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
[Tags("Community")]
[Produces("application/json")]
public class CommunityController : ControllerBase
{
    private readonly AppDbContext _db;

    public CommunityController(AppDbContext db) => _db = db;

    [HttpGet("communities")]
    [ProducesResponseType(typeof(ApiResponse<List<Community>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetCommunities([FromQuery] long? categoryId = null)
    {
        var q = _db.Communities.AsNoTracking().Where(c => c.IsActive);
        if (categoryId.HasValue) q = q.Where(c => c.LinkedCategoryId == categoryId.Value);
        return Ok(ApiResponse<List<Community>>.Ok(await q.OrderByDescending(c => c.MemberCount).ThenBy(c => c.Name).ToListAsync()));
    }

    [Authorize]
    [HttpPost("communities")]
    [ProducesResponseType(typeof(ApiResponse<Community>), StatusCodes.Status201Created)]
    public async Task<IActionResult> CreateCommunity([FromBody] CreateCommunityRequest request)
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized(ApiResponse.Fail("Invalid token.", 401));
        if (string.IsNullOrWhiteSpace(request.Name)) return BadRequest(ApiResponse.Fail("Name is required."));

        var comm = new Community
        {
            LinkedCategoryId = request.LinkedCategoryId,
            Name = request.Name.Trim(),
            Description = request.Description?.Trim(),
            OwnerId = userId.Value,
            JoinRequirement = request.JoinRequirement,
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };
        _db.Communities.Add(comm);
        await _db.SaveChangesAsync();

        _db.CommunityMembers.Add(new CommunityMember
        {
            UserId = userId.Value,
            CommunityId = comm.Id,
            Role = "admin",
            Status = "active",
            JoinedAt = DateTime.UtcNow
        });
        await _db.SaveChangesAsync(); // trg_community_members_count updates member_count=1

        comm = await _db.Communities.AsNoTracking().FirstAsync(c => c.Id == comm.Id);
        return StatusCode(201, ApiResponse<Community>.Created(comm, "Community created."));
    }

    [Authorize]
    [HttpPost("communities/{id:long}/join")]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status200OK)]
    public async Task<IActionResult> Join(long id)
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized(ApiResponse.Fail("Invalid token.", 401));

        var comm = await _db.Communities.FindAsync(id);
        if (comm is null || !comm.IsActive) return NotFound(ApiResponse.Fail("Community not found.", 404));

