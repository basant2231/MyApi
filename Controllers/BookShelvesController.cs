using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MyApi.Data;
using MyApi.Models;
using MyApi.Models.DTOs;

namespace MyApi.Controllers;

[ApiController]
[Route("api")]
[Tags("Shelves")]
[Authorize]
[Produces("application/json")]
public class BookShelvesController : ControllerBase
{
    private readonly AppDbContext _db;

    public BookShelvesController(AppDbContext db) => _db = db;

    [HttpGet("shelves")]
    [ProducesResponseType(typeof(ApiResponse<List<BookShelf>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetMyShelves()
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized(ApiResponse.Fail("Invalid token.", 401));

        var rows = await _db.BookShelves.AsNoTracking()
            .Where(s => s.UserId == userId.Value)
            .OrderBy(s => s.SortOrder).ThenBy(s => s.Name)
            .ToListAsync();
        return Ok(ApiResponse<List<BookShelf>>.Ok(rows));
    }

    [HttpPost("shelves")]
    [ProducesResponseType(typeof(ApiResponse<BookShelf>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Create([FromBody] CreateShelfRequest request)
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized(ApiResponse.Fail("Invalid token.", 401));
        if (string.IsNullOrWhiteSpace(request.Name)) return BadRequest(ApiResponse.Fail("Shelf name is required."));

        var name = request.Name.Trim();
        if (await _db.BookShelves.AnyAsync(s => s.UserId == userId.Value && EF.Functions.ILike(s.Name, name)))
            return BadRequest(ApiResponse.Fail("You already have a shelf with this name."));

        var shelf = new BookShelf
        {
            UserId = userId.Value,
            Name = name,
            ShelfType = "custom",
            SortOrder = Math.Max(0, request.SortOrder),
            IsSystem = false,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };
        _db.BookShelves.Add(shelf);
        await _db.SaveChangesAsync();
        return StatusCode(201, ApiResponse<BookShelf>.Created(shelf, "Shelf created."));
    }

    [HttpPut("shelves/{id:long}")]
    [ProducesResponseType(typeof(ApiResponse<BookShelf>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Update(long id, [FromBody] UpdateShelfRequest request)
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized(ApiResponse.Fail("Invalid token.", 401));

        var shelf = await _db.BookShelves.FirstOrDefaultAsync(s => s.Id == id && s.UserId == userId.Value);
        if (shelf is null) return NotFound(ApiResponse.Fail("Shelf not found.", 404));
        if (shelf.IsSystem) return BadRequest(ApiResponse.Fail("System shelves cannot be renamed."));

        if (!string.IsNullOrWhiteSpace(request.Name)) shelf.Name = request.Name.Trim();
        if (request.SortOrder.HasValue) shelf.SortOrder = Math.Max(0, request.SortOrder.Value);
        shelf.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();
        return Ok(ApiResponse<BookShelf>.Ok(shelf, "Shelf updated."));
    }

    [HttpDelete("shelves/{id:long}")]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(long id)
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized(ApiResponse.Fail("Invalid token.", 401));

        var shelf = await _db.BookShelves.FirstOrDefaultAsync(s => s.Id == id && s.UserId == userId.Value);
        if (shelf is null) return NotFound(ApiResponse.Fail("Shelf not found.", 404));
        if (shelf.IsSystem) return BadRequest(ApiResponse.Fail("System shelves cannot be deleted."));

        _db.BookShelves.Remove(shelf);
        await _db.SaveChangesAsync();
        return Ok(ApiResponse.Ok("Shelf deleted."));
    }

    [HttpPut("books/{bookId:long}/shelf")]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> AssignBook(long bookId, [FromBody] AssignBookShelfRequest request)
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized(ApiResponse.Fail("Invalid token.", 401));
        if (!await _db.Books.AnyAsync(b => b.Id == bookId && !b.IsDeleted))
            return NotFound(ApiResponse.Fail("Book not found.", 404));

        if (request.ShelfId.HasValue && !await _db.BookShelves.AnyAsync(s => s.Id == request.ShelfId.Value && s.UserId == userId.Value))
            return NotFound(ApiResponse.Fail("Shelf not found.", 404));

        var ub = await _db.UserBooks.FindAsync(userId.Value, bookId);
        if (ub is null)
        {
            ub = new UserBook
            {
                UserId = userId.Value,
                BookId = bookId,
                ShelfId = request.ShelfId,
                ReadStatus = "to_read",
                SyncStatus = "synced",
                Version = 1,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };
            _db.UserBooks.Add(ub);
        }
        else
        {
            ub.ShelfId = request.ShelfId;
            ub.Version++;
            ub.UpdatedAt = DateTime.UtcNow;
        }
        await _db.SaveChangesAsync();
        return Ok(ApiResponse.Ok("Book shelf assignment updated."));
    }

    private long? GetUserId()
    {
        var claim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        return claim is not null && long.TryParse(claim, out var id) ? id : null;
    }
}
