using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.OutputCaching;
using Microsoft.EntityFrameworkCore;
using MyApi.Data;
using MyApi.Models;
using MyApi.Models.DTOs;
using MyApi.Services;

namespace MyApi.Controllers;

[ApiController]
[Route("api")]
[Tags("Reference")]
[Produces("application/json")]
public class ReferenceController : ControllerBase
{
    private readonly AppDbContext _db;

    public ReferenceController(AppDbContext db) => _db = db;

    [HttpGet("governorates")]
    [OutputCache(PolicyName = "PublicReference60s")]
    [ProducesResponseType(typeof(ApiResponse<List<Governorate>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetGovernorates()
    {
        var items = await _db.Governorates.AsNoTracking()
            .OrderBy(g => g.Name)
            .ToListAsync();
        return Ok(ApiResponse<List<Governorate>>.Ok(items));
    }

    [HttpGet("governorates/stats")]
    [OutputCache(PolicyName = "PublicReference60s", VaryByQueryKeys = ["economicZone", "search", "sortBy", "descending"])]
    [ProducesResponseType(typeof(ApiResponse<List<GovernorateStatsSummaryDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAllGovernorateStats(
        [FromQuery] string? economicZone = null,
        [FromQuery] string? search = null,
        [FromQuery] string? sortBy = null,
        [FromQuery] bool descending = true)
    {
        var rows = await BuildRankedGovernorateStatsAsync();

        if (!string.IsNullOrWhiteSpace(economicZone))
            rows = rows.Where(r => string.Equals(r.EconomicZone, economicZone.Trim(), StringComparison.OrdinalIgnoreCase)).ToList();
        if (!string.IsNullOrWhiteSpace(search))
            rows = rows.Where(r => r.Name.Contains(search.Trim(), StringComparison.OrdinalIgnoreCase)
                                || r.Code.Contains(search.Trim(), StringComparison.OrdinalIgnoreCase)).ToList();

        rows = (sortBy?.Trim().ToLowerInvariant()) switch
        {
            "name" => descending ? rows.OrderByDescending(r => r.Name).ToList() : rows.OrderBy(r => r.Name).ToList(),
            "rank" => descending ? rows.OrderByDescending(r => r.RankPosition).ToList() : rows.OrderBy(r => r.RankPosition).ToList(),
            "books" => descending ? rows.OrderByDescending(r => r.BooksSubmittedTotal).ThenBy(r => r.RankPosition).ToList() : rows.OrderBy(r => r.BooksSubmittedTotal).ThenBy(r => r.RankPosition).ToList(),
            "winners" => descending ? rows.OrderByDescending(r => r.WinnersCount).ThenBy(r => r.RankPosition).ToList() : rows.OrderBy(r => r.WinnersCount).ThenBy(r => r.RankPosition).ToList(),
            _ => descending
                ? rows.OrderByDescending(r => r.RegisteredParticipants).ThenBy(r => r.RankPosition).ToList()
                : rows.OrderBy(r => r.RegisteredParticipants).ThenBy(r => r.RankPosition).ToList()
        };

        return Ok(ApiResponse<List<GovernorateStatsSummaryDto>>.Ok(rows));
    }

    [HttpGet("governorates/{id:long}/stats")]
    [OutputCache(PolicyName = "PublicReference60s", VaryByRouteValueNames = ["id"])]
    [ProducesResponseType(typeof(ApiResponse<GovernorateStatsSummaryDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetGovernorateStats(long id)
    {
        var rows = await BuildRankedGovernorateStatsAsync();
        var item = rows.FirstOrDefault(r => r.GovernorateId == id);
        if (item is null)
            return NotFound(ApiResponse.Fail("Governorate not found.", 404));
        return Ok(ApiResponse<GovernorateStatsSummaryDto>.Ok(item));
    }

    /// <summary>
    /// Full Governorates Competition Hub (`المحافظات`): caller's governorate hero card
    /// (rank badge, KPIs, completion %, gap to #1, personal contribution %), map legend,
    /// Top 5 rankings, and all 27 SVG heatmap regions backed by real-time aggregates.
    /// </summary>
    [HttpGet("governorates/hub")]
    [ProducesResponseType(typeof(ApiResponse<GovernoratesHubResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetGovernoratesHub([FromQuery] int topCount = 5)
    {
        var regions = await _db.Governorates.AsNoTracking().ToListAsync();
        if (regions.Count == 0)
            return NotFound(ApiResponse.Fail("No governorates configured.", 404));

        var liveMap = new Dictionary<long, (long Reg, long Active, long Books)>();
        await _db.Database.OpenConnectionAsync(HttpContext.RequestAborted);
        try
        {
            var conn = _db.Database.GetDbConnection();
            await using var cmd = conn.CreateCommand();
            cmd.CommandText = "SELECT governorate_id, registered_participants, active_participants, books_total FROM nrp_get_governorate_live_totals();";
            await using var r = await cmd.ExecuteReaderAsync(HttpContext.RequestAborted);
            while (await r.ReadAsync(HttpContext.RequestAborted))
                liveMap[r.GetInt64(0)] = (r.GetInt64(1), r.GetInt64(2), r.GetInt64(3));
        }
        finally
        {
            await _db.Database.CloseConnectionAsync();
        }

        var maxBooks = liveMap.Count == 0 ? 0L : liveMap.Values.Max(v => v.Books);
        var entries = regions.Select(g =>
        {
            var (reg, active, books) = liveMap.GetValueOrDefault(g.Id);
            var (tier, labelAr, colorKey) = GovernoratesHubHelper.ClassifyHeatmapTier(books, maxBooks);
            return new GovernorateRankEntryDto
            {
                GovernorateId = g.Id,
                Code = g.Code,
                SvgRegionId = g.SvgRegionId,
                NameEn = g.Name,
                NameAr = g.NameAr ?? g.Name,
                EconomicZone = g.EconomicZone,
                RegisteredParticipants = reg,
                ActiveParticipants = active,
                BooksTotal = books,
                BooksLabel = $"{HomeLibraryHelper.FormatCompactCount((int)Math.Min(int.MaxValue, books))} كتاب",
                CompletionRate = GovernoratesHubHelper.ComputeCompletionRate(active, reg),
                Tier = tier,
                TierLabelAr = labelAr,
                ColorKey = colorKey
            };
        })
        .OrderByDescending(e => e.BooksTotal)
        .ThenByDescending(e => e.RegisteredParticipants)
        .ThenBy(e => e.NameEn, StringComparer.OrdinalIgnoreCase)
        .ToList();

        for (var i = 0; i < entries.Count; i++)
            entries[i].RankPosition = i + 1;

        var userId = GetUserId();
        long? userGovId = null;
        int myBooks = 0;
        if (userId.HasValue)
        {
            userGovId = await _db.Users.AsNoTracking()
                .Where(u => u.Id == userId.Value)
                .Select(u => u.PrimaryGovernorateId)
                .FirstOrDefaultAsync();

            var mySubmitted = await _db.CompetitionSubmissions.AsNoTracking()
                .Where(s => s.UserId == userId.Value)
                .Select(s => (int?)s.BooksSubmittedCount)
                .MaxAsync() ?? 0;
            var myFinished = await _db.UserBooks.AsNoTracking()
                .CountAsync(ub => ub.UserId == userId.Value && !ub.IsDeleted && ub.ReadStatus == "finished");
            myBooks = Math.Max(mySubmitted, myFinished);
        }

        var myGov = (userGovId.HasValue ? entries.FirstOrDefault(e => e.GovernorateId == userGovId.Value) : null)
                    ?? entries.FirstOrDefault(e => e.Code == "CAI")
                    ?? entries[0];
        myGov.IsMyGovernorate = true;

        var first = entries[0];
        var (progressPct, behind, gapMsg) = GovernoratesHubHelper.ComputeGapToFirst(
            myGov.RankPosition, myGov.BooksTotal, first.BooksTotal, first.NameAr);

        var hero = new MyGovernorateHeroDto
        {
            GovernorateId = myGov.GovernorateId,
            Code = myGov.Code,
            NameEn = myGov.NameEn,
            NameAr = myGov.NameAr,
            RankPosition = myGov.RankPosition,
            RankLabel = $"#{myGov.RankPosition}",
            RegisteredParticipants = myGov.RegisteredParticipants,
            ParticipantsLabel = HomeLibraryHelper.FormatCompactCount((int)Math.Min(int.MaxValue, myGov.RegisteredParticipants)),
            BooksTotal = myGov.BooksTotal,
            BooksLabel = HomeLibraryHelper.FormatCompactCount((int)Math.Min(int.MaxValue, myGov.BooksTotal)),
            CompletionRate = myGov.CompletionRate,
            ProgressToFirstPercent = progressPct,
            BooksBehindFirst = behind,
            FirstPlaceGovernorateNameAr = first.NameAr,
            GapMessageAr = gapMsg,
            MyContribution = userId.HasValue
                ? GovernoratesHubHelper.ComputeContribution(myBooks, myGov.BooksTotal, myGov.NameAr)
                : null,
            CtaTitleAr = myGov.RankPosition <= 1
                ? $"حافظ على صدارة {myGov.NameAr}!"
                : $"ساعد {myGov.NameAr} توصل المركز الأول!"
        };

        return Ok(ApiResponse<GovernoratesHubResponse>.Ok(new GovernoratesHubResponse
        {
            MyGovernorate = hero,
            Legend = GovernoratesHubHelper.GetLegend().ToList(),
            TopRankings = entries.Take(Math.Clamp(topCount, 1, 27)).ToList(),
            MapRegions = entries
        }));
    }

    [HttpGet("faqs")]
    [OutputCache(PolicyName = "PublicReference60s", VaryByQueryKeys = ["category"])]
    [ProducesResponseType(typeof(ApiResponse<List<Faq>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetFaqs([FromQuery] string? category = null)
    {
        var query = _db.Faqs.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(category))
            query = query.Where(f => f.Category == category.Trim().ToLowerInvariant());

        var items = await query.OrderBy(f => f.SortOrder).ThenBy(f => f.Id).ToListAsync();
        return Ok(ApiResponse<List<Faq>>.Ok(items));
    }

    [HttpGet("competitions/seasons/current")]
    [Tags("Competitions")]
    [ProducesResponseType(typeof(ApiResponse<ActiveSeasonResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetCurrentSeason([FromQuery] long? categoryId = null)
    {
        var season = await _db.CompetitionSeasons.AsNoTracking()
            .Include(s => s.Stages.OrderBy(st => st.StageOrder))
            .Include(s => s.Quotas).ThenInclude(q => q.Category)
            .OrderByDescending(s => s.Status == "open")
            .ThenByDescending(s => s.StartDate)
            .FirstOrDefaultAsync();

        if (season is null)
            return NotFound(ApiResponse.Fail("No competition season found.", 404));

        var serverNow = DateTime.UtcNow;
        var userId = GetUserId();
        var isRegistered = userId.HasValue && await _db.CompetitionRegistrations.AsNoTracking()
            .AnyAsync(r => r.SeasonId == season.Id && r.UserId == userId.Value);

        var prizesQuery = _db.CompetitionPrizes.AsNoTracking().Where(p => p.SeasonId == season.Id);
        if (categoryId.HasValue)
            prizesQuery = prizesQuery.Where(p => p.CategoryId == categoryId.Value);

        var catCodes = season.Quotas.ToDictionary(q => q.CategoryId, q => q.Category.Code);
        var prizes = (await prizesQuery
            .OrderBy(p => p.CategoryId)
            .ThenBy(p => p.RankPosition)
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

        var countdownTarget = season.EndDate.ToDateTime(TimeOnly.MaxValue, DateTimeKind.Utc);
        var response = new ActiveSeasonResponse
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
            DaysRemaining = HomeLibraryHelper.ComputeDaysRemaining(countdownTarget, serverNow),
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
        return Ok(ApiResponse<ActiveSeasonResponse>.Ok(response));
    }

    private async Task<List<GovernorateStatsSummaryDto>> BuildRankedGovernorateStatsAsync()
    {
        var regions = await _db.Governorates.AsNoTracking().ToListAsync();
        var perfs = await _db.GovernoratePerformances.AsNoTracking().ToDictionaryAsync(p => p.GovernorateId);

        var rows = regions.Select(g =>
        {
            perfs.TryGetValue(g.Id, out var p);
            return new GovernorateStatsSummaryDto
            {
                GovernorateId = g.Id,
                Code = g.Code,
                SvgRegionId = g.SvgRegionId,
                Name = g.Name,
                NameAr = g.NameAr ?? g.Name,
                EconomicZone = g.EconomicZone,
                RegisteredParticipants = p?.RegisteredParticipants ?? 0,
                ActiveParticipants = p?.ActiveParticipants ?? 0,
                BooksSubmittedTotal = p?.BooksSubmittedTotal ?? 0,
                WinnersCount = p?.WinnersCount ?? 0,
                TotalPrizesEgp = p?.TotalPrizesEgp ?? 0,
                Tier = 6
            };
        }).ToList();

        var maxParticipants = rows.Count == 0 ? 0 : rows.Max(r => r.RegisteredParticipants);
        if (maxParticipants > 0)
        {
            foreach (var r in rows)
            {
                var ratio = (double)r.RegisteredParticipants / maxParticipants;
                r.Tier = ratio >= 0.80 ? 1
                    : ratio >= 0.60 ? 2
                    : ratio >= 0.40 ? 3
                    : ratio >= 0.20 ? 4
                    : ratio > 0.00 ? 5
                    : 6;
            }
        }

        var previousRanks = new Dictionary<long, int>();
        var activeSeasonId = await _db.CompetitionSeasons.AsNoTracking()
            .OrderByDescending(s => s.Status == "open").ThenByDescending(s => s.StartDate)
            .Select(s => (long?)s.Id)
            .FirstOrDefaultAsync();

        if (activeSeasonId.HasValue)
        {
            var latestSnapDate = await _db.GovernorateRankSnapshots.AsNoTracking()
                .Where(s => s.SeasonId == activeSeasonId.Value)
                .Select(s => (DateOnly?)s.SnapshotDate)
                .MaxAsync();

            if (latestSnapDate.HasValue)
            {
                previousRanks = await _db.GovernorateRankSnapshots.AsNoTracking()
                    .Where(s => s.SeasonId == activeSeasonId.Value && s.SnapshotDate == latestSnapDate.Value)
                    .ToDictionaryAsync(s => s.GovernorateId, s => (int)s.RankPosition);
            }
        }

        HomeLibraryHelper.ApplyGovernorateRankings(rows, previousRanks);
        return rows;
    }

    private long? GetUserId()
    {
        var claim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        return claim is not null && long.TryParse(claim, out var id) ? id : null;
    }
}
