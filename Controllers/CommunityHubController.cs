using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MyApi.Data;
using MyApi.Models;
using MyApi.Models.DTOs;
using MyApi.Services;
using Npgsql;
using NpgsqlTypes;

namespace MyApi.Controllers;

/// <summary>
/// Community Hub (`المجتمع`), Weekly Reading Champions (`أبطال القراءة هذا الأسبوع`),
/// Active Groups Grid (`مجموعات نشطة للانضمام`), and Rich Group Chat / Stream (`الشعر و الأدب الشعري`).
/// </summary>
[ApiController]
[Route("api")]
[Tags("Community")]
[Produces("application/json")]
public class CommunityHubController : ControllerBase
{
    private readonly AppDbContext _db;

    public CommunityHubController(AppDbContext db) => _db = db;

    /// <summary>
    /// Single-request payload for the Community Hub (`المجتمع` -> `المجموعات`):
    /// weekly champions, featured club, and active category-linked groups grid.
    /// </summary>
    [HttpGet("community/hub")]
    [ProducesResponseType(typeof(ApiResponse<CommunityHubResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetHub()
    {
        var userId = GetUserId();
        var champions = await LoadChampionsAsync("week", 10);

        FeaturedBookClubDto? featuredClub = null;
        var now = DateTime.UtcNow;
        var club = await _db.BookClubs.AsNoTracking()
            .Where(c => c.IsFeatured
                && (c.FeaturedFrom == null || c.FeaturedFrom <= now)
                && (c.FeaturedUntil == null || c.FeaturedUntil >= now))
            .OrderByDescending(c => c.MemberCount).ThenByDescending(c => c.CreatedAt)
            .FirstOrDefaultAsync();
        if (club is not null)
        {
            var cCover = club.CoverAssetId.HasValue
                ? await _db.Assets.AsNoTracking().Where(a => a.Id == club.CoverAssetId.Value).Select(a => a.Url).FirstOrDefaultAsync()
                : null;
            var cBookTitle = club.CurrentBookId.HasValue
                ? await _db.Books.AsNoTracking().Where(b => b.Id == club.CurrentBookId.Value).Select(b => b.Title).FirstOrDefaultAsync()
                : null;
            var cJoined = userId.HasValue && await _db.UserClubMemberships.AsNoTracking()
                .AnyAsync(m => m.UserId == userId.Value && m.ClubId == club.Id && m.IsActive);
            var cBookmarked = userId.HasValue && await _db.UserBookmarkedClubs.AsNoTracking()
                .AnyAsync(b => b.UserId == userId.Value && b.ClubId == club.Id);
            featuredClub = new FeaturedBookClubDto
            {
                Id = club.Id, CommunityId = club.CommunityId, Name = club.Name,
                Description = club.Description, CoverUrl = cCover, MeetingFrequency = club.MeetingFrequency,
                CurrentBookId = club.CurrentBookId, CurrentBookTitle = cBookTitle,
                MemberCount = club.MemberCount, IsJoined = cJoined, IsBookmarked = cBookmarked,
                IsFeatured = club.IsFeatured, FeaturedUntil = club.FeaturedUntil
            };
        }

        var comms = await _db.Communities.AsNoTracking()
            .Where(c => c.IsActive)
            .OrderByDescending(c => c.MemberCount).ThenBy(c => c.Id)
            .Take(20)
            .ToListAsync();

        var catIds = comms.Where(c => c.LinkedCategoryId.HasValue).Select(c => c.LinkedCategoryId!.Value).Distinct().ToList();
        var catSlugs = catIds.Count == 0
            ? new Dictionary<long, string>()
            : await _db.Categories.AsNoTracking().Where(c => catIds.Contains(c.Id)).ToDictionaryAsync(c => c.Id, c => c.Slug);
        var pinnedIds = comms.Where(c => c.PinnedBookId.HasValue).Select(c => c.PinnedBookId!.Value).Distinct().ToList();
        var pinnedTitles = pinnedIds.Count == 0
            ? new Dictionary<long, string>()
            : await _db.Books.AsNoTracking().Where(b => pinnedIds.Contains(b.Id)).ToDictionaryAsync(b => b.Id, b => b.Title);
        var coverIds = comms.Where(c => c.CoverAssetId.HasValue).Select(c => c.CoverAssetId!.Value).Distinct().ToList();
        var covers = coverIds.Count == 0
            ? new Dictionary<long, string>()
            : await _db.Assets.AsNoTracking().Where(a => coverIds.Contains(a.Id)).ToDictionaryAsync(a => a.Id, a => a.Url);

        var joinedIds = new HashSet<long>();
        if (userId.HasValue && comms.Count > 0)
        {
            var cids = comms.Select(c => c.Id).ToList();
            joinedIds = (await _db.CommunityMembers.AsNoTracking()
                .Where(m => m.UserId == userId.Value && cids.Contains(m.CommunityId) && m.Status == "active")
                .Select(m => m.CommunityId).ToListAsync()).ToHashSet();
        }

        var since24h = now.AddHours(-24);
        var activePostCommIds = (await _db.CommunityPosts.AsNoTracking()
            .Where(p => !p.IsDeleted && p.CreatedAt >= since24h)
            .Select(p => p.CommunityId).Distinct().ToListAsync()).ToHashSet();
        var activeMsgCommIds = (await _db.CommunityMessages.AsNoTracking()
            .Where(m => !m.IsDeleted && m.CreatedAt >= since24h)
            .Select(m => m.CommunityId).Distinct().ToListAsync()).ToHashSet();

        var groups = new List<ActiveGroupCardDto>();
        foreach (var c in comms)
        {
            var avatars = await LoadCommunityAvatarsAsync(c.Id, 4);
            groups.Add(new ActiveGroupCardDto
            {
                Id = c.Id,
                LinkedCategoryId = c.LinkedCategoryId,
                LinkedCategorySlug = c.LinkedCategoryId.HasValue ? catSlugs.GetValueOrDefault(c.LinkedCategoryId.Value) : null,
                Name = c.Name,
                Description = c.Description,
                CurrentTopic = c.CurrentTopic,
                CoverUrl = c.CoverAssetId.HasValue ? covers.GetValueOrDefault(c.CoverAssetId.Value) : null,
                AccentColor = c.AccentColor,
                MemberCount = c.MemberCount,
                SampleAvatarUrls = avatars,
                OverflowCount = Math.Max(0, c.MemberCount - avatars.Count),
                IsActiveNow = activePostCommIds.Contains(c.Id) || activeMsgCommIds.Contains(c.Id) || c.MemberCount > 0,
                IsJoined = joinedIds.Contains(c.Id),
                PinnedBookId = c.PinnedBookId,
                PinnedBookTitle = c.PinnedBookId.HasValue ? pinnedTitles.GetValueOrDefault(c.PinnedBookId.Value) : null
            });
        }

        return Ok(ApiResponse<CommunityHubResponse>.Ok(new CommunityHubResponse
        {
            WeeklyChampions = champions,
            FeaturedClub = featuredClub,
            ActiveGroups = groups
        }));
    }

    /// <summary>
    /// Weekly or monthly top reading champions (`أبطال القراءة هذا الأسبوع`).
    /// Strictly zero-PII and respects `show_in_leaderboards`.
    /// </summary>
    [HttpGet("community/champions")]
    [ProducesResponseType(typeof(ApiResponse<List<ReadingChampionDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> GetChampions([FromQuery] string period = "week", [FromQuery] int limit = 10)
    {
        var p = period.Trim().ToLowerInvariant();
        if (p is not ("week" or "month"))
            return BadRequest(ApiResponse.Fail("period must be 'week' or 'month'."));

        return Ok(ApiResponse<List<ReadingChampionDto>>.Ok(await LoadChampionsAsync(p, limit)));
    }

    /// <summary>
    /// Rich group chat stream with pinned Book of the Month banner (`كتاب الشهر 📌`)
    /// and embedded books, quotes, live polls, progress cards, milestones, and reactions.
    /// </summary>
    [HttpGet("communities/{id:long}/chat")]
    [ProducesResponseType(typeof(ApiResponse<CommunityChatStreamResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetChatStream(long id, [FromQuery] int page = 1, [FromQuery] int pageSize = 30)
    {
        var comm = await _db.Communities.AsNoTracking().FirstOrDefaultAsync(c => c.Id == id && c.IsActive);
        if (comm is null)
            return NotFound(ApiResponse.Fail("Community not found.", 404));

        var userId = GetUserId();
        var isJoined = userId.HasValue && await _db.CommunityMembers.AsNoTracking()
            .AnyAsync(m => m.UserId == userId.Value && m.CommunityId == id && m.Status == "active");

        var bookCount = comm.LinkedCategoryId.HasValue
            ? await _db.BookCategories.AsNoTracking()
                .CountAsync(bc => bc.CategoryId == comm.LinkedCategoryId.Value && !bc.Book.IsDeleted && bc.Book.ApprovalStatus == "approved")
            : 0;

        PinnedBookBannerDto? pinned = null;
        if (comm.PinnedBookId.HasValue)
        {
            var pb = await _db.Books.AsNoTracking().Include(b => b.Author).Include(b => b.CoverAsset)
                .FirstOrDefaultAsync(b => b.Id == comm.PinnedBookId.Value && !b.IsDeleted);
            if (pb is not null)
            {
                var (totalMem, finishedCnt, pct) = await LoadPinnedCompletionAsync(comm.Id, pb.Id);
                pinned = new PinnedBookBannerDto
                {
                    BookId = pb.Id,
                    Title = pb.Title,
                    Author = pb.Author?.Name ?? string.Empty,
                    CoverImageUrl = pb.CoverAsset?.Url,
                    TotalMembers = totalMem,
                    FinishedCount = finishedCnt,
                    PercentCompleted = pct
                };
            }
        }

        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 50);
        var msgs = await _db.CommunityMessages.AsNoTracking()
            .Where(m => m.CommunityId == id && !m.IsDeleted)
            .OrderByDescending(m => m.CreatedAt).ThenByDescending(m => m.Id)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .ToListAsync();
        msgs.Reverse(); // chronological order for chat UI

        var dtos = await EnrichMessagesAsync(msgs, userId);
        return Ok(ApiResponse<CommunityChatStreamResponse>.Ok(new CommunityChatStreamResponse
        {
            CommunityId = comm.Id,
            Name = comm.Name,
            BookCount = bookCount,
            MemberCount = comm.MemberCount,
            IsJoined = isJoined,
            PinnedBook = pinned,
            Messages = dtos
        }));
    }

    [Authorize]
    [HttpPost("communities/{id:long}/messages")]
    [ProducesResponseType(typeof(ApiResponse<CommunityMessageDto>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> SendMessage(long id, [FromBody] CreateCommunityMessageRequest request)
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized(ApiResponse.Fail("Invalid token.", 401));

        var comm = await _db.Communities.AsNoTracking().FirstOrDefaultAsync(c => c.Id == id && c.IsActive);
        if (comm is null) return NotFound(ApiResponse.Fail("Community not found.", 404));

        var isStaff = IsStaff();
        if (comm.JoinRequirement is "moderated" or "invite_only" && !isStaff && comm.OwnerId != userId.Value)
        {
            var member = await _db.CommunityMembers.AsNoTracking()
                .AnyAsync(m => m.CommunityId == id && m.UserId == userId.Value && m.Status == "active");
            if (!member)
                return StatusCode(StatusCodes.Status403Forbidden, ApiResponse.Fail("Active membership required to send messages in this community.", 403));
        }

        if (request.BookId.HasValue && !await _db.Books.AnyAsync(b => b.Id == request.BookId.Value && !b.IsDeleted))
            return NotFound(ApiResponse.Fail("Attached book not found.", 404));
        if (request.QuoteId.HasValue && !await _db.Quotes.AnyAsync(q => q.Id == request.QuoteId.Value && !q.IsDeleted))
            return NotFound(ApiResponse.Fail("Attached quote not found.", 404));
        if (request.PollId.HasValue && !await _db.Polls.AnyAsync(p => p.Id == request.PollId.Value && p.CommunityId == id))
            return NotFound(ApiResponse.Fail("Poll not found in this community.", 404));
        if (request.ChallengeId.HasValue && !await _db.ReadingChallenges.AnyAsync(c => c.Id == request.ChallengeId.Value))
            return NotFound(ApiResponse.Fail("Challenge not found.", 404));
        if (request.AttachmentAssetId.HasValue)
        {
            var asset = await _db.Assets.AsNoTracking().FirstOrDefaultAsync(a => a.Id == request.AttachmentAssetId.Value);
            if (asset is null) return NotFound(ApiResponse.Fail("Attachment asset not found.", 404));
            if (asset.OwnerUserId.HasValue && asset.OwnerUserId != userId.Value && !isStaff)
                return StatusCode(StatusCodes.Status403Forbidden, ApiResponse.Fail("You can only attach assets you own.", 403));
        }

        var msg = new CommunityMessage
        {
            CommunityId = id,
            SenderUserId = userId.Value,
            MessageType = request.MessageType.Trim().ToLowerInvariant(),
            Content = string.IsNullOrWhiteSpace(request.Content) ? null : request.Content.Trim(),
            BookId = request.BookId,
            QuoteId = request.QuoteId,
            PollId = request.PollId,
            ChallengeId = request.ChallengeId,
            AttachmentAssetId = request.AttachmentAssetId,
            ProgressPercent = request.ProgressPercent,
            PagesRead = request.PagesRead,
            CreatedAt = DateTime.UtcNow
        };
        _db.CommunityMessages.Add(msg);
        await _db.SaveChangesAsync();

        var enriched = await EnrichMessagesAsync([msg], userId);
        return StatusCode(201, ApiResponse<CommunityMessageDto>.Created(enriched[0], "Message sent."));
    }

    [Authorize]
    [HttpDelete("communities/messages/{messageId:long}")]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteMessage(long messageId)
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized(ApiResponse.Fail("Invalid token.", 401));

        var msg = await _db.CommunityMessages.FirstOrDefaultAsync(m => m.Id == messageId && !m.IsDeleted);
        if (msg is null) return NotFound(ApiResponse.Fail("Message not found.", 404));
        if (msg.SenderUserId != userId.Value && !IsStaff())
            return StatusCode(StatusCodes.Status403Forbidden, ApiResponse.Fail("You can only delete your own messages.", 403));

        msg.IsDeleted = true;
        await _db.SaveChangesAsync();
        return Ok(ApiResponse.Ok("Message deleted."));
    }

    [Authorize]
    [HttpPost("communities/messages/{messageId:long}/reactions")]
    [ProducesResponseType(typeof(ApiResponse<List<MessageReactionCountDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ToggleMessageReaction(long messageId, [FromBody] ReactCommunityMessageRequest request)
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized(ApiResponse.Fail("Invalid token.", 401));
        if (!await _db.CommunityMessages.AsNoTracking().AnyAsync(m => m.Id == messageId && !m.IsDeleted))
            return NotFound(ApiResponse.Fail("Message not found.", 404));

        var rxType = request.ReactionType.Trim().ToLowerInvariant();
        var existing = await _db.CommunityMessageReactions.FindAsync(messageId, userId.Value, rxType);
        if (existing is not null)
            _db.CommunityMessageReactions.Remove(existing);
        else
            _db.CommunityMessageReactions.Add(new CommunityMessageReaction
            {
                MessageId = messageId, UserId = userId.Value, ReactionType = rxType, CreatedAt = DateTime.UtcNow
            });
        await _db.SaveChangesAsync();

        var allRx = await _db.CommunityMessageReactions.AsNoTracking()
            .Where(r => r.MessageId == messageId).ToListAsync();
        var counts = allRx.GroupBy(r => r.ReactionType)
            .Select(g => new MessageReactionCountDto
            {
                ReactionType = g.Key,
                Count = g.Count(),
                ReactedByMe = g.Any(x => x.UserId == userId.Value)
            }).OrderByDescending(x => x.Count).ToList();
        return Ok(ApiResponse<List<MessageReactionCountDto>>.Ok(counts, "Reaction updated."));
    }

    [Authorize]
    [HttpPut("communities/{id:long}/pinned-book")]
    [ProducesResponseType(typeof(ApiResponse<PinnedBookBannerDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> PinBook(long id, [FromBody] PinCommunityBookRequest request)
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized(ApiResponse.Fail("Invalid token.", 401));

        var comm = await _db.Communities.FirstOrDefaultAsync(c => c.Id == id && c.IsActive);
        if (comm is null) return NotFound(ApiResponse.Fail("Community not found.", 404));
        if (comm.OwnerId != userId.Value && !IsStaff())
            return StatusCode(StatusCodes.Status403Forbidden, ApiResponse.Fail("Only the community owner or staff can pin the book of the month.", 403));

        if (request.BookId.HasValue && !await _db.Books.AnyAsync(b => b.Id == request.BookId.Value && !b.IsDeleted))
            return NotFound(ApiResponse.Fail("Book not found.", 404));

        comm.PinnedBookId = request.BookId;
        comm.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();

        if (!request.BookId.HasValue)
            return Ok(ApiResponse.Ok("Pinned book cleared."));

        var pb = await _db.Books.AsNoTracking().Include(b => b.Author).Include(b => b.CoverAsset)
            .FirstAsync(b => b.Id == request.BookId.Value);
        var (totalMem, finishedCnt, pct) = await LoadPinnedCompletionAsync(comm.Id, pb.Id);
        return Ok(ApiResponse<PinnedBookBannerDto>.Ok(new PinnedBookBannerDto
        {
            BookId = pb.Id, Title = pb.Title, Author = pb.Author?.Name ?? string.Empty,
            CoverImageUrl = pb.CoverAsset?.Url, TotalMembers = totalMem,
            FinishedCount = finishedCnt, PercentCompleted = pct
        }, "Book of the month pinned."));
    }

    // ── Helpers ──

    private async Task<List<CommunityMessageDto>> EnrichMessagesAsync(IReadOnlyList<CommunityMessage> msgs, long? viewerId)
    {
        if (msgs.Count == 0) return [];
        var msgIds = msgs.Select(m => m.Id).ToList();
        var senderIds = msgs.Select(m => m.SenderUserId).Distinct().ToArray();
        var bookIds = msgs.Where(m => m.BookId.HasValue).Select(m => m.BookId!.Value).Distinct().ToList();
        var quoteIds = msgs.Where(m => m.QuoteId.HasValue).Select(m => m.QuoteId!.Value).Distinct().ToList();
        var pollIds = msgs.Where(m => m.PollId.HasValue).Select(m => m.PollId!.Value).Distinct().ToList();
        var assetIds = msgs.Where(m => m.AttachmentAssetId.HasValue).Select(m => m.AttachmentAssetId!.Value).Distinct().ToList();

        var senders = await SocialLookupHelper.LoadAuthorCardsAsync(_db, senderIds, HttpContext.RequestAborted);
        var books = bookIds.Count == 0
            ? new Dictionary<long, PostAttachedBookDto>()
            : await _db.Books.AsNoTracking().Include(b => b.Author).Include(b => b.CoverAsset)
                .Where(b => bookIds.Contains(b.Id))
                .ToDictionaryAsync(b => b.Id, b => new PostAttachedBookDto
                {
                    Id = b.Id, Title = b.Title, Author = b.Author?.Name ?? string.Empty,
                    CoverImageUrl = b.CoverAsset?.Url, HasCover = !string.IsNullOrWhiteSpace(b.CoverAsset?.Url),
                    CoverFallbackColorKey = ReaderMetricsHelper.PickCoverFallbackColorKey(b.Id)
                });
        var quotes = quoteIds.Count == 0
            ? new Dictionary<long, QuoteDetailDto>()
            : await _db.Quotes.AsNoTracking().Where(q => quoteIds.Contains(q.Id))
                .ToDictionaryAsync(q => q.Id, q => new QuoteDetailDto
                {
                    Id = q.Id, UserId = q.UserId, BookId = q.BookId, AuthorId = q.AuthorId,
                    Text = q.Text, PageNumber = q.PageNumber, LikeCount = q.LikeCount, CreatedAt = q.CreatedAt
                });
        var assets = assetIds.Count == 0
            ? new Dictionary<long, string>()
            : await _db.Assets.AsNoTracking().Where(a => assetIds.Contains(a.Id)).ToDictionaryAsync(a => a.Id, a => a.Url);

        var polls = new Dictionary<long, EmbeddedPollDto>();
        if (pollIds.Count > 0)
        {
            var pollRows = await _db.Polls.AsNoTracking().Where(p => pollIds.Contains(p.Id)).ToListAsync();
            var opts = await _db.PollOptions.AsNoTracking().Where(o => pollIds.Contains(o.PollId)).OrderBy(o => o.Id).ToListAsync();
            foreach (var p in pollRows)
            {
                var pOpts = opts.Where(o => o.PollId == p.Id).ToList();
                var totalVotes = pOpts.Sum(o => o.VoteCount);
                polls[p.Id] = new EmbeddedPollDto
                {
                    PollId = p.Id, Question = p.Question, AllowMultipleChoices = p.AllowMultipleChoices,
                    TotalVotes = totalVotes, ClosesAt = p.ClosesAt,
                    Options = pOpts.Select(o => new PollOptionWithPctDto
                    {
                        Id = o.Id, BookId = o.BookId, OptionText = o.OptionText, VoteCount = o.VoteCount,
                        Percentage = totalVotes == 0 ? 0.0 : Math.Round((double)o.VoteCount / totalVotes * 100.0, 1)
                    }).ToList()
                };
            }
        }

        var rxRows = await _db.CommunityMessageReactions.AsNoTracking()
            .Where(r => msgIds.Contains(r.MessageId)).ToListAsync();
        var rxByMsg = rxRows.GroupBy(r => r.MessageId).ToDictionary(
            g => g.Key,
            g => g.GroupBy(x => x.ReactionType)
                .Select(rg => new MessageReactionCountDto
                {
                    ReactionType = rg.Key,
                    Count = rg.Count(),
                    ReactedByMe = viewerId.HasValue && rg.Any(x => x.UserId == viewerId.Value)
                }).OrderByDescending(x => x.Count).ToList());

        var isStaff = IsStaff();
        return msgs.Select(m =>
        {
            senders.TryGetValue(m.SenderUserId, out var senderCard);
            return new CommunityMessageDto
            {
                Id = m.Id, CommunityId = m.CommunityId, SenderUserId = m.SenderUserId,
                Sender = senderCard ?? new PublicAuthorCardDto { UserId = m.SenderUserId, Username = $"reader_{m.SenderUserId}", DisplayName = $"Reader #{m.SenderUserId}" },
                MessageType = m.MessageType, Content = m.Content,
                Book = m.BookId.HasValue ? books.GetValueOrDefault(m.BookId.Value) : null,
                Quote = m.QuoteId.HasValue ? quotes.GetValueOrDefault(m.QuoteId.Value) : null,
                Poll = m.PollId.HasValue ? polls.GetValueOrDefault(m.PollId.Value) : null,
                ChallengeId = m.ChallengeId,
                AttachmentUrl = m.AttachmentAssetId.HasValue ? assets.GetValueOrDefault(m.AttachmentAssetId.Value) : null,
                ProgressPercent = m.ProgressPercent, PagesRead = m.PagesRead,
                Reactions = rxByMsg.GetValueOrDefault(m.Id, []),
                IsMine = viewerId.HasValue && m.SenderUserId == viewerId.Value,
                CanDelete = viewerId.HasValue && (m.SenderUserId == viewerId.Value || isStaff),
                CreatedAt = m.CreatedAt
            };
        }).ToList();
    }

    private async Task<List<ReadingChampionDto>> LoadChampionsAsync(string period, int limit)
    {
        var daysBack = period == "month" ? 29 : 6;
        var since = ReaderMetricsHelper.GetCairoToday().AddDays(-daysBack);
        var list = new List<ReadingChampionDto>();
        await _db.Database.OpenConnectionAsync(HttpContext.RequestAborted);
        try
        {
            var conn = _db.Database.GetDbConnection();
            await using var cmd = conn.CreateCommand();
            cmd.CommandText = "SELECT user_id, username, full_name, avatar_url, books_finished_count, pages_read, minutes_read FROM nrp_get_weekly_champions(@since, @lim);";
            cmd.Parameters.Add(new NpgsqlParameter("@since", NpgsqlDbType.Date) { Value = since });
            cmd.Parameters.Add(new NpgsqlParameter("@lim", NpgsqlDbType.Integer) { Value = Math.Clamp(limit, 1, 50) });
            await using var r = await cmd.ExecuteReaderAsync(HttpContext.RequestAborted);
            var rank = 1;
            while (await r.ReadAsync(HttpContext.RequestAborted))
            {
                var username = r.GetString(1);
                var fullName = r.IsDBNull(2) ? null : r.GetString(2);
                list.Add(new ReadingChampionDto
                {
                    Rank = rank++,
                    UserId = r.GetInt64(0),
                    Username = username,
                    DisplayName = !string.IsNullOrWhiteSpace(fullName) ? fullName : username,
                    AvatarUrl = r.IsDBNull(3) ? null : r.GetString(3),
                    BooksFinishedCount = r.GetInt64(4),
                    PagesRead = r.GetInt64(5),
                    MinutesRead = r.GetInt64(6)
                });
            }
        }
        finally
        {
            await _db.Database.CloseConnectionAsync();
        }
        return list;
    }

    private async Task<List<string>> LoadCommunityAvatarsAsync(long communityId, int limit)
    {
        var urls = new List<string>();
        await _db.Database.OpenConnectionAsync(HttpContext.RequestAborted);
        try
        {
            var conn = _db.Database.GetDbConnection();
            await using var cmd = conn.CreateCommand();
            cmd.CommandText = "SELECT avatar_url FROM nrp_get_community_sample_avatars(@cid, @lim);";
            var p1 = cmd.CreateParameter(); p1.ParameterName = "@cid"; p1.Value = communityId; cmd.Parameters.Add(p1);
            var p2 = cmd.CreateParameter(); p2.ParameterName = "@lim"; p2.Value = limit; cmd.Parameters.Add(p2);
            await using var r = await cmd.ExecuteReaderAsync(HttpContext.RequestAborted);
            while (await r.ReadAsync(HttpContext.RequestAborted))
                if (!r.IsDBNull(0)) urls.Add(r.GetString(0));
        }
        finally
        {
            await _db.Database.CloseConnectionAsync();
        }
        return urls;
    }

    private async Task<(long Total, long Finished, double Percent)> LoadPinnedCompletionAsync(long communityId, long bookId)
    {
        await _db.Database.OpenConnectionAsync(HttpContext.RequestAborted);
        try
        {
            var conn = _db.Database.GetDbConnection();
            await using var cmd = conn.CreateCommand();
            cmd.CommandText = "SELECT total_members, finished_count, percent_completed FROM nrp_get_pinned_book_completion(@cid, @bid);";
            var p1 = cmd.CreateParameter(); p1.ParameterName = "@cid"; p1.Value = communityId; cmd.Parameters.Add(p1);
            var p2 = cmd.CreateParameter(); p2.ParameterName = "@bid"; p2.Value = bookId; cmd.Parameters.Add(p2);
            await using var r = await cmd.ExecuteReaderAsync(HttpContext.RequestAborted);
            if (!await r.ReadAsync(HttpContext.RequestAborted)) return (0, 0, 0.0);
            return (r.GetInt64(0), r.GetInt64(1), r.GetDouble(2));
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
        => User.FindFirst("user_type")?.Value is "admin" or "coordinator";
}
