using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MyApi.Data;
using MyApi.Models;
using MyApi.Models.DTOs;

namespace MyApi.Controllers;

[ApiController]
[Route("api/social")]
[Tags("Social")]
[Produces("application/json")]
public class SocialExtrasController : ControllerBase
{
    private readonly AppDbContext _db;

    public SocialExtrasController(AppDbContext db) => _db = db;

    // ── Follows ──
    [Authorize]
    [HttpPost("users/{targetUserId:long}/follow")]
    [ProducesResponseType(typeof(ApiResponse<FollowActionResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Follow(long targetUserId)
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized(ApiResponse.Fail("Invalid token.", 401));
        if (userId.Value == targetUserId) return BadRequest(ApiResponse.Fail("You cannot follow yourself."));

        if (!await UserExistsAsync(targetUserId))
            return NotFound(ApiResponse.Fail("Target user not found.", 404));

        if (!await _db.UserFollows.AnyAsync(f => f.FollowerId == userId.Value && f.FollowingId == targetUserId))
        {
            _db.UserFollows.Add(new UserFollow { FollowerId = userId.Value, FollowingId = targetUserId, CreatedAt = DateTime.UtcNow });
            await _db.SaveChangesAsync();
        }
        var followerCount = await GetFollowerCountAsync(targetUserId);
        return Ok(ApiResponse<FollowActionResponse>.Ok(
            new FollowActionResponse { TargetUserId = targetUserId, IsFollowing = true, FollowerCount = followerCount },
            "Now following user."));
    }

    [Authorize]
    [HttpDelete("users/{targetUserId:long}/follow")]
    [ProducesResponseType(typeof(ApiResponse<FollowActionResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Unfollow(long targetUserId)
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized(ApiResponse.Fail("Invalid token.", 401));
        if (!await UserExistsAsync(targetUserId))
            return NotFound(ApiResponse.Fail("Target user not found.", 404));

        var existing = await _db.UserFollows.FindAsync(userId.Value, targetUserId);
        if (existing is not null)
        {
            _db.UserFollows.Remove(existing);
            await _db.SaveChangesAsync();
        }
        var followerCount = await GetFollowerCountAsync(targetUserId);
        return Ok(ApiResponse<FollowActionResponse>.Ok(
            new FollowActionResponse { TargetUserId = targetUserId, IsFollowing = false, FollowerCount = followerCount },
            "Unfollowed user."));
    }

    [Authorize]
    [HttpGet("follows/my")]
    [ProducesResponseType(typeof(ApiResponse<FollowsSummaryDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetMyFollows()
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized(ApiResponse.Fail("Invalid token.", 401));
        var following = await _db.UserFollows.AsNoTracking().Where(f => f.FollowerId == userId.Value).Select(f => f.FollowingId).ToListAsync();
        var followers = await _db.UserFollows.AsNoTracking().Where(f => f.FollowingId == userId.Value).Select(f => f.FollowerId).ToListAsync();
        return Ok(ApiResponse<FollowsSummaryDto>.Ok(new FollowsSummaryDto
        {
            FollowingCount = following.Count,
            FollowerCount = followers.Count,
            FollowingUserIds = following,
            FollowerUserIds = followers
        }));
    }

    private async Task<bool> UserExistsAsync(long targetUserId)
    {
        await _db.Database.OpenConnectionAsync(HttpContext.RequestAborted);
        try
        {
            var conn = _db.Database.GetDbConnection();
            await using var cmd = conn.CreateCommand();
            cmd.CommandText = "SELECT nrp_user_exists(@uid);";
            var p = cmd.CreateParameter();
            p.ParameterName = "@uid";
            p.Value = targetUserId;
            cmd.Parameters.Add(p);
            var scalar = await cmd.ExecuteScalarAsync(HttpContext.RequestAborted);
            return scalar is true;
        }
        finally
        {
            await _db.Database.CloseConnectionAsync();
        }
    }

    private async Task<long> GetFollowerCountAsync(long targetUserId)
    {
        await _db.Database.OpenConnectionAsync(HttpContext.RequestAborted);
        try
        {
            var conn = _db.Database.GetDbConnection();
            await using var cmd = conn.CreateCommand();
            cmd.CommandText = "SELECT follower_count FROM nrp_get_public_profile_header(@uid, @viewer);";
            var p1 = cmd.CreateParameter(); p1.ParameterName = "@uid"; p1.Value = targetUserId; cmd.Parameters.Add(p1);
            var p2 = cmd.CreateParameter(); p2.ParameterName = "@viewer"; p2.Value = GetUserId() is long v ? v : DBNull.Value; cmd.Parameters.Add(p2);
            var scalar = await cmd.ExecuteScalarAsync(HttpContext.RequestAborted);
            return scalar is long l ? l : Convert.ToInt64(scalar ?? 0L);
        }
        finally
        {
            await _db.Database.CloseConnectionAsync();
        }
    }

    // ── Book Clubs & Sessions ──
    [HttpGet("clubs")]
    [ProducesResponseType(typeof(ApiResponse<List<BookClub>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetClubs([FromQuery] long? communityId = null)
    {
        var q = _db.BookClubs.AsNoTracking().AsQueryable();
        if (communityId.HasValue) q = q.Where(c => c.CommunityId == communityId.Value);
        return Ok(ApiResponse<List<BookClub>>.Ok(await q.OrderByDescending(c => c.MemberCount).ThenBy(c => c.Name).ToListAsync()));
    }

    /// <summary>
    /// Featured reading club banner for the Digital Library hub (`متميز هذا الأسبوع`).
    /// </summary>
    [HttpGet("clubs/featured")]
    [ProducesResponseType(typeof(ApiResponse<FeaturedBookClubDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetFeaturedClub()
    {
        var now = DateTime.UtcNow;
        var club = await _db.BookClubs.AsNoTracking()
            .Where(c => c.IsFeatured
                && (c.FeaturedFrom == null || c.FeaturedFrom <= now)
                && (c.FeaturedUntil == null || c.FeaturedUntil >= now))
            .OrderByDescending(c => c.MemberCount)
            .ThenByDescending(c => c.CreatedAt)
            .FirstOrDefaultAsync();

        club ??= await _db.BookClubs.AsNoTracking()
            .OrderByDescending(c => c.IsFeatured)
            .ThenByDescending(c => c.MemberCount)
            .FirstOrDefaultAsync();

        if (club is null)
            return NotFound(ApiResponse.Fail("No book club available.", 404));

        var coverUrl = club.CoverAssetId.HasValue
            ? await _db.Assets.AsNoTracking().Where(a => a.Id == club.CoverAssetId.Value).Select(a => a.Url).FirstOrDefaultAsync()
            : null;
        var bookTitle = club.CurrentBookId.HasValue
            ? await _db.Books.AsNoTracking().Where(b => b.Id == club.CurrentBookId.Value).Select(b => b.Title).FirstOrDefaultAsync()
            : null;

        var userId = GetUserId();
        var isJoined = userId.HasValue && await _db.UserClubMemberships.AsNoTracking()
            .AnyAsync(m => m.UserId == userId.Value && m.ClubId == club.Id && m.IsActive);
        var isBookmarked = userId.HasValue && await _db.UserBookmarkedClubs.AsNoTracking()
            .AnyAsync(b => b.UserId == userId.Value && b.ClubId == club.Id);

        var avatars = await GetClubSampleAvatarsAsync(club.Id, 5);
        return Ok(ApiResponse<FeaturedBookClubDto>.Ok(new FeaturedBookClubDto
        {
            Id = club.Id,
            CommunityId = club.CommunityId,
            Name = club.Name,
            Description = club.Description,
            CoverUrl = coverUrl,
            MeetingFrequency = club.MeetingFrequency,
            CurrentBookId = club.CurrentBookId,
            CurrentBookTitle = bookTitle,
            MemberCount = club.MemberCount,
            SampleAvatarUrls = avatars,
            OverflowCount = Math.Max(0, club.MemberCount - avatars.Count),
            IsJoined = isJoined,
            IsBookmarked = isBookmarked,
            IsFeatured = club.IsFeatured,
            FeaturedUntil = club.FeaturedUntil
        }));
    }

    [Authorize]
    [HttpPost("clubs/{id:long}/bookmark")]
    [ProducesResponseType(typeof(ApiResponse<ClubBookmarkActionResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> BookmarkClub(long id)
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized(ApiResponse.Fail("Invalid token.", 401));
        if (!await _db.BookClubs.AnyAsync(c => c.Id == id))
            return NotFound(ApiResponse.Fail("Club not found.", 404));

        if (!await _db.UserBookmarkedClubs.AnyAsync(b => b.UserId == userId.Value && b.ClubId == id))
        {
            _db.UserBookmarkedClubs.Add(new UserBookmarkedClub
            {
                UserId = userId.Value,
                ClubId = id,
                CreatedAt = DateTime.UtcNow
            });
            await _db.SaveChangesAsync();
        }
        return Ok(ApiResponse<ClubBookmarkActionResponse>.Ok(
            new ClubBookmarkActionResponse { ClubId = id, IsBookmarked = true },
            "Club bookmarked."));
    }

    [Authorize]
    [HttpDelete("clubs/{id:long}/bookmark")]
    [ProducesResponseType(typeof(ApiResponse<ClubBookmarkActionResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> UnbookmarkClub(long id)
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized(ApiResponse.Fail("Invalid token.", 401));

        var existing = await _db.UserBookmarkedClubs.FindAsync(userId.Value, id);
        if (existing is not null)
        {
            _db.UserBookmarkedClubs.Remove(existing);
            await _db.SaveChangesAsync();
        }
        return Ok(ApiResponse<ClubBookmarkActionResponse>.Ok(
            new ClubBookmarkActionResponse { ClubId = id, IsBookmarked = false },
            "Club bookmark removed."));
    }

    [Authorize(Policy = "RequireCoordinatorOrAdmin")]
    [HttpPost("clubs")]
    [ProducesResponseType(typeof(ApiResponse<BookClub>), StatusCodes.Status201Created)]
    public async Task<IActionResult> CreateClub([FromBody] CreateBookClubRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Name)) return BadRequest(ApiResponse.Fail("Club name is required."));
        if (!await _db.Communities.AnyAsync(c => c.Id == request.CommunityId))
            return NotFound(ApiResponse.Fail("Community not found.", 404));

        var club = new BookClub
        {
            CommunityId = request.CommunityId,
            Name = request.Name.Trim(),
            Description = request.Description?.Trim(),
            StartDate = request.StartDate,
            EndDate = request.EndDate,
            MeetingFrequency = request.MeetingFrequency?.Trim(),
            CurrentBookId = request.CurrentBookId,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };
        _db.BookClubs.Add(club);
        await _db.SaveChangesAsync();
        return StatusCode(201, ApiResponse<BookClub>.Created(club, "Book club created."));
    }

    [Authorize]
    [HttpPost("clubs/{id:long}/join")]
    [ProducesResponseType(typeof(ApiResponse<ClubMembershipActionResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> JoinClub(long id)
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized(ApiResponse.Fail("Invalid token.", 401));
        if (!await _db.BookClubs.AnyAsync(c => c.Id == id)) return NotFound(ApiResponse.Fail("Club not found.", 404));

        var existing = await _db.UserClubMemberships.FindAsync(userId.Value, id);
        var alreadyMember = existing is not null && existing.IsActive;
        if (existing is null)
            _db.UserClubMemberships.Add(new UserClubMembership { UserId = userId.Value, ClubId = id, IsActive = true, JoinedAt = DateTime.UtcNow });
        else if (!existing.IsActive)
            existing.IsActive = true;
        await _db.SaveChangesAsync(); // trg_club_memberships_count updates member_count

        var memberCount = await _db.BookClubs.AsNoTracking()
            .Where(c => c.Id == id).Select(c => c.MemberCount).FirstAsync();
        return Ok(ApiResponse<ClubMembershipActionResponse>.Ok(
            new ClubMembershipActionResponse
            {
                ClubId = id,
                IsJoined = true,
                IsAlreadyMember = alreadyMember,
                MemberCount = memberCount
            },
            alreadyMember ? "Already a member of this book club." : "Joined book club."));
    }

    [Authorize]
    [HttpDelete("clubs/{id:long}/leave")]
    [ProducesResponseType(typeof(ApiResponse<ClubMembershipActionResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> LeaveClub(long id)
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized(ApiResponse.Fail("Invalid token.", 401));
        if (!await _db.BookClubs.AnyAsync(c => c.Id == id)) return NotFound(ApiResponse.Fail("Club not found.", 404));

        var existing = await _db.UserClubMemberships.FindAsync(userId.Value, id);
        if (existing is not null)
        {
            _db.UserClubMemberships.Remove(existing);
            await _db.SaveChangesAsync();
        }
        var memberCount = await _db.BookClubs.AsNoTracking()
            .Where(c => c.Id == id).Select(c => c.MemberCount).FirstAsync();
        return Ok(ApiResponse<ClubMembershipActionResponse>.Ok(
            new ClubMembershipActionResponse
            {
                ClubId = id,
                IsJoined = false,
                IsAlreadyMember = false,
                MemberCount = memberCount
            },
            "Left book club."));
    }

    private async Task<List<string>> GetClubSampleAvatarsAsync(long clubId, int limit)
    {
        var urls = new List<string>();
        await _db.Database.OpenConnectionAsync(HttpContext.RequestAborted);
        try
        {
            var conn = _db.Database.GetDbConnection();
            await using var cmd = conn.CreateCommand();
            cmd.CommandText = "SELECT avatar_url FROM nrp_get_club_sample_avatars(@cid, @lim);";
            var p1 = cmd.CreateParameter(); p1.ParameterName = "@cid"; p1.Value = clubId; cmd.Parameters.Add(p1);
            var p2 = cmd.CreateParameter(); p2.ParameterName = "@lim"; p2.Value = limit; cmd.Parameters.Add(p2);
            await using var reader = await cmd.ExecuteReaderAsync(HttpContext.RequestAborted);
            while (await reader.ReadAsync(HttpContext.RequestAborted))
            {
                if (!reader.IsDBNull(0)) urls.Add(reader.GetString(0));
            }
        }
        finally
        {
            await _db.Database.CloseConnectionAsync();
        }
        return urls;
    }

    [HttpGet("clubs/{id:long}/sessions")]
    [ProducesResponseType(typeof(ApiResponse<List<ClubSession>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetClubSessions(long id)
        => Ok(ApiResponse<List<ClubSession>>.Ok(
            await _db.ClubSessions.AsNoTracking().Where(s => s.ClubId == id).OrderBy(s => s.ScheduledDate).ToListAsync()));

    [Authorize(Policy = "RequireCoordinatorOrAdmin")]
    [HttpPost("clubs/{id:long}/sessions")]
    [ProducesResponseType(typeof(ApiResponse<ClubSession>), StatusCodes.Status201Created)]
    public async Task<IActionResult> CreateClubSession(long id, [FromBody] CreateClubSessionRequest request)
    {
        if (!await _db.BookClubs.AnyAsync(c => c.Id == id)) return NotFound(ApiResponse.Fail("Club not found.", 404));
        var session = new ClubSession
        {
            ClubId = id,
            BookId = request.BookId,
            ScheduledDate = request.ScheduledDate,
            DiscussionTopic = request.DiscussionTopic?.Trim(),
            CreatedAt = DateTime.UtcNow
        };
        _db.ClubSessions.Add(session);
        await _db.SaveChangesAsync();
        return StatusCode(201, ApiResponse<ClubSession>.Created(session, "Club session scheduled."));
    }

    // ── Polls ──
    [HttpGet("communities/{communityId:long}/polls")]
    [ProducesResponseType(typeof(ApiResponse<List<PollDetailDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetPolls(long communityId)
    {
        var polls = await _db.Polls.AsNoTracking().Where(p => p.CommunityId == communityId).OrderByDescending(p => p.CreatedAt).ToListAsync();
        var pollIds = polls.Select(p => p.Id).ToList();
        var options = await _db.PollOptions.AsNoTracking().Where(o => pollIds.Contains(o.PollId)).ToListAsync();
        var result = polls.Select(p => new PollDetailDto { Poll = p, Options = options.Where(o => o.PollId == p.Id).ToList() }).ToList();
        return Ok(ApiResponse<List<PollDetailDto>>.Ok(result));
    }

    [Authorize]
    [HttpPost("communities/{communityId:long}/polls")]
    [ProducesResponseType(typeof(ApiResponse<PollDetailDto>), StatusCodes.Status201Created)]
    public async Task<IActionResult> CreatePoll(long communityId, [FromBody] CreatePollRequest request)
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized(ApiResponse.Fail("Invalid token.", 401));
        if (string.IsNullOrWhiteSpace(request.Question) || request.Options.Count < 2)
            return BadRequest(ApiResponse.Fail("Question and at least 2 options are required."));
        if (!await _db.Communities.AnyAsync(c => c.Id == communityId))
            return NotFound(ApiResponse.Fail("Community not found.", 404));

        var poll = new Poll
        {
            CommunityId = communityId,
            CreatorUserId = userId.Value,
            Question = request.Question.Trim(),
            AllowMultipleChoices = request.AllowMultipleChoices,
            ClosesAt = request.ClosesAt,
            CreatedAt = DateTime.UtcNow
        };
        _db.Polls.Add(poll);
        await _db.SaveChangesAsync();

        var opts = request.Options.Select(o => new PollOption
        {
            PollId = poll.Id,
            BookId = o.BookId,
            OptionText = o.OptionText.Trim()
        }).ToList();
        _db.PollOptions.AddRange(opts);
        await _db.SaveChangesAsync();

        return StatusCode(201, ApiResponse<PollDetailDto>.Created(new PollDetailDto { Poll = poll, Options = opts }, "Poll created."));
    }

    [Authorize]
    [HttpPost("polls/{pollId:long}/vote")]
    [ProducesResponseType(typeof(ApiResponse<PollOption>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Vote(long pollId, [FromBody] VotePollRequest request)
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized(ApiResponse.Fail("Invalid token.", 401));

        var poll = await _db.Polls.FindAsync(pollId);
        if (poll is null) return NotFound(ApiResponse.Fail("Poll not found.", 404));
        if (poll.ClosesAt.HasValue && poll.ClosesAt.Value <= DateTime.UtcNow)
            return BadRequest(ApiResponse.Fail("Poll is closed."));

        var option = await _db.PollOptions.FirstOrDefaultAsync(o => o.Id == request.OptionId && o.PollId == pollId);
        if (option is null) return NotFound(ApiResponse.Fail("Poll option not found.", 404));

        if (!await _db.PollVotes.AnyAsync(v => v.PollId == pollId && v.OptionId == option.Id && v.UserId == userId.Value))
        {
            _db.PollVotes.Add(new PollVote
            {
                PollId = pollId,
                OptionId = option.Id,
                UserId = userId.Value,
                AllowMultipleChoices = poll.AllowMultipleChoices,
                VotedAt = DateTime.UtcNow
            });
            try
            {
                await _db.SaveChangesAsync(); // trg_poll_votes_option_count + single-choice trigger
            }
            catch (DbUpdateException ex) when (ex.InnerException is Npgsql.PostgresException pg && pg.SqlState is "23505" or "23514" or "P0001")
            {
                return BadRequest(ApiResponse.Fail("This poll allows only a single choice. You have already voted."));
            }
        }
        var refreshed = await _db.PollOptions.AsNoTracking().FirstAsync(o => o.Id == option.Id);
        return Ok(ApiResponse<PollOption>.Ok(refreshed, "Vote recorded."));
    }

    // ── Tags & Post Tags ──
    [HttpGet("tags")]
    [ProducesResponseType(typeof(ApiResponse<List<Tag>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetTags()
        => Ok(ApiResponse<List<Tag>>.Ok(await _db.Tags.AsNoTracking().OrderBy(t => t.Name).ToListAsync()));

    [Authorize]
    [HttpPost("tags")]
    [ProducesResponseType(typeof(ApiResponse<Tag>), StatusCodes.Status201Created)]
    public async Task<IActionResult> CreateTag([FromBody] CreateTagRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Name)) return BadRequest(ApiResponse.Fail("Tag name is required."));
        var name = request.Name.Trim().ToLowerInvariant();
        var existing = await _db.Tags.FirstOrDefaultAsync(t => t.Name == name);
        if (existing is not null) return Ok(ApiResponse<Tag>.Ok(existing, "Tag already exists."));

        var tag = new Tag { Name = name };
        _db.Tags.Add(tag);
        await _db.SaveChangesAsync();
        return StatusCode(201, ApiResponse<Tag>.Created(tag, "Tag created."));
    }

    [Authorize]
    [HttpPost("posts/{postId:long}/tags")]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status200OK)]
    public async Task<IActionResult> AttachPostTag(long postId, [FromBody] AttachPostTagRequest request)
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized(ApiResponse.Fail("Invalid token.", 401));

        var post = await _db.CommunityPosts.AsNoTracking().FirstOrDefaultAsync(p => p.Id == postId && !p.IsDeleted);
        if (post is null)
            return NotFound(ApiResponse.Fail("Post not found.", 404));

        var isStaff = User.FindFirst("user_type")?.Value is "admin" or "coordinator";
        if (post.UserId != userId.Value && !isStaff)
            return StatusCode(StatusCodes.Status403Forbidden, ApiResponse.Fail("You can only tag your own posts.", 403));

        if (!await _db.Tags.AnyAsync(t => t.Id == request.TagId))
            return NotFound(ApiResponse.Fail("Tag not found.", 404));

        if (!await _db.PostTags.AnyAsync(pt => pt.PostId == postId && pt.TagId == request.TagId))
        {
            _db.PostTags.Add(new PostTag { PostId = postId, TagId = request.TagId });
            await _db.SaveChangesAsync();
        }
        return Ok(ApiResponse.Ok("Tag attached to post."));
    }

    // ── Social Shares ──
    [Authorize]
    [HttpPost("shares")]
    [ProducesResponseType(typeof(ApiResponse<SocialShare>), StatusCodes.Status201Created)]
    public async Task<IActionResult> CreateShare([FromBody] CreateSocialShareRequest request)
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized(ApiResponse.Fail("Invalid token.", 401));
        if (request.ShareType is not ("book" or "post" or "quote" or "shelf" or "achievement" or "streak"))
            return BadRequest(ApiResponse.Fail("Invalid shareType."));

        var share = new SocialShare
        {
            UserId = userId.Value,
            ShareType = request.ShareType,
            BookId = request.BookId,
            PostId = request.PostId,
            QuoteId = request.QuoteId,
            ProgressPercent = request.ProgressPercent,
            Caption = request.Caption?.Trim(),
            CreatedAt = DateTime.UtcNow
        };
        _db.SocialShares.Add(share);
        await _db.SaveChangesAsync();
        return StatusCode(201, ApiResponse<SocialShare>.Created(share, "Share recorded."));
    }

    [Authorize]
    [HttpGet("shares/my")]
    [ProducesResponseType(typeof(ApiResponse<List<SocialShare>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetMyShares()
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized(ApiResponse.Fail("Invalid token.", 401));
        return Ok(ApiResponse<List<SocialShare>>.Ok(
            await _db.SocialShares.AsNoTracking().Where(s => s.UserId == userId.Value).OrderByDescending(s => s.CreatedAt).Take(50).ToListAsync()));
    }

    private long? GetUserId()
    {
        var claim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        return claim is not null && long.TryParse(claim, out var id) ? id : null;
    }
}
