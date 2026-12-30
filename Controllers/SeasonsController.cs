using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MyApi.Data;
using MyApi.Models;
using MyApi.Models.DTOs;

namespace MyApi.Controllers;

[ApiController]
[Route("api/competitions")]
[Tags("Competitions")]
[Produces("application/json")]
public class SeasonsController : ControllerBase
{
    private readonly AppDbContext _db;

    public SeasonsController(AppDbContext db) => _db = db;

    [HttpGet("seasons")]
    [ProducesResponseType(typeof(ApiResponse<List<CompetitionSeason>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> ListSeasons()
    {
        var seasons = await _db.CompetitionSeasons.AsNoTracking()
            .Include(s => s.Stages.OrderBy(st => st.StageOrder))
            .Include(s => s.Quotas).ThenInclude(q => q.Category)
            .OrderByDescending(s => s.StartDate)
            .ToListAsync();
        return Ok(ApiResponse<List<CompetitionSeason>>.Ok(seasons));
    }

    [HttpGet("seasons/{id:long}")]
    [ProducesResponseType(typeof(ApiResponse<CompetitionSeason>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetSeason(long id)
    {
        var season = await _db.CompetitionSeasons.AsNoTracking()
            .Include(s => s.Stages.OrderBy(st => st.StageOrder))
            .Include(s => s.Quotas).ThenInclude(q => q.Category)
            .FirstOrDefaultAsync(s => s.Id == id);
        if (season is null) return NotFound(ApiResponse.Fail("Season not found.", 404));
        return Ok(ApiResponse<CompetitionSeason>.Ok(season));
    }

    [Authorize(Policy = "RequireAdmin")]
    [HttpPost("seasons")]
    [ProducesResponseType(typeof(ApiResponse<CompetitionSeason>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> CreateSeason([FromBody] CreateSeasonRequest request)
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized(ApiResponse.Fail("Invalid token.", 401));
        if (string.IsNullOrWhiteSpace(request.Code) || string.IsNullOrWhiteSpace(request.Name))
            return BadRequest(ApiResponse.Fail("Code and Name are required."));
        if (request.EndDate < request.StartDate)
            return BadRequest(ApiResponse.Fail("EndDate must be >= StartDate."));
        if (request.Status is not ("draft" or "open" or "evaluation" or "completed" or "archived"))
            return BadRequest(ApiResponse.Fail("Invalid season status."));

        var code = request.Code.Trim().ToLowerInvariant();
        if (await _db.CompetitionSeasons.AnyAsync(s => s.Code == code))
            return BadRequest(ApiResponse.Fail("A season with this code already exists."));

        var season = new CompetitionSeason
        {
            Code = code,
            Name = request.Name.Trim(),
            Description = request.Description?.Trim(),
            StartDate = request.StartDate,
            EndDate = request.EndDate,
            RegistrationOpensAt = request.RegistrationOpensAt,
            RegistrationClosesAt = request.RegistrationClosesAt,
            LoggingDeadlineAt = request.LoggingDeadlineAt,
            SemiFinalsDeadlineAt = request.SemiFinalsDeadlineAt,
            FinalsDeadlineAt = request.FinalsDeadlineAt,
            TargetTotalParticipants = request.TargetTotalParticipants,
            TargetTotalBooks = request.TargetTotalBooks,
            Status = request.Status,
            CreatedByUserId = userId.Value,
            Version = 1,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };
        _db.CompetitionSeasons.Add(season);
        await _db.SaveChangesAsync();
        return StatusCode(201, ApiResponse<CompetitionSeason>.Created(season, "Competition season created."));
    }

    [Authorize(Policy = "RequireAdmin")]
    [HttpPut("seasons/{id:long}")]
    [ProducesResponseType(typeof(ApiResponse<CompetitionSeason>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UpdateSeason(long id, [FromBody] UpdateSeasonRequest request)
    {
        var season = await _db.CompetitionSeasons.FindAsync(id);
        if (season is null) return NotFound(ApiResponse.Fail("Season not found.", 404));

        if (!string.IsNullOrWhiteSpace(request.Name)) season.Name = request.Name.Trim();
        if (request.Description is not null) season.Description = request.Description.Trim();
        if (request.TargetTotalParticipants.HasValue) season.TargetTotalParticipants = request.TargetTotalParticipants;
        if (request.TargetTotalBooks.HasValue) season.TargetTotalBooks = request.TargetTotalBooks;
        if (!string.IsNullOrWhiteSpace(request.Status))
        {
            var st = request.Status.Trim().ToLowerInvariant();
            if (st is not ("draft" or "open" or "evaluation" or "completed" or "archived"))
                return BadRequest(ApiResponse.Fail("Invalid season status."));
            season.Status = st;
        }
        season.Version++;
        season.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();
        return Ok(ApiResponse<CompetitionSeason>.Ok(season, "Competition season updated."));
    }

    [Authorize(Policy = "RequireAdmin")]
    [HttpPost("seasons/{id:long}/stages")]
    [ProducesResponseType(typeof(ApiResponse<CompetitionStage>), StatusCodes.Status201Created)]
    public async Task<IActionResult> AddStage(long id, [FromBody] CreateSeasonStageRequest request)
    {
        if (!await _db.CompetitionSeasons.AnyAsync(s => s.Id == id))
            return NotFound(ApiResponse.Fail("Season not found.", 404));
        if (request.EndsAt < request.StartsAt)
            return BadRequest(ApiResponse.Fail("EndsAt must be >= StartsAt."));

        var stage = new CompetitionStage
        {
            SeasonId = id,
            StageOrder = request.StageOrder,
            StageCode = request.StageCode.Trim().ToLowerInvariant(),
            Name = request.Name.Trim(),
            StartsAt = request.StartsAt,
            EndsAt = request.EndsAt,
            IsLocked = request.IsLocked
        };
        _db.CompetitionStages.Add(stage);
        await _db.SaveChangesAsync();
        return StatusCode(201, ApiResponse<CompetitionStage>.Created(stage, "Stage added."));
    }

    [Authorize(Policy = "RequireAdmin")]
    [HttpPatch("seasons/{id:long}/stages/{stageId:long}")]
    [ProducesResponseType(typeof(ApiResponse<CompetitionStage>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UpdateStage(long id, long stageId, [FromBody] UpdateSeasonStageRequest request)
    {
        var stage = await _db.CompetitionStages.FirstOrDefaultAsync(s => s.Id == stageId && s.SeasonId == id);
        if (stage is null) return NotFound(ApiResponse.Fail("Stage not found.", 404));

        if (request.IsLocked.HasValue) stage.IsLocked = request.IsLocked.Value;
        if (request.StartsAt.HasValue) stage.StartsAt = request.StartsAt.Value;
        if (request.EndsAt.HasValue) stage.EndsAt = request.EndsAt.Value;
        if (request.ExtendDays.HasValue) stage.EndsAt = stage.EndsAt.AddDays(request.ExtendDays.Value);
        if (stage.EndsAt < stage.StartsAt)
            return BadRequest(ApiResponse.Fail("EndsAt must be >= StartsAt."));

        await _db.SaveChangesAsync();
        return Ok(ApiResponse<CompetitionStage>.Ok(stage, "Competition stage updated."));
    }

    [Authorize(Policy = "RequireAdmin")]
    [HttpPatch("seasons/{id:long}/deadlines")]
    [ProducesResponseType(typeof(ApiResponse<CompetitionSeason>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UpdateDeadlines(long id, [FromBody] UpdateSeasonDeadlinesRequest request)
    {
        var season = await _db.CompetitionSeasons.FindAsync(id);
        if (season is null) return NotFound(ApiResponse.Fail("Season not found.", 404));

        if (request.RegistrationClosesAt.HasValue) season.RegistrationClosesAt = request.RegistrationClosesAt.Value;
        if (request.LoggingDeadlineAt.HasValue) season.LoggingDeadlineAt = request.LoggingDeadlineAt.Value;
        if (request.SemiFinalsDeadlineAt.HasValue) season.SemiFinalsDeadlineAt = request.SemiFinalsDeadlineAt.Value;
        if (request.FinalsDeadlineAt.HasValue) season.FinalsDeadlineAt = request.FinalsDeadlineAt.Value;
        if (request.ExtendLoggingDays.HasValue)
            season.LoggingDeadlineAt = season.LoggingDeadlineAt.AddDays(request.ExtendLoggingDays.Value);

        season.Version++;
        season.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();
        return Ok(ApiResponse<CompetitionSeason>.Ok(season, "Competition season deadlines updated."));
    }

    [Authorize(Policy = "RequireAdmin")]
    [HttpPut("seasons/{id:long}/quotas")]
    [ProducesResponseType(typeof(ApiResponse<CompetitionQuota>), StatusCodes.Status200OK)]
    public async Task<IActionResult> UpsertQuota(long id, [FromBody] UpsertSeasonQuotaRequest request)
    {
        if (!await _db.CompetitionSeasons.AnyAsync(s => s.Id == id))
            return NotFound(ApiResponse.Fail("Season not found.", 404));
        if (!await _db.CompetitionCategories.AnyAsync(c => c.Id == request.CategoryId))
            return NotFound(ApiResponse.Fail("Competition category not found.", 404));

        var quota = await _db.CompetitionQuotas.FirstOrDefaultAsync(q => q.SeasonId == id && q.CategoryId == request.CategoryId);
        if (quota is null)
        {
            quota = new CompetitionQuota { SeasonId = id, CategoryId = request.CategoryId };
            _db.CompetitionQuotas.Add(quota);
        }
        quota.RequiredBooksCount = request.RequiredBooksCount;
        quota.MaxBooksCount = request.MaxBooksCount;
        quota.RequiredPagesCount = request.RequiredPagesCount;
        quota.MinSummaryWordCount = request.MinSummaryWordCount;
        quota.PrizeDiamondEgp = request.PrizeDiamondEgp;
        quota.PrizeGoldEgp = request.PrizeGoldEgp;
        quota.PrizeSilverEgp = request.PrizeSilverEgp;
        await _db.SaveChangesAsync();
        return Ok(ApiResponse<CompetitionQuota>.Ok(quota, "Season quota saved."));
    }

    // ── Stage History ──
    [Authorize]
    [HttpGet("registrations/{registrationId:long}/stage-history")]
    [ProducesResponseType(typeof(ApiResponse<List<CompetitionStageHistory>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetStageHistory(long registrationId)
    {
        var rows = await _db.CompetitionStageHistories.AsNoTracking()
            .Where(h => h.RegistrationId == registrationId)
            .OrderByDescending(h => h.DecidedAt)
            .ToListAsync();
        return Ok(ApiResponse<List<CompetitionStageHistory>>.Ok(rows));
    }

    [Authorize(Policy = "RequireCoordinatorOrAdmin")]
    [HttpPost("registrations/{registrationId:long}/stage-history")]
    [ProducesResponseType(typeof(ApiResponse<CompetitionStageHistory>), StatusCodes.Status201Created)]
    public async Task<IActionResult> RecordStageDecision(long registrationId, [FromBody] RecordStageDecisionRequest request)
    {
        var actorId = GetUserId();
        if (actorId is null) return Unauthorized(ApiResponse.Fail("Invalid token.", 401));
        if (request.Decision is not ("promoted" or "held" or "eliminated" or "reinstated"))
            return BadRequest(ApiResponse.Fail("Decision must be 'promoted', 'held', 'eliminated', or 'reinstated'."));

        var reg = await _db.CompetitionRegistrations.FindAsync(registrationId);
        if (reg is null) return NotFound(ApiResponse.Fail("Registration not found.", 404));

        var entry = new CompetitionStageHistory
        {
            RegistrationId = reg.Id,
            SeasonId = reg.SeasonId,
            FromStageId = reg.CurrentStageId,
            ToStageId = request.ToStageId,
            Decision = request.Decision,
            DecidedByUserId = actorId.Value,
            Notes = request.Notes?.Trim(),
            DecidedAt = DateTime.UtcNow
        };
        _db.CompetitionStageHistories.Add(entry);
        reg.CurrentStageId = request.ToStageId;
        reg.Version++;
        await _db.SaveChangesAsync();
        return StatusCode(201, ApiResponse<CompetitionStageHistory>.Created(entry, "Stage decision recorded."));
    }

    // ── Official Results & Rankings Views ──
    [HttpGet("rankings")]
    [ProducesResponseType(typeof(ApiResponse<List<SeasonCategoryRankingMvRow>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetRankings([FromQuery] long? seasonId = null, [FromQuery] long? categoryId = null)
    {
        // Only expose approved results publicly
        var q = _db.SeasonCategoryRankingsMv.AsNoTracking().Where(r => r.IsApproved);
        if (seasonId.HasValue) q = q.Where(r => r.SeasonId == seasonId.Value);
        if (categoryId.HasValue) q = q.Where(r => r.CategoryId == categoryId.Value);
        return Ok(ApiResponse<List<SeasonCategoryRankingMvRow>>.Ok(
            await q.OrderBy(r => r.ComputedRank).Take(200).ToListAsync()));
    }

    [HttpGet("history")]
    [ProducesResponseType(typeof(ApiResponse<List<HistoricalSeasonResultMvRow>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetHistoricalResults([FromQuery] long? seasonId = null, [FromQuery] long? categoryId = null)
    {
        var q = _db.HistoricalSeasonResultsMv.AsNoTracking().AsQueryable();
        if (seasonId.HasValue) q = q.Where(r => r.SeasonId == seasonId.Value);
        if (categoryId.HasValue) q = q.Where(r => r.CategoryId == categoryId.Value);
        return Ok(ApiResponse<List<HistoricalSeasonResultMvRow>>.Ok(
            await q.OrderBy(r => r.RankPosition).Take(200).ToListAsync()));
    }

    [Authorize]
    [HttpGet("results/my")]
    [ProducesResponseType(typeof(ApiResponse<List<CompetitionResult>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetMyResults()
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized(ApiResponse.Fail("Invalid token.", 401));
        var rows = await _db.CompetitionResults.AsNoTracking()
            .Where(r => r.UserId == userId.Value)
            .OrderByDescending(r => r.SeasonId)
            .ToListAsync();
        return Ok(ApiResponse<List<CompetitionResult>>.Ok(rows));
    }

    [Authorize(Policy = "RequireAdmin")]
    [HttpPost("results")]
    [ProducesResponseType(typeof(ApiResponse<CompetitionResult>), StatusCodes.Status201Created)]
    public async Task<IActionResult> CreateResult([FromBody] CreateCompetitionResultRequest request)
    {
        if (request.TierAwarded is not ("none" or "bronze" or "silver" or "gold" or "diamond" or "champion"))
            return BadRequest(ApiResponse.Fail("Invalid tierAwarded."));
        var reg = await _db.CompetitionRegistrations.FindAsync(request.RegistrationId);
        if (reg is null) return NotFound(ApiResponse.Fail("Registration not found.", 404));

        var result = new CompetitionResult
        {
            SeasonId = reg.SeasonId,
            RegistrationId = reg.Id,
            UserId = reg.UserId,
            CategoryId = reg.CategoryId,
            GovernorateId = reg.GovernorateId,
            FinalScore = request.FinalScore,
            NationalRank = request.NationalRank,
            GovernorateRank = request.GovernorateRank,
            TierAwarded = request.TierAwarded,
            IsApproved = false,
            Version = 1
        };
        _db.CompetitionResults.Add(result);
        await _db.SaveChangesAsync();
        return StatusCode(201, ApiResponse<CompetitionResult>.Created(result, "Competition result recorded."));
    }

    [Authorize(Policy = "RequireAdmin")]
    [HttpPatch("results/{id:long}/approve")]
    [ProducesResponseType(typeof(ApiResponse<CompetitionResult>), StatusCodes.Status200OK)]
    public async Task<IActionResult> ApproveResult(long id, [FromBody] ApproveResultRequest request)
    {
        var adminId = GetUserId();
        if (adminId is null) return Unauthorized(ApiResponse.Fail("Invalid token.", 401));
        var res = await _db.CompetitionResults.FindAsync(id);
        if (res is null) return NotFound(ApiResponse.Fail("Result not found.", 404));

        res.IsApproved = true;
        res.ApprovedByUserId = adminId.Value;
        res.ApprovedAt = DateTime.UtcNow;
        if (request.Publish) res.PublishedAt = DateTime.UtcNow;
        res.Version++;
        await _db.SaveChangesAsync();
        return Ok(ApiResponse<CompetitionResult>.Ok(res, request.Publish ? "Result approved and published." : "Result approved."));
    }

    private long? GetUserId()
    {
        var claim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        return claim is not null && long.TryParse(claim, out var id) ? id : null;
    }
}
