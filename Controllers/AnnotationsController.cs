using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MyApi.Data;
using MyApi.Models;
using MyApi.Models.DTOs;

namespace MyApi.Controllers;

[ApiController]
[Route("api/annotations")]
[Tags("Annotations")]
[Authorize]
[Produces("application/json")]
public class AnnotationsController : ControllerBase
{
    private readonly AppDbContext _db;

    public AnnotationsController(AppDbContext db) => _db = db;

    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<List<BookAnnotation>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAll([FromQuery] long? bookId = null, [FromQuery] string? type = null)
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized(ApiResponse.Fail("Invalid token.", 401));

        var q = _db.BookAnnotations.AsNoTracking().Where(a => a.UserId == userId.Value && !a.IsDeleted);
        if (bookId.HasValue) q = q.Where(a => a.BookId == bookId.Value);
        if (!string.IsNullOrWhiteSpace(type)) q = q.Where(a => a.AnnotationType == type.Trim().ToLowerInvariant());

        return Ok(ApiResponse<List<BookAnnotation>>.Ok(await q.OrderBy(a => a.PageNumber).ThenByDescending(a => a.UpdatedAt).ToListAsync()));
    }

    [HttpGet("bookmarks")]
    [ProducesResponseType(typeof(ApiResponse<List<BookmarkViewRow>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetBookmarks([FromQuery] long? bookId = null)
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized(ApiResponse.Fail("Invalid token.", 401));

        var q = _db.BookmarksView.AsNoTracking().Where(b => b.UserId == userId.Value);
        if (bookId.HasValue) q = q.Where(b => b.BookId == bookId.Value);
        return Ok(ApiResponse<List<BookmarkViewRow>>.Ok(await q.OrderBy(b => b.PageNumber).ToListAsync()));
    }

    [HttpGet("highlights")]
    [ProducesResponseType(typeof(ApiResponse<List<HighlightViewRow>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetHighlights([FromQuery] long? bookId = null)
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized(ApiResponse.Fail("Invalid token.", 401));

        var q = _db.HighlightsView.AsNoTracking().Where(h => h.UserId == userId.Value);
        if (bookId.HasValue) q = q.Where(h => h.BookId == bookId.Value);
        return Ok(ApiResponse<List<HighlightViewRow>>.Ok(await q.OrderBy(h => h.PageNumber).ToListAsync()));
    }

    [HttpGet("notes")]
    [ProducesResponseType(typeof(ApiResponse<List<NoteViewRow>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetNotes([FromQuery] long? bookId = null)
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized(ApiResponse.Fail("Invalid token.", 401));

        var q = _db.NotesView.AsNoTracking().Where(n => n.UserId == userId.Value);
        if (bookId.HasValue) q = q.Where(n => n.BookId == bookId.Value);
        return Ok(ApiResponse<List<NoteViewRow>>.Ok(await q.OrderBy(n => n.PageNumber).ToListAsync()));
    }

    [HttpPost]
    [ProducesResponseType(typeof(ApiResponse<BookAnnotation>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Create([FromBody] CreateAnnotationRequest request)
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized(ApiResponse.Fail("Invalid token.", 401));

        var type = request.AnnotationType.Trim().ToLowerInvariant();
        if (type is not ("bookmark" or "highlight" or "note"))
            return BadRequest(ApiResponse.Fail("AnnotationType must be 'bookmark', 'highlight', or 'note'."));
        if (request.PageNumber < 1)
            return BadRequest(ApiResponse.Fail("PageNumber must be >= 1."));
        if (!await _db.Books.AnyAsync(b => b.Id == request.BookId && !b.IsDeleted))
            return NotFound(ApiResponse.Fail("Book not found.", 404));

        // Ensure composite FK (user_id, book_id) -> user_books exists
        if (!await _db.UserBooks.AnyAsync(ub => ub.UserId == userId.Value && ub.BookId == request.BookId))
        {
            _db.UserBooks.Add(new UserBook
            {
                UserId = userId.Value,
                BookId = request.BookId,
                ReadStatus = "reading",
                StartDate = DateTime.UtcNow,
                SyncStatus = "synced",
                Version = 1,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            });
            await _db.SaveChangesAsync();
        }

        var item = new BookAnnotation
        {
            UserId = userId.Value,
            BookId = request.BookId,
            PageNumber = request.PageNumber,
            AnnotationType = type,
            Text = request.Text?.Trim(),
            Color = request.Color?.Trim(),
            SyncStatus = "synced",
            Version = 1,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };
        _db.BookAnnotations.Add(item);
        await _db.SaveChangesAsync();
        return StatusCode(201, ApiResponse<BookAnnotation>.Created(item, "Annotation saved."));
    }

    [HttpPut("{id:long}")]
    [ProducesResponseType(typeof(ApiResponse<BookAnnotation>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Update(long id, [FromBody] UpdateAnnotationRequest request)
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized(ApiResponse.Fail("Invalid token.", 401));

        var item = await _db.BookAnnotations.FirstOrDefaultAsync(a => a.Id == id && a.UserId == userId.Value && !a.IsDeleted);
        if (item is null) return NotFound(ApiResponse.Fail("Annotation not found.", 404));

        if (request.PageNumber.HasValue)
        {
            if (request.PageNumber.Value < 1) return BadRequest(ApiResponse.Fail("PageNumber must be >= 1."));
            item.PageNumber = request.PageNumber.Value;
        }
        if (request.Text is not null) item.Text = request.Text.Trim();
        if (request.Color is not null) item.Color = request.Color.Trim();
        item.Version++;
        item.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();
        return Ok(ApiResponse<BookAnnotation>.Ok(item, "Annotation updated."));
    }

    [HttpDelete("{id:long}")]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(long id)
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized(ApiResponse.Fail("Invalid token.", 401));

        var item = await _db.BookAnnotations.FirstOrDefaultAsync(a => a.Id == id && a.UserId == userId.Value && !a.IsDeleted);
        if (item is null) return NotFound(ApiResponse.Fail("Annotation not found.", 404));

        item.IsDeleted = true;
        item.Version++;
        item.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();
        return Ok(ApiResponse.Ok("Annotation deleted."));
    }

    private long? GetUserId()
    {
        var claim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        return claim is not null && long.TryParse(claim, out var id) ? id : null;
    }
}
