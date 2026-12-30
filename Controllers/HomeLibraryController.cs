using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MyApi.Data;
using MyApi.Models;
using MyApi.Models.DTOs;
using MyApi.Services;

namespace MyApi.Controllers;

/// <summary>
/// Consolidated mobile Home (`الرئيسية`) hub and global omnisearch endpoints.
/// Public-safe when unauthenticated; enriches user-specific fields (`isRegistered`,
/// `governorateRank`, `unreadNotificationsCount`, `readingActivity`) when JWT is present.
/// </summary>
[ApiController]
[Route("api")]
[Tags("Home & Search")]
[Produces("application/json")]
public class HomeLibraryController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly IBookService _bookService;
    private readonly ICategoryService _categoryService;
    private readonly IAiInterviewProvider _ai;

    public HomeLibraryController(
        AppDbContext db,
        IBookService bookService,
        ICategoryService categoryService,
        IAiInterviewProvider ai)
    {
        _db = db;
        _bookService = bookService;
        _categoryService = categoryService;
        _ai = ai;
    }

    /// <summary>
    /// Global omnisearch across books (title/author/ISBN/category), groups (communities &amp; clubs),
    /// authors, and localized categories.
    /// </summary>
    [HttpGet("search")]
    [ProducesResponseType(typeof(ApiResponse<OmnisearchResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Omnisearch(
        [FromQuery] string? q = null,
        [FromQuery] string type = "all",
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20)
    {
        var normalizedType = type.Trim().ToLowerInvariant();
        if (normalizedType is not ("all" or "books" or "groups" or "authors" or "categories"))
            return BadRequest(ApiResponse.Fail("type must be 'all', 'books', 'groups', 'authors', or 'categories'."));
        if (q is { Length: > 100 })
            return BadRequest(ApiResponse.Fail("Query parameter 'q' cannot exceed 100 characters."));

        var term = q?.Trim() ?? string.Empty;
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 50);
        var userId = GetUserId();

        var response = new OmnisearchResponse
        {
            Query = term,
            Type = normalizedType,
            Page = page,
            PageSize = pageSize
        };

        var pattern = string.IsNullOrWhiteSpace(term) ? null : $"%{term}%";

        if (normalizedType is "all" or "books")
        {
            var booksPage = await _bookService.QueryBooksAsync(
                new BookQueryFilter(Page: page, PageSize: pageSize, Search: term, SortBy: "popularity", Descending: true),
                userId);
            response.Books = booksPage.Items;
            response.TotalBooks = booksPage.TotalCount;
        }

        if (normalizedType is "all" or "groups")
        {
            var commQuery = _db.Communities.AsNoTracking().Where(c => c.IsActive);
            var clubQuery = _db.BookClubs.AsNoTracking();
            if (pattern is not null)
            {
                commQuery = commQuery.Where(c => EF.Functions.ILike(c.Name, pattern) || (c.Description != null && EF.Functions.ILike(c.Description, pattern)));
                clubQuery = clubQuery.Where(c => EF.Functions.ILike(c.Name, pattern) || (c.Description != null && EF.Functions.ILike(c.Description, pattern)));
            }

            var commItems = await commQuery
                .Select(c => new OmnisearchGroupItemDto
                {
                    Id = c.Id, ItemType = "community", Name = c.Name,
                    Description = c.Description, MemberCount = c.MemberCount, IsFeatured = false
                }).ToListAsync();
            var clubItems = await clubQuery
                .Select(c => new OmnisearchGroupItemDto
                {
                    Id = c.Id, ItemType = "club", Name = c.Name,
                    Description = c.Description, MemberCount = c.MemberCount, IsFeatured = c.IsFeatured
                }).ToListAsync();

            var merged = clubItems.Concat(commItems)
                .OrderByDescending(g => g.IsFeatured)
                .ThenByDescending(g => g.MemberCount)
                .ThenBy(g => g.Name)
                .ToList();
            response.TotalGroups = merged.Count;
            response.Groups = merged.Skip((page - 1) * pageSize).Take(pageSize).ToList();
        }

        if (normalizedType is "all" or "authors")
        {
            var authorQuery = _db.Authors.AsNoTracking();
            if (pattern is not null)
                authorQuery = authorQuery.Where(a => EF.Functions.ILike(a.Name, pattern) || (a.Nationality != null && EF.Functions.ILike(a.Nationality, pattern)));

            response.TotalAuthors = await authorQuery.CountAsync();
            response.Authors = await authorQuery
                .OrderByDescending(a => a.Books.Count(b => !b.IsDeleted && b.ApprovalStatus == "approved"))
                .ThenBy(a => a.Name)
                .Skip((page - 1) * pageSize).Take(pageSize)
                .Select(a => new OmnisearchAuthorItemDto
                {
                    Id = a.Id,
                    Name = a.Name,
                    Nationality = a.Nationality,
                    BooksCount = a.Books.Count(b => !b.IsDeleted && b.ApprovalStatus == "approved")
                }).ToListAsync();
        }

        if (normalizedType is "all" or "categories")
        {
            var catQuery = _db.Categories.AsNoTracking().Where(c => c.IsVisible);
            if (pattern is not null)
            {
                catQuery = catQuery.Where(c =>
                    EF.Functions.ILike(c.Name, pattern) ||
                    EF.Functions.ILike(c.Slug, pattern) ||
                    (c.NameAr != null && EF.Functions.ILike(c.NameAr, pattern)) ||
                    (c.NameEn != null && EF.Functions.ILike(c.NameEn, pattern)));
            }

            response.TotalCategories = await catQuery.CountAsync();
            response.Categories = await catQuery
                .OrderByDescending(c => c.Priority).ThenBy(c => c.SortOrder)
                .Skip((page - 1) * pageSize).Take(pageSize)
                .Select(c => new OmnisearchCategoryItemDto
                {
                    Id = c.Id,
                    Slug = c.Slug,
                    NameEn = c.NameEn ?? c.Name,
                    NameAr = c.NameAr,
                    RouteTarget = c.RouteTarget,
                    BookCount = c.BookCategories.Count(bc => !bc.Book.IsDeleted && bc.Book.ApprovalStatus == "approved")
                }).ToListAsync();
        }

        return Ok(ApiResponse<OmnisearchResponse>.Ok(response));
    }

    /// <summary>
    /// Single-request aggregator for the mobile Home screen (`الرئيسية`).
    /// </summary>
    [HttpGet("home/summary")]
    [ProducesResponseType(typeof(ApiResponse<HomeSummaryResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetHomeSummary([FromQuery] int shelfLimit = 6)
    {
        var serverNow = DateTime.UtcNow;
        var userId = GetUserId();

        // 1. Active season + DB-driven Ranks 1..5 prizes + live UTC countdown
        ActiveSeasonResponse? activeSeason = null;
        var season = await _db.CompetitionSeasons.AsNoTracking()
            .Include(s => s.Stages.OrderBy(st => st.StageOrder))
            .Include(s => s.Quotas).ThenInclude(q => q.Category)
            .OrderByDescending(s => s.Status == "open")
            .ThenByDescending(s => s.StartDate)
            .FirstOrDefaultAsync();

        if (season is not null)
        {
            var isRegistered = userId.HasValue && await _db.CompetitionRegistrations.AsNoTracking()
                .AnyAsync(r => r.SeasonId == season.Id && r.UserId == userId.Value);
            var catCodes = season.Quotas.ToDictionary(q => q.CategoryId, q => q.Category.Code);
            var prizes = (await _db.CompetitionPrizes.AsNoTracking()
                .Where(p => p.SeasonId == season.Id)
                .OrderBy(p => p.CategoryId).ThenBy(p => p.RankPosition)
                .ToListAsync())
                .Select(p => new SeasonPrizeDto
                {
                    CategoryId = p.CategoryId,
                    CategoryCode = catCodes.GetValueOrDefault(p.CategoryId, string.Empty),
                    RankPosition = p.RankPosition,
                    TierLabel = p.TierLabel,
                    RequiredBooks = p.RequiredBooks,
                    PrizeEgp = p.PrizeEgp
                }).ToList();

            var endUtc = season.EndDate.ToDateTime(TimeOnly.MaxValue, DateTimeKind.Utc);
            activeSeason = new ActiveSeasonResponse
            {
                Id = season.Id,
                Code = season.Code,
                Name = season.Name,
                Description = season.Description,
                StartDate = season.StartDate,
                EndDate = season.EndDate,
                RegistrationClosesAt = season.RegistrationClosesAt,
                LoggingDeadlineAt = season.LoggingDeadlineAt,
                ServerTimeUtc = serverNow,
                DaysRemaining = HomeLibraryHelper.ComputeDaysRemaining(endUtc, serverNow),
                IsRegistered = isRegistered,
                Status = season.Status,
                Stages = season.Stages.OrderBy(s => s.StageOrder).ToList(),
                Quotas = season.Quotas.OrderBy(q => q.CategoryId).Select(q => new SeasonQuotaResponse
                {
                    CategoryId = q.CategoryId,
                    CategoryCode = q.Category.Code,
                    NameAr = q.Category.NameAr,
                    NameEn = q.Category.NameEn,
                    RequiredBooksCount = q.RequiredBooksCount,
                    MaxBooksCount = q.MaxBooksCount,
                    RequiredPagesCount = q.RequiredPagesCount,
                    MinSummaryWordCount = q.MinSummaryWordCount,
                    PrizeDiamondEgp = q.PrizeDiamondEgp,
                    PrizeGoldEgp = q.PrizeGoldEgp,
                    PrizeSilverEgp = q.PrizeSilverEgp
                }).ToList(),
                Prizes = prizes
            };
        }

        // 2. Caller's governorate rank card (falls back to Cairo or top governorate if anonymous)
        HomeGovernorateRankDto? govRank = null;
        var regions = await _db.Governorates.AsNoTracking().ToListAsync();
        if (regions.Count > 0)
        {
            var perfs = await _db.GovernoratePerformances.AsNoTracking().ToDictionaryAsync(p => p.GovernorateId);
            var statsRows = regions.Select(g =>
            {
                perfs.TryGetValue(g.Id, out var p);
                return new GovernorateStatsSummaryDto
                {
                    GovernorateId = g.Id,
                    Code = g.Code,
                    SvgRegionId = g.SvgRegionId,
                    Name = g.Name,
                    EconomicZone = g.EconomicZone,
                    RegisteredParticipants = p?.RegisteredParticipants ?? 0,
                    ActiveParticipants = p?.ActiveParticipants ?? 0,
                    BooksSubmittedTotal = p?.BooksSubmittedTotal ?? 0,
                    WinnersCount = p?.WinnersCount ?? 0,
                    TotalPrizesEgp = p?.TotalPrizesEgp ?? 0
                };
            }).ToList();

            var prevRanks = new Dictionary<long, int>();
            if (season is not null)
            {
                var snapDate = await _db.GovernorateRankSnapshots.AsNoTracking()
                    .Where(s => s.SeasonId == season.Id)
                    .Select(s => (DateOnly?)s.SnapshotDate)
                    .MaxAsync();
                if (snapDate.HasValue)
                {
                    prevRanks = await _db.GovernorateRankSnapshots.AsNoTracking()
                        .Where(s => s.SeasonId == season.Id && s.SnapshotDate == snapDate.Value)
                        .ToDictionaryAsync(s => s.GovernorateId, s => (int)s.RankPosition);
                }
            }
            HomeLibraryHelper.ApplyGovernorateRankings(statsRows, prevRanks);

            long? userGovId = null;
            if (userId.HasValue)
            {
                userGovId = await _db.Users.AsNoTracking()
                    .Where(u => u.Id == userId.Value)
                    .Select(u => u.PrimaryGovernorateId)
                    .FirstOrDefaultAsync();
            }

            var target = (userGovId.HasValue ? statsRows.FirstOrDefault(r => r.GovernorateId == userGovId.Value) : null)
                         ?? statsRows.OrderBy(r => r.RankPosition).First();

            govRank = new HomeGovernorateRankDto
            {
                GovernorateId = target.GovernorateId,
                Code = target.Code,
                Name = target.Name,
                RankPosition = target.RankPosition,
                TotalGovernorates = statsRows.Count,
                RegisteredParticipants = target.RegisteredParticipants,
                BooksSubmittedTotal = target.BooksSubmittedTotal,
                TrendDirection = target.TrendDirection,
                TrendDelta = target.TrendDelta,
                PointsToNextRank = target.PointsToNextRank,
                NextRankProgressPercent = target.NextRankProgressPercent
            };
        }

        // 3. Hall of Fame summary
        var winnersQuery = _db.CompetitionWinners.AsNoTracking();
        if (season is not null) winnersQuery = winnersQuery.Where(w => w.SeasonId == season.Id);
        var winnersCount = await winnersQuery.CountAsync();
        var topWinners = await winnersQuery
            .OrderBy(w => w.RankPosition).ThenByDescending(w => w.AwardedAt)
            .Take(5).ToListAsync();
        var hasUnseenWinners = winnersCount > 0 && topWinners.Any(w => w.AwardedAt >= serverNow.AddDays(-30));

        // 4. Categories, curated shelves, AI status
        var categories = await _categoryService.GetCategoriesAsync(visibleOnly: true, userId);
        var shelvesResp = await _bookService.GetCuratedShelvesAsync(Math.Clamp(shelfLimit, 1, 12), deduplicateAcrossShelves: true, userId);

        const int maxDailyAi = 10;
        var cairoToday = ReaderMetricsHelper.GetCairoToday(serverNow);
        var todayStartUtc = cairoToday.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
        var aiUsedToday = userId.HasValue
            ? await _db.AiInterviewSessions.AsNoTracking().CountAsync(s => s.UserId == userId.Value && s.StartedAt >= todayStartUtc)
            : 0;
        var aiStatus = new AiStatusDto
        {
            Available = true,
            Provider = _ai.ProviderName,
            ModelName = _ai.ModelName,
            VoiceSttAvailable = _ai.ProviderName != "local_rubric",
            MaxDailySessions = maxDailyAi,
            SessionsUsedToday = aiUsedToday,
            RemainingSessionsToday = Math.Max(0, maxDailyAi - aiUsedToday),
            RouteTarget = "/ai-trainer"
        };

        // 5. Authenticated chrome: unread notifications + 16-week heatmap + streak
        var unreadCount = 0;
        var streakDays = 0;
        Heatmap16WeeksDto? heatmap = null;
        if (userId.HasValue)
        {
            unreadCount = await _db.Notifications.AsNoTracking()
                .CountAsync(n => n.UserId == userId.Value && !n.IsRead);

            streakDays = await _db.UserStreaks.AsNoTracking()
                .Where(s => s.UserId == userId.Value)
                .Select(s => s.CurrentStreakDays)
                .FirstOrDefaultAsync();

            var start112 = cairoToday.AddDays(-111);
            var yearStart = new DateOnly(cairoToday.Year, 1, 1);
            var activities = await _db.UserDailyActivities.AsNoTracking()
                .Where(a => a.UserId == userId.Value && a.ActivityDate >= (yearStart < start112 ? yearStart : start112))
                .ToListAsync();
            var hoursThisYear = activities
                .Where(a => a.ActivityDate >= yearStart)
                .Sum(a => a.MinutesRead) / 60.0;
            heatmap = ReaderMetricsHelper.Build16WeekHeatmap(activities, cairoToday, hoursThisYear);
        }

        return Ok(ApiResponse<HomeSummaryResponse>.Ok(new HomeSummaryResponse
        {
            ServerTimeUtc = serverNow,
            ActiveSeason = activeSeason,
            GovernorateRank = govRank,
            HallOfFame = new HomeHallOfFameSummaryDto
            {
                SeasonId = season?.Id,
                SeasonCode = season?.Code,
                SeasonName = season?.Name,
                WinnersCount = winnersCount,
                HasUnseenWinners = hasUnseenWinners,
                TopWinners = topWinners
            },
            Categories = categories,
            CuratedShelves = shelvesResp.Shelves.Take(4).ToList(),
            AiStatus = aiStatus,
            UnreadNotificationsCount = unreadCount,
            HasUnreadNotifications = unreadCount > 0,
            StreakDays = streakDays,
            ReadingActivity = heatmap
        }));
    }

    private long? GetUserId()
    {
        var claim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        return claim is not null && long.TryParse(claim, out var id) ? id : null;
    }
}
