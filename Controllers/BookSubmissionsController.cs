using System.Security.Claims;
using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MyApi.Models;
using MyApi.Models.DTOs;
using MyApi.Services;

namespace MyApi.Controllers;

[ApiController]
[Route("api/book-submissions")]
[Tags("BookSubmissions")]
[Authorize]
[Produces("application/json")]
public class BookSubmissionsController : ControllerBase
{
    private readonly IBookSubmissionService _service;
    private readonly IValidator<CreateBookSubmissionRequest> _createValidator;
    private readonly IValidator<UpdateBookSubmissionRequest> _updateValidator;
    private readonly IValidator<BulkCreateBookSubmissionsRequest> _bulkValidator;
    private readonly IValidator<ReviewBookSubmissionRequest> _reviewValidator;

    public BookSubmissionsController(
        IBookSubmissionService service,
        IValidator<CreateBookSubmissionRequest> createValidator,
        IValidator<UpdateBookSubmissionRequest> updateValidator,
        IValidator<BulkCreateBookSubmissionsRequest> bulkValidator,
        IValidator<ReviewBookSubmissionRequest> reviewValidator)
    {
        _service = service;
        _createValidator = createValidator;
        _updateValidator = updateValidator;
        _bulkValidator = bulkValidator;
        _reviewValidator = reviewValidator;
    }

