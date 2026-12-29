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
