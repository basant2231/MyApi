using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MyApi.Data;
using MyApi.Models;
using MyApi.Models.DTOs;

namespace MyApi.Controllers;

[ApiController]
[Route("api/authors")]
[Tags("Authors")]
[Produces("application/json")]
public class AuthorsController : ControllerBase
{
    private readonly AppDbContext _db;

    public AuthorsController(AppDbContext db) => _db = db;

    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<PaginatedResponse<AuthorSummaryDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAll(
        [FromQuery] string? search = null,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 25)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 100);

        var query = _db.Authors.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(search))
            query = query.Where(a => EF.Functions.ILike(a.Name, $"%{search.Trim()}%"));

        var total = await query.CountAsync();
        var items = await query
            .OrderBy(a => a.Name)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(a => new AuthorSummaryDto
            {
                Id = a.Id,
                Name = a.Name,
                Bio = a.Bio,
                BirthDate = a.BirthDate,
                Nationality = a.Nationality,
                ProfilePictureId = a.ProfilePictureId,
                BooksCount = a.Books.Count(b => !b.IsDeleted && b.ApprovalStatus == "approved"),
                CreatedAt = a.CreatedAt,
                UpdatedAt = a.UpdatedAt
            })
            .ToListAsync();

        var totalPages = (int)Math.Ceiling(total / (double)pageSize);
        return Ok(ApiResponse<PaginatedResponse<AuthorSummaryDto>>.Ok(new PaginatedResponse<AuthorSummaryDto>
        {
            Items = items,
            Page = page,
            PageSize = pageSize,
            TotalCount = total,
            TotalPages = totalPages,
            HasPreviousPage = page > 1,
            HasNextPage = page < totalPages
        }));
    }

    [HttpGet("{id:long}")]
    [ProducesResponseType(typeof(ApiResponse<AuthorSummaryDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(long id)
    {
        var author = await _db.Authors.AsNoTracking()
            .Where(a => a.Id == id)
            .Select(a => new AuthorSummaryDto
            {
                Id = a.Id,
                Name = a.Name,
                Bio = a.Bio,
                BirthDate = a.BirthDate,
                Nationality = a.Nationality,
                ProfilePictureId = a.ProfilePictureId,
                BooksCount = a.Books.Count(b => !b.IsDeleted && b.ApprovalStatus == "approved"),
                CreatedAt = a.CreatedAt,
                UpdatedAt = a.UpdatedAt
            })
            .FirstOrDefaultAsync();

        if (author is null) return NotFound(ApiResponse.Fail("Author not found.", 404));
        return Ok(ApiResponse<AuthorSummaryDto>.Ok(author));
    }

    [Authorize(Policy = "RequireCoordinatorOrAdmin")]
    [HttpPost]
    [ProducesResponseType(typeof(ApiResponse<AuthorSummaryDto>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Create([FromBody] UpsertAuthorRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Name))
            return BadRequest(ApiResponse.Fail("Author name is required."));

        var name = request.Name.Trim();
        if (await _db.Authors.AnyAsync(a => EF.Functions.ILike(a.Name, name)))
            return BadRequest(ApiResponse.Fail("An author with this name already exists."));

        if (request.ProfilePictureId.HasValue && !await _db.Assets.AnyAsync(a => a.Id == request.ProfilePictureId.Value))
            return BadRequest(ApiResponse.Fail("Invalid profilePictureId."));

        var author = new Author
        {
            Name = name,
            Bio = request.Bio?.Trim(),
            BirthDate = request.BirthDate,
            Nationality = request.Nationality?.Trim(),
            ProfilePictureId = request.ProfilePictureId,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };
        _db.Authors.Add(author);
        await _db.SaveChangesAsync();

        return StatusCode(201, ApiResponse<AuthorSummaryDto>.Created(new AuthorSummaryDto
        {
            Id = author.Id,
            Name = author.Name,
            Bio = author.Bio,
            BirthDate = author.BirthDate,
            Nationality = author.Nationality,
            ProfilePictureId = author.ProfilePictureId,
            BooksCount = 0,
            CreatedAt = author.CreatedAt,
            UpdatedAt = author.UpdatedAt
        }, "Author created."));
    }

    [Authorize(Policy = "RequireCoordinatorOrAdmin")]
    [HttpPut("{id:long}")]
    [ProducesResponseType(typeof(ApiResponse<AuthorSummaryDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Update(long id, [FromBody] UpsertAuthorRequest request)
    {
        var author = await _db.Authors.FindAsync(id);
        if (author is null) return NotFound(ApiResponse.Fail("Author not found.", 404));

        if (!string.IsNullOrWhiteSpace(request.Name))
        {
            var name = request.Name.Trim();
            if (await _db.Authors.AnyAsync(a => a.Id != id && EF.Functions.ILike(a.Name, name)))
                return BadRequest(ApiResponse.Fail("Another author already uses this name."));
            author.Name = name;
        }
        if (request.Bio is not null) author.Bio = request.Bio.Trim();
        if (request.BirthDate.HasValue) author.BirthDate = request.BirthDate;
        if (request.Nationality is not null) author.Nationality = request.Nationality.Trim();
        if (request.ProfilePictureId.HasValue)
        {
            if (!await _db.Assets.AnyAsync(a => a.Id == request.ProfilePictureId.Value))
                return BadRequest(ApiResponse.Fail("Invalid profilePictureId."));
            author.ProfilePictureId = request.ProfilePictureId;
        }
        author.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();

        var booksCount = await _db.Books.CountAsync(b => b.AuthorId == id && !b.IsDeleted && b.ApprovalStatus == "approved");
        return Ok(ApiResponse<AuthorSummaryDto>.Ok(new AuthorSummaryDto
        {
            Id = author.Id,
            Name = author.Name,
            Bio = author.Bio,
            BirthDate = author.BirthDate,
            Nationality = author.Nationality,
            ProfilePictureId = author.ProfilePictureId,
            BooksCount = booksCount,
            CreatedAt = author.CreatedAt,
            UpdatedAt = author.UpdatedAt
        }, "Author updated."));
    }

    [Authorize(Policy = "RequireAdmin")]
    [HttpDelete("{id:long}")]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(long id)
    {
        var author = await _db.Authors.FindAsync(id);
        if (author is null) return NotFound(ApiResponse.Fail("Author not found.", 404));
        _db.Authors.Remove(author);
        await _db.SaveChangesAsync();
        return Ok(ApiResponse.Ok("Author deleted."));
    }
}
