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
[Route("api/ai")]
[Tags("Ai")]
[Authorize]
[Produces("application/json")]
public class AiController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly IAiInterviewProvider _ai;

    public AiController(AppDbContext db, IAiInterviewProvider ai)
    {
        _db = db;
        _ai = ai;
    }

    [HttpGet("status")]
    [ProducesResponseType(typeof(ApiResponse<AiStatusDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetStatus()
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized(ApiResponse.Fail("Invalid token.", 401));

        const int maxDaily = 10;
        var todayStartUtc = ReaderMetricsHelper.GetCairoToday().ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
        var usedToday = await _db.AiInterviewSessions.AsNoTracking()
            .CountAsync(s => s.UserId == userId.Value && s.StartedAt >= todayStartUtc);

        return Ok(ApiResponse<AiStatusDto>.Ok(new AiStatusDto
        {
            Available = true,
            Provider = _ai.ProviderName,
            ModelName = _ai.ModelName,
            VoiceSttAvailable = _ai.ProviderName != "local_rubric",
            MaxDailySessions = maxDaily,
            SessionsUsedToday = usedToday,
            RemainingSessionsToday = Math.Max(0, maxDaily - usedToday),
            RouteTarget = "/ai-trainer"
        }));
    }

    [HttpPost("sessions")]
    [ProducesResponseType(typeof(ApiResponse<AiSessionStartDto>), StatusCodes.Status201Created)]
    public async Task<IActionResult> StartSession([FromBody] StartAiSessionRequest request)
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized(ApiResponse.Fail("Invalid token.", 401));
        if (request.Mode is not ("trainer" or "full_mock")) return BadRequest(ApiResponse.Fail("Mode must be 'trainer' or 'full_mock'."));
        if (request.InputMode is not ("text" or "voice" or "mixed")) return BadRequest(ApiResponse.Fail("InputMode must be 'text', 'voice', or 'mixed'."));

        string? bookTitle = null;
        if (request.BookId.HasValue)
        {
            var book = await _db.Books.AsNoTracking().FirstOrDefaultAsync(b => b.Id == request.BookId.Value && !b.IsDeleted);
            if (book is null) return NotFound(ApiResponse.Fail("Book not found.", 404));
            bookTitle = book.Title;
        }

        var attemptNo = await _db.AiInterviewSessions.CountAsync(s => s.UserId == userId.Value && s.BookId == request.BookId) + 1;
        var session = new AiInterviewSession
        {
            UserId = userId.Value,
            BookId = request.BookId,
            Mode = request.Mode,
            InputMode = request.InputMode,
            AttemptNumber = attemptNo,
            Status = "active",
            ModelProvider = _ai.ProviderName,
            ModelName = _ai.ModelName,
            ModelVersion = _ai.ModelVersion,
            PromptTemplateVersion = _ai.PromptTemplateVersion,
            StartedAt = DateTime.UtcNow
        };
        _db.AiInterviewSessions.Add(session);
        await _db.SaveChangesAsync();

        var generated = _ai.GenerateQuestions(bookTitle, request.Mode);
        var questions = new List<AiInterviewQuestion>();
        for (var i = 0; i < generated.Count; i++)
        {
            var q = new AiInterviewQuestion
            {
                AiSessionId = session.Id,
                SequenceNo = i + 1,
                RubricDimension = generated[i].Dimension,
                QuestionText = generated[i].Question,
                CreatedAt = DateTime.UtcNow
            };
            questions.Add(q);
            _db.AiInterviewQuestions.Add(q);
        }
        await _db.SaveChangesAsync();

        return StatusCode(201, ApiResponse<AiSessionStartDto>.Created(
            new AiSessionStartDto { Session = session, Questions = questions },
            "AI interview session started."));
    }

    [HttpGet("sessions/my")]
    [ProducesResponseType(typeof(ApiResponse<List<AiInterviewSession>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetMySessions()
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized(ApiResponse.Fail("Invalid token.", 401));
        var rows = await _db.AiInterviewSessions.AsNoTracking()
            .Where(s => s.UserId == userId.Value).OrderByDescending(s => s.StartedAt).ToListAsync();
        return Ok(ApiResponse<List<AiInterviewSession>>.Ok(rows));
    }

    [HttpGet("sessions/{id:long}")]
    [ProducesResponseType(typeof(ApiResponse<AiSessionDetailDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetSession(long id)
    {
        var session = await _db.AiInterviewSessions.AsNoTracking().FirstOrDefaultAsync(s => s.Id == id);
        if (session is null) return NotFound(ApiResponse.Fail("AI session not found.", 404));

        var questions = await _db.AiInterviewQuestions.AsNoTracking().Where(q => q.AiSessionId == id).OrderBy(q => q.SequenceNo).ToListAsync();
        var answers = await _db.AiInterviewAnswers.AsNoTracking().Where(a => a.AiSessionId == id).ToListAsync();
        var messages = await _db.AiMessages.AsNoTracking().Where(m => m.AiSessionId == id).OrderBy(m => m.CreatedAt).ToListAsync();
        var eval = await _db.AiEvaluations.AsNoTracking().Where(e => e.AiSessionId == id && e.IsLatest).FirstOrDefaultAsync();
        var scores = eval is null ? [] : await _db.AiEvaluationScores.AsNoTracking().Where(sc => sc.AiEvaluationId == eval.Id).ToListAsync();
        var plan = eval is null ? null : await _db.AiImprovementPlans.AsNoTracking().FirstOrDefaultAsync(p => p.AiEvaluationId == eval.Id);
        var recs = plan is null ? [] : await _db.AiRecommendations.AsNoTracking().Where(r => r.PlanId == plan.Id).OrderBy(r => r.PriorityOrder).ToListAsync();

        return Ok(ApiResponse<AiSessionDetailDto>.Ok(new AiSessionDetailDto
        {
            Session = session, Questions = questions, Answers = answers, Messages = messages,
            Evaluation = eval, Scores = scores, ImprovementPlan = plan, Recommendations = recs
        }));
    }

    [HttpPost("sessions/{id:long}/answers")]
    [ProducesResponseType(typeof(ApiResponse<AiInterviewAnswer>), StatusCodes.Status200OK)]
    public async Task<IActionResult> SubmitAnswer(long id, [FromBody] SubmitAiAnswerRequest request)
    {
        var session = await _db.AiInterviewSessions.FindAsync(id);
        if (session is null) return NotFound(ApiResponse.Fail("AI session not found.", 404));
        if (string.IsNullOrWhiteSpace(request.AnswerText)) return BadRequest(ApiResponse.Fail("AnswerText is required."));

        var q = await _db.AiInterviewQuestions.FirstOrDefaultAsync(x => x.Id == request.QuestionId && x.AiSessionId == id);
        if (q is null) return NotFound(ApiResponse.Fail("Question not found in this session.", 404));

        var existing = await _db.AiInterviewAnswers.FirstOrDefaultAsync(a => a.QuestionId == q.Id);
        if (existing is null)
        {
            existing = new AiInterviewAnswer
            {
                AiSessionId = id,
                QuestionId = q.Id,
                AnswerText = request.AnswerText.Trim(),
                TranscriptConfidence = request.TranscriptConfidence,
                ResponseTimeSeconds = request.ResponseTimeSeconds,
                CreatedAt = DateTime.UtcNow
            };
            _db.AiInterviewAnswers.Add(existing);
        }
        else
        {
            existing.AnswerText = request.AnswerText.Trim();
            existing.TranscriptConfidence = request.TranscriptConfidence;
            existing.ResponseTimeSeconds = request.ResponseTimeSeconds;
        }
        await _db.SaveChangesAsync();
        return Ok(ApiResponse<AiInterviewAnswer>.Ok(existing, "Answer recorded."));
    }

    [HttpPost("sessions/{id:long}/messages")]
    [ProducesResponseType(typeof(ApiResponse<AiMessage>), StatusCodes.Status201Created)]
    public async Task<IActionResult> SendMessage(long id, [FromBody] SendAiMessageRequest request)
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized(ApiResponse.Fail("Invalid token.", 401));
        var session = await _db.AiInterviewSessions.FindAsync(id);
        if (session is null) return NotFound(ApiResponse.Fail("AI session not found.", 404));
        if (string.IsNullOrWhiteSpace(request.Content)) return BadRequest(ApiResponse.Fail("Content is required."));

        var msg = new AiMessage
        {
            UserId = userId.Value,
            BookId = session.BookId,
            AiSessionId = id,
            Role = "user",
            PromptAction = request.PromptAction,
            Content = request.Content.Trim(),
            CreatedAt = DateTime.UtcNow
        };
        _db.AiMessages.Add(msg);
        await _db.SaveChangesAsync();
        return StatusCode(201, ApiResponse<AiMessage>.Created(msg, "Message saved."));
    }

    [HttpPost("sessions/{id:long}/evaluate")]
    [ProducesResponseType(typeof(ApiResponse<AiEvaluationResultDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> EvaluateSession(long id)
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized(ApiResponse.Fail("Invalid token.", 401));

        var session = await _db.AiInterviewSessions.FindAsync(id);
        if (session is null) return NotFound(ApiResponse.Fail("AI session not found.", 404));

        var bookTitle = session.BookId.HasValue
            ? await _db.Books.AsNoTracking().Where(b => b.Id == session.BookId.Value).Select(b => b.Title).FirstOrDefaultAsync()
            : null;
        var questions = await _db.AiInterviewQuestions.AsNoTracking().Where(q => q.AiSessionId == id).ToListAsync();
        var answers = await _db.AiInterviewAnswers.AsNoTracking().Where(a => a.AiSessionId == id).ToListAsync();
        var pairs = questions.Select(q => (q.RubricDimension, answers.FirstOrDefault(a => a.QuestionId == q.Id)?.AnswerText ?? string.Empty)).ToList();

        var sw = System.Diagnostics.Stopwatch.StartNew();
        var result = await _ai.EvaluateAsync(bookTitle, pairs, HttpContext.RequestAborted);
        sw.Stop();

        _db.AiRequestLogs.Add(new AiRequestLog
        {
            UserId = userId.Value,
            AiSessionId = id,
            OperationType = "evaluate_session",
            ModelProvider = result.Provider,
            ModelName = result.ModelName,
            ModelVersion = result.ModelVersion,
            PromptTemplateVersion = result.PromptTemplateVersion,
            AttemptNo = 1,
            RequestStatus = "success",
            LatencyMs = (int)sw.ElapsedMilliseconds,
            CreatedAt = DateTime.UtcNow
        });

        var prevLatest = await _db.AiEvaluations.Where(e => e.AiSessionId == id && e.IsLatest).ToListAsync();
        foreach (var old in prevLatest) old.IsLatest = false;
        var version = prevLatest.Count == 0 ? 1 : prevLatest.Max(e => e.EvaluationVersion) + 1;

        var eval = new AiEvaluation
        {
            AiSessionId = id,
            EvaluationVersion = version,
            IsLatest = true,
            OverallScore = result.OverallScore,
            DiagnosticSummary = result.DiagnosticSummary,
            ModelProvider = result.Provider,
            ModelName = result.ModelName,
            ModelVersion = result.ModelVersion,
            PromptTemplateVersion = result.PromptTemplateVersion,
            EvaluationStatus = "completed",
            EvaluatedAt = DateTime.UtcNow
        };
        _db.AiEvaluations.Add(eval);
        session.Status = "completed";
        session.EndedAt = DateTime.UtcNow;
        session.DurationSeconds = (int)Math.Max(0, (session.EndedAt.Value - session.StartedAt).TotalSeconds);
        await _db.SaveChangesAsync();

        var scoreEntities = result.Scores.Select(s => new AiEvaluationScore
        {
            AiEvaluationId = eval.Id,
            DimensionCode = s.DimensionCode,
            Score = s.Score,
            MaxScore = s.MaxScore,
            FeedbackNotes = s.Feedback
        }).ToList();
        _db.AiEvaluationScores.AddRange(scoreEntities);

        var plan = new AiImprovementPlan
        {
            AiEvaluationId = eval.Id,
            UserId = userId.Value,
            SummaryNotes = result.ImprovementSummary,
            ModelVersion = result.ModelVersion,
            PromptTemplateVersion = result.PromptTemplateVersion,
            CreatedAt = DateTime.UtcNow
        };
        _db.AiImprovementPlans.Add(plan);
        await _db.SaveChangesAsync();

        var recEntities = result.Recommendations.Select((r, idx) => new AiRecommendation
        {
            PlanId = plan.Id,
            RecommendationType = r.Type,
            Title = r.Title,
            Description = r.Description,
            PriorityOrder = idx + 1
        }).ToList();
        _db.AiRecommendations.AddRange(recEntities);
        await _db.SaveChangesAsync();

        return Ok(ApiResponse<AiEvaluationResultDto>.Ok(new AiEvaluationResultDto
        {
            Evaluation = eval, Scores = scoreEntities, ImprovementPlan = plan, Recommendations = recEntities
        }, "Practice evaluation generated."));
    }

    private long? GetUserId()
    {
        var claim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        return claim is not null && long.TryParse(claim, out var id) ? id : null;
    }
}
