using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MyApi.Data;
using MyApi.Models;
using MyApi.Models.DTOs;
using MyApi.Services;

namespace MyApi.Controllers;

/// <summary>
/// Knowledge Sections hub backing the 9 dedicated section screens
/// (Literature, History, Religion, Philosophy, Poetry, Science, Biographies, Children, Theatre &amp; Art).
/// </summary>
[ApiController]
[Route("api/sections")]
[Tags("Sections")]
[Produces("application/json")]
public class SectionsController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly IBookService _bookService;

    public SectionsController(AppDbContext db, IBookService bookService)
    {
        _db = db;
        _bookService = bookService;
    }

    /// <summary>
    /// Lists all 9 curated Knowledge Sections with hero metadata, live book/reader counts,
    /// and linked community join state.
    /// </summary>
    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<List<KnowledgeSectionSummaryDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> ListSections()
    {
        var userId = GetUserId();
        var cats = await _db.Categories.AsNoTracking()
            .Include(c => c.HeroImageAsset)
            .Where(c => c.IsVisible && c.IsOnboardingInterest)
            .OrderBy(c => c.OnboardingOrder ?? 99).ThenBy(c => c.Id)
            .ToListAsync();

        var catIds = cats.Select(c => c.Id).ToList();
        var bookCounts = await _db.BookCategories.AsNoTracking()
            .Where(bc => catIds.Contains(bc.CategoryId) && !bc.Book.IsDeleted && bc.Book.ApprovalStatus == "approved")
            .GroupBy(bc => bc.CategoryId)
            .Select(g => new { g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.Key, x => x.Count);

        var comms = await _db.Communities.AsNoTracking()
            .Where(c => c.IsActive && c.LinkedCategoryId.HasValue && catIds.Contains(c.LinkedCategoryId.Value))
            .OrderByDescending(c => c.MemberCount).ThenBy(c => c.Id)
            .ToListAsync();
        var commByCat = comms.GroupBy(c => c.LinkedCategoryId!.Value)
            .ToDictionary(g => g.Key, g => g.First());

        var joinedCommIds = new HashSet<long>();
        if (userId.HasValue && commByCat.Count > 0)
        {
            var cids = commByCat.Values.Select(c => c.Id).ToList();
            joinedCommIds = (await _db.CommunityMembers.AsNoTracking()
                .Where(m => m.UserId == userId.Value && cids.Contains(m.CommunityId) && m.Status == "active")
                .Select(m => m.CommunityId)
                .ToListAsync()).ToHashSet();
        }

        var result = cats.Select(c =>
        {
            commByCat.TryGetValue(c.Id, out var comm);
            return new KnowledgeSectionSummaryDto
            {
                CategoryId = c.Id,
                Slug = c.Slug,
                TitleAr = c.NameAr ?? c.Name,
                TitleEn = c.NameEn ?? c.Name,
                HeroSubtitleAr = c.HeroSubtitleAr ?? c.Description,
                HeroImageUrl = c.HeroImageAsset?.Url,
                AccentColor = c.AccentColor,
                RouteTarget = c.RouteTarget ?? "/sections/library",
                BookCount = bookCounts.GetValueOrDefault(c.Id),
                ReaderCount = comm?.MemberCount ?? 0,
                LinkedCommunityId = comm?.Id,
                IsJoinedCommunity = comm is not null && joinedCommIds.Contains(comm.Id)
            };
        }).ToList();

        return Ok(ApiResponse<List<KnowledgeSectionSummaryDto>>.Ok(result));
    }

    /// <summary>
    /// Full payload for a single Knowledge Section screen (hero, popular quotes, reader discussions, top books).
    /// </summary>
    [HttpGet("{slug}")]
    [ProducesResponseType(typeof(ApiResponse<KnowledgeSectionDetailResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetSection(string slug, [FromQuery] int booksLimit = 10, [FromQuery] int quotesLimit = 6)
    {
        var normalized = slug.Trim().ToLowerInvariant();
        var cat = await _db.Categories.AsNoTracking()
            .Include(c => c.HeroImageAsset)
            .FirstOrDefaultAsync(c => c.IsVisible && c.Slug == normalized);
        if (cat is null)
            return NotFound(ApiResponse.Fail("Section not found.", 404));

        var userId = GetUserId();
        var comm = await _db.Communities.AsNoTracking()
            .Where(c => c.IsActive && c.LinkedCategoryId == cat.Id)
            .OrderByDescending(c => c.MemberCount).ThenBy(c => c.Id)
            .FirstOrDefaultAsync();

        var isJoined = userId.HasValue && comm is not null && await _db.CommunityMembers.AsNoTracking()
            .AnyAsync(m => m.UserId == userId.Value && m.CommunityId == comm.Id && m.Status == "active");

        var bookPage = await _bookService.QueryBooksAsync(
            new BookQueryFilter(Page: 1, PageSize: Math.Clamp(booksLimit, 1, 20), CategoryId: cat.Id, SortBy: "popularity", Descending: true),
            userId);

        var catBookIds = await _db.BookCategories.AsNoTracking()
            .Where(bc => bc.CategoryId == cat.Id && !bc.Book.IsDeleted && bc.Book.ApprovalStatus == "approved")
            .Select(bc => bc.BookId)
            .ToListAsync();

        var quoteRows = await _db.Quotes.AsNoTracking()
            .Where(q => !q.IsDeleted && q.BookId.HasValue && catBookIds.Contains(q.BookId.Value))
            .OrderByDescending(q => q.LikeCount).ThenByDescending(q => q.CreatedAt)
            .Take(Math.Clamp(quotesLimit, 1, 20))
            .ToListAsync();

        // If the section has no section-specific quotes yet, fall back cleanly to latest general quotes
        if (quoteRows.Count == 0)
        {
            quoteRows = await _db.Quotes.AsNoTracking()
                .Where(q => !q.IsDeleted)
                .OrderByDescending(q => q.LikeCount).ThenByDescending(q => q.CreatedAt)
                .Take(Math.Clamp(quotesLimit, 1, 20))
                .ToListAsync();
        }

        var popularQuotes = await BuildQuoteDtosAsync(quoteRows, userId);

        var discussions = new List<CommunityPostDetailDto>();
        if (comm is not null)
        {
            var posts = await _db.CommunityPosts.AsNoTracking()
                .Where(p => p.CommunityId == comm.Id && !p.IsDeleted && p.IsApproved && p.ParentPostId == null)
                .OrderByDescending(p => p.LikeCount + p.CommentCount)
                .ThenByDescending(p => p.CreatedAt)
                .Take(5)
                .ToListAsync();

            if (posts.Count > 0)
            {
                var authors = await SocialLookupHelper.LoadAuthorCardsAsync(_db, posts.Select(p => p.UserId).Distinct().ToArray(), HttpContext.RequestAborted);
                var shareCounts = await SocialLookupHelper.LoadShareCountsAsync(_db, "post", posts.Select(p => p.Id).ToArray(), HttpContext.RequestAborted);
                var serverNow = DateTime.UtcNow;
                discussions = posts.Select(p =>
                {
                    authors.TryGetValue(p.UserId, out var a);
                    return new CommunityPostDetailDto
                    {
                        Id = p.Id, CommunityId = p.CommunityId, UserId = p.UserId,
                        Author = a ?? new PublicAuthorCardDto { UserId = p.UserId, Username = $"reader_{p.UserId}", DisplayName = $"Reader #{p.UserId}" },
                        BookId = p.BookId, Title = p.Title, Content = p.Content,
                        Visibility = p.Visibility, MoodTag = p.MoodTag,
                        MoodLabelAr = SocialLookupHelper.GetMoodLabelAr(p.MoodTag),
                        LikeCount = p.LikeCount, CommentCount = p.CommentCount,
                        ShareCount = shareCounts.GetValueOrDefault(p.Id),
                        IsTrending = SocialLookupHelper.ComputeIsPostTrending(p.IsTrending, p.LikeCount, p.CommentCount),
                        ModerationStatus = p.ModerationStatus, IsApproved = p.IsApproved,
                        CreatedAt = p.CreatedAt, UpdatedAt = p.UpdatedAt, ServerTimeUtc = serverNow
                    };
                }).ToList();
            }
        }

        var readerCount = comm?.MemberCount ?? 0;
        return Ok(ApiResponse<KnowledgeSectionDetailResponse>.Ok(new KnowledgeSectionDetailResponse
        {
            CategoryId = cat.Id,
            Slug = cat.Slug,
            TitleAr = cat.NameAr ?? cat.Name,
            TitleEn = cat.NameEn ?? cat.Name,
            HeroSubtitleAr = cat.HeroSubtitleAr ?? cat.Description,
            HeroImageUrl = cat.HeroImageAsset?.Url,
            AccentColor = cat.AccentColor,
            RouteTarget = cat.RouteTarget ?? "/sections/library",
            BookCount = catBookIds.Count,
            ReaderCount = readerCount,
            ReaderCountLabel = HomeLibraryHelper.FormatCompactCount(readerCount),
            LinkedCommunityId = comm?.Id,
            IsJoinedCommunity = isJoined,
            PopularQuotes = popularQuotes,
            ReaderDiscussions = discussions,
            TopBooks = bookPage.Items
        }));
    }

    private async Task<List<QuoteDetailDto>> BuildQuoteDtosAsync(IReadOnlyList<Quote> quotes, long? userId)
    {
        if (quotes.Count == 0) return [];
        var quoteIds = quotes.Select(q => q.Id).ToArray();
        var bookIds = quotes.Where(q => q.BookId.HasValue).Select(q => q.BookId!.Value).Distinct().ToList();
        var authorIds = quotes.Where(q => q.AuthorId.HasValue).Select(q => q.AuthorId!.Value).Distinct().ToList();

        var books = bookIds.Count == 0
            ? new Dictionary<long, string>()
            : await _db.Books.AsNoTracking().Where(b => bookIds.Contains(b.Id)).ToDictionaryAsync(b => b.Id, b => b.Title);
        var authors = authorIds.Count == 0
            ? new Dictionary<long, string>()
            : await _db.Authors.AsNoTracking().Where(a => authorIds.Contains(a.Id)).ToDictionaryAsync(a => a.Id, a => a.Name);
        var shareCounts = await SocialLookupHelper.LoadShareCountsAsync(_db, "quote", quoteIds, HttpContext.RequestAborted);
        var likedIds = userId.HasValue
            ? (await _db.QuoteLikes.AsNoTracking()
                .Where(ql => ql.UserId == userId.Value && quoteIds.Contains(ql.QuoteId))
                .Select(ql => ql.QuoteId).ToListAsync()).ToHashSet()
            : [];

        return quotes.Select(q => new QuoteDetailDto
        {
            Id = q.Id,
            UserId = q.UserId,
            BookId = q.BookId,
            BookTitle = q.BookId.HasValue ? books.GetValueOrDefault(q.BookId.Value) : null,
            AuthorId = q.AuthorId,
            AuthorName = q.AuthorId.HasValue ? authors.GetValueOrDefault(q.AuthorId.Value) : null,
            Text = q.Text,
            PageNumber = q.PageNumber,
            LikeCount = q.LikeCount,
            ShareCount = shareCounts.GetValueOrDefault(q.Id),
            IsLikedByMe = likedIds.Contains(q.Id),
            CreatedAt = q.CreatedAt
        }).ToList();
    }

    private long? GetUserId()
    {
        var claim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        return claim is not null && long.TryParse(claim, out var id) ? id : null;
    }
}
