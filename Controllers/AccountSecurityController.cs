using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using MyApi.Data;
using MyApi.Models;
using MyApi.Models.DTOs;
using MyApi.Services;

namespace MyApi.Controllers;

[ApiController]
[Route("api/auth")]
[Tags("Auth")]
[Produces("application/json")]
[EnableRateLimiting("auth")]
public class AccountSecurityController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly ITokenService _tokenService;
    private readonly IEncryptionService _encryption;
    private readonly IAuditService _audit;
    private readonly IOtpDeliveryService _otpDelivery;
    private readonly IHostEnvironment _env;
    private readonly ILogger<AccountSecurityController> _logger;

    public AccountSecurityController(
        AppDbContext db,
        ITokenService tokenService,
        IEncryptionService encryption,
        IAuditService audit,
        IOtpDeliveryService otpDelivery,
        IHostEnvironment env,
        ILogger<AccountSecurityController> logger)
    {
        _db = db;
        _tokenService = tokenService;
        _encryption = encryption;
        _audit = audit;
        _otpDelivery = otpDelivery;
        _env = env;
        _logger = logger;
    }

    /// <summary>
    /// Issues a 10-minute hashed 6-digit OTP in `password_reset_tokens`.
    /// Never reveals whether an email exists. Email delivery integration replaces dev-only response field.
    /// </summary>
    [HttpPost("forgot-password")]
    [ProducesResponseType(typeof(ApiResponse<ForgotPasswordAcceptedResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> ForgotPassword([FromBody] ForgotPasswordRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Email))
            return BadRequest(ApiResponse.Fail("Email is required."));

        var email = request.Email.Trim().ToLowerInvariant();
        string? devOtp = null;

        await using var tx = await _db.Database.BeginTransactionAsync();
        await _db.Database.ExecuteSqlRawAsync("SELECT set_config('app.auth_flow', 'true', true);");

        var user = await _db.Users.FirstOrDefaultAsync(u => u.Email == email);
        if (user is not null && user.IsActive)
        {
            var otp = RandomNumberGenerator.GetInt32(100000, 1000000).ToString("D6");
            _db.PasswordResetTokens.Add(new PasswordResetToken
            {
                UserId = user.Id,
                Purpose = "password_reset",
                OtpHash = _tokenService.HashToken(otp),
                ExpiresAt = DateTime.UtcNow.AddMinutes(10),
                CreatedAt = DateTime.UtcNow
            });
            await _db.SaveChangesAsync();
            await _audit.LogAsync(user.Id, "PASSWORD_RESET_REQUESTED", "user", user.Id.ToString(), null, GetIp());
            await _otpDelivery.SendPasswordResetOtpAsync(email, otp, HttpContext.RequestAborted);
            if (_env.IsDevelopment()) devOtp = otp;
            _logger.LogInformation("Password reset OTP created for user {UserId}.", user.Id);
        }

        await tx.CommitAsync();

        var response = new ForgotPasswordAcceptedResponse
        {
            Message = "If the account exists, an OTP has been dispatched.",
            DevOtp = _env.IsDevelopment() ? devOtp : null
        };
        return Ok(ApiResponse<ForgotPasswordAcceptedResponse>.Ok(response));
    }

    [HttpPost("reset-password")]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status200OK)]
    public async Task<IActionResult> ResetPassword([FromBody] ResetPasswordRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Email) || string.IsNullOrWhiteSpace(request.Otp) ||
            string.IsNullOrWhiteSpace(request.NewPassword) || request.NewPassword.Length < 12)
            return BadRequest(ApiResponse.Fail("Valid email, 6-digit OTP, and 12+ character password are required."));

        var email = request.Email.Trim().ToLowerInvariant();
        var otpHash = _tokenService.HashToken(request.Otp.Trim());

        await using var tx = await _db.Database.BeginTransactionAsync();
        await _db.Database.ExecuteSqlRawAsync("SELECT set_config('app.auth_flow', 'true', true);");

        var user = await _db.Users.Include(u => u.RefreshTokens).FirstOrDefaultAsync(u => u.Email == email);
        if (user is null)
            return BadRequest(ApiResponse.Fail("Invalid or expired OTP."));

        var token = await _db.PasswordResetTokens
            .Where(t => t.UserId == user.Id && t.Purpose == "password_reset" && t.UsedAt == null && t.ExpiresAt > DateTime.UtcNow)
            .OrderByDescending(t => t.CreatedAt)
            .FirstOrDefaultAsync();

        if (token is null || token.Attempts >= 5)
            return BadRequest(ApiResponse.Fail("Invalid or expired OTP."));

        if (!CryptographicOperations.FixedTimeEquals(
                Encoding.UTF8.GetBytes(token.OtpHash),
                Encoding.UTF8.GetBytes(otpHash)))
        {
            token.Attempts++;
            await _db.SaveChangesAsync();
            await tx.CommitAsync();
            return BadRequest(ApiResponse.Fail("Invalid or expired OTP."));
        }

        token.UsedAt = DateTime.UtcNow;
        user.PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.NewPassword, workFactor: 12);
        user.FailedLoginAttempts = 0;
        user.LockoutEnd = null;
        user.UpdatedAt = DateTime.UtcNow;

        foreach (var rt in user.RefreshTokens.Where(t => t.RevokedAt == null))
            rt.RevokedAt = DateTime.UtcNow;

        await _db.SaveChangesAsync();
        await _audit.LogAsync(user.Id, "PASSWORD_RESET_COMPLETED", "user", user.Id.ToString(), null, GetIp());
        await tx.CommitAsync();

        return Ok(ApiResponse.Ok("Password reset successfully. Please log in with your new password."));
    }

    [Authorize]
    [HttpPost("mfa/enroll")]
    [ProducesResponseType(typeof(ApiResponse<MfaEnrollResponse>), StatusCodes.Status201Created)]
    public async Task<IActionResult> EnrollTotp()
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized(ApiResponse.Fail("Invalid token.", 401));
        var email = User.FindFirst(ClaimTypes.Email)?.Value ?? $"user-{userId}";

        var secretBase32 = TotpHelper.GenerateBase32Secret();
        var method = new MfaMethod
        {
            UserId = userId.Value,
            MethodType = "totp",
            SecretEncrypted = _encryption.Encrypt(secretBase32),
            DestinationMasked = "Authenticator App",
            IsPrimary = !await _db.MfaMethods.AnyAsync(m => m.UserId == userId.Value && m.IsVerified),
            IsVerified = false,
            CreatedAt = DateTime.UtcNow
        };

        _db.MfaMethods.Add(method);
        await _db.SaveChangesAsync();
        await _audit.LogAsync(userId.Value, "MFA_ENROLL_STARTED", "mfa_method", method.Id.ToString(), new { method.MethodType }, GetIp());

        return StatusCode(201, ApiResponse<MfaEnrollResponse>.Created(new MfaEnrollResponse
        {
            MethodId = method.Id,
            MethodType = method.MethodType,
            SecretBase32 = secretBase32,
            OtpAuthUri = TotpHelper.BuildOtpAuthUri("NRP Egypt", email, secretBase32)
        }, "Scan the URI in your authenticator app and verify with a 6-digit code."));
    }

    [Authorize]
    [HttpPost("mfa/verify")]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status200OK)]
    public async Task<IActionResult> VerifyTotp([FromBody] VerifyMfaCodeRequest request)
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized(ApiResponse.Fail("Invalid token.", 401));

        var method = await _db.MfaMethods.FirstOrDefaultAsync(m => m.Id == request.MethodId && m.UserId == userId.Value);
        if (method is null) return NotFound(ApiResponse.Fail("MFA method not found.", 404));

        var secret = _encryption.Decrypt(method.SecretEncrypted);
        var valid = TotpHelper.VerifyCode(secret, request.Code);

        var challenge = new MfaChallenge
        {
            UserId = userId.Value,
            MfaMethodId = method.Id,
            OtpHash = _tokenService.HashToken(request.Code),
            ExpiresAt = DateTime.UtcNow.AddMinutes(5),
            Attempts = 1,
            VerifiedAt = valid ? DateTime.UtcNow : null,
            CreatedAt = DateTime.UtcNow
        };
        _db.MfaChallenges.Add(challenge);

        if (!valid)
        {
            await _db.SaveChangesAsync();
            await _audit.LogAsync(userId.Value, "MFA_VERIFY_FAILED", "mfa_method", method.Id.ToString(), null, GetIp());
            return BadRequest(ApiResponse.Fail("Invalid TOTP code."));
        }

        method.IsVerified = true;
        await _db.SaveChangesAsync();
        await _audit.LogAsync(userId.Value, "MFA_VERIFIED", "mfa_method", method.Id.ToString(), null, GetIp());

        return Ok(ApiResponse.Ok("TOTP MFA verified and activated."));
    }

    [Authorize]
    [HttpGet("mfa/methods")]
    [ProducesResponseType(typeof(ApiResponse<List<MfaMethodSummaryDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetMethods()
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized(ApiResponse.Fail("Invalid token.", 401));

        var methods = await _db.MfaMethods.AsNoTracking()
            .Where(m => m.UserId == userId.Value)
            .Select(m => new MfaMethodSummaryDto
            {
                Id = m.Id,
                MethodType = m.MethodType,
                DestinationMasked = m.DestinationMasked,
                IsPrimary = m.IsPrimary,
                IsVerified = m.IsVerified,
                CreatedAt = m.CreatedAt
            })
            .ToListAsync();
        return Ok(ApiResponse<List<MfaMethodSummaryDto>>.Ok(methods));
    }

    [Authorize]
    [HttpDelete("mfa/methods/{id:long}")]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status200OK)]
    public async Task<IActionResult> DeleteMethod(long id)
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized(ApiResponse.Fail("Invalid token.", 401));

        var method = await _db.MfaMethods.FirstOrDefaultAsync(m => m.Id == id && m.UserId == userId.Value);
        if (method is null) return NotFound(ApiResponse.Fail("MFA method not found.", 404));

        _db.MfaMethods.Remove(method);
        await _db.SaveChangesAsync();
        await _audit.LogAsync(userId.Value, "MFA_METHOD_REMOVED", "mfa_method", id.ToString(), null, GetIp());
        return Ok(ApiResponse.Ok("MFA method removed."));
    }

    private long? GetUserId()
    {
        var claim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        return claim is not null && long.TryParse(claim, out var id) ? id : null;
    }

    private string GetIp()
        => HttpContext.Connection.RemoteIpAddress?.MapToIPv4().ToString() ?? "unknown";
}
