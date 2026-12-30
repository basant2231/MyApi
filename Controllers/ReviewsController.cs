using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MyApi.Data;
using MyApi.Models;
using MyApi.Models.DTOs;
using Npgsql;
using NpgsqlTypes;

namespace MyApi.Controllers;

[ApiController]
[Route("api")]
[Tags("Reviews")]
[Produces("application/json")]
public class ReviewsController : ControllerBase
{
    private readonly AppDbContext _db;

    public ReviewsController(AppDbContext db) => _db = db;

    [HttpGet("books/{bookId:long}/reviews")]
    [ProducesResponseType(typeof(ApiResponse<List<ReviewDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetByBook(long bookId)
    {
        if (!await _db.Books.AnyAsync(b => b.Id == bookId && !b.IsDeleted))
            return NotFound(ApiResponse.Fail("Book not found.", 404));

        var rawRows = await _db.Reviews.AsNoTracking()
            .Where(r => r.BookId == bookId && !r.IsDeleted)
            .OrderByDescending(r => r.CreatedAt)
            .ToListAsync();

        var usernameMap = await ResolvePublicUsernamesAsync(rawRows.Select(r => r.UserId).Distinct().ToArray());
        var rows = rawRows.Select(r => new ReviewDto
        {
            Id = r.Id,
            UserId = r.UserId,
            Username = usernameMap.GetValueOrDefault(r.UserId, $"Reader #{r.UserId}"),
            BookId = r.BookId,
            Rating = r.Rating,
            Content = r.Content,
            WouldRecommend = r.WouldRecommend,
            MoodTag = r.MoodTag,
            DifficultyLevel = r.DifficultyLevel,
            IsSpoiler = r.IsSpoiler,
            CreatedAt = r.CreatedAt,
            UpdatedAt = r.UpdatedAt
        }).ToList();

        return Ok(ApiResponse<List<ReviewDto>>.Ok(rows));
    }

    [Authorize]
    [HttpPost("books/{bookId:long}/reviews")]
    [ProducesResponseType(typeof(ApiResponse<ReviewDto>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Upsert(long bookId, [FromBody] CreateReviewRequest request)
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized(ApiResponse.Fail("Invalid token.", 401));
        if (request.Rating is < 1 or > 5)
            return BadRequest(ApiResponse.Fail("Rating must be between 1 and 5."));
        if (string.IsNullOrWhiteSpace(request.Content))
            return BadRequest(ApiResponse.Fail("Review content is required."));
        if (!await _db.Books.AnyAsync(b => b.Id == bookId && !b.IsDeleted))
            return NotFound(ApiResponse.Fail("Book not found.", 404));

        var existing = await _db.Reviews.FirstOrDefaultAsync(r => r.BookId == bookId && r.UserId == userId.Value);
        if (existing is null)
        {
            existing = new BookReview
            {
                BookId = bookId,
                UserId = userId.Value,
                Rating = request.Rating,
                Content = request.Content.Trim(),
                WouldRecommend = request.WouldRecommend,
                MoodTag = request.MoodTag?.Trim(),
                DifficultyLevel = request.DifficultyLevel?.Trim(),
                IsSpoiler = request.IsSpoiler,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };
            _db.Reviews.Add(existing);
        }
        else
        {
            existing.Rating = request.Rating;
            existing.Content = request.Content.Trim();
            existing.WouldRecommend = request.WouldRecommend;
            existing.MoodTag = request.MoodTag?.Trim();
            existing.DifficultyLevel = request.DifficultyLevel?.Trim();
            existing.IsSpoiler = request.IsSpoiler;
            existing.IsDeleted = false;
            existing.UpdatedAt = DateTime.UtcNow;
        }

        await _db.SaveChangesAsync(); // trg_reviews_recalc_book_rating updates books.average_rating
        var username = User.FindFirst(ClaimTypes.Name)?.Value ?? string.Empty;
        return StatusCode(201, ApiResponse<ReviewDto>.Created(new ReviewDto
        {
            Id = existing.Id,
            UserId = existing.UserId,
            Username = username,
            BookId = existing.BookId,
            Rating = existing.Rating,
            Content = existing.Content,
            WouldRecommend = existing.WouldRecommend,
            MoodTag = existing.MoodTag,
            DifficultyLevel = existing.DifficultyLevel,
            IsSpoiler = existing.IsSpoiler,
            CreatedAt = existing.CreatedAt,
            UpdatedAt = existing.UpdatedAt
        }, "Review saved."));
    }

    [Authorize]
    [HttpPut("reviews/{id:long}")]
    [ProducesResponseType(typeof(ApiResponse<ReviewDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Update(long id, [FromBody] UpdateReviewRequest request)
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized(ApiResponse.Fail("Invalid token.", 401));

        var review = await _db.Reviews.FirstOrDefaultAsync(r => r.Id == id && !r.IsDeleted);
        if (review is null) return NotFound(ApiResponse.Fail("Review not found.", 404));
        if (review.UserId != userId.Value && !IsStaff())
            return StatusCode(403, ApiResponse.Fail("You can only edit your own reviews.", 403));

        if (request.Rating.HasValue)
        {
            if (request.Rating.Value is < 1 or > 5) return BadRequest(ApiResponse.Fail("Rating must be between 1 and 5."));
            review.Rating = request.Rating.Value;
        }
        if (request.Content is not null) review.Content = request.Content.Trim();
        if (request.WouldRecommend.HasValue) review.WouldRecommend = request.WouldRecommend.Value;
        if (request.MoodTag is not null) review.MoodTag = request.MoodTag.Trim();
        if (request.DifficultyLevel is not null) review.DifficultyLevel = request.DifficultyLevel.Trim();
        if (request.IsSpoiler.HasValue) review.IsSpoiler = request.IsSpoiler.Value;
        review.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();

        var usernameMap = await ResolvePublicUsernamesAsync([review.UserId]);
        return Ok(ApiResponse<ReviewDto>.Ok(new ReviewDto
        {
            Id = review.Id,
            UserId = review.UserId,
            Username = usernameMap.GetValueOrDefault(review.UserId, User.FindFirst(ClaimTypes.Name)?.Value ?? $"Reader #{review.UserId}"),
            BookId = review.BookId,
            Rating = review.Rating,
            Content = review.Content,
            WouldRecommend = review.WouldRecommend,
            MoodTag = review.MoodTag,
            DifficultyLevel = review.DifficultyLevel,
            IsSpoiler = review.IsSpoiler,
            CreatedAt = review.CreatedAt,
            UpdatedAt = review.UpdatedAt
        }, "Review updated."));
    }

    [Authorize]
    [HttpDelete("reviews/{id:long}")]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(long id)
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized(ApiResponse.Fail("Invalid token.", 401));

        var review = await _db.Reviews.FirstOrDefaultAsync(r => r.Id == id && !r.IsDeleted);
        if (review is null) return NotFound(ApiResponse.Fail("Review not found.", 404));
        if (review.UserId != userId.Value && !IsStaff())
            return StatusCode(403, ApiResponse.Fail("You can only delete your own reviews.", 403));

        review.IsDeleted = true;
        review.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();
        return Ok(ApiResponse.Ok("Review deleted."));
    }

    private long? GetUserId()
    {
        var claim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        return claim is not null && long.TryParse(claim, out var id) ? id : null;
    }

    private bool IsStaff()
        => User.FindFirst("user_type")?.Value is "admin" or "coordinator";

    private async Task<Dictionary<long, string>> ResolvePublicUsernamesAsync(long[] userIds)
    {
        var map = new Dictionary<long, string>();
        if (userIds.Length == 0) return map;

        await _db.Database.OpenConnectionAsync(HttpContext.RequestAborted);
        try
        {
            var conn = _db.Database.GetDbConnection();
            await using var cmd = conn.CreateCommand();
            cmd.CommandText = "SELECT user_id, username FROM nrp_get_public_usernames(@ids);";
            cmd.Parameters.Add(new NpgsqlParameter("@ids", NpgsqlDbType.Array | NpgsqlDbType.Bigint) { Value = userIds });
            await using var reader = await cmd.ExecuteReaderAsync(HttpContext.RequestAborted);
            while (await reader.ReadAsync(HttpContext.RequestAborted))
                map[reader.GetInt64(0)] = reader.GetString(1);
        }
        finally
        {
            await _db.Database.CloseConnectionAsync();
        }
        return map;
    }
}
