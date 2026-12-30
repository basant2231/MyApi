using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MyApi.Data;
using MyApi.Models;
using MyApi.Models.DTOs;
using MyApi.Services;

namespace MyApi.Controllers;

/// <summary>
/// Post-registration onboarding endpoints backing:
///   1. `اختيار الفئة` (Choose Category — 4 styled cards: طالب، طالب جامعي، مؤسسة، معلم)
///   2. `اختر اهتماماتك` (Choose Interests — curated 3x3 grid of 9 domains, min 3 or Skip)
/// </summary>
[ApiController]
[Route("api")]
[Tags("Onboarding")]
[Produces("application/json")]
public class OnboardingController : ControllerBase
{
    private readonly AppDbContext _db;

    public OnboardingController(AppDbContext db) => _db = db;

    /// <summary>
    /// Returns the 4 styled competition category cards and the 9 curated onboarding interest domains
    /// with live approved book counts. Enriches `isSelected` when authenticated.
    /// </summary>
    [HttpGet("onboarding/options")]
    [ProducesResponseType(typeof(ApiResponse<OnboardingOptionsResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetOptions()
    {
        var userId = GetUserId();
        long? selectedCategoryId = null;
        var selectedInterestIds = new HashSet<long>();

        if (userId.HasValue)
        {
            selectedCategoryId = await _db.Users.AsNoTracking()
                .Where(u => u.Id == userId.Value)
                .Select(u => u.SelectedCategoryId)
                .FirstOrDefaultAsync();

            selectedInterestIds = (await _db.UserInterests.AsNoTracking()
                .Where(ui => ui.UserId == userId.Value)
                .Select(ui => ui.CategoryId)
                .ToListAsync()).ToHashSet();
        }

        var activeSeasonId = await _db.CompetitionSeasons.AsNoTracking()
            .OrderByDescending(s => s.Status == "open").ThenByDescending(s => s.StartDate)
            .Select(s => (long?)s.Id)
            .FirstOrDefaultAsync();

        var quotaMap = activeSeasonId.HasValue
            ? await _db.CompetitionQuotas.AsNoTracking()
                .Where(q => q.SeasonId == activeSeasonId.Value)
                .ToDictionaryAsync(q => q.CategoryId, q => (int?)q.RequiredBooksCount)
            : new Dictionary<long, int?>();

        var catRows = await _db.CompetitionCategories.AsNoTracking()
            .Where(c => c.IsActive)
            .OrderBy(c => c.DisplayOrder).ThenBy(c => c.Id)
            .ToListAsync();

        var categoryCards = catRows.Select(c => new OnboardingCategoryCardDto
        {
            Id = c.Id,
            Code = c.Code,
            NameAr = c.NameAr,
            NameEn = c.NameEn,
            CardTitleAr = c.CardTitleAr ?? c.NameAr,
            CardSubtitleAr = c.CardSubtitleAr ?? c.NameEn,
            AccentColor = c.AccentColor,
            IconKey = c.IconKey,
            DisplayOrder = c.DisplayOrder,
            MinAge = c.MinAge,
            MaxAge = c.MaxAge,
            RequiredBooksCount = quotaMap.GetValueOrDefault(c.Id),
            IsSelected = selectedCategoryId == c.Id
        }).ToList();

        var interestCats = await _db.Categories.AsNoTracking()
            .Include(c => c.IconAsset)
            .Where(c => c.IsVisible && c.IsOnboardingInterest)
            .OrderBy(c => c.OnboardingOrder ?? 99).ThenBy(c => c.Id)
            .ToListAsync();

        var bookCounts = await _db.BookCategories.AsNoTracking()
            .Where(bc => !bc.Book.IsDeleted && bc.Book.ApprovalStatus == "approved")
            .GroupBy(bc => bc.CategoryId)
            .Select(g => new { g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.Key, x => x.Count);

        var interestOptions = interestCats.Select(c =>
        {
            var cnt = bookCounts.GetValueOrDefault(c.Id);
            return new OnboardingInterestOptionDto
            {
                CategoryId = c.Id,
                Slug = c.Slug,
                NameAr = c.NameAr ?? c.Name,
                NameEn = c.NameEn ?? c.Name,
                IconUrl = c.IconAsset?.Url,
                RouteTarget = c.RouteTarget ?? "/sections/library",
                BookCount = cnt,
                BookCountLabel = OnboardingHelper.FormatArabicBookCountLabel(cnt),
                OnboardingOrder = c.OnboardingOrder ?? 99,
                IsSelected = selectedInterestIds.Contains(c.Id)
            };
        }).ToList();

        return Ok(ApiResponse<OnboardingOptionsResponse>.Ok(new OnboardingOptionsResponse
        {
            MinInterestsRequired = OnboardingHelper.MinInterestsRequired,
            CanSkipInterests = true,
            Categories = categoryCards,
            Interests = interestOptions
        }));
    }

    /// <summary>
    /// Current user's onboarding progress (`choose_category` -> `choose_interests` -> `complete`).
    /// </summary>
    [Authorize]
    [HttpGet("onboarding/status")]
    [ProducesResponseType(typeof(ApiResponse<OnboardingStatusResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetStatus()
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized(ApiResponse.Fail("Invalid token.", 401));

        var user = await _db.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == userId.Value);
        if (user is null) return NotFound(ApiResponse.Fail("User not found.", 404));

        return Ok(ApiResponse<OnboardingStatusResponse>.Ok(await BuildStatusAsync(user)));
    }

    /// <summary>
    /// Save the user's chosen competition category (`اختيار الفئة` -> `إختيار`).
    /// </summary>
    [Authorize]
    [HttpPut("profile/category")]
    [ProducesResponseType(typeof(ApiResponse<OnboardingStatusResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> SelectCategory([FromBody] SelectCategoryRequest request)
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized(ApiResponse.Fail("Invalid token.", 401));

        var user = await _db.Users.FindAsync(userId.Value);
        if (user is null) return NotFound(ApiResponse.Fail("User not found.", 404));

        var category = await _db.CompetitionCategories.AsNoTracking()
            .FirstOrDefaultAsync(c => c.Id == request.CategoryId && c.IsActive);
        if (category is null)
            return NotFound(ApiResponse.Fail("Competition category not found.", 404));

        if (user.DateOfBirth is DateOnly dob && (category.MinAge.HasValue || category.MaxAge.HasValue))
        {
            var today = ReaderMetricsHelper.GetCairoToday();
            var age = today.Year - dob.Year - (today < dob.AddYears(today.Year - dob.Year) ? 1 : 0);
            if (category.MinAge.HasValue && age < category.MinAge.Value)
                return BadRequest(ApiResponse.Fail($"Category '{category.NameEn}' requires minimum age {category.MinAge.Value} (current age: {age})."));
            if (category.MaxAge.HasValue && age > category.MaxAge.Value)
                return BadRequest(ApiResponse.Fail($"Category '{category.NameEn}' requires maximum age {category.MaxAge.Value} (current age: {age})."));
        }

        user.SelectedCategoryId = category.Id;
        var interestsCount = await _db.UserInterests.CountAsync(ui => ui.UserId == userId.Value);
        if (OnboardingHelper.IsCompleted(user.SelectedCategoryId, interestsCount, user.InterestsSkipped))
            user.OnboardingCompletedAt ??= DateTime.UtcNow;
        user.UpdatedAt = DateTime.UtcNow;

        await _db.SaveChangesAsync();
        return Ok(ApiResponse<OnboardingStatusResponse>.Ok(await BuildStatusAsync(user), "Category selected."));
    }

    /// <summary>
    /// Skip selecting reading interests (`اختر اهتماماتك` -> `تخطي`).
    /// Users can always pick or update interests later from Settings.
    /// </summary>
    [Authorize]
    [HttpPost("profile/interests/skip")]
    [ProducesResponseType(typeof(ApiResponse<OnboardingStatusResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> SkipInterests()
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized(ApiResponse.Fail("Invalid token.", 401));

        var user = await _db.Users.FindAsync(userId.Value);
        if (user is null) return NotFound(ApiResponse.Fail("User not found.", 404));

        user.InterestsSkipped = true;
        if (user.SelectedCategoryId.HasValue)
            user.OnboardingCompletedAt ??= DateTime.UtcNow;
        user.UpdatedAt = DateTime.UtcNow;

        await _db.SaveChangesAsync();
        return Ok(ApiResponse<OnboardingStatusResponse>.Ok(await BuildStatusAsync(user), "Interests step skipped."));
    }

    private async Task<OnboardingStatusResponse> BuildStatusAsync(User user)
    {
        var interestsCount = await _db.UserInterests.AsNoTracking().CountAsync(ui => ui.UserId == user.Id);
        CompetitionCategory? cat = null;
        if (user.SelectedCategoryId.HasValue)
            cat = await _db.CompetitionCategories.AsNoTracking().FirstOrDefaultAsync(c => c.Id == user.SelectedCategoryId.Value);

        var next = OnboardingHelper.ResolveNextStep(user.SelectedCategoryId, interestsCount, user.InterestsSkipped);
        return new OnboardingStatusResponse
        {
            SelectedCategoryId = user.SelectedCategoryId,
            SelectedCategoryCode = cat?.Code,
            SelectedCategoryTitleAr = cat?.CardTitleAr ?? cat?.NameAr,
            InterestsCount = interestsCount,
            InterestsSkipped = user.InterestsSkipped,
            OnboardingCompleted = next == "complete",
            OnboardingCompletedAt = user.OnboardingCompletedAt,
            NextStep = next,
            MinInterestsRequired = OnboardingHelper.MinInterestsRequired,
            CanSkipInterests = true
        };
    }

    private long? GetUserId()
    {
        var claim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        return claim is not null && long.TryParse(claim, out var id) ? id : null;
    }
}