    [HttpPost]
    [ProducesResponseType(typeof(ApiResponse<BookSubmissionResponse>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Submit([FromBody] CreateBookSubmissionRequest request)
    {
        var validation = await _createValidator.ValidateAsync(request);
        if (!validation.IsValid)
            return BadRequest(ApiResponse.Fail("Validation failed.", 400, validation.Errors.Select(e => e.ErrorMessage).ToList()));

        var userId = GetUserId();
        if (userId is null) return Unauthorized(ApiResponse.Fail("Invalid token.", 401));

        try
        {
            var created = await _service.SubmitAsync(request, userId.Value);
            var msg = created.SubmissionStatus == "draft"
                ? "Book submission saved as draft."
                : "Book submission received for review.";
            return StatusCode(201, ApiResponse<BookSubmissionResponse>.Created(created, msg));
        }
        catch (DuplicateSubmissionException ex)
        {
            return Conflict(ApiResponse.Fail(ex.Message, 409));
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(ApiResponse.Fail(ex.Message));
        }
    }

    [HttpPost("bulk")]
    [ProducesResponseType(typeof(ApiResponse<BulkOperationResultResponse<BookSubmissionResponse>>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> BulkSubmit([FromBody] BulkCreateBookSubmissionsRequest request)
    {
        var validation = await _bulkValidator.ValidateAsync(request);
        if (!validation.IsValid)
            return BadRequest(ApiResponse.Fail("Validation failed.", 400, validation.Errors.Select(e => e.ErrorMessage).ToList()));

        var userId = GetUserId();
        if (userId is null) return Unauthorized(ApiResponse.Fail("Invalid token.", 401));

        var result = await _service.BulkSubmitAsync(request, userId.Value);
        if (request.AllOrNothing && result.FailedCount > 0)
            return BadRequest(ApiResponse<BulkOperationResultResponse<BookSubmissionResponse>>.Fail(
                "Bulk submission failed validation; no records were saved.", 400,
                result.Errors.Select(e => $"[{e.Index}] {e.Reference}: {e.Error}").ToList()));

        return StatusCode(201, ApiResponse<BulkOperationResultResponse<BookSubmissionResponse>>.Created(
            result, $"Created {result.CreatedCount} of {result.RequestedCount} book submissions."));
    }

    [HttpGet("my")]
    [ProducesResponseType(typeof(ApiResponse<PaginatedResponse<BookSubmissionResponse>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetMy(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        [FromQuery] string? search = null,
        [FromQuery] long? categoryId = null,
        [FromQuery] string? status = null,
        [FromQuery] DateOnly? fromDate = null,
        [FromQuery] DateOnly? toDate = null,
        [FromQuery] string? sortBy = null,
        [FromQuery] bool descending = true)
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized(ApiResponse.Fail("Invalid token.", 401));

        var result = await _service.GetMySubmissionsAsync(
            userId.Value, page, pageSize, search, categoryId, status, fromDate, toDate, sortBy, descending);
        return Ok(ApiResponse<PaginatedResponse<BookSubmissionResponse>>.Ok(result));
    }

    [HttpGet("{id:long}")]
    [ProducesResponseType(typeof(ApiResponse<BookSubmissionResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(long id)
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized(ApiResponse.Fail("Invalid token.", 401));
        var isStaff = User.FindFirst("user_type")?.Value is "admin" or "coordinator" or "auditor";
        try
        {
            return Ok(ApiResponse<BookSubmissionResponse>.Ok(await _service.GetByIdAsync(id, userId.Value, isStaff)));
        }
        catch (KeyNotFoundException)
        {
            return NotFound(ApiResponse.Fail("Book submission not found.", 404));
        }
    }

    [HttpPut("{id:long}")]
    [ProducesResponseType(typeof(ApiResponse<BookSubmissionResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Update(long id, [FromBody] UpdateBookSubmissionRequest request)
    {
        var validation = await _updateValidator.ValidateAsync(request);
        if (!validation.IsValid)
            return BadRequest(ApiResponse.Fail("Validation failed.", 400, validation.Errors.Select(e => e.ErrorMessage).ToList()));

        var userId = GetUserId();
        if (userId is null) return Unauthorized(ApiResponse.Fail("Invalid token.", 401));

        try
        {
            var updated = await _service.UpdateAsync(id, request, userId.Value);
            return Ok(ApiResponse<BookSubmissionResponse>.Ok(updated, "Book submission updated."));
        }
        catch (KeyNotFoundException)
        {
            return NotFound(ApiResponse.Fail("Book submission not found.", 404));
        }
        catch (UnauthorizedAccessException ex)
        {
            return StatusCode(403, ApiResponse.Fail(ex.Message, 403));
        }
        catch (DuplicateSubmissionException ex)
        {
            return Conflict(ApiResponse.Fail(ex.Message, 409));
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(ApiResponse.Fail(ex.Message));
        }
    }

    [HttpPost("{id:long}/submit")]
    [ProducesResponseType(typeof(ApiResponse<BookSubmissionResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> SubmitDraft(long id)
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized(ApiResponse.Fail("Invalid token.", 401));

        try
        {
            var result = await _service.SubmitDraftAsync(id, userId.Value);
            return Ok(ApiResponse<BookSubmissionResponse>.Ok(result, "Draft submitted for review."));
        }
        catch (KeyNotFoundException)
        {
            return NotFound(ApiResponse.Fail("Book submission not found.", 404));
        }
        catch (UnauthorizedAccessException ex)
        {
            return StatusCode(403, ApiResponse.Fail(ex.Message, 403));
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(ApiResponse.Fail(ex.Message));
        }
    }

    [HttpDelete("{id:long}")]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(long id)
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized(ApiResponse.Fail("Invalid token.", 401));

        try
        {
            await _service.DeleteAsync(id, userId.Value);
            return Ok(ApiResponse.Ok("Book submission deleted."));
        }
        catch (KeyNotFoundException)
        {
            return NotFound(ApiResponse.Fail("Book submission not found.", 404));
        }
        catch (UnauthorizedAccessException ex)
        {
            return StatusCode(403, ApiResponse.Fail(ex.Message, 403));
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(ApiResponse.Fail(ex.Message));
        }
    }

    [Authorize(Policy = "RequireCoordinatorOrAdmin")]
    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<List<BookSubmissionResponse>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetQueue([FromQuery] string? status = null)
        => Ok(ApiResponse<List<BookSubmissionResponse>>.Ok(await _service.GetQueueAsync(status)));

    [Authorize(Policy = "RequireCoordinatorOrAdmin")]
    [HttpPatch("{id:long}/review")]
    [ProducesResponseType(typeof(ApiResponse<BookSubmissionResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Review(long id, [FromBody] ReviewBookSubmissionRequest request)
    {
        var validation = await _reviewValidator.ValidateAsync(request);
        if (!validation.IsValid)
            return BadRequest(ApiResponse.Fail("Validation failed.", 400, validation.Errors.Select(e => e.ErrorMessage).ToList()));

        var userId = GetUserId();
        if (userId is null) return Unauthorized(ApiResponse.Fail("Invalid token.", 401));

        try
        {
            var result = await _service.ReviewAsync(id, request, userId.Value);
            return Ok(ApiResponse<BookSubmissionResponse>.Ok(result, $"Submission {result.SubmissionStatus}."));
        }
        catch (KeyNotFoundException)
        {
            return NotFound(ApiResponse.Fail("Book submission not found.", 404));
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(ApiResponse.Fail(ex.Message));
        }
    }

    private long? GetUserId()
    {
        var claim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        return claim is not null && long.TryParse(claim, out var id) ? id : null;
    }
}
