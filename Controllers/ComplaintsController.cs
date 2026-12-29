using System.Security.Claims;
using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MyApi.Models;
using MyApi.Models.DTOs;
using MyApi.Services;

namespace MyApi.Controllers;

[ApiController]
[Route("api/complaints")]
[Tags("Complaints")]
[Authorize]
[Produces("application/json")]
public class ComplaintsController : ControllerBase
{
    private readonly IComplaintService _service;
    private readonly IValidator<CreateComplaintRequest> _createValidator;
    private readonly IValidator<UpdateComplaintStatusRequest> _statusValidator;

    public ComplaintsController(
        IComplaintService service,
        IValidator<CreateComplaintRequest> createValidator,
        IValidator<UpdateComplaintStatusRequest> statusValidator)
    {
        _service = service;
        _createValidator = createValidator;
        _statusValidator = statusValidator;
    }

    [HttpPost]
    [ProducesResponseType(typeof(ApiResponse<ComplaintResponse>), StatusCodes.Status201Created)]
    public async Task<IActionResult> Create([FromBody] CreateComplaintRequest request)
    {
        var validation = await _createValidator.ValidateAsync(request);
        if (!validation.IsValid)
            return BadRequest(ApiResponse.Fail("Validation failed.", 400, validation.Errors.Select(e => e.ErrorMessage).ToList()));

        var userId = GetUserId();
        if (userId is null) return Unauthorized(ApiResponse.Fail("Invalid token.", 401));

        var created = await _service.CreateAsync(request, userId.Value);
        return StatusCode(201, ApiResponse<ComplaintResponse>.Created(created, $"Complaint logged under {created.TicketNumber}."));
    }

    [HttpGet("my")]
    [ProducesResponseType(typeof(ApiResponse<List<ComplaintResponse>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetMy()
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized(ApiResponse.Fail("Invalid token.", 401));
        return Ok(ApiResponse<List<ComplaintResponse>>.Ok(await _service.GetMyAsync(userId.Value)));
    }

    [HttpGet("{id:long}")]
    [ProducesResponseType(typeof(ApiResponse<ComplaintResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetById(long id)
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized(ApiResponse.Fail("Invalid token.", 401));
        var userType = User.FindFirst("user_type")?.Value ?? User.FindFirst(ClaimTypes.Role)?.Value ?? "participant";

        try
        {
            return Ok(ApiResponse<ComplaintResponse>.Ok(await _service.GetByIdAsync(id, userId.Value, userType)));
        }
        catch (KeyNotFoundException)
        {
            return NotFound(ApiResponse.Fail("Complaint not found.", 404));
        }
    }

    [Authorize(Policy = "RequireCoordinatorOrAdmin")]
    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<List<ComplaintResponse>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetQueue([FromQuery] string? status = null, [FromQuery] string? priority = null)
        => Ok(ApiResponse<List<ComplaintResponse>>.Ok(await _service.GetQueueAsync(status, priority)));

    [Authorize(Policy = "RequireCoordinatorOrAdmin")]
    [HttpPatch("{id:long}/status")]
    [ProducesResponseType(typeof(ApiResponse<ComplaintResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> UpdateStatus(long id, [FromBody] UpdateComplaintStatusRequest request)
    {
        var validation = await _statusValidator.ValidateAsync(request);
        if (!validation.IsValid)
            return BadRequest(ApiResponse.Fail("Validation failed.", 400, validation.Errors.Select(e => e.ErrorMessage).ToList()));

        var userId = GetUserId();
        if (userId is null) return Unauthorized(ApiResponse.Fail("Invalid token.", 401));

        try
        {
            return Ok(ApiResponse<ComplaintResponse>.Ok(await _service.UpdateStatusAsync(id, request, userId.Value), "Complaint updated."));
        }
        catch (KeyNotFoundException)
        {
            return NotFound(ApiResponse.Fail("Complaint not found.", 404));
        }
    }

    private long? GetUserId()
    {
        var claim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        return claim is not null && long.TryParse(claim, out var id) ? id : null;
    }
}
