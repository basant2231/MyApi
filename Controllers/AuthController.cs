using System.Security.Claims;
using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using MyApi.Models;
using MyApi.Models.DTOs;
using MyApi.Services;

namespace MyApi.Controllers;

[ApiController]
[Route("api/auth")]
[Tags("Auth")]
[Produces("application/json")]
[EnableRateLimiting("auth")]
public class AuthController : ControllerBase
{
    private readonly IAuthService _authService;
    private readonly IValidator<RegisterRequest> _registerValidator;
    private readonly IValidator<LoginRequest> _loginValidator;
    private readonly IValidator<RefreshTokenRequest> _refreshTokenValidator;
    private readonly IValidator<ChangePasswordRequest> _changePasswordValidator;
    private readonly IValidator<SetNrpCodeRequest> _nrpCodeValidator;

    public AuthController(
        IAuthService authService,
        IValidator<RegisterRequest> registerValidator,
        IValidator<LoginRequest> loginValidator,
        IValidator<RefreshTokenRequest> refreshTokenValidator,
        IValidator<ChangePasswordRequest> changePasswordValidator,
        IValidator<SetNrpCodeRequest> nrpCodeValidator)
    {
        _authService = authService;
        _registerValidator = registerValidator;
        _loginValidator = loginValidator;
        _refreshTokenValidator = refreshTokenValidator;
        _changePasswordValidator = changePasswordValidator;
        _nrpCodeValidator = nrpCodeValidator;
    }

