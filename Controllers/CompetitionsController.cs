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
public class CompetitionsController : ControllerBase
{
    private readonly AppDbContext _db;

    public CompetitionsController(AppDbContext db) => _db = db;

    [HttpGet("categories")]
    [ProducesResponseType(typeof(ApiResponse<List<CompetitionCategory>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetCategories()
        => Ok(ApiResponse<List<CompetitionCategory>>.Ok(
            await _db.CompetitionCategories.AsNoTracking().Where(c => c.IsActive).OrderBy(c => c.Id).ToListAsync()));

    [HttpGet("winners")]
    [ProducesResponseType(typeof(ApiResponse<List<CompetitionWinner>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetHallOfFame([FromQuery] long? seasonId = null, [FromQuery] long? categoryId = null)
    {
        var q = _db.CompetitionWinners.AsNoTracking().Include(w => w.WinningBooks).AsQueryable();
        if (seasonId.HasValue) q = q.Where(w => w.SeasonId == seasonId.Value);
        if (categoryId.HasValue) q = q.Where(w => w.CategoryId == categoryId.Value);
        return Ok(ApiResponse<List<CompetitionWinner>>.Ok(
            await q.OrderBy(w => w.RankPosition).ThenByDescending(w => w.AwardedAt).ToListAsync()));
    }

    [Authorize]
    [HttpPost("register")]
    [ProducesResponseType(typeof(ApiResponse<RegisterCompetitionResultDto>), StatusCodes.Status201Created)]
    public async Task<IActionResult> Register([FromBody] RegisterCompetitionRequest request)
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized(ApiResponse.Fail("Invalid token.", 401));

        var season = await _db.CompetitionSeasons.FindAsync(request.SeasonId);
        if (season is null) return NotFound(ApiResponse.Fail("Competition season not found.", 404));
        if (season.Status != "open") return BadRequest(ApiResponse.Fail("Registration is not open for this season."));

        if (await _db.CompetitionRegistrations.AnyAsync(r => r.SeasonId == request.SeasonId && r.UserId == userId.Value))
            return BadRequest(ApiResponse.Fail("You are already registered in this season."));

        if (!await _db.CompetitionCategories.AnyAsync(c => c.Id == request.CategoryId && c.IsActive))
            return BadRequest(ApiResponse.Fail("Invalid competition category."));

        if (!await _db.Governorates.AnyAsync(g => g.Id == request.GovernorateId))
            return BadRequest(ApiResponse.Fail("Invalid governorate."));

        var firstStage = await _db.CompetitionStages
            .Where(s => s.SeasonId == request.SeasonId)
            .OrderBy(s => s.StageOrder)
            .FirstOrDefaultAsync();
        if (firstStage is null) return BadRequest(ApiResponse.Fail("Season has no stages configured."));

        var reg = new CompetitionRegistration
        {
            SeasonId = request.SeasonId,
            UserId = userId.Value,
            CategoryId = request.CategoryId,
            GovernorateId = request.GovernorateId,
            InstitutionId = request.InstitutionId,
            EligibilityStatus = "pending",
            CurrentStageId = firstStage.Id,
            Status = "active",
            Version = 1,
            RegisteredAt = DateTime.UtcNow
        };
        _db.CompetitionRegistrations.Add(reg);
        await _db.SaveChangesAsync();

        var portfolio = new CompetitionSubmission
        {
            RegistrationId = reg.Id,
            SeasonId = reg.SeasonId,
            UserId = userId.Value,
            CategoryId = reg.CategoryId,
            CurrentStageId = firstStage.Id,
            DossierStatus = "draft",
            Version = 1,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };
        _db.CompetitionSubmissions.Add(portfolio);
        await _db.SaveChangesAsync();

        return StatusCode(201, ApiResponse<RegisterCompetitionResultDto>.Created(
            new RegisterCompetitionResultDto { Registration = reg, PortfolioId = portfolio.Id },
            "Registered for competition season."));
    }

    [Authorize]
    [HttpGet("my")]
    [ProducesResponseType(typeof(ApiResponse<List<CompetitionRegistration>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetMyRegistrations()
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized(ApiResponse.Fail("Invalid token.", 401));
        var rows = await _db.CompetitionRegistrations.AsNoTracking()
            .Where(r => r.UserId == userId.Value).OrderByDescending(r => r.RegisteredAt).ToListAsync();
        return Ok(ApiResponse<List<CompetitionRegistration>>.Ok(rows));
    }

    [Authorize]
    [HttpGet("portfolio")]
    [ProducesResponseType(typeof(ApiResponse<CompetitionSubmission>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetPortfolio([FromQuery] long? seasonId = null)
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized(ApiResponse.Fail("Invalid token.", 401));

        var q = _db.CompetitionSubmissions.AsNoTracking()
            .Include(p => p.Items)
            .Where(p => p.UserId == userId.Value);
        if (seasonId.HasValue) q = q.Where(p => p.SeasonId == seasonId.Value);

        var portfolio = await q.OrderByDescending(p => p.CreatedAt).FirstOrDefaultAsync();
        if (portfolio is null) return NotFound(ApiResponse.Fail("No competition portfolio found. Register for a season first.", 404));
        return Ok(ApiResponse<CompetitionSubmission>.Ok(portfolio));
    }

    [Authorize]
    [HttpPost("portfolio/items")]
    [ProducesResponseType(typeof(ApiResponse<CompetitionSubmissionItem>), StatusCodes.Status201Created)]
    public async Task<IActionResult> AddPortfolioItem([FromBody] AddPortfolioItemRequest request)
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized(ApiResponse.Fail("Invalid token.", 401));
        if (string.IsNullOrWhiteSpace(request.SummaryText))
            return BadRequest(ApiResponse.Fail("SummaryText is required."));

        var portfolio = await _db.CompetitionSubmissions.Include(p => p.Items)
            .Where(p => p.UserId == userId.Value)
            .OrderByDescending(p => p.CreatedAt)
            .FirstOrDefaultAsync();
        if (portfolio is null) return NotFound(ApiResponse.Fail("No active competition portfolio found.", 404));
        if (portfolio.DossierStatus is "submitted" or "locked" or "approved")
            return BadRequest(ApiResponse.Fail($"Portfolio is '{portfolio.DossierStatus}' and cannot be modified."));

        var book = await _db.Books.FirstOrDefaultAsync(b => b.Id == request.BookId && !b.IsDeleted);
        if (book is null) return NotFound(ApiResponse.Fail("Book not found.", 404));

        // Ensure composite FK (user_id, book_id) -> user_books exists
        if (!await _db.UserBooks.AnyAsync(ub => ub.UserId == userId.Value && ub.BookId == request.BookId))
        {
            _db.UserBooks.Add(new UserBook
            {
                UserId = userId.Value,
                BookId = request.BookId,
                ReadStatus = "finished",
                StartDate = DateTime.UtcNow,
                EndDate = DateTime.UtcNow,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            });
            await _db.SaveChangesAsync();
        }

        if (portfolio.Items.Any(i => i.BookId == request.BookId))
            return BadRequest(ApiResponse.Fail("This book is already in your portfolio."));

        var wordCount = request.SummaryText.Trim().Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries).Length;
        var item = new CompetitionSubmissionItem
        {
            PortfolioId = portfolio.Id,
            UserId = userId.Value,
            BookId = request.BookId,
            BookSubmissionId = request.BookSubmissionId,
            SummaryText = request.SummaryText.Trim(),
            WordCount = wordCount,
            VerificationStatus = "pending",
            Version = 1,
            AddedAt = DateTime.UtcNow
        };
        _db.CompetitionSubmissionItems.Add(item);
        portfolio.BooksSubmittedCount = portfolio.Items.Count + 1;
        portfolio.PagesSubmittedCount += book.PageCount ?? 0;
        portfolio.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();

        return StatusCode(201, ApiResponse<CompetitionSubmissionItem>.Created(item, "Book added to competition portfolio."));
    }

    [Authorize]
    [HttpPost("portfolio/submit")]
    [ProducesResponseType(typeof(ApiResponse<CompetitionSubmission>), StatusCodes.Status200OK)]
    public async Task<IActionResult> SubmitPortfolio()
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized(ApiResponse.Fail("Invalid token.", 401));

        var portfolio = await _db.CompetitionSubmissions.Include(p => p.Items)
            .Where(p => p.UserId == userId.Value)
            .OrderByDescending(p => p.CreatedAt)
            .FirstOrDefaultAsync();
        if (portfolio is null) return NotFound(ApiResponse.Fail("No portfolio found.", 404));
        if (portfolio.Items.Count == 0) return BadRequest(ApiResponse.Fail("Add at least one book before submitting your portfolio."));
        if (portfolio.DossierStatus != "draft") return BadRequest(ApiResponse.Fail($"Portfolio is already '{portfolio.DossierStatus}'."));

        portfolio.DossierStatus = "submitted";
        portfolio.SubmittedAt = DateTime.UtcNow;
        portfolio.Version++;
        portfolio.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();

        return Ok(ApiResponse<CompetitionSubmission>.Ok(portfolio, "Competition portfolio submitted for review."));
    }

    private long? GetUserId()
    {
        var claim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        return claim is not null && long.TryParse(claim, out var id) ? id : null;
    }
}
