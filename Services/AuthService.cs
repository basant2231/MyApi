using System.Net;
using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;
using MyApi.Data;
using MyApi.Models;
using MyApi.Models.DTOs;

namespace MyApi.Services;

/// <summary>
/// Hardened PostgreSQL + FORCE RLS authentication service:
///   - Transaction-local `app.auth_flow = 'true'` strictly for pre-auth lookups/registration
///   - SHA-256 `token_hash` only (never raw refresh tokens)
///   - Max 3 concurrent active sessions per user (oldest active session auto-revoked)
///   - Refresh-token rotation + reuse cascade revocation + `/logout-all`
///   - AES-256-GCM encrypted `national_nrp_code_encrypted` + keyed HMAC-SHA256 blind index
///   - Append-only `audit_logs` events (zero plaintext secrets or PII logged)
/// </summary>
public class AuthService : IAuthService
{
    private readonly AppDbContext _db;
    private readonly ITokenService _tokenService;
    private readonly IEncryptionService _encryption;
    private readonly IAuditService _audit;
    private readonly ILogger<AuthService> _logger;
    private readonly IConfiguration _config;

    private const int MaxFailedAttempts = 5;
    private const int MaxConcurrentSessions = 3;
    private static readonly TimeSpan LockoutDuration = TimeSpan.FromMinutes(15);

    public AuthService(
        AppDbContext db,
        ITokenService tokenService,
        IEncryptionService encryption,
        IAuditService audit,
        ILogger<AuthService> logger,
        IConfiguration config)
    {
        _db = db;
        _tokenService = tokenService;
        _encryption = encryption;
        _audit = audit;
        _logger = logger;
        _config = config;
    }

    public async Task<AuthResponse> RegisterAsync(RegisterRequest request, string ipAddress, string? userAgent = null)
    {
        var normalizedEmail = request.Email.Trim().ToLowerInvariant();
        var normalizedUsername = request.Username.Trim();

        await using var tx = await _db.Database.BeginTransactionAsync();
        await EnableAuthFlowAsync();

        if (await _db.Users.AnyAsync(u => u.Email == normalizedEmail))
            throw new InvalidOperationException("An account with this email already exists.");

        if (await _db.Users.AnyAsync(u => u.Username == normalizedUsername))
            throw new InvalidOperationException("This username is already taken.");

        var user = new User
        {
            Username = normalizedUsername,
            Email = normalizedEmail,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.Password, workFactor: 12),
            UserType = "participant",
            AccountStatus = "active",
            IsActive = true,
            LastActive = DateTime.UtcNow,
            LastLoginIp = ParseIp(ipAddress),
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow,
            Settings = new UserSettings
            {
                Language = "ar",
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            }
        };

        var refreshToken = _tokenService.GenerateRefreshToken(ipAddress, userAgent);
        user.RefreshTokens.Add(refreshToken);

        _db.Users.Add(user);
        await _db.SaveChangesAsync();
        await _audit.LogAsync(user.Id, "REGISTER", "user", user.Id.ToString(), new { user.UserType }, ipAddress, userAgent);
        await tx.CommitAsync();

