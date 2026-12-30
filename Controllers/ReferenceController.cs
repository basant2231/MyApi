using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.OutputCaching;
using Microsoft.EntityFrameworkCore;
using MyApi.Data;
using MyApi.Models;
using MyApi.Models.DTOs;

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
        var regions = await _db.Governorates.AsNoTracking().ToListAsync();
        var perfs = await _db.GovernoratePerformances.AsNoTracking().ToDictionaryAsync(p => p.GovernorateId);

        var rows = regions.Select(g =>
        {
            perfs.TryGetValue(g.Id, out var p);
            var active = p?.ActiveParticipants ?? 0;
            return new GovernorateStatsSummaryDto
            {
                GovernorateId = g.Id,
                Code = g.Code,
                SvgRegionId = g.SvgRegionId,
                Name = g.Name,
                EconomicZone = g.EconomicZone,
                RegisteredParticipants = p?.RegisteredParticipants ?? 0,
                ActiveParticipants = active,
                BooksSubmittedTotal = p?.BooksSubmittedTotal ?? 0,
                WinnersCount = p?.WinnersCount ?? 0,
                TotalPrizesEgp = p?.TotalPrizesEgp ?? 0,
                Tier = 6
            };
        }).ToList();

        // Compute relative 6-tier chromatic heatmap classification (1=Very High .. 6=Very Low)
        var maxParticipants = rows.Max(r => r.RegisteredParticipants);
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

        if (!string.IsNullOrWhiteSpace(economicZone))
            rows = rows.Where(r => string.Equals(r.EconomicZone, economicZone.Trim(), StringComparison.OrdinalIgnoreCase)).ToList();
        if (!string.IsNullOrWhiteSpace(search))
            rows = rows.Where(r => r.Name.Contains(search.Trim(), StringComparison.OrdinalIgnoreCase)
                                || r.Code.Contains(search.Trim(), StringComparison.OrdinalIgnoreCase)).ToList();

        rows = (sortBy?.Trim().ToLowerInvariant()) switch
        {
            "name" => descending ? rows.OrderByDescending(r => r.Name).ToList() : rows.OrderBy(r => r.Name).ToList(),
            "books" => descending ? rows.OrderByDescending(r => r.BooksSubmittedTotal).ToList() : rows.OrderBy(r => r.BooksSubmittedTotal).ToList(),
            "winners" => descending ? rows.OrderByDescending(r => r.WinnersCount).ToList() : rows.OrderBy(r => r.WinnersCount).ToList(),
            _ => descending
                ? rows.OrderByDescending(r => r.RegisteredParticipants).ThenBy(r => r.Name).ToList()
                : rows.OrderBy(r => r.RegisteredParticipants).ThenBy(r => r.Name).ToList()
        };

        return Ok(ApiResponse<List<GovernorateStatsSummaryDto>>.Ok(rows));
    }

    [HttpGet("governorates/{id:long}/stats")]
    [OutputCache(PolicyName = "PublicReference60s", VaryByRouteValueNames = ["id"])]
    [ProducesResponseType(typeof(ApiResponse<GovernoratePerformance>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetGovernorateStats(long id)
    {
        var stats = await _db.GovernoratePerformances.AsNoTracking()
            .FirstOrDefaultAsync(g => g.GovernorateId == id);
        if (stats is null)
            return NotFound(ApiResponse.Fail("Governorate not found.", 404));
        return Ok(ApiResponse<GovernoratePerformance>.Ok(stats));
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
    [OutputCache(PolicyName = "PublicReference60s")]
    [ProducesResponseType(typeof(ApiResponse<ActiveSeasonResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetCurrentSeason()
    {
        var season = await _db.CompetitionSeasons.AsNoTracking()
            .Include(s => s.Stages.OrderBy(st => st.StageOrder))
            .Include(s => s.Quotas).ThenInclude(q => q.Category)
            .OrderByDescending(s => s.Status == "open")
            .ThenByDescending(s => s.StartDate)
            .FirstOrDefaultAsync();

        if (season is null)
            return NotFound(ApiResponse.Fail("No competition season found.", 404));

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
            }).ToList()
        };
        return Ok(ApiResponse<ActiveSeasonResponse>.Ok(response));
    }
}