        var existing = await _db.CommunityMembers.FindAsync(userId.Value, id);
        if (existing is not null)
        {
            existing.Status = comm.JoinRequirement == "open" ? "active" : "pending";
        }
        else
        {
            _db.CommunityMembers.Add(new CommunityMember
            {
                UserId = userId.Value,
                CommunityId = id,
                Role = "member",
                Status = comm.JoinRequirement == "open" ? "active" : "pending",
                JoinedAt = DateTime.UtcNow
            });
        }
        await _db.SaveChangesAsync();
        return Ok(ApiResponse.Ok("Joined community."));
    }

    [Authorize]
    [HttpDelete("communities/{id:long}/leave")]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status200OK)]
    public async Task<IActionResult> Leave(long id)
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized(ApiResponse.Fail("Invalid token.", 401));

        var existing = await _db.CommunityMembers.FindAsync(userId.Value, id);
        if (existing is null) return NotFound(ApiResponse.Fail("Membership not found.", 404));
        _db.CommunityMembers.Remove(existing);
        await _db.SaveChangesAsync();
        return Ok(ApiResponse.Ok("Left community."));
    }

    [HttpGet("communities/{id:long}/posts")]
    [ProducesResponseType(typeof(ApiResponse<List<CommunityPost>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetPosts(long id, [FromQuery] int page = 1, [FromQuery] int pageSize = 20)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 50);
        var posts = await _db.CommunityPosts.AsNoTracking()
            .Where(p => p.CommunityId == id && !p.IsDeleted && p.IsApproved && p.ParentPostId == null)
            .OrderByDescending(p => p.CreatedAt)
            .Skip((page - 1) * pageSize).Take(pageSize).ToListAsync();
        return Ok(ApiResponse<List<CommunityPost>>.Ok(posts));
    }

    [Authorize]
    [HttpPost("communities/{id:long}/posts")]
    [ProducesResponseType(typeof(ApiResponse<CommunityPost>), StatusCodes.Status201Created)]
    public async Task<IActionResult> CreatePost(long id, [FromBody] CreateCommunityPostRequest request)
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized(ApiResponse.Fail("Invalid token.", 401));
        if (string.IsNullOrWhiteSpace(request.Content)) return BadRequest(ApiResponse.Fail("Content is required."));
        var comm = await _db.Communities.FirstOrDefaultAsync(c => c.Id == id && c.IsActive);
        if (comm is null)
            return NotFound(ApiResponse.Fail("Community not found.", 404));

        var isStaff = User.FindFirst("user_type")?.Value is "admin" or "coordinator";
        var isOwner = comm.OwnerId == userId.Value;
        if (comm.JoinRequirement is "moderated" or "invite_only" && !isStaff && !isOwner)
        {
            var isActiveMember = await _db.CommunityMembers.AnyAsync(m =>
                m.CommunityId == id && m.UserId == userId.Value && m.Status == "active");
            if (!isActiveMember)
                return StatusCode(StatusCodes.Status403Forbidden,
                    ApiResponse.Fail("Active community membership is required to post in this community.", 403));
        }

        var autoApprove = comm.JoinRequirement != "moderated" || isStaff || isOwner;
        var post = new CommunityPost
        {
            CommunityId = id,
            UserId = userId.Value,
            BookId = request.BookId,
            Title = request.Title?.Trim(),
            Content = request.Content.Trim(),
            ParentPostId = request.ParentPostId,
            ModerationStatus = autoApprove ? "approved" : "pending",
            IsApproved = autoApprove,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };
        _db.CommunityPosts.Add(post);
        await _db.SaveChangesAsync();
        return StatusCode(201, ApiResponse<CommunityPost>.Created(post,
            autoApprove ? "Post published." : "Post submitted for moderator approval."));
    }

    [Authorize]
    [HttpPost("posts/{id:long}/reactions")]
    [ProducesResponseType(typeof(ApiResponse<PostReactionToggleDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> ToggleReaction(long id, [FromBody] ReactPostRequest request)
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized(ApiResponse.Fail("Invalid token.", 401));
        if (request.Type is not ("like" or "love" or "insightful" or "bookmark"))
            return BadRequest(ApiResponse.Fail("Invalid reaction type."));
        if (!await _db.CommunityPosts.AnyAsync(p => p.Id == id && !p.IsDeleted))
            return NotFound(ApiResponse.Fail("Post not found.", 404));

        var existing = await _db.PostReactions.FirstOrDefaultAsync(r => r.PostId == id && r.UserId == userId.Value && r.Type == request.Type);
        bool active;
        if (existing is not null)
        {
            _db.PostReactions.Remove(existing);
            active = false;
        }
        else
        {
            _db.PostReactions.Add(new PostReaction { PostId = id, UserId = userId.Value, Type = request.Type, CreatedAt = DateTime.UtcNow });
            active = true;
        }
        await _db.SaveChangesAsync(); // trg_post_reactions_like_count updates like_count
        var post = await _db.CommunityPosts.AsNoTracking().FirstAsync(p => p.Id == id);
        return Ok(ApiResponse<PostReactionToggleDto>.Ok(
            new PostReactionToggleDto { PostId = id, Type = request.Type, Active = active, LikeCount = post.LikeCount }));
    }

    [HttpGet("posts/{id:long}/threads")]
    [ProducesResponseType(typeof(ApiResponse<List<DiscussionThread>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetThreads(long id)
        => Ok(ApiResponse<List<DiscussionThread>>.Ok(
            await _db.DiscussionThreads.AsNoTracking().Where(t => t.PostId == id && !t.IsDeleted).OrderBy(t => t.CreatedAt).ToListAsync()));

    [Authorize]
    [HttpPost("posts/{id:long}/threads")]
    [ProducesResponseType(typeof(ApiResponse<DiscussionThread>), StatusCodes.Status201Created)]
    public async Task<IActionResult> CreateThread(long id, [FromBody] CreateThreadRequest request)
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized(ApiResponse.Fail("Invalid token.", 401));
        if (string.IsNullOrWhiteSpace(request.Content)) return BadRequest(ApiResponse.Fail("Content is required."));
        if (!await _db.CommunityPosts.AnyAsync(p => p.Id == id && !p.IsDeleted))
            return NotFound(ApiResponse.Fail("Post not found.", 404));

        var thread = new DiscussionThread
        {
            PostId = id,
            UserId = userId.Value,
            Content = request.Content.Trim(),
            ParentThreadId = request.ParentThreadId,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };
        _db.DiscussionThreads.Add(thread);
        await _db.SaveChangesAsync(); // trg_discussion_threads_comment_count updates comment_count
        return StatusCode(201, ApiResponse<DiscussionThread>.Created(thread, "Reply added."));
    }

    [Authorize]
    [HttpPost("threads/{id:long}/vote")]
    [ProducesResponseType(typeof(ApiResponse<ThreadVoteResultDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> VoteThread(long id, [FromBody] VoteThreadRequest request)
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized(ApiResponse.Fail("Invalid token.", 401));
        if (request.VoteValue is not (-1 or 1)) return BadRequest(ApiResponse.Fail("VoteValue must be 1 or -1."));
        if (!await _db.DiscussionThreads.AnyAsync(t => t.Id == id && !t.IsDeleted))
            return NotFound(ApiResponse.Fail("Thread not found.", 404));

        var existing = await _db.ThreadVotes.FindAsync(id, userId.Value);
        if (existing is null)
            _db.ThreadVotes.Add(new ThreadVote { ThreadId = id, UserId = userId.Value, VoteValue = request.VoteValue, VotedAt = DateTime.UtcNow });
        else
            existing.VoteValue = request.VoteValue;
        await _db.SaveChangesAsync(); // trg_thread_votes_like_count updates like_count
        var thread = await _db.DiscussionThreads.AsNoTracking().FirstAsync(t => t.Id == id);
        return Ok(ApiResponse<ThreadVoteResultDto>.Ok(new ThreadVoteResultDto { ThreadId = id, LikeCount = thread.LikeCount }));
    }

    // ── Quotes ──
    [HttpGet("quotes")]
    [ProducesResponseType(typeof(ApiResponse<List<Quote>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetQuotes([FromQuery] long? bookId = null)
    {
        var q = _db.Quotes.AsNoTracking().Where(x => !x.IsDeleted);
        if (bookId.HasValue) q = q.Where(x => x.BookId == bookId.Value);
        return Ok(ApiResponse<List<Quote>>.Ok(await q.OrderByDescending(x => x.CreatedAt).Take(50).ToListAsync()));
    }

    [Authorize]
    [HttpPost("quotes")]
    [ProducesResponseType(typeof(ApiResponse<Quote>), StatusCodes.Status201Created)]
    public async Task<IActionResult> CreateQuote([FromBody] CreateQuoteRequest request)
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized(ApiResponse.Fail("Invalid token.", 401));
        if (string.IsNullOrWhiteSpace(request.Text)) return BadRequest(ApiResponse.Fail("Quote text is required."));

        var quote = new Quote
        {
            UserId = userId.Value,
            BookId = request.BookId,
            AuthorId = request.AuthorId,
            Text = request.Text.Trim(),
            PageNumber = request.PageNumber,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };
        _db.Quotes.Add(quote);
        await _db.SaveChangesAsync();
        return StatusCode(201, ApiResponse<Quote>.Created(quote, "Quote shared."));
    }

    [Authorize]
    [HttpDelete("quotes/{id:long}")]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status200OK)]
    public async Task<IActionResult> DeleteQuote(long id)
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized(ApiResponse.Fail("Invalid token.", 401));
        var quote = await _db.Quotes.FindAsync(id);
        if (quote is null) return NotFound(ApiResponse.Fail("Quote not found.", 404));
        if (quote.UserId != userId.Value && User.FindFirst("user_type")?.Value is not ("admin" or "coordinator"))
            return StatusCode(403, ApiResponse.Fail("You can only delete your own quotes.", 403));
        quote.IsDeleted = true;
        quote.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();
        return Ok(ApiResponse.Ok("Quote deleted."));
    }

    private long? GetUserId()
    {
        var claim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        return claim is not null && long.TryParse(claim, out var id) ? id : null;
    }
}
