using System.Security.Claims;
using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MyApi.Models;
using MyApi.Models.DTOs;
using MyApi.Services;

namespace MyApi.Controllers;

[ApiController]
[Route("api")]
[Tags("Books")]
[Produces("application/json")]
public class BookCommentsController : ControllerBase
{
    private readonly IBookCommentService _service;
    private readonly IValidator<CreateBookCommentRequest> _validator;

    public BookCommentsController(IBookCommentService service, IValidator<CreateBookCommentRequest> validator)
    {
        _service = service;
        _validator = validator;
    }

    [HttpGet("books/{bookId:long}/comments")]
    [ProducesResponseType(typeof(ApiResponse<List<BookCommentResponse>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetBookComments(long bookId)
    {
        try
        {
            return Ok(ApiResponse<List<BookCommentResponse>>.Ok(await _service.GetCommentsAsync(bookId)));
        }
        catch (KeyNotFoundException)
        {
            return NotFound(ApiResponse.Fail("Book not found.", 404));
        }
    }

    [Authorize]
    [HttpPost("books/{bookId:long}/comments")]
    [ProducesResponseType(typeof(ApiResponse<BookCommentResponse>), StatusCodes.Status201Created)]
    public async Task<IActionResult> Create(long bookId, [FromBody] CreateBookCommentRequest request)
    {
        var validation = await _validator.ValidateAsync(request);
        if (!validation.IsValid)
            return BadRequest(ApiResponse.Fail("Validation failed.", 400, validation.Errors.Select(e => e.ErrorMessage).ToList()));

        var userId = GetUserId();
        if (userId is null) return Unauthorized(ApiResponse.Fail("Invalid token.", 401));

        try
        {
            var created = await _service.CreateAsync(bookId, request, userId.Value);
            return StatusCode(201, ApiResponse<BookCommentResponse>.Created(created, "Comment posted."));
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(ApiResponse.Fail(ex.Message, 404));
        }
    }

    [Authorize]
    [HttpDelete("comments/{id:long}")]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status200OK)]
    public async Task<IActionResult> Delete(long id)
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized(ApiResponse.Fail("Invalid token.", 401));
        var userType = User.FindFirst("user_type")?.Value ?? User.FindFirst(ClaimTypes.Role)?.Value ?? "participant";

        try
        {
            await _service.DeleteAsync(id, userId.Value, userType);
            return Ok(ApiResponse.Ok("Comment deleted."));
        }
        catch (KeyNotFoundException)
        {
            return NotFound(ApiResponse.Fail("Comment not found.", 404));
        }
        catch (UnauthorizedAccessException ex)
        {
            return StatusCode(403, ApiResponse.Fail(ex.Message, 403));
        }
    }

    private long? GetUserId()
    {
        var claim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        return claim is not null && long.TryParse(claim, out var id) ? id : null;
    }
}