    [HttpPost("register")]
    [ProducesResponseType(typeof(ApiResponse<AuthResponse>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Register([FromBody] RegisterRequest request)
    {
        var validation = await _registerValidator.ValidateAsync(request);
        if (!validation.IsValid)
            return BadRequest(ApiResponse.Fail("Validation failed.", 400, validation.Errors.Select(e => e.ErrorMessage).ToList()));

        try
        {
            var response = await _authService.RegisterAsync(request, GetIpAddress(), GetUserAgent());
            return StatusCode(201, ApiResponse<AuthResponse>.Created(response, "Account created successfully."));
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(ApiResponse.Fail(ex.Message));
        }
    }

    [HttpPost("login")]
    [ProducesResponseType(typeof(ApiResponse<AuthResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Login([FromBody] LoginRequest request)
    {
        var validation = await _loginValidator.ValidateAsync(request);
        if (!validation.IsValid)
            return BadRequest(ApiResponse.Fail("Validation failed.", 400, validation.Errors.Select(e => e.ErrorMessage).ToList()));

        try
        {
            var response = await _authService.LoginAsync(request, GetIpAddress(), GetUserAgent());
            var msg = response.MfaRequired
                ? "MFA verification required. Submit the 6-digit TOTP code to /api/auth/login/mfa."
                : "Login successful.";
            return Ok(ApiResponse<AuthResponse>.Ok(response, msg));
        }
        catch (UnauthorizedAccessException ex)
        {
            return Unauthorized(ApiResponse.Fail(ex.Message, 401));
        }
    }

    [HttpPost("login/mfa")]
    [ProducesResponseType(typeof(ApiResponse<AuthResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> VerifyMfaLogin([FromBody] MfaLoginVerifyRequest request)
    {
        try
        {
            var response = await _authService.VerifyMfaLoginAsync(request, GetIpAddress(), GetUserAgent());
            return Ok(ApiResponse<AuthResponse>.Ok(response, "MFA verification successful."));
        }
        catch (UnauthorizedAccessException ex)
        {
            return Unauthorized(ApiResponse.Fail(ex.Message, 401));
        }
    }

    [HttpPost("refresh-token")]
    [ProducesResponseType(typeof(ApiResponse<AuthResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> RefreshToken([FromBody] RefreshTokenRequest request)
    {
        var validation = await _refreshTokenValidator.ValidateAsync(request);
        if (!validation.IsValid)
            return BadRequest(ApiResponse.Fail("Validation failed.", 400, validation.Errors.Select(e => e.ErrorMessage).ToList()));

        try
        {
            var response = await _authService.RefreshTokenAsync(request.RefreshToken, GetIpAddress(), GetUserAgent());
            return Ok(ApiResponse<AuthResponse>.Ok(response, "Token refreshed successfully."));
        }
        catch (UnauthorizedAccessException ex)
        {
            return Unauthorized(ApiResponse.Fail(ex.Message, 401));
        }
    }

    [Authorize]
    [HttpPost("logout")]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status200OK)]
    public async Task<IActionResult> Logout([FromBody] RefreshTokenRequest request)
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized(ApiResponse.Fail("Invalid token.", 401));

        try
        {
            await _authService.RevokeTokenAsync(request.RefreshToken, userId.Value, GetIpAddress());
            return Ok(ApiResponse.Ok("Logged out successfully."));
        }
        catch (UnauthorizedAccessException ex)
        {
            return Unauthorized(ApiResponse.Fail(ex.Message, 401));
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(ApiResponse.Fail(ex.Message));
        }
    }

    [Authorize]
    [HttpPost("logout-all")]
    [ProducesResponseType(typeof(ApiResponse<RevokedSessionsResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> LogoutAll()
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized(ApiResponse.Fail("Invalid token.", 401));

        var revoked = await _authService.LogoutAllAsync(userId.Value, GetIpAddress());
        return Ok(ApiResponse<RevokedSessionsResponse>.Ok(new RevokedSessionsResponse { RevokedSessions = revoked }, "All sessions terminated."));
    }

    [Authorize]
    [HttpGet("sessions")]
    [ProducesResponseType(typeof(ApiResponse<List<ActiveSessionResponse>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetActiveSessions()
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized(ApiResponse.Fail("Invalid token.", 401));

        var sessions = await _authService.GetActiveSessionsAsync(userId.Value);
        return Ok(ApiResponse<List<ActiveSessionResponse>>.Ok(sessions));
    }

    [Authorize]
    [HttpGet("profile")]
    [ProducesResponseType(typeof(ApiResponse<UserProfile>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetProfile()
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized(ApiResponse.Fail("Invalid token.", 401));

        try
        {
            return Ok(ApiResponse<UserProfile>.Ok(await _authService.GetProfileAsync(userId.Value)));
        }
        catch (KeyNotFoundException)
        {
            return NotFound(ApiResponse.Fail("User not found.", 404));
        }
    }

    [Authorize]
    [HttpPost("change-password")]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status200OK)]
    public async Task<IActionResult> ChangePassword([FromBody] ChangePasswordRequest request)
    {
        var validation = await _changePasswordValidator.ValidateAsync(request);
        if (!validation.IsValid)
            return BadRequest(ApiResponse.Fail("Validation failed.", 400, validation.Errors.Select(e => e.ErrorMessage).ToList()));

        var userId = GetUserId();
        if (userId is null) return Unauthorized(ApiResponse.Fail("Invalid token.", 401));

        try
        {
            await _authService.ChangePasswordAsync(userId.Value, request, GetIpAddress());
            return Ok(ApiResponse.Ok("Password changed successfully. Please log in again."));
        }
        catch (UnauthorizedAccessException ex)
        {
            return Unauthorized(ApiResponse.Fail(ex.Message, 401));
        }
        catch (KeyNotFoundException)
        {
            return NotFound(ApiResponse.Fail("User not found.", 404));
        }
    }

    [Authorize]
    [HttpPut("nrp-code")]
    [ProducesResponseType(typeof(ApiResponse<MaskedNrpCodeResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> SetNrpCode([FromBody] SetNrpCodeRequest request)
    {
        var validation = await _nrpCodeValidator.ValidateAsync(request);
        if (!validation.IsValid)
            return BadRequest(ApiResponse.Fail("Validation failed.", 400, validation.Errors.Select(e => e.ErrorMessage).ToList()));

        var userId = GetUserId();
        if (userId is null) return Unauthorized(ApiResponse.Fail("Invalid token.", 401));

        try
        {
            var result = await _authService.SetNrpCodeAsync(userId.Value, request.NationalNrpCode, GetIpAddress());
            return Ok(ApiResponse<MaskedNrpCodeResponse>.Ok(result, "National NRP code encrypted and saved."));
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(ApiResponse.Fail(ex.Message));
        }
    }

    [Authorize]
    [HttpGet("nrp-code")]
    [ProducesResponseType(typeof(ApiResponse<MaskedNrpCodeResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetMaskedNrpCode()
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized(ApiResponse.Fail("Invalid token.", 401));

        var result = await _authService.GetMaskedNrpCodeAsync(userId.Value, GetIpAddress());
        return Ok(ApiResponse<MaskedNrpCodeResponse>.Ok(result));
    }

    [Authorize]
    [HttpPut("terms")]
    [ProducesResponseType(typeof(ApiResponse<UserProfile>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> AcceptTerms([FromBody] AcceptTermsRequest request)
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized(ApiResponse.Fail("Invalid token.", 401));

        try
        {
            var profile = await _authService.AcceptTermsAsync(userId.Value, request.TermsVersion, GetIpAddress());
            return Ok(ApiResponse<UserProfile>.Ok(profile, "Terms acceptance recorded."));
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(ApiResponse.Fail(ex.Message));
        }
        catch (KeyNotFoundException)
        {
            return NotFound(ApiResponse.Fail("User not found.", 404));
        }
    }

    private long? GetUserId()
    {
        var claim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        return claim is not null && long.TryParse(claim, out var id) ? id : null;
    }

    private string? GetUserAgent()
        => Request.Headers.UserAgent.FirstOrDefault();

    private string GetIpAddress()
        => HttpContext.Connection.RemoteIpAddress?.MapToIPv4().ToString() ?? "unknown";
}
