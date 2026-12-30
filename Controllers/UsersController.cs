using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MyApi.Data;
using MyApi.Models;
using MyApi.Models.DTOs;

namespace MyApi.Controllers;

/// <summary>
/// Public/privacy-aware Account Hub endpoints (`About Me`, `Posts`, `My Opinions`, `Scholar Badge`).
/// Zero PII (email, phone, NRP code) is ever exposed on public profile queries.
/// </summary>
[ApiController]
[Route("api/users")]
[Tags("Users")]
[Produces("application/json")]
public class UsersController : ControllerBase
{
    private readonly AppDbContext _db;

    public UsersController(AppDbContext db) => _db = db;

    [HttpGet("{userId:long}/profile")]
    [ProducesResponseType(typeof(ApiResponse<PublicProfileResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetPublicProfile(long userId)
    {
        var viewerId = GetUserId();
        var header = await ReadProfileHeaderAsync(userId, viewerId);
        if (header is null)
            return NotFound(ApiResponse.Fail("User not found.", 404));

        if (!header.IsVisible)
        {
            if (viewerId is null)
                return Unauthorized(ApiResponse.Fail("Authentication required to view this profile.", 401));
            return StatusCode(StatusCodes.Status403Forbidden, ApiResponse.Fail("This profile is private.", 403));
        }

        string? avatarUrl = null;
        if (header.AvatarAssetId.HasValue)
        {
            avatarUrl = await _db.Assets.AsNoTracking()
                .Where(a => a.Id == header.AvatarAssetId.Value)
                .Select(a => a.Url)
                .FirstOrDefaultAsync();
        }

        // Interests are readable by self/staff under RLS; omit silently for others unless public view helper added
        var interests = new List<PublicProfileInterestDto>();
        if (viewerId == userId || IsStaff())
        {
            interests = await _db.UserInterests.AsNoTracking()
                .Where(ui => ui.UserId == userId)
                .OrderByDescending(ui => ui.Category.Priority).ThenBy(ui => ui.Category.SortOrder)
                .Select(ui => new PublicProfileInterestDto
                {
                    CategoryId = ui.CategoryId,
                    NameEn = ui.Category.NameEn ?? ui.Category.Name,
                    NameAr = ui.Category.NameAr
                })
                .ToListAsync();
        }

        return Ok(ApiResponse<PublicProfileResponse>.Ok(new PublicProfileResponse
        {
            UserId = header.UserId,
            Username = header.Username,
            FullName = header.FullName,
            Bio = header.Bio,
            AvatarUrl = avatarUrl,
            LevelNumber = header.LevelNumber,
            TierLevel = header.TierLevel,
            Points = header.Points,
            ScholarBadge = header.ActiveBadgeId.HasValue
                ? new ScholarBadgeDto
                {
                    Id = header.ActiveBadgeId.Value,
                    Code = header.ActiveBadgeCode ?? string.Empty,
                    Name = header.ActiveBadgeName ?? string.Empty
                }
                : null,
            FollowState = new FollowStateDto
            {
                IsFollowing = header.IsFollowing,
                FollowerCount = header.FollowerCount,
                FollowingCount = header.FollowingCount,
                CanFollow = viewerId.HasValue && viewerId.Value != header.UserId
            },
            FavoritesAndOpinions = new FavoritesAndOpinionsCountDto
            {
                FavoritesCount = header.FavoritesCount,
                ReviewsCount = header.ReviewsCount,
                CommentsCount = header.CommentsCount,
                QuotesCount = header.QuotesCount
            },
            Interests = interests
        }));
    }

    [HttpGet("{userId:long}/posts")]
    [ProducesResponseType(typeof(ApiResponse<PaginatedResponse<CommunityPost>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetUserPosts(long userId, [FromQuery] int page = 1, [FromQuery] int pageSize = 20)
    {
        var viewerId = GetUserId();
        var header = await ReadProfileHeaderAsync(userId, viewerId);
        if (header is null)
            return NotFound(ApiResponse.Fail("User not found.", 404));
        if (!header.IsVisible)
            return viewerId is null
                ? Unauthorized(ApiResponse.Fail("Authentication required to view this user's posts.", 401))
                : StatusCode(StatusCodes.Status403Forbidden, ApiResponse.Fail("This profile is private.", 403));

        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 50);

        var q = _db.CommunityPosts.AsNoTracking()
            .Where(p => p.UserId == userId && !p.IsDeleted && p.ParentPostId == null);

        if (viewerId != userId && !IsStaff())
            q = q.Where(p => p.IsApproved);

        var total = await q.CountAsync();
        var totalPages = (int)Math.Ceiling(total / (double)pageSize);
        var items = await q.OrderByDescending(p => p.CreatedAt)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .ToListAsync();

        return Ok(ApiResponse<PaginatedResponse<CommunityPost>>.Ok(new PaginatedResponse<CommunityPost>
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

    [Authorize]
    [HttpGet("me/opinions")]
    [ProducesResponseType(typeof(ApiResponse<PaginatedResponse<OpinionItemDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> GetMyOpinions(
        [FromQuery] string type = "all",
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20)
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized(ApiResponse.Fail("Invalid token.", 401));

        var normalized = type.Trim().ToLowerInvariant();
        if (normalized is not ("all" or "review" or "comment" or "quote"))
            return BadRequest(ApiResponse.Fail("Type must be 'all', 'review', 'comment', or 'quote'."));

        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 50);

        var combined = new List<OpinionItemDto>();
        if (normalized is "all" or "review")
        {
            var reviews = await _db.Reviews.AsNoTracking()
                .Where(r => r.UserId == userId.Value && !r.IsDeleted)
                .Select(r => new OpinionItemDto
                {
                    Type = "review", Id = r.Id, BookId = r.BookId,
                    BookTitle = r.Book.Title, Rating = r.Rating,
                    Content = r.Content, CreatedAt = r.CreatedAt
                }).ToListAsync();
            combined.AddRange(reviews);
        }
        if (normalized is "all" or "comment")
        {
            var comments = await _db.BookComments.AsNoTracking()
                .Where(c => c.UserId == userId.Value && c.Status == "visible")
                .Select(c => new OpinionItemDto
                {
                    Type = "comment", Id = c.Id, BookId = c.BookId,
                    BookTitle = c.Book.Title, Content = c.Content,
                    CreatedAt = c.CreatedAt
                }).ToListAsync();
            combined.AddRange(comments);
        }
        if (normalized is "all" or "quote")
        {
            var quotes = await _db.Quotes.AsNoTracking()
                .Where(q => q.UserId == userId.Value && !q.IsDeleted)
                .Select(q => new OpinionItemDto
                {
                    Type = "quote", Id = q.Id, BookId = q.BookId,
                    Content = q.Text, CreatedAt = q.CreatedAt
                }).ToListAsync();
            combined.AddRange(quotes);
        }

        var ordered = combined.OrderByDescending(x => x.CreatedAt).ToList();
        var total = ordered.Count;
        var totalPages = (int)Math.Ceiling(total / (double)pageSize);
        var paged = ordered.Skip((page - 1) * pageSize).Take(pageSize).ToList();

        return Ok(ApiResponse<PaginatedResponse<OpinionItemDto>>.Ok(new PaginatedResponse<OpinionItemDto>
        {
            Items = paged,
            Page = page,
            PageSize = pageSize,
            TotalCount = total,
            TotalPages = totalPages,
            HasPreviousPage = page > 1,
            HasNextPage = page < totalPages
        }));
    }

    [Authorize]
    [HttpPut("me/badge")]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> EquipScholarBadge([FromBody] EquipBadgeRequest request)
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized(ApiResponse.Fail("Invalid token.", 401));

        var user = await _db.Users.FindAsync(userId.Value);
        if (user is null) return NotFound(ApiResponse.Fail("User not found.", 404));

        if (request.AchievementId.HasValue)
        {
            var unlocked = await _db.UserAchievements.AsNoTracking()
                .AnyAsync(ua => ua.UserId == userId.Value && ua.AchievementId == request.AchievementId.Value && ua.IsUnlocked);
            if (!unlocked)
                return BadRequest(ApiResponse.Fail("You can only equip an achievement badge you have unlocked."));
        }

        user.ActiveBadgeId = request.AchievementId;
        user.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();
        return Ok(ApiResponse.Ok("Scholar badge updated."));
    }

    private sealed record ProfileHeaderRow(
        long UserId, string Username, string? FullName, string? Bio, long? AvatarAssetId,
        int LevelNumber, string TierLevel, int Points, long? ActiveBadgeId,
        string? ActiveBadgeCode, string? ActiveBadgeName, long FollowerCount,
        long FollowingCount, bool IsFollowing, long FavoritesCount, long ReviewsCount,
        long CommentsCount, long QuotesCount, bool IsVisible);

    private async Task<ProfileHeaderRow?> ReadProfileHeaderAsync(long targetUserId, long? viewerId)
    {
        await _db.Database.OpenConnectionAsync(HttpContext.RequestAborted);
        try
        {
            var conn = _db.Database.GetDbConnection();
            await using var cmd = conn.CreateCommand();
            cmd.CommandText = """
                SELECT user_id, username, full_name, bio, avatar_asset_id,
                       level_number, tier_level, points, active_badge_id,
                       active_badge_code, active_badge_name, follower_count,
                       following_count, is_following, favorites_count, reviews_count,
                       comments_count, quotes_count, is_visible
                FROM nrp_get_public_profile_header(@target, @viewer);
                """;
            var p1 = cmd.CreateParameter(); p1.ParameterName = "@target"; p1.Value = targetUserId; cmd.Parameters.Add(p1);
            var p2 = cmd.CreateParameter(); p2.ParameterName = "@viewer"; p2.Value = viewerId.HasValue ? viewerId.Value : DBNull.Value; cmd.Parameters.Add(p2);

            await using var r = await cmd.ExecuteReaderAsync(HttpContext.RequestAborted);
            if (!await r.ReadAsync(HttpContext.RequestAborted)) return null;

            return new ProfileHeaderRow(
                r.GetInt64(0),
                r.GetString(1),
                r.IsDBNull(2) ? null : r.GetString(2),
                r.IsDBNull(3) ? null : r.GetString(3),
                r.IsDBNull(4) ? null : r.GetInt64(4),
                r.GetInt32(5),
                r.GetString(6),
                r.GetInt32(7),
                r.IsDBNull(8) ? null : r.GetInt64(8),
                r.IsDBNull(9) ? null : r.GetString(9),
                r.IsDBNull(10) ? null : r.GetString(10),
                r.GetInt64(11),
                r.GetInt64(12),
                r.GetBoolean(13),
                r.GetInt64(14),
                r.GetInt64(15),
                r.GetInt64(16),
                r.GetInt64(17),
                r.GetBoolean(18));
        }
        finally
        {
            await _db.Database.CloseConnectionAsync();
        }
    }

    private long? GetUserId()
    {
        var claim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        return claim is not null && long.TryParse(claim, out var id) ? id : null;
    }

    private bool IsStaff()
        => User.FindFirst("user_type")?.Value is "admin" or "coordinator" or "auditor";
}
