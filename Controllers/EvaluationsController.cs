using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MyApi.Data;
using MyApi.Models;
using MyApi.Models.DTOs;

namespace MyApi.Controllers;

/// <summary>
/// Official human judging domain (strictly separated from AI practice sessions).
/// </summary>
[ApiController]
[Route("api/evaluations")]
[Tags("Evaluations")]
[Authorize]
[Produces("application/json")]
public class EvaluationsController : ControllerBase
{
    private readonly AppDbContext _db;

    public EvaluationsController(AppDbContext db) => _db = db;

    // ── Committees ──
    [Authorize(Policy = "RequireCoordinatorOrAdmin")]
    [HttpGet("committees")]
    [ProducesResponseType(typeof(ApiResponse<List<EvaluationCommittee>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetCommittees([FromQuery] long? seasonId = null)
    {
        var q = _db.EvaluationCommittees.AsNoTracking().AsQueryable();
        if (seasonId.HasValue) q = q.Where(c => c.SeasonId == seasonId.Value);
        return Ok(ApiResponse<List<EvaluationCommittee>>.Ok(await q.OrderBy(c => c.Name).ToListAsync()));
    }

    [Authorize(Policy = "RequireAdmin")]
    [HttpPost("committees")]
    [ProducesResponseType(typeof(ApiResponse<EvaluationCommittee>), StatusCodes.Status201Created)]
    public async Task<IActionResult> CreateCommittee([FromBody] CreateCommitteeRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Name)) return BadRequest(ApiResponse.Fail("Committee name is required."));
        if (request.CommitteeLevel is not ("school" or "administration" or "governorate" or "national"))
            return BadRequest(ApiResponse.Fail("Invalid committeeLevel."));

        var seasonExists = await _db.CompetitionSeasons.AnyAsync(s => s.Id == request.SeasonId);
        if (!seasonExists)
            return NotFound(ApiResponse.Fail("Competition season not found.", 404));

        var stageExists = await _db.CompetitionStages.AnyAsync(s => s.Id == request.StageId && s.SeasonId == request.SeasonId);
        if (!stageExists)
            return BadRequest(ApiResponse.Fail("Competition stage does not exist for this season."));

        if (request.GovernorateId.HasValue && !await _db.Governorates.AnyAsync(g => g.Id == request.GovernorateId.Value))
            return BadRequest(ApiResponse.Fail("Invalid governorateId."));

        var committee = new EvaluationCommittee
        {
            SeasonId = request.SeasonId,
            StageId = request.StageId,
            GovernorateId = request.GovernorateId,
            Name = request.Name.Trim(),
            CommitteeLevel = request.CommitteeLevel,
            CreatedAt = DateTime.UtcNow
        };
        _db.EvaluationCommittees.Add(committee);
        await _db.SaveChangesAsync();
        return StatusCode(201, ApiResponse<EvaluationCommittee>.Created(committee, "Evaluation committee created."));
    }

    [Authorize(Policy = "RequireAdmin")]
    [HttpPost("committees/{id:long}/members")]
    [ProducesResponseType(typeof(ApiResponse<CommitteeMember>), StatusCodes.Status201Created)]
    public async Task<IActionResult> AddCommitteeMember(long id, [FromBody] AddCommitteeMemberRequest request)
    {
        if (request.MemberRole is not ("chair" or "judge" or "observer" or "secretary"))
            return BadRequest(ApiResponse.Fail("Invalid memberRole."));
        if (!await _db.EvaluationCommittees.AnyAsync(c => c.Id == id))
            return NotFound(ApiResponse.Fail("Committee not found.", 404));

        var member = await _db.CommitteeMembers.FindAsync(id, request.UserId);
        if (member is null)
        {
            member = new CommitteeMember
            {
                CommitteeId = id,
                UserId = request.UserId,
                MemberRole = request.MemberRole,
                AssignedAt = DateTime.UtcNow,
                IsActive = true
            };
            _db.CommitteeMembers.Add(member);
        }
        else
        {
            member.MemberRole = request.MemberRole;
            member.IsActive = true;
        }
        await _db.SaveChangesAsync();
        return StatusCode(201, ApiResponse<CommitteeMember>.Created(member, "Committee member saved."));
    }

    // ── Rubrics & Criteria ──
    [HttpGet("rubrics")]
    [ProducesResponseType(typeof(ApiResponse<List<EvaluationRubric>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetRubrics([FromQuery] long? seasonId = null, [FromQuery] long? categoryId = null)
    {
        var q = _db.EvaluationRubrics.AsNoTracking().Where(r => r.IsActive);
        if (seasonId.HasValue) q = q.Where(r => r.SeasonId == seasonId.Value);
        if (categoryId.HasValue) q = q.Where(r => r.CategoryId == categoryId.Value);
        return Ok(ApiResponse<List<EvaluationRubric>>.Ok(await q.OrderBy(r => r.Id).ToListAsync()));
    }

    [Authorize(Policy = "RequireAdmin")]
    [HttpPost("rubrics")]
    [ProducesResponseType(typeof(ApiResponse<EvaluationRubric>), StatusCodes.Status201Created)]
    public async Task<IActionResult> CreateRubric([FromBody] CreateRubricRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Name)) return BadRequest(ApiResponse.Fail("Rubric name is required."));
        if (request.MaxTotalScore <= 0 || request.PassingScore < 0 || request.PassingScore > request.MaxTotalScore)
            return BadRequest(ApiResponse.Fail("Invalid scoring thresholds."));

        if (!await _db.CompetitionSeasons.AnyAsync(s => s.Id == request.SeasonId))
            return NotFound(ApiResponse.Fail("Competition season not found.", 404));
        if (!await _db.CompetitionCategories.AnyAsync(c => c.Id == request.CategoryId))
            return NotFound(ApiResponse.Fail("Competition category not found.", 404));
        if (!await _db.CompetitionStages.AnyAsync(s => s.Id == request.StageId && s.SeasonId == request.SeasonId))
            return BadRequest(ApiResponse.Fail("Competition stage does not exist for this season."));

        var rubric = new EvaluationRubric
        {
            SeasonId = request.SeasonId,
            CategoryId = request.CategoryId,
            StageId = request.StageId,
            Name = request.Name.Trim(),
            MaxTotalScore = request.MaxTotalScore,
            PassingScore = request.PassingScore,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };
        _db.EvaluationRubrics.Add(rubric);
        await _db.SaveChangesAsync();
        return StatusCode(201, ApiResponse<EvaluationRubric>.Created(rubric, "Rubric created."));
    }

    [HttpGet("rubrics/{id:long}/criteria")]
    [ProducesResponseType(typeof(ApiResponse<List<EvaluationCriterion>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetCriteria(long id)
        => Ok(ApiResponse<List<EvaluationCriterion>>.Ok(
            await _db.EvaluationCriteria.AsNoTracking().Where(c => c.RubricId == id).OrderBy(c => c.SortOrder).ToListAsync()));

    [Authorize(Policy = "RequireAdmin")]
    [HttpPost("rubrics/{id:long}/criteria")]
    [ProducesResponseType(typeof(ApiResponse<EvaluationCriterion>), StatusCodes.Status201Created)]
    public async Task<IActionResult> AddCriterion(long id, [FromBody] CreateCriterionRequest request)
    {
        if (!await _db.EvaluationRubrics.AnyAsync(r => r.Id == id))
            return NotFound(ApiResponse.Fail("Rubric not found.", 404));
        if (request.WeightPercent <= 0 || request.WeightPercent > 100 || request.MaxScore <= 0)
            return BadRequest(ApiResponse.Fail("WeightPercent must be (0, 100] and MaxScore > 0."));

        var criterion = new EvaluationCriterion
        {
            RubricId = id,
            Code = request.Code.Trim().ToLowerInvariant(),
            Name = request.Name.Trim(),
            Description = request.Description?.Trim(),
            WeightPercent = request.WeightPercent,
            MaxScore = request.MaxScore,
            SortOrder = Math.Max(0, request.SortOrder)
        };
        _db.EvaluationCriteria.Add(criterion);
        await _db.SaveChangesAsync();
        return StatusCode(201, ApiResponse<EvaluationCriterion>.Created(criterion, "Criterion added."));
    }

    // ── Assignments ──
    [Authorize(Policy = "RequireCoordinatorOrAdmin")]
    [HttpPost("assignments")]
    [ProducesResponseType(typeof(ApiResponse<EvaluationAssignment>), StatusCodes.Status201Created)]
    public async Task<IActionResult> CreateAssignment([FromBody] CreateEvaluationAssignmentRequest request)
    {
        var actorId = GetUserId();
        if (actorId is null) return Unauthorized(ApiResponse.Fail("Invalid token.", 401));
        var portfolio = await _db.CompetitionSubmissions.FindAsync(request.PortfolioId);
        if (portfolio is null) return NotFound(ApiResponse.Fail("Portfolio not found.", 404));

        var assignment = new EvaluationAssignment
        {
            PortfolioId = portfolio.Id,
            SeasonId = portfolio.SeasonId,
            StageId = request.StageId,
            CommitteeId = request.CommitteeId,
            EvaluatorUserId = request.EvaluatorUserId,
            AssignedByUserId = actorId.Value,
            AssignedAt = DateTime.UtcNow,
            DueAt = request.DueAt,
            Status = "assigned",
            Version = 1
        };
        _db.EvaluationAssignments.Add(assignment);
        await _db.SaveChangesAsync();
        return StatusCode(201, ApiResponse<EvaluationAssignment>.Created(assignment, "Evaluation assigned."));
    }

    [HttpGet("assignments/my")]
    [ProducesResponseType(typeof(ApiResponse<List<EvaluationAssignment>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetMyAssignments()
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized(ApiResponse.Fail("Invalid token.", 401));
        var rows = await _db.EvaluationAssignments.AsNoTracking()
            .Where(a => a.EvaluatorUserId == userId.Value)
            .OrderByDescending(a => a.AssignedAt)
            .ToListAsync();
        return Ok(ApiResponse<List<EvaluationAssignment>>.Ok(rows));
    }

    [Authorize(Policy = "RequireCoordinatorOrAdmin")]
    [HttpGet("assignments")]
    [ProducesResponseType(typeof(ApiResponse<List<EvaluationAssignment>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> ListAssignments([FromQuery] string? status = null)
    {
        var q = _db.EvaluationAssignments.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(status)) q = q.Where(a => a.Status == status.Trim().ToLowerInvariant());
        return Ok(ApiResponse<List<EvaluationAssignment>>.Ok(await q.OrderByDescending(a => a.AssignedAt).ToListAsync()));
    }

    // ── Evaluations & Scores ──
    [Authorize(Policy = "RequireEvaluatorOrAdmin")]
    [HttpPost]
    [ProducesResponseType(typeof(ApiResponse<Evaluation>), StatusCodes.Status201Created)]
    public async Task<IActionResult> CreateEvaluation([FromBody] CreateEvaluationRequest request)
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized(ApiResponse.Fail("Invalid token.", 401));
        if (request.Recommendation is not ("advance" or "hold" or "reject" or "winner"))
            return BadRequest(ApiResponse.Fail("Invalid recommendation."));

        var assignment = await _db.EvaluationAssignments.FindAsync(request.AssignmentId);
        if (assignment is null) return NotFound(ApiResponse.Fail("Assignment not found.", 404));
        if (assignment.EvaluatorUserId != userId.Value)
            return StatusCode(403, ApiResponse.Fail("You can only evaluate assignments assigned to you.", 403));

        var eval = new Evaluation
        {
            AssignmentId = assignment.Id,
            PortfolioId = assignment.PortfolioId,
            SeasonId = assignment.SeasonId,
            StageId = assignment.StageId,
            RubricId = request.RubricId,
            EvaluatorUserId = userId.Value,
            TotalScore = 0,
            OverallComments = request.OverallComments?.Trim(),
            Recommendation = request.Recommendation,
            EvaluationStatus = "draft",
            IsAppealReevaluation = request.IsAppealReevaluation,
            ParentEvaluationId = request.ParentEvaluationId,
            Version = 1,
            CreatedAt = DateTime.UtcNow
        };
        _db.Evaluations.Add(eval);
        assignment.Status = "in_progress";
        await _db.SaveChangesAsync();
        return StatusCode(201, ApiResponse<Evaluation>.Created(eval, "Evaluation draft created."));
    }

    [HttpGet("{id:long}")]
    [ProducesResponseType(typeof(ApiResponse<EvaluationDetailDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetEvaluation(long id)
    {
        var eval = await _db.Evaluations.AsNoTracking().FirstOrDefaultAsync(e => e.Id == id);
        if (eval is null) return NotFound(ApiResponse.Fail("Evaluation not found.", 404));
        var scores = await _db.EvaluationScores.AsNoTracking().Where(s => s.EvaluationId == id).ToListAsync();
        return Ok(ApiResponse<EvaluationDetailDto>.Ok(new EvaluationDetailDto { Evaluation = eval, Scores = scores }));
    }

    [Authorize(Policy = "RequireEvaluatorOrAdmin")]
    [HttpPut("{id:long}/scores")]
    [ProducesResponseType(typeof(ApiResponse<EvaluationDetailDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> SaveScores(long id, [FromBody] SubmitEvaluationScoresRequest request)
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized(ApiResponse.Fail("Invalid token.", 401));
        var eval = await _db.Evaluations.FindAsync(id);
        if (eval is null) return NotFound(ApiResponse.Fail("Evaluation not found.", 404));
        if (eval.EvaluatorUserId != userId.Value)
            return StatusCode(403, ApiResponse.Fail("You can only score your own evaluation.", 403));
        if (eval.EvaluationStatus != "draft")
            return BadRequest(ApiResponse.Fail($"Evaluations in status '{eval.EvaluationStatus}' cannot be modified."));

        if (!string.IsNullOrWhiteSpace(request.Recommendation)
            && request.Recommendation.Trim().ToLowerInvariant() is not ("advance" or "hold" or "reject" or "winner"))
            return BadRequest(ApiResponse.Fail("Invalid recommendation."));

        var criteriaMap = await _db.EvaluationCriteria.AsNoTracking()
            .Where(c => c.RubricId == eval.RubricId)
            .ToDictionaryAsync(c => c.Id);

        foreach (var input in request.Scores)
        {
            if (!criteriaMap.TryGetValue(input.CriterionId, out var criterion))
                return BadRequest(ApiResponse.Fail($"Criterion {input.CriterionId} does not belong to rubric {eval.RubricId}."));

            if (input.Score < 0 || input.Score > criterion.MaxScore)
                return BadRequest(ApiResponse.Fail(
                    $"Score {input.Score} for criterion '{criterion.Name}' must be between 0 and {criterion.MaxScore}."));
        }

        foreach (var input in request.Scores)
        {
            var existing = await _db.EvaluationScores.FirstOrDefaultAsync(s => s.EvaluationId == id && s.CriterionId == input.CriterionId);
            if (existing is null)
            {
                _db.EvaluationScores.Add(new EvaluationScore
                {
                    EvaluationId = id,
                    RubricId = eval.RubricId,
                    CriterionId = input.CriterionId,
                    Score = input.Score,
                    Comments = input.Comments?.Trim()
                });
            }
            else
            {
                existing.Score = input.Score;
                existing.Comments = input.Comments?.Trim();
            }
        }
        await _db.SaveChangesAsync();

        var allScores = await _db.EvaluationScores.Where(s => s.EvaluationId == id).ToListAsync();
        eval.TotalScore = allScores.Sum(s => s.Score);
        if (request.OverallComments is not null) eval.OverallComments = request.OverallComments.Trim();
        if (!string.IsNullOrWhiteSpace(request.Recommendation)) eval.Recommendation = request.Recommendation.Trim().ToLowerInvariant();
        eval.Version++;
        await _db.SaveChangesAsync();

        return Ok(ApiResponse<EvaluationDetailDto>.Ok(new EvaluationDetailDto { Evaluation = eval, Scores = allScores }, "Scores saved."));
    }

    [Authorize(Policy = "RequireEvaluatorOrAdmin")]
    [HttpPost("{id:long}/submit")]
    [ProducesResponseType(typeof(ApiResponse<Evaluation>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Submit(long id)
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized(ApiResponse.Fail("Invalid token.", 401));
        var eval = await _db.Evaluations.FindAsync(id);
        if (eval is null) return NotFound(ApiResponse.Fail("Evaluation not found.", 404));
        if (eval.EvaluatorUserId != userId.Value)
            return StatusCode(403, ApiResponse.Fail("You can only submit your own evaluation.", 403));

        eval.EvaluationStatus = "submitted";
        eval.SubmittedAt = DateTime.UtcNow;
        eval.Version++;
        var assignment = await _db.EvaluationAssignments.FindAsync(eval.AssignmentId);
        if (assignment is not null) assignment.Status = "submitted";
        await _db.SaveChangesAsync();
        return Ok(ApiResponse<Evaluation>.Ok(eval, "Official evaluation submitted."));
    }

    [Authorize(Policy = "RequireCoordinatorOrAdmin")]
    [HttpGet("statistics")]
    [ProducesResponseType(typeof(ApiResponse<List<EvaluationStatisticMvRow>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetStatistics([FromQuery] long? seasonId = null)
    {
        var q = _db.EvaluationStatisticsMv.AsNoTracking().AsQueryable();
        if (seasonId.HasValue) q = q.Where(s => s.SeasonId == seasonId.Value);
        return Ok(ApiResponse<List<EvaluationStatisticMvRow>>.Ok(await q.ToListAsync()));
    }

    private long? GetUserId()
    {
        var claim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        return claim is not null && long.TryParse(claim, out var id) ? id : null;
    }
}