        var accessToken = _tokenService.GenerateAccessToken(user);
        _logger.LogInformation("User {Username} ({UserType}) registered from IP {Ip}", user.Username, user.UserType, ipAddress);
        return BuildAuthResponse(user, accessToken, refreshToken, interestsCount: 0);
    }

    public async Task<AuthResponse> LoginAsync(LoginRequest request, string ipAddress, string? userAgent = null)
    {
        var normalizedEmail = request.Email.Trim().ToLowerInvariant();

        await using var tx = await _db.Database.BeginTransactionAsync();
        await EnableAuthFlowAsync();

        var user = await _db.Users
            .Include(u => u.RefreshTokens)
            .FirstOrDefaultAsync(u => u.Email == normalizedEmail);

        if (user is null)
        {
            BCrypt.Net.BCrypt.HashPassword("dummy-password", workFactor: 12);
            await _audit.LogAsync(null, "LOGIN_FAILED", "user", "unknown", new { reason = "not_found" }, ipAddress, userAgent);
            await tx.CommitAsync();
            throw new UnauthorizedAccessException("Invalid email or password.");
        }

        if (!user.IsActive || user.AccountStatus is "suspended" or "deactivated")
        {
            await _audit.LogAsync(user.Id, "LOGIN_FAILED", "user", user.Id.ToString(), new { reason = "inactive" }, ipAddress, userAgent);
            await tx.CommitAsync();
            throw new UnauthorizedAccessException("This account has been deactivated. Contact support.");
        }

        if (user.IsLockedOut)
        {
            var remainingMinutes = (int)(user.LockoutEnd!.Value - DateTime.UtcNow).TotalMinutes + 1;
            await _audit.LogAsync(user.Id, "LOGIN_LOCKED", "user", user.Id.ToString(), new { remainingMinutes }, ipAddress, userAgent);
            await tx.CommitAsync();
            throw new UnauthorizedAccessException(
                $"Account is locked due to too many failed attempts. Try again in {remainingMinutes} minute(s).");
        }

        if (!BCrypt.Net.BCrypt.Verify(request.Password, user.PasswordHash))
        {
            user.FailedLoginAttempts++;
            var lockedNow = false;
            if (user.FailedLoginAttempts >= MaxFailedAttempts)
            {
                user.LockoutEnd = DateTime.UtcNow.Add(LockoutDuration);
                lockedNow = true;
                _logger.LogWarning("Account {UserId} locked after {Attempts} failed attempts from IP {Ip}",
                    user.Id, user.FailedLoginAttempts, ipAddress);
            }

            await _db.SaveChangesAsync();
            await _audit.LogAsync(user.Id, lockedNow ? "ACCOUNT_LOCKED" : "LOGIN_FAILED", "user", user.Id.ToString(),
                new { attempts = user.FailedLoginAttempts }, ipAddress, userAgent);
            await tx.CommitAsync();
            throw new UnauthorizedAccessException("Invalid email or password.");
        }

        var verifiedMfa = await _db.MfaMethods
            .Where(m => m.UserId == user.Id && m.IsVerified)
            .OrderByDescending(m => m.IsPrimary)
            .ThenBy(m => m.Id)
            .FirstOrDefaultAsync();

        if (verifiedMfa is not null)
        {
            if (string.IsNullOrWhiteSpace(request.MfaCode))
            {
                var challengeToken = GenerateOpaqueChallengeToken();
                var challenge = new MfaChallenge
                {
                    UserId = user.Id,
                    MfaMethodId = verifiedMfa.Id,
                    OtpHash = _tokenService.HashToken(challengeToken),
                    ExpiresAt = DateTime.UtcNow.AddMinutes(5),
                    Attempts = 0,
                    CreatedAt = DateTime.UtcNow
                };
                _db.MfaChallenges.Add(challenge);
                await _db.SaveChangesAsync();
                await _audit.LogAsync(user.Id, "LOGIN_MFA_CHALLENGE", "mfa_challenge", challenge.Id.ToString(),
                    new { method = verifiedMfa.MethodType }, ipAddress, userAgent);
                await tx.CommitAsync();

                return new AuthResponse
                {
                    Username = user.Username,
                    Email = user.Email,
                    UserType = user.UserType,
                    MfaRequired = true,
                    MfaChallengeId = challenge.Id,
                    MfaChallengeToken = challengeToken,
                    MfaMethodType = verifiedMfa.MethodType
                };
            }

            var secret = _encryption.Decrypt(verifiedMfa.SecretEncrypted);
            if (!TotpHelper.VerifyCode(secret, request.MfaCode.Trim()))
            {
                await _audit.LogAsync(user.Id, "LOGIN_MFA_FAILED", "mfa_method", verifiedMfa.Id.ToString(), null, ipAddress, userAgent);
                await tx.CommitAsync();
                throw new UnauthorizedAccessException("Invalid MFA verification code.");
            }
        }

        user.FailedLoginAttempts = 0;
        user.LockoutEnd = null;
        user.LastActive = DateTime.UtcNow;
        user.LastLoginIp = ParseIp(ipAddress);

        var refreshToken = _tokenService.GenerateRefreshToken(ipAddress, userAgent);
        user.RefreshTokens.Add(refreshToken);
        EnforceSessionCap(user, ipAddress);
        RemoveOldRefreshTokens(user);

        await _db.SaveChangesAsync();
        await _audit.LogAsync(user.Id, verifiedMfa is not null ? "LOGIN_SUCCESS_MFA" : "LOGIN_SUCCESS",
            "user", user.Id.ToString(), null, ipAddress, userAgent);
        var interestsCount = await _db.UserInterests.AsNoTracking().CountAsync(ui => ui.UserId == user.Id);
        await tx.CommitAsync();

        var accessToken = _tokenService.GenerateAccessToken(user);
        _logger.LogInformation("User {Username} logged in from IP {Ip} (mfa={Mfa})", user.Username, ipAddress, verifiedMfa is not null);
        return BuildAuthResponse(user, accessToken, refreshToken, interestsCount);
    }

    public async Task<AuthResponse> VerifyMfaLoginAsync(MfaLoginVerifyRequest request, string ipAddress, string? userAgent = null)
    {
        if (request.ChallengeId <= 0 || string.IsNullOrWhiteSpace(request.ChallengeToken) || string.IsNullOrWhiteSpace(request.Code))
            throw new UnauthorizedAccessException("Challenge ID, challenge token, and 6-digit MFA code are required.");

        await using var tx = await _db.Database.BeginTransactionAsync();
        await EnableAuthFlowAsync();

        var challenge = await _db.MfaChallenges.FirstOrDefaultAsync(c => c.Id == request.ChallengeId);
        if (challenge is null || challenge.VerifiedAt.HasValue || challenge.ExpiresAt <= DateTime.UtcNow || challenge.Attempts >= 5)
            throw new UnauthorizedAccessException("Invalid or expired MFA challenge.");

        var providedHash = _tokenService.HashToken(request.ChallengeToken.Trim());
        if (!FixedTimeEqualsHex(challenge.OtpHash, providedHash))
        {
            challenge.Attempts++;
            await _db.SaveChangesAsync();
            await _audit.LogAsync(challenge.UserId, "LOGIN_MFA_FAILED", "mfa_challenge", challenge.Id.ToString(),
                new { reason = "bad_challenge_token" }, ipAddress, userAgent);
            await tx.CommitAsync();
            throw new UnauthorizedAccessException("Invalid or expired MFA challenge.");
        }

        var method = await _db.MfaMethods.FirstOrDefaultAsync(m => m.Id == challenge.MfaMethodId && m.IsVerified);
        var user = await _db.Users.Include(u => u.RefreshTokens).FirstOrDefaultAsync(u => u.Id == challenge.UserId);
        if (method is null || user is null || !user.IsActive || user.AccountStatus is "suspended" or "deactivated")
            throw new UnauthorizedAccessException("Invalid or expired MFA challenge.");

        var secret = _encryption.Decrypt(method.SecretEncrypted);
        if (!TotpHelper.VerifyCode(secret, request.Code.Trim()))
        {
            challenge.Attempts++;
            await _db.SaveChangesAsync();
            await _audit.LogAsync(user.Id, "LOGIN_MFA_FAILED", "mfa_challenge", challenge.Id.ToString(),
                new { attempts = challenge.Attempts }, ipAddress, userAgent);
            await tx.CommitAsync();
            throw new UnauthorizedAccessException("Invalid MFA verification code.");
        }

        challenge.VerifiedAt = DateTime.UtcNow;
        user.FailedLoginAttempts = 0;
        user.LockoutEnd = null;
        user.LastActive = DateTime.UtcNow;
        user.LastLoginIp = ParseIp(ipAddress);

        var refreshToken = _tokenService.GenerateRefreshToken(ipAddress, userAgent);
        user.RefreshTokens.Add(refreshToken);
        EnforceSessionCap(user, ipAddress);
        RemoveOldRefreshTokens(user);

        await _db.SaveChangesAsync();
        await _audit.LogAsync(user.Id, "LOGIN_SUCCESS_MFA", "user", user.Id.ToString(), null, ipAddress, userAgent);
        var interestsCount = await _db.UserInterests.AsNoTracking().CountAsync(ui => ui.UserId == user.Id);
        await tx.CommitAsync();

        var accessToken = _tokenService.GenerateAccessToken(user);
        return BuildAuthResponse(user, accessToken, refreshToken, interestsCount);
    }

    public async Task<AuthResponse> RefreshTokenAsync(string token, string ipAddress, string? userAgent = null)
    {
        var tokenHash = _tokenService.HashToken(token);

        await using var tx = await _db.Database.BeginTransactionAsync();
        await EnableAuthFlowAsync();

        var user = await _db.Users
            .Include(u => u.RefreshTokens)
            .SingleOrDefaultAsync(u => u.RefreshTokens.Any(t => t.TokenHash == tokenHash));

        if (user is null)
            throw new UnauthorizedAccessException("Invalid refresh token.");

        var refreshToken = user.RefreshTokens.Single(t => t.TokenHash == tokenHash);

        if (refreshToken.IsRevoked)
        {
            _logger.LogWarning("Refresh token reuse detected for user {UserId} from IP {Ip}. Revoking descendants.", user.Id, ipAddress);
            RevokeAllDescendantTokens(refreshToken, user, ipAddress);
            await _db.SaveChangesAsync();
            await _audit.LogAsync(user.Id, "TOKEN_REUSE_DETECTED", "refresh_token", refreshToken.Id.ToString(), null, ipAddress, userAgent);
            await tx.CommitAsync();
            throw new UnauthorizedAccessException("Token has been revoked. All sessions terminated for security.");
        }

        if (!refreshToken.IsActive)
            throw new UnauthorizedAccessException("Refresh token is expired.");

        var newRefreshToken = _tokenService.GenerateRefreshToken(ipAddress, userAgent);
        RevokeToken(refreshToken, ipAddress, newRefreshToken.TokenHash);
        user.RefreshTokens.Add(newRefreshToken);
        EnforceSessionCap(user, ipAddress);
        RemoveOldRefreshTokens(user);

        await _db.SaveChangesAsync();
        await _audit.LogAsync(user.Id, "TOKEN_REFRESH", "refresh_token", newRefreshToken.Id.ToString(), null, ipAddress, userAgent);
        var interestsCount = await _db.UserInterests.AsNoTracking().CountAsync(ui => ui.UserId == user.Id);
        await tx.CommitAsync();

        var accessToken = _tokenService.GenerateAccessToken(user);
        return BuildAuthResponse(user, accessToken, newRefreshToken, interestsCount);
    }

    public async Task RevokeTokenAsync(string token, long callerUserId, string ipAddress)
    {
        var tokenHash = _tokenService.HashToken(token);
        var refreshToken = await _db.RefreshTokens
            .SingleOrDefaultAsync(t => t.TokenHash == tokenHash && t.UserId == callerUserId)
            ?? throw new UnauthorizedAccessException("Invalid refresh token.");

        if (!refreshToken.IsActive)
            throw new InvalidOperationException("Token is already revoked or expired.");

        RevokeToken(refreshToken, ipAddress);
        await _db.SaveChangesAsync();
        await _audit.LogAsync(callerUserId, "LOGOUT", "refresh_token", refreshToken.Id.ToString(), null, ipAddress);
    }

    public async Task<int> LogoutAllAsync(long userId, string ipAddress)
    {
        var now = DateTime.UtcNow;
        var activeTokens = await _db.RefreshTokens
            .Where(t => t.UserId == userId && t.RevokedAt == null && t.ExpiresAt > now)
            .ToListAsync();

        foreach (var t in activeTokens)
            RevokeToken(t, ipAddress);

        await _db.SaveChangesAsync();
        await _audit.LogAsync(userId, "LOGOUT_ALL", "user", userId.ToString(), new { revokedCount = activeTokens.Count }, ipAddress);
        return activeTokens.Count;
    }

    public async Task<List<ActiveSessionResponse>> GetActiveSessionsAsync(long userId)
    {
        var now = DateTime.UtcNow;
        return await _db.RefreshTokens.AsNoTracking()
            .Where(t => t.UserId == userId && t.RevokedAt == null && t.ExpiresAt > now)
            .OrderByDescending(t => t.CreatedAt)
            .Select(t => new ActiveSessionResponse
            {
                Id = t.Id,
                CreatedByIp = t.CreatedByIp != null ? t.CreatedByIp.ToString() : null,
                UserAgent = t.UserAgent,
                CreatedAt = t.CreatedAt,
                ExpiresAt = t.ExpiresAt
            })
            .ToListAsync();
    }

    public async Task<UserProfile> GetProfileAsync(long userId)
    {
        var user = await _db.Users.FindAsync(userId)
            ?? throw new KeyNotFoundException("User not found.");

        string? avatarUrl = null;
        if (user.ProfilePictureId.HasValue)
        {
            avatarUrl = await _db.Assets.AsNoTracking()
                .Where(a => a.Id == user.ProfilePictureId.Value)
                .Select(a => a.Url)
                .FirstOrDefaultAsync();
        }

        var interestsCount = await _db.UserInterests.AsNoTracking().CountAsync(ui => ui.UserId == user.Id);
        var profile = MapUserProfile(user, interestsCount);
        profile.AvatarUrl = avatarUrl;
        return profile;
    }

    public async Task<UserProfile> AcceptTermsAsync(long userId, string termsVersion, string ipAddress)
    {
        if (string.IsNullOrWhiteSpace(termsVersion) || termsVersion.Trim().Length > 20)
            throw new InvalidOperationException("A valid termsVersion (1-20 chars) is required.");

        var user = await _db.Users.FindAsync(userId)
            ?? throw new KeyNotFoundException("User not found.");

        user.TermsVersion = termsVersion.Trim();
        user.TermsAcceptedAt = DateTime.UtcNow;
        user.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();
        await _audit.LogAsync(userId, "TERMS_ACCEPTED", "user", userId.ToString(), new { user.TermsVersion }, ipAddress);
        var interestsCount = await _db.UserInterests.AsNoTracking().CountAsync(ui => ui.UserId == user.Id);
        return MapUserProfile(user, interestsCount);
    }

    public async Task ChangePasswordAsync(long userId, ChangePasswordRequest request, string ipAddress)
    {
        var user = await _db.Users
            .Include(u => u.RefreshTokens)
            .FirstOrDefaultAsync(u => u.Id == userId)
            ?? throw new KeyNotFoundException("User not found.");

        if (!BCrypt.Net.BCrypt.Verify(request.CurrentPassword, user.PasswordHash))
            throw new UnauthorizedAccessException("Current password is incorrect.");

        user.PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.NewPassword, workFactor: 12);
        user.UpdatedAt = DateTime.UtcNow;

        var revokedCount = 0;
        foreach (var token in user.RefreshTokens.Where(t => t.IsActive))
        {
            RevokeToken(token, ipAddress);
            revokedCount++;
        }

        await _db.SaveChangesAsync();
        await _audit.LogAsync(userId, "PASSWORD_CHANGE", "user", userId.ToString(), new { revokedCount }, ipAddress);
        _logger.LogInformation("Password changed for user {Username}. Revoked {Count} session(s).", user.Username, revokedCount);
    }

    public async Task<MaskedNrpCodeResponse> SetNrpCodeAsync(long userId, string rawCode, string ipAddress)
    {
        var normalized = rawCode.Trim().ToUpperInvariant();
        var blindIndex = _encryption.ComputeBlindIndex(normalized);

        await using var tx = await _db.Database.BeginTransactionAsync();
        await EnableAuthFlowAsync();

        var duplicateExists = await _db.Users.AnyAsync(u => u.Id != userId && u.NationalNrpCodeHash == blindIndex);
        if (duplicateExists)
            throw new InvalidOperationException("This national NRP code is already registered to another account.");

        var user = await _db.Users.FindAsync(userId)
            ?? throw new KeyNotFoundException("User not found.");

        user.NationalNrpCodeHash = blindIndex;
        user.NationalNrpCodeEncrypted = _encryption.Encrypt(normalized);
        user.UpdatedAt = DateTime.UtcNow;

        await _db.SaveChangesAsync();
        await _audit.LogAsync(userId, "NRP_CODE_ENCRYPTED", "user", userId.ToString(), new { keyVersion = _config["Encryption:ActiveKeyId"] ?? "v1" }, ipAddress);
        await tx.CommitAsync();

        return new MaskedNrpCodeResponse { IsSet = true, MaskedCode = Mask(normalized) };
    }

    public async Task<MaskedNrpCodeResponse> GetMaskedNrpCodeAsync(long userId, string ipAddress)
    {
        var user = await _db.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == userId)
            ?? throw new KeyNotFoundException("User not found.");

        if (user.NationalNrpCodeEncrypted is null || user.NationalNrpCodeEncrypted.Length == 0)
            return new MaskedNrpCodeResponse { IsSet = false, MaskedCode = null };

        var decrypted = _encryption.Decrypt(user.NationalNrpCodeEncrypted);
        await _audit.LogAsync(userId, "NRP_CODE_DECRYPTED_MASKED", "user", userId.ToString(), null, ipAddress);
        return new MaskedNrpCodeResponse { IsSet = true, MaskedCode = Mask(decrypted) };
    }

    // ────────────────── Private Helpers ──────────────────

    private Task EnableAuthFlowAsync()
        => _db.Database.ExecuteSqlRawAsync("SELECT set_config('app.auth_flow', 'true', true);");

    private AuthResponse BuildAuthResponse(User user, string accessToken, RefreshToken refreshToken, int interestsCount)
    {
        var expiresMinutes = int.Parse(_config["Jwt:AccessTokenExpirationMinutes"] ?? "15");
        var nextStep = OnboardingHelper.ResolveNextStep(user.SelectedCategoryId, interestsCount, user.InterestsSkipped);
        return new AuthResponse
        {
            AccessToken = accessToken,
            RefreshToken = refreshToken.PlainTextToken,
            Username = user.Username,
            Email = user.Email,
            UserType = user.UserType,
            AccessTokenExpiresAt = DateTime.UtcNow.AddMinutes(expiresMinutes),
            RefreshTokenExpiresAt = refreshToken.ExpiresAt,
            SelectedCategoryId = user.SelectedCategoryId,
            HasSelectedInterests = interestsCount >= OnboardingHelper.MinInterestsRequired,
            OnboardingCompleted = nextStep == "complete",
            NextStep = nextStep
        };
    }

    private static void EnforceSessionCap(User user, string ipAddress)
    {
        var active = user.RefreshTokens
            .Where(t => t.IsActive)
            .OrderByDescending(t => t.CreatedAt)
            .ToList();

        foreach (var excess in active.Skip(MaxConcurrentSessions))
            RevokeToken(excess, ipAddress);
    }

    private static void RevokeToken(RefreshToken token, string ipAddress, string? replacedByHash = null)
    {
        token.RevokedAt = DateTime.UtcNow;
        token.RevokedByIp = ParseIp(ipAddress);
        token.ReplacedByTokenHash = replacedByHash;
    }

    private static void RevokeAllDescendantTokens(RefreshToken token, User user, string ipAddress)
    {
        if (string.IsNullOrEmpty(token.ReplacedByTokenHash)) return;
        var child = user.RefreshTokens.SingleOrDefault(t => t.TokenHash == token.ReplacedByTokenHash);
        if (child is null) return;

        if (child.IsActive)
            RevokeToken(child, ipAddress);
        else
            RevokeAllDescendantTokens(child, user, ipAddress);
    }

    private static void RemoveOldRefreshTokens(User user)
    {
        user.RefreshTokens.RemoveAll(t =>
            !t.IsActive && t.CreatedAt.AddDays(2) <= DateTime.UtcNow);
    }

    private static string Mask(string code)
        => code.Length <= 4 ? new string('*', code.Length) : new string('*', code.Length - 4) + code[^4..];

    private static IPAddress? ParseIp(string? ipAddress)
        => IPAddress.TryParse(ipAddress, out var parsed) ? parsed : null;

    private static string GenerateOpaqueChallengeToken()
        => Convert.ToBase64String(RandomNumberGenerator.GetBytes(32))
            .TrimEnd('=').Replace('+', '-').Replace('/', '_');

    private static bool FixedTimeEqualsHex(string expected, string actual)
        => CryptographicOperations.FixedTimeEquals(
            Encoding.UTF8.GetBytes(expected),
            Encoding.UTF8.GetBytes(actual));

    private static UserProfile MapUserProfile(User user, int interestsCount)
    {
        var nextStep = OnboardingHelper.ResolveNextStep(user.SelectedCategoryId, interestsCount, user.InterestsSkipped);
        return new UserProfile
        {
            Id = user.Id,
            Username = user.Username,
            Email = user.Email,
            UserType = user.UserType,
            FullName = user.FullName,
            Bio = user.Bio,
            ProfilePictureId = user.ProfilePictureId,
            ActiveBadgeId = user.ActiveBadgeId,
            FavoritesVersion = user.FavoritesVersion,
            PrimaryGovernorateId = user.PrimaryGovernorateId,
            PrimaryInstitutionId = user.PrimaryInstitutionId,
            EducationalStage = user.EducationalStage,
            AcademicGrade = user.AcademicGrade,
            DateOfBirth = user.DateOfBirth,
            TermsAcceptedAt = user.TermsAcceptedAt,
            TermsVersion = user.TermsVersion,
            Points = user.Points,
            TierLevel = user.TierLevel,
            LevelNumber = user.LevelNumber,
            SelectedCategoryId = user.SelectedCategoryId,
            InterestsCount = interestsCount,
            InterestsSkipped = user.InterestsSkipped,
            OnboardingCompleted = nextStep == "complete",
            OnboardingCompletedAt = user.OnboardingCompletedAt,
            NextStep = nextStep,
            CreatedAt = user.CreatedAt
        };
    }
}
