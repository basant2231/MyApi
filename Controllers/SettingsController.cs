using System.Security.Claims;
using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MyApi.Models;
using MyApi.Models.DTOs;
using MyApi.Services;

namespace MyApi.Controllers;

[ApiController]
[Route("api/settings")]
[Tags("Settings")]
[Authorize]
[Produces("application/json")]
public class SettingsController : ControllerBase
{
    private readonly ISettingsService _service;
    private readonly IValidator<UpdateUserSettingsRequest> _validator;

    public SettingsController(ISettingsService service, IValidator<UpdateUserSettingsRequest> validator)
    {
        _service = service;
        _validator = validator;
    }

    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<UserSettingsResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Get()
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized(ApiResponse.Fail("Invalid token.", 401));
        return Ok(ApiResponse<UserSettingsResponse>.Ok(await _service.GetAsync(userId.Value)));
    }

    [HttpPut]
    [ProducesResponseType(typeof(ApiResponse<UserSettingsResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Update([FromBody] UpdateUserSettingsRequest request)
    {
        var validation = await _validator.ValidateAsync(request);
        if (!validation.IsValid)
            return BadRequest(ApiResponse.Fail("Validation failed.", 400, validation.Errors.Select(e => e.ErrorMessage).ToList()));

        var userId = GetUserId();
        if (userId is null) return Unauthorized(ApiResponse.Fail("Invalid token.", 401));
        return Ok(ApiResponse<UserSettingsResponse>.Ok(await _service.UpdateAsync(userId.Value, request), "Settings updated."));
    }

    private long? GetUserId()
    {
        var claim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        return claim is not null && long.TryParse(claim, out var id) ? id : null;
    }
}
