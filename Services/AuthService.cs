using System.Net;
using Microsoft.EntityFrameworkCore;
using MyApi.Data;
using MyApi.Models;
using MyApi.Models.DTOs;

namespace MyApi.Services;

/// <summary>
/// PostgreSQL + RLS-aware authentication service.
/// Uses transaction-local `app.auth_flow = 'true'` only for pre-auth lookups/registration,
/// stores SHA-256 `token_hash` only (never raw refresh tokens), and keeps lockout/rotation rules.
/// </summary>
public class AuthService : IAuthService
{
    private readonly AppDbContext _db;
    private readonly ITokenService _tokenService;
    private readonly ILogger<AuthService> _logger;
    private readonly IConfiguration _config;

    private const int MaxFailedAttempts = 5;
    private static readonly TimeSpan LockoutDuration = TimeSpan.FromMinutes(15);

    public AuthService(
        AppDbContext db,
        ITokenService tokenService,
        ILogger<AuthService> logger,
        IConfiguration config)
    {
        _db = db;
        _tokenService = tokenService;
        _logger = logger;
        _config = config;
    }

    public async Task<AuthResponse> RegisterAsync(RegisterRequest request, string ipAddress)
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

        var refreshToken = _tokenService.GenerateRefreshToken(ipAddress);
        user.RefreshTokens.Add(refreshToken);

        _db.Users.Add(user);
        await _db.SaveChangesAsync();
        await tx.CommitAsync();

        var accessToken = _tokenService.GenerateAccessToken(user);
        _logger.LogInformation("User {Username} ({UserType}) registered from IP {Ip}", user.Username, user.UserType, ipAddress);

