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
    private readonly IValidator<ReplyComplaintRequest> _replyValidator;
    private readonly IValidator<EscalateComplaintRequest> _escalateValidator;
    private readonly IValidator<CloseComplaintRequest> _closeValidator;

    public ComplaintsController(
        IComplaintService service,
        IValidator<CreateComplaintRequest> createValidator,
        IValidator<UpdateComplaintStatusRequest> statusValidator,
        IValidator<ReplyComplaintRequest> replyValidator,
        IValidator<EscalateComplaintRequest> escalateValidator,
        IValidator<CloseComplaintRequest> closeValidator)
    {
        _service = service;
        _createValidator = createValidator;
        _statusValidator = statusValidator;
        _replyValidator = replyValidator;
        _escalateValidator = escalateValidator;
        _closeValidator = closeValidator;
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

        try
        {
            var created = await _service.CreateAsync(request, userId.Value);
            return StatusCode(201, ApiResponse<ComplaintResponse>.Created(created, $"Complaint logged under {created.TicketNumber}."));
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(ApiResponse.Fail(ex.Message, 404));
        }
        catch (UnauthorizedAccessException ex)
        {
            return StatusCode(StatusCodes.Status403Forbidden, ApiResponse.Fail(ex.Message, 403));
        }
        catch (ArgumentException ex)
        {
            return BadRequest(ApiResponse.Fail(ex.Message, 400));
        }
    }

    [HttpGet("my")]
    [ProducesResponseType(typeof(ApiResponse<List<ComplaintResponse>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetMy([FromQuery] string? filter = "all")
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized(ApiResponse.Fail("Invalid token.", 401));

        try
        {
            return Ok(ApiResponse<List<ComplaintResponse>>.Ok(await _service.GetMyAsync(userId.Value, filter)));
        }
        catch (ArgumentException ex)
        {
            return BadRequest(ApiResponse.Fail(ex.Message, 400));
        }
    }

    [HttpGet("my/summary")]
    [ProducesResponseType(typeof(ApiResponse<ComplaintMySummaryResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetMySummary([FromQuery] string? filter = "all")
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized(ApiResponse.Fail("Invalid token.", 401));

        try
        {
            return Ok(ApiResponse<ComplaintMySummaryResponse>.Ok(await _service.GetMySummaryAsync(userId.Value, filter)));
        }
        catch (ArgumentException ex)
        {
            return BadRequest(ApiResponse.Fail(ex.Message, 400));
        }
    }

    [HttpGet("{id:long}")]
    [ProducesResponseType(typeof(ApiResponse<ComplaintResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetById(long id)
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized(ApiResponse.Fail("Invalid token.", 401));

        try
        {
            return Ok(ApiResponse<ComplaintResponse>.Ok(await _service.GetByIdAsync(id, userId.Value, GetUserType())));
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(ApiResponse.Fail(ex.Message, 404));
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
        catch (KeyNotFoundException ex)
        {
            return NotFound(ApiResponse.Fail(ex.Message, 404));
        }
    }

    [Authorize(Policy = "RequireCoordinatorOrAdmin")]
    [HttpPost("{id:long}/reply")]
    [ProducesResponseType(typeof(ApiResponse<ComplaintResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Reply(long id, [FromBody] ReplyComplaintRequest request)
    {
        var validation = await _replyValidator.ValidateAsync(request);
        if (!validation.IsValid)
            return BadRequest(ApiResponse.Fail("Validation failed.", 400, validation.Errors.Select(e => e.ErrorMessage).ToList()));

        var userId = GetUserId();
        if (userId is null) return Unauthorized(ApiResponse.Fail("Invalid token.", 401));

        try
        {
            var updated = await _service.ReplyAsync(id, request, userId.Value, GetUserType());
            return Ok(ApiResponse<ComplaintResponse>.Ok(updated, "Reply sent."));
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(ApiResponse.Fail(ex.Message, 404));
        }
        catch (UnauthorizedAccessException ex)
        {
            return StatusCode(StatusCodes.Status403Forbidden, ApiResponse.Fail(ex.Message, 403));
        }
        catch (ArgumentException ex)
        {
            return BadRequest(ApiResponse.Fail(ex.Message, 400));
        }
    }

    [Authorize(Policy = "RequireCoordinatorOrAdmin")]
    [HttpPost("{id:long}/escalate")]
    [ProducesResponseType(typeof(ApiResponse<ComplaintResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Escalate(long id, [FromBody] EscalateComplaintRequest request)
    {
        var validation = await _escalateValidator.ValidateAsync(request);
        if (!validation.IsValid)
            return BadRequest(ApiResponse.Fail("Validation failed.", 400, validation.Errors.Select(e => e.ErrorMessage).ToList()));

        var userId = GetUserId();
        if (userId is null) return Unauthorized(ApiResponse.Fail("Invalid token.", 401));

        try
        {
            var updated = await _service.EscalateAsync(id, request, userId.Value);
            return Ok(ApiResponse<ComplaintResponse>.Ok(updated, "Complaint escalated."));
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(ApiResponse.Fail(ex.Message, 404));
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(ApiResponse.Fail(ex.Message, 409));
        }
    }

    [Authorize(Policy = "RequireCoordinatorOrAdmin")]
    [HttpPost("{id:long}/close")]
    [ProducesResponseType(typeof(ApiResponse<ComplaintResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Close(long id, [FromBody] CloseComplaintRequest request)
    {
        var validation = await _closeValidator.ValidateAsync(request);
        if (!validation.IsValid)
            return BadRequest(ApiResponse.Fail("Validation failed.", 400, validation.Errors.Select(e => e.ErrorMessage).ToList()));

        var userId = GetUserId();
        if (userId is null) return Unauthorized(ApiResponse.Fail("Invalid token.", 401));

        try
        {
            var updated = await _service.CloseAsync(id, request, userId.Value, GetUserType());
            return Ok(ApiResponse<ComplaintResponse>.Ok(updated, "Complaint closed."));
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(ApiResponse.Fail(ex.Message, 404));
        }
        catch (UnauthorizedAccessException ex)
        {
            return StatusCode(StatusCodes.Status403Forbidden, ApiResponse.Fail(ex.Message, 403));
        }
        catch (ArgumentException ex)
        {
            return BadRequest(ApiResponse.Fail(ex.Message, 400));
        }
    }

    private long? GetUserId()
    {
        var claim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        return claim is not null && long.TryParse(claim, out var id) ? id : null;
    }

    private string GetUserType()
        => User.FindFirst("user_type")?.Value ?? User.FindFirst(ClaimTypes.Role)?.Value ?? "participant";
}
