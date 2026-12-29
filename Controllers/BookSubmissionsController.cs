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
    private readonly IValidator<ReviewBookSubmissionRequest> _reviewValidator;

    public BookSubmissionsController(
        IBookSubmissionService service,
        IValidator<CreateBookSubmissionRequest> createValidator,
        IValidator<ReviewBookSubmissionRequest> reviewValidator)
    {
        _service = service;
        _createValidator = createValidator;
        _reviewValidator = reviewValidator;
    }

    [HttpPost]
    [ProducesResponseType(typeof(ApiResponse<BookSubmissionResponse>), StatusCodes.Status201Created)]
    public async Task<IActionResult> Submit([FromBody] CreateBookSubmissionRequest request)
    {
        var validation = await _createValidator.ValidateAsync(request);
        if (!validation.IsValid)
            return BadRequest(ApiResponse.Fail("Validation failed.", 400, validation.Errors.Select(e => e.ErrorMessage).ToList()));

        var userId = GetUserId();
        if (userId is null) return Unauthorized(ApiResponse.Fail("Invalid token.", 401));

        var created = await _service.SubmitAsync(request, userId.Value);
        return StatusCode(201, ApiResponse<BookSubmissionResponse>.Created(created, "Book submission received for review."));
    }

    [HttpGet("my")]
    [ProducesResponseType(typeof(ApiResponse<List<BookSubmissionResponse>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetMy()
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized(ApiResponse.Fail("Invalid token.", 401));
        return Ok(ApiResponse<List<BookSubmissionResponse>>.Ok(await _service.GetMySubmissionsAsync(userId.Value)));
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