        return BuildAuthResponse(user, accessToken, refreshToken);
    }

    public async Task<AuthResponse> LoginAsync(LoginRequest request, string ipAddress)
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
            throw new UnauthorizedAccessException("Invalid email or password.");
        }

        if (!user.IsActive || user.AccountStatus is "suspended" or "deactivated")
            throw new UnauthorizedAccessException("This account has been deactivated. Contact support.");

        if (user.IsLockedOut)
        {
            var remainingMinutes = (int)(user.LockoutEnd!.Value - DateTime.UtcNow).TotalMinutes + 1;
            _logger.LogWarning("Locked account login attempt for {Email} from IP {Ip}", normalizedEmail, ipAddress);
            throw new UnauthorizedAccessException(
                $"Account is locked due to too many failed attempts. Try again in {remainingMinutes} minute(s).");
        }

        if (!BCrypt.Net.BCrypt.Verify(request.Password, user.PasswordHash))
        {
            user.FailedLoginAttempts++;
            if (user.FailedLoginAttempts >= MaxFailedAttempts)
            {
                user.LockoutEnd = DateTime.UtcNow.Add(LockoutDuration);
                _logger.LogWarning("Account {Email} locked after {Attempts} failed attempts from IP {Ip}",
                    normalizedEmail, user.FailedLoginAttempts, ipAddress);
            }

            await _db.SaveChangesAsync();
            await tx.CommitAsync();
            throw new UnauthorizedAccessException("Invalid email or password.");
        }

        user.FailedLoginAttempts = 0;
        user.LockoutEnd = null;
        user.LastActive = DateTime.UtcNow;
        user.LastLoginIp = ParseIp(ipAddress);

        var refreshToken = _tokenService.GenerateRefreshToken(ipAddress);
        user.RefreshTokens.Add(refreshToken);
        RemoveOldRefreshTokens(user);

        await _db.SaveChangesAsync();
        await tx.CommitAsync();

        var accessToken = _tokenService.GenerateAccessToken(user);
        _logger.LogInformation("User {Username} logged in from IP {Ip}", user.Username, ipAddress);

        return BuildAuthResponse(user, accessToken, refreshToken);
    }

    public async Task<AuthResponse> RefreshTokenAsync(string token, string ipAddress)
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
            _logger.LogWarning(
                "Attempted reuse of revoked refresh token for user {UserId} from IP {Ip}. Revoking descendants.",
                user.Id, ipAddress);

            RevokeAllDescendantTokens(refreshToken, user, ipAddress);
            await _db.SaveChangesAsync();
            await tx.CommitAsync();
            throw new UnauthorizedAccessException("Token has been revoked. All sessions terminated for security.");
        }

        if (!refreshToken.IsActive)
            throw new UnauthorizedAccessException("Refresh token is expired.");

        var newRefreshToken = _tokenService.GenerateRefreshToken(ipAddress);
        RevokeToken(refreshToken, ipAddress, newRefreshToken.TokenHash);
        user.RefreshTokens.Add(newRefreshToken);
        RemoveOldRefreshTokens(user);

        await _db.SaveChangesAsync();
        await tx.CommitAsync();

        var accessToken = _tokenService.GenerateAccessToken(user);
        _logger.LogInformation("Token refreshed for user {Username} from IP {Ip}", user.Username, ipAddress);

        return BuildAuthResponse(user, accessToken, newRefreshToken);
    }

    public async Task RevokeTokenAsync(string token, long callerUserId, string ipAddress)
    {
        var tokenHash = _tokenService.HashToken(token);
        var refreshToken = await _db.RefreshTokens
            .SingleOrDefaultAsync(t => t.TokenHash == tokenHash && t.UserId == callerUserId);

        if (refreshToken is null)
            throw new UnauthorizedAccessException("Invalid refresh token.");

        if (!refreshToken.IsActive)
            throw new InvalidOperationException("Token is already revoked or expired.");

        RevokeToken(refreshToken, ipAddress);
        await _db.SaveChangesAsync();

        _logger.LogInformation("Refresh token revoked for user {UserId} from IP {Ip}", callerUserId, ipAddress);
    }

    public async Task<UserProfile> GetProfileAsync(long userId)
    {
        var user = await _db.Users.FindAsync(userId)
            ?? throw new KeyNotFoundException("User not found.");

        return new UserProfile
        {
            Id = user.Id,
            Username = user.Username,
            Email = user.Email,
            UserType = user.UserType,
            FullName = user.FullName,
            Points = user.Points,
            TierLevel = user.TierLevel,
            LevelNumber = user.LevelNumber,
            CreatedAt = user.CreatedAt
        };
    }

    public async Task ChangePasswordAsync(long userId, ChangePasswordRequest request)
    {
        var user = await _db.Users
            .Include(u => u.RefreshTokens)
            .FirstOrDefaultAsync(u => u.Id == userId)
            ?? throw new KeyNotFoundException("User not found.");

        if (!BCrypt.Net.BCrypt.Verify(request.CurrentPassword, user.PasswordHash))
            throw new UnauthorizedAccessException("Current password is incorrect.");

        user.PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.NewPassword, workFactor: 12);
        user.UpdatedAt = DateTime.UtcNow;

        foreach (var token in user.RefreshTokens.Where(t => t.IsActive))
        {
            RevokeToken(token, "system");
        }

        await _db.SaveChangesAsync();
        _logger.LogInformation("Password changed for user {Username}. All sessions revoked.", user.Username);
    }

    // ────────────────── Private Helpers ──────────────────

    private Task EnableAuthFlowAsync()
        => _db.Database.ExecuteSqlRawAsync("SELECT set_config('app.auth_flow', 'true', true);");

    private AuthResponse BuildAuthResponse(User user, string accessToken, RefreshToken refreshToken)
    {
        var expiresMinutes = int.Parse(_config["Jwt:AccessTokenExpirationMinutes"] ?? "15");
        return new AuthResponse
        {
            AccessToken = accessToken,
            RefreshToken = refreshToken.PlainTextToken,
            Username = user.Username,
            Email = user.Email,
            UserType = user.UserType,
            AccessTokenExpiresAt = DateTime.UtcNow.AddMinutes(expiresMinutes),
            RefreshTokenExpiresAt = refreshToken.ExpiresAt
        };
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

    private static IPAddress? ParseIp(string? ipAddress)
        => IPAddress.TryParse(ipAddress, out var parsed) ? parsed : null;
}
