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
[Route("api/[controller]")]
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
    public async Task<IActionResult> Login([FromBody] LoginRequest request)
    {
        var validation = await _loginValidator.ValidateAsync(request);
        if (!validation.IsValid)
            return BadRequest(ApiResponse.Fail("Validation failed.", 400, validation.Errors.Select(e => e.ErrorMessage).ToList()));

        try
        {
            var response = await _authService.LoginAsync(request, GetIpAddress(), GetUserAgent());
            return Ok(ApiResponse<AuthResponse>.Ok(response, "Login successful."));
        }
        catch (UnauthorizedAccessException ex)
        {
            return Unauthorized(ApiResponse.Fail(ex.Message, 401));
        }
    }

    [HttpPost("refresh-token")]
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
    public async Task<IActionResult> LogoutAll()
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized(ApiResponse.Fail("Invalid token.", 401));

        var revoked = await _authService.LogoutAllAsync(userId.Value, GetIpAddress());
        return Ok(ApiResponse<object>.Ok(new { revokedSessions = revoked }, "All sessions terminated."));
    }

    [Authorize]
    [HttpGet("sessions")]
    public async Task<IActionResult> GetActiveSessions()
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized(ApiResponse.Fail("Invalid token.", 401));

        var sessions = await _authService.GetActiveSessionsAsync(userId.Value);
        return Ok(ApiResponse<List<ActiveSessionResponse>>.Ok(sessions));
    }

    [Authorize]
    [HttpGet("profile")]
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
    public async Task<IActionResult> GetMaskedNrpCode()
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized(ApiResponse.Fail("Invalid token.", 401));

        var result = await _authService.GetMaskedNrpCodeAsync(userId.Value, GetIpAddress());
        return Ok(ApiResponse<MaskedNrpCodeResponse>.Ok(result));
    }

    private long? GetUserId()
    {
        var claim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        return claim is not null && long.TryParse(claim, out var id) ? id : null;
    }

    private string? GetUserAgent()
        => Request.Headers.UserAgent.FirstOrDefault();

    private string GetIpAddress()
    {
        if (Request.Headers.TryGetValue("X-Forwarded-For", out var forwardedFor))
        {
            var ip = forwardedFor.FirstOrDefault()?.Split(',').FirstOrDefault()?.Trim();
            if (!string.IsNullOrEmpty(ip)) return ip;
        }
        return HttpContext.Connection.RemoteIpAddress?.MapToIPv4().ToString() ?? "unknown";
    }
}
