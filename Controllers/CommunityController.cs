using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MyApi.Data;
using MyApi.Models;
using MyApi.Models.DTOs;
using MyApi.Services;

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
    [ProducesResponseType(typeof(ApiResponse<List<CommunityPostDetailDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetPosts(
        long id,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        [FromQuery] string? tag = null,
        [FromQuery] string? moodTag = null,
        [FromQuery] long? bookId = null)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 50);

        var q = _db.CommunityPosts.AsNoTracking()
            .Where(p => p.CommunityId == id && !p.IsDeleted && p.IsApproved && p.ParentPostId == null);

        if (!string.IsNullOrWhiteSpace(moodTag))
        {
            var m = moodTag.Trim().ToLowerInvariant();
            q = q.Where(p => p.MoodTag == m);
        }
        if (bookId.HasValue)
            q = q.Where(p => p.BookId == bookId.Value);
        if (!string.IsNullOrWhiteSpace(tag))
        {
            var tName = tag.Trim().TrimStart('#').ToLowerInvariant();
            var matchingPostIds = _db.PostTags.AsNoTracking()
                .Join(_db.Tags.AsNoTracking(), pt => pt.TagId, t => t.Id, (pt, t) => new { pt.PostId, t.Name })
                .Where(x => x.Name == tName)
                .Select(x => x.PostId);
            q = q.Where(p => matchingPostIds.Contains(p.Id));
        }

        var posts = await q.OrderByDescending(p => p.CreatedAt)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .ToListAsync();

        var detailed = await EnrichPostsAsync(posts);
        return Ok(ApiResponse<List<CommunityPostDetailDto>>.Ok(detailed));
    }

    /// <summary>
    /// Post Detail screen (`المنشور`) with author card, attached book, mood, tags,
    /// reaction state, share count, trending badge, and server timestamp.
    /// </summary>
    [HttpGet("posts/{id:long}")]
    [ProducesResponseType(typeof(ApiResponse<CommunityPostDetailDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetPost(long id)
    {
        var post = await _db.CommunityPosts.AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == id && !p.IsDeleted);
        if (post is null)
            return NotFound(ApiResponse.Fail("Post not found.", 404));

        var viewerId = GetUserId();
        if (!post.IsApproved && post.UserId != viewerId && !IsStaff())
            return NotFound(ApiResponse.Fail("Post not found.", 404));

        var detailed = await EnrichPostsAsync([post]);
        return Ok(ApiResponse<CommunityPostDetailDto>.Ok(detailed[0]));
    }

    [Authorize]
    [HttpPost("communities/{id:long}/posts")]
    [ProducesResponseType(typeof(ApiResponse<CommunityPostDetailDto>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> CreatePost(long id, [FromBody] CreateCommunityPostRequest request)
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized(ApiResponse.Fail("Invalid token.", 401));
        var comm = await _db.Communities.FirstOrDefaultAsync(c => c.Id == id && c.IsActive);
        if (comm is null)
            return NotFound(ApiResponse.Fail("Community not found.", 404));

        var isStaff = IsStaff();
        var isOwner = comm.OwnerId == userId.Value;
        if (comm.JoinRequirement is "moderated" or "invite_only" && !isStaff && !isOwner)
        {
            var isActiveMember = await _db.CommunityMembers.AnyAsync(m =>
                m.CommunityId == id && m.UserId == userId.Value && m.Status == "active");
            if (!isActiveMember)
                return StatusCode(StatusCodes.Status403Forbidden,
                    ApiResponse.Fail("Active community membership is required to post in this community.", 403));
        }

        if (request.BookId.HasValue && !await _db.Books.AnyAsync(b => b.Id == request.BookId.Value && !b.IsDeleted))
            return NotFound(ApiResponse.Fail("Attached book not found.", 404));

        if (request.AttachmentAssetId.HasValue)
        {
            var asset = await _db.Assets.AsNoTracking().FirstOrDefaultAsync(a => a.Id == request.AttachmentAssetId.Value);
            if (asset is null)
                return NotFound(ApiResponse.Fail("Attachment asset not found.", 404));
            if (asset.OwnerUserId.HasValue && asset.OwnerUserId != userId.Value && !isStaff)
                return StatusCode(StatusCodes.Status403Forbidden, ApiResponse.Fail("You can only attach assets you own.", 403));
        }

        var autoApprove = comm.JoinRequirement != "moderated" || isStaff || isOwner;
        var post = new CommunityPost
        {
            CommunityId = id,
            UserId = userId.Value,
            BookId = request.BookId,
            Title = request.Title?.Trim(),
            Content = request.Content.Trim(),
            Visibility = request.Visibility.Trim().ToLowerInvariant(),
            MoodTag = request.MoodTag?.Trim().ToLowerInvariant(),
            AttachmentAssetId = request.AttachmentAssetId,
            LinkUrl = string.IsNullOrWhiteSpace(request.LinkUrl) ? null : request.LinkUrl.Trim(),
            ParentPostId = request.ParentPostId,
            ModerationStatus = autoApprove ? "approved" : "pending",
            IsApproved = autoApprove,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };
        _db.CommunityPosts.Add(post);
        await _db.SaveChangesAsync();

        await SyncPostTagsAsync(post.Id, request.TagIds, request.TagNames);

        var detailed = await EnrichPostsAsync([post]);
        return StatusCode(201, ApiResponse<CommunityPostDetailDto>.Created(detailed[0],
            autoApprove ? "Post published." : "Post submitted for moderator approval."));
    }

    [Authorize]
    [HttpPut("posts/{id:long}")]
    [ProducesResponseType(typeof(ApiResponse<CommunityPostDetailDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UpdatePost(long id, [FromBody] UpdateCommunityPostRequest request)
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized(ApiResponse.Fail("Invalid token.", 401));

        var post = await _db.CommunityPosts.FirstOrDefaultAsync(p => p.Id == id && !p.IsDeleted);
        if (post is null) return NotFound(ApiResponse.Fail("Post not found.", 404));
        var isStaff = IsStaff();
        if (post.UserId != userId.Value && !isStaff)
            return StatusCode(StatusCodes.Status403Forbidden, ApiResponse.Fail("You can only edit your own posts.", 403));

        if (request.Title is not null) post.Title = request.Title.Trim();
        if (request.Content is not null) post.Content = request.Content.Trim();
        if (request.Visibility is not null) post.Visibility = request.Visibility.Trim().ToLowerInvariant();
        if (request.ClearMoodTag) post.MoodTag = null;
        else if (request.MoodTag is not null) post.MoodTag = request.MoodTag.Trim().ToLowerInvariant();

        if (request.ClearBook) post.BookId = null;
        else if (request.BookId.HasValue)
        {
            if (!await _db.Books.AnyAsync(b => b.Id == request.BookId.Value && !b.IsDeleted))
                return NotFound(ApiResponse.Fail("Attached book not found.", 404));
            post.BookId = request.BookId.Value;
        }

        if (request.ClearAttachment) post.AttachmentAssetId = null;
        else if (request.AttachmentAssetId.HasValue)
        {
            var asset = await _db.Assets.AsNoTracking().FirstOrDefaultAsync(a => a.Id == request.AttachmentAssetId.Value);
            if (asset is null) return NotFound(ApiResponse.Fail("Attachment asset not found.", 404));
            if (asset.OwnerUserId.HasValue && asset.OwnerUserId != userId.Value && !isStaff)
                return StatusCode(StatusCodes.Status403Forbidden, ApiResponse.Fail("You can only attach assets you own.", 403));
            post.AttachmentAssetId = request.AttachmentAssetId.Value;
        }

        if (request.LinkUrl is not null)
            post.LinkUrl = string.IsNullOrWhiteSpace(request.LinkUrl) ? null : request.LinkUrl.Trim();

        post.UpdatedByUserId = userId.Value;
        post.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();

        if (request.TagNames is not null)
        {
            var oldLinks = await _db.PostTags.Where(pt => pt.PostId == id).ToListAsync();
            _db.PostTags.RemoveRange(oldLinks);
            await _db.SaveChangesAsync();
            await SyncPostTagsAsync(id, null, request.TagNames);
        }

        var detailed = await EnrichPostsAsync([post]);
        return Ok(ApiResponse<CommunityPostDetailDto>.Ok(detailed[0], "Post updated."));
    }

    [Authorize]
    [HttpDelete("posts/{id:long}")]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeletePost(long id)
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized(ApiResponse.Fail("Invalid token.", 401));

        var post = await _db.CommunityPosts.FirstOrDefaultAsync(p => p.Id == id && !p.IsDeleted);
        if (post is null) return NotFound(ApiResponse.Fail("Post not found.", 404));
        if (post.UserId != userId.Value && !IsStaff())
            return StatusCode(StatusCodes.Status403Forbidden, ApiResponse.Fail("You can only delete your own posts.", 403));

        post.IsDeleted = true;
        post.UpdatedByUserId = userId.Value;
        post.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();
        return Ok(ApiResponse.Ok("Post deleted."));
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

    /// <summary>
    /// Nested comment tree (`التعليقات`) with author cards, like counts, and caller vote state.
    /// </summary>
    [HttpGet("posts/{id:long}/threads")]
    [ProducesResponseType(typeof(ApiResponse<List<DiscussionThreadDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetThreads(long id)
    {
        if (!await _db.CommunityPosts.AsNoTracking().AnyAsync(p => p.Id == id && !p.IsDeleted))
            return NotFound(ApiResponse.Fail("Post not found.", 404));

        var flat = await _db.DiscussionThreads.AsNoTracking()
            .Where(t => t.PostId == id && !t.IsDeleted)
            .OrderBy(t => t.CreatedAt).ThenBy(t => t.Id)
            .ToListAsync();

        var authors = await SocialLookupHelper.LoadAuthorCardsAsync(
            _db, flat.Select(t => t.UserId).Distinct().ToArray(), HttpContext.RequestAborted);

        var viewerId = GetUserId();
        var myVotes = new Dictionary<long, short>();
        if (viewerId.HasValue && flat.Count > 0)
        {
            var threadIds = flat.Select(t => t.Id).ToList();
            myVotes = await _db.ThreadVotes.AsNoTracking()
                .Where(v => v.UserId == viewerId.Value && threadIds.Contains(v.ThreadId))
                .ToDictionaryAsync(v => v.ThreadId, v => v.VoteValue);
        }

        var tree = SocialLookupHelper.BuildThreadTree(flat, authors, myVotes, viewerId, IsStaff());
        return Ok(ApiResponse<List<DiscussionThreadDto>>.Ok(tree));
    }

    [Authorize]
    [HttpPost("posts/{id:long}/threads")]
    [ProducesResponseType(typeof(ApiResponse<DiscussionThreadDto>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> CreateThread(long id, [FromBody] CreateThreadRequest request)
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized(ApiResponse.Fail("Invalid token.", 401));
        if (string.IsNullOrWhiteSpace(request.Content)) return BadRequest(ApiResponse.Fail("Content is required."));
        if (request.Content.Length > 2000) return BadRequest(ApiResponse.Fail("Reply content cannot exceed 2000 characters."));
        if (!await _db.CommunityPosts.AnyAsync(p => p.Id == id && !p.IsDeleted))
            return NotFound(ApiResponse.Fail("Post not found.", 404));

        if (request.ParentThreadId.HasValue)
        {
            var parentValid = await _db.DiscussionThreads.AsNoTracking()
                .AnyAsync(t => t.Id == request.ParentThreadId.Value && t.PostId == id && !t.IsDeleted);
            if (!parentValid)
                return BadRequest(ApiResponse.Fail("Parent comment does not exist in this post."));
        }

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

        var authors = await SocialLookupHelper.LoadAuthorCardsAsync(_db, [userId.Value], HttpContext.RequestAborted);
        var dto = SocialLookupHelper.BuildThreadTree([thread], authors, new Dictionary<long, short>(), userId, IsStaff())[0];
        return StatusCode(201, ApiResponse<DiscussionThreadDto>.Created(dto, "Reply added."));
    }

    [Authorize]
    [HttpDelete("threads/{id:long}")]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteThread(long id)
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized(ApiResponse.Fail("Invalid token.", 401));

        var thread = await _db.DiscussionThreads.FirstOrDefaultAsync(t => t.Id == id && !t.IsDeleted);
        if (thread is null) return NotFound(ApiResponse.Fail("Comment not found.", 404));
        if (thread.UserId != userId.Value && !IsStaff())
            return StatusCode(StatusCodes.Status403Forbidden, ApiResponse.Fail("You can only delete your own comments.", 403));

        thread.IsDeleted = true;
        thread.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync(); // trg_discussion_threads_comment_count updates comment_count
        return Ok(ApiResponse.Ok("Comment deleted."));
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

    [Authorize]
    [HttpDelete("threads/{id:long}/vote")]
    [ProducesResponseType(typeof(ApiResponse<ThreadVoteResultDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> RemoveThreadVote(long id)
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized(ApiResponse.Fail("Invalid token.", 401));
        if (!await _db.DiscussionThreads.AnyAsync(t => t.Id == id && !t.IsDeleted))
            return NotFound(ApiResponse.Fail("Thread not found.", 404));

        var existing = await _db.ThreadVotes.FindAsync(id, userId.Value);
        if (existing is not null)
        {
            _db.ThreadVotes.Remove(existing);
            await _db.SaveChangesAsync(); // trg_thread_votes_like_count updates like_count
        }
        var thread = await _db.DiscussionThreads.AsNoTracking().FirstAsync(t => t.Id == id);
        return Ok(ApiResponse<ThreadVoteResultDto>.Ok(new ThreadVoteResultDto { ThreadId = id, LikeCount = thread.LikeCount }, "Vote removed."));
    }

    // ── Quotes ──
    [HttpGet("quotes")]
    [ProducesResponseType(typeof(ApiResponse<List<QuoteDetailDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetQuotes([FromQuery] long? bookId = null)
    {
        var q = _db.Quotes.AsNoTracking().Where(x => !x.IsDeleted);
        if (bookId.HasValue) q = q.Where(x => x.BookId == bookId.Value);
        var quotes = await q.OrderByDescending(x => x.CreatedAt).Take(50).ToListAsync();
        var quoteIds = quotes.Select(x => x.Id).ToArray();
        var bookIds = quotes.Where(x => x.BookId.HasValue).Select(x => x.BookId!.Value).Distinct().ToList();
        var authorIds = quotes.Where(x => x.AuthorId.HasValue).Select(x => x.AuthorId!.Value).Distinct().ToList();
        var books = bookIds.Count == 0 ? new Dictionary<long, string>() : await _db.Books.AsNoTracking().Where(b => bookIds.Contains(b.Id)).ToDictionaryAsync(b => b.Id, b => b.Title);
        var authors = authorIds.Count == 0 ? new Dictionary<long, string>() : await _db.Authors.AsNoTracking().Where(a => authorIds.Contains(a.Id)).ToDictionaryAsync(a => a.Id, a => a.Name);
        var shareCounts = await SocialLookupHelper.LoadShareCountsAsync(_db, "quote", quoteIds, HttpContext.RequestAborted);
        var viewerId = GetUserId();
        var likedIds = viewerId.HasValue && quoteIds.Length > 0
            ? (await _db.QuoteLikes.AsNoTracking()
                .Where(ql => ql.UserId == viewerId.Value && quoteIds.Contains(ql.QuoteId))
                .Select(ql => ql.QuoteId).ToListAsync()).ToHashSet()
            : [];

        var dtos = quotes.Select(x => new QuoteDetailDto
        {
            Id = x.Id,
            UserId = x.UserId,
            BookId = x.BookId,
            BookTitle = x.BookId.HasValue ? books.GetValueOrDefault(x.BookId.Value) : null,
            AuthorId = x.AuthorId,
            AuthorName = x.AuthorId.HasValue ? authors.GetValueOrDefault(x.AuthorId.Value) : null,
            Text = x.Text,
            PageNumber = x.PageNumber,
            LikeCount = x.LikeCount,
            ShareCount = shareCounts.GetValueOrDefault(x.Id),
            IsLikedByMe = likedIds.Contains(x.Id),
            CreatedAt = x.CreatedAt
        }).ToList();
        return Ok(ApiResponse<List<QuoteDetailDto>>.Ok(dtos));
    }

    [Authorize]
    [HttpPost("quotes/{id:long}/like")]
    [ProducesResponseType(typeof(ApiResponse<QuoteLikeToggleResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ToggleQuoteLike(long id)
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized(ApiResponse.Fail("Invalid token.", 401));
        if (!await _db.Quotes.AsNoTracking().AnyAsync(x => x.Id == id && !x.IsDeleted))
            return NotFound(ApiResponse.Fail("Quote not found.", 404));

        var existing = await _db.QuoteLikes.FindAsync(id, userId.Value);
        bool isLiked;
        if (existing is not null)
        {
            _db.QuoteLikes.Remove(existing);
            isLiked = false;
        }
        else
        {
            _db.QuoteLikes.Add(new QuoteLike { QuoteId = id, UserId = userId.Value, CreatedAt = DateTime.UtcNow });
            isLiked = true;
        }
        await _db.SaveChangesAsync(); // trg_quote_likes_count syncs quotes.like_count

        var likeCount = await _db.Quotes.AsNoTracking().Where(x => x.Id == id).Select(x => x.LikeCount).FirstAsync();
        return Ok(ApiResponse<QuoteLikeToggleResponse>.Ok(new QuoteLikeToggleResponse
        {
            QuoteId = id,
            IsLiked = isLiked,
            LikeCount = likeCount
        }, isLiked ? "Quote liked." : "Quote unliked."));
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
        if (quote.UserId != userId.Value && !IsStaff())
            return StatusCode(403, ApiResponse.Fail("You can only delete your own quotes.", 403));
        quote.IsDeleted = true;
        quote.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();
        return Ok(ApiResponse.Ok("Quote deleted."));
    }

    // ── Helpers ──

    private async Task SyncPostTagsAsync(long postId, List<long>? tagIds, List<string>? tagNames)
    {
        var toAttach = new HashSet<long>();
        if (tagIds is { Count: > 0 })
        {
            var validIds = await _db.Tags.AsNoTracking()
                .Where(t => tagIds.Contains(t.Id))
                .Select(t => t.Id)
                .ToListAsync();
            foreach (var tid in validIds) toAttach.Add(tid);
        }

        var normalized = SocialLookupHelper.NormalizeTagNames(tagNames);
        if (normalized.Count > 0)
        {
            var existing = await _db.Tags.Where(t => normalized.Contains(t.Name)).ToListAsync();
            var existingMap = existing.ToDictionary(t => t.Name, t => t.Id);
            foreach (var name in normalized)
            {
                if (existingMap.TryGetValue(name, out var eid))
                {
                    toAttach.Add(eid);
                }
                else
                {
                    var created = new Tag { Name = name };
                    _db.Tags.Add(created);
                    await _db.SaveChangesAsync();
                    toAttach.Add(created.Id);
                }
            }
        }

        if (toAttach.Count > 0)
        {
            var already = (await _db.PostTags.AsNoTracking()
                .Where(pt => pt.PostId == postId)
                .Select(pt => pt.TagId)
                .ToListAsync()).ToHashSet();
            foreach (var tid in toAttach.Where(id => !already.Contains(id)))
                _db.PostTags.Add(new PostTag { PostId = postId, TagId = tid });
            await _db.SaveChangesAsync();
        }
    }

    private async Task<List<CommunityPostDetailDto>> EnrichPostsAsync(IReadOnlyList<CommunityPost> posts)
    {
        if (posts.Count == 0) return [];

        var postIds = posts.Select(p => p.Id).ToArray();
        var userIds = posts.Select(p => p.UserId).Distinct().ToArray();
        var bookIds = posts.Where(p => p.BookId.HasValue).Select(p => p.BookId!.Value).Distinct().ToList();
        var assetIds = posts.Where(p => p.AttachmentAssetId.HasValue).Select(p => p.AttachmentAssetId!.Value).Distinct().ToList();

        var authors = await SocialLookupHelper.LoadAuthorCardsAsync(_db, userIds, HttpContext.RequestAborted);
        var shareCounts = await SocialLookupHelper.LoadShareCountsAsync(_db, "post", postIds, HttpContext.RequestAborted);

        var books = bookIds.Count == 0
            ? new Dictionary<long, PostAttachedBookDto>()
            : await _db.Books.AsNoTracking()
                .Include(b => b.Author).Include(b => b.CoverAsset)
                .Where(b => bookIds.Contains(b.Id) && !b.IsDeleted)
                .ToDictionaryAsync(b => b.Id, b => new PostAttachedBookDto
                {
                    Id = b.Id,
                    Title = b.Title,
                    Author = b.Author?.Name ?? string.Empty,
                    CoverImageUrl = b.CoverAsset?.Url,
                    HasCover = !string.IsNullOrWhiteSpace(b.CoverAsset?.Url),
                    CoverFallbackColorKey = ReaderMetricsHelper.PickCoverFallbackColorKey(b.Id)
                });

        var assets = assetIds.Count == 0
            ? new Dictionary<long, string>()
            : await _db.Assets.AsNoTracking()
                .Where(a => assetIds.Contains(a.Id))
                .ToDictionaryAsync(a => a.Id, a => a.Url);

        var tagRows = await _db.PostTags.AsNoTracking()
            .Where(pt => postIds.Contains(pt.PostId))
            .Join(_db.Tags.AsNoTracking(), pt => pt.TagId, t => t.Id, (pt, t) => new { pt.PostId, t.Id, t.Name })
            .ToListAsync();
        var tagsByPost = tagRows
            .GroupBy(x => x.PostId)
            .ToDictionary(g => g.Key, g => g.OrderBy(x => x.Name).Select(x => new PostTagDto { Id = x.Id, Name = x.Name }).ToList());

        var viewerId = GetUserId();
        var myReactions = new Dictionary<long, List<string>>();
        if (viewerId.HasValue)
        {
            var rRows = await _db.PostReactions.AsNoTracking()
                .Where(r => r.UserId == viewerId.Value && postIds.Contains(r.PostId))
                .ToListAsync();
            myReactions = rRows.GroupBy(r => r.PostId)
                .ToDictionary(g => g.Key, g => g.Select(x => x.Type).ToList());
        }

        var serverNow = DateTime.UtcNow;
        var isStaff = IsStaff();

        return posts.Select(p =>
        {
            authors.TryGetValue(p.UserId, out var authorCard);
            myReactions.TryGetValue(p.Id, out var reacts);
            reacts ??= [];
            return new CommunityPostDetailDto
            {
                Id = p.Id,
                CommunityId = p.CommunityId,
                UserId = p.UserId,
                Author = authorCard ?? new PublicAuthorCardDto { UserId = p.UserId, Username = $"reader_{p.UserId}", DisplayName = $"Reader #{p.UserId}" },
                BookId = p.BookId,
                Book = p.BookId.HasValue && books.TryGetValue(p.BookId.Value, out var bk) ? bk : null,
                Title = p.Title,
                Content = p.Content,
                Visibility = p.Visibility,
                MoodTag = p.MoodTag,
                MoodLabelAr = SocialLookupHelper.GetMoodLabelAr(p.MoodTag),
                AttachmentAssetId = p.AttachmentAssetId,
                AttachmentUrl = p.AttachmentAssetId.HasValue ? assets.GetValueOrDefault(p.AttachmentAssetId.Value) : null,
                LinkUrl = p.LinkUrl,
                Tags = tagsByPost.GetValueOrDefault(p.Id, []),
                LikeCount = p.LikeCount,
                CommentCount = p.CommentCount,
                ShareCount = shareCounts.GetValueOrDefault(p.Id),
                IsLikedByMe = reacts.Any(r => r != "bookmark"),
                MyReactionTypes = reacts,
                IsTrending = SocialLookupHelper.ComputeIsPostTrending(p.IsTrending, p.LikeCount, p.CommentCount),
                ParentPostId = p.ParentPostId,
                ModerationStatus = p.ModerationStatus,
                IsApproved = p.IsApproved,
                CanEdit = viewerId.HasValue && (p.UserId == viewerId.Value || isStaff),
                CanDelete = viewerId.HasValue && (p.UserId == viewerId.Value || isStaff),
                CreatedAt = p.CreatedAt,
                UpdatedAt = p.UpdatedAt,
                ServerTimeUtc = serverNow
            };
        }).ToList();
    }

    private long? GetUserId()
    {
        var claim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        return claim is not null && long.TryParse(claim, out var id) ? id : null;
    }

    private bool IsStaff()
        => User.FindFirst("user_type")?.Value is "admin" or "coordinator";
}
