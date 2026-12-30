using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MyApi.Data;
using MyApi.Models;
using MyApi.Models.DTOs;

namespace MyApi.Controllers;

[ApiController]
[Route("api")]
[Tags("Engagement")]
[Authorize]
[Produces("application/json")]
public class EngagementController : ControllerBase
{
    private readonly AppDbContext _db;

    public EngagementController(AppDbContext db) => _db = db;

    [HttpGet("achievements")]
    [ProducesResponseType(typeof(ApiResponse<List<AchievementProgressDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAchievements()
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized(ApiResponse.Fail("Invalid token.", 401));

        var badges = await _db.Achievements.AsNoTracking()
            .Include(a => a.Requirements)
            .Where(a => a.IsActive)
            .OrderBy(a => a.Id)
            .ToListAsync();

        var progress = await _db.UserAchievements.AsNoTracking()
            .Where(ua => ua.UserId == userId.Value)
            .ToDictionaryAsync(ua => ua.AchievementId);

        var result = badges.Select(b =>
        {
            progress.TryGetValue(b.Id, out var up);
            var target = b.Requirements.FirstOrDefault()?.TargetValue ?? 1;
            return new AchievementProgressDto
            {
                Id = b.Id, Code = b.Code, Name = b.Name, Description = b.Description,
                Category = b.Category, XpReward = b.XpReward,
                TargetValue = target,
                ProgressValue = up?.ProgressValue ?? 0,
                IsUnlocked = up?.IsUnlocked ?? false,
                UnlockedAt = up?.UnlockedAt
            };
        }).ToList();
        return Ok(ApiResponse<List<AchievementProgressDto>>.Ok(result));
    }

    [HttpGet("challenges")]
    [ProducesResponseType(typeof(ApiResponse<List<ChallengeProgressDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetChallenges()
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized(ApiResponse.Fail("Invalid token.", 401));

        var challenges = await _db.ReadingChallenges.AsNoTracking().OrderBy(c => c.StartDate).ThenBy(c => c.Id).ToListAsync();
        var progress = await _db.UserChallenges.AsNoTracking()
            .Where(uc => uc.UserId == userId.Value)
            .ToDictionaryAsync(uc => uc.ChallengeId);

        var result = challenges.Select(c =>
        {
            progress.TryGetValue(c.Id, out var uc);
            return new ChallengeProgressDto
            {
                Id = c.Id, Name = c.Name, Description = c.Description,
                ChallengeCadence = c.ChallengeCadence, StartDate = c.StartDate, EndDate = c.EndDate,
                Goal = c.Goal, TargetBooks = c.TargetBooks, TargetPages = c.TargetPages, BonusXp = c.BonusXp,
                BooksCompleted = uc?.BooksCompleted ?? 0,
                PagesRead = uc?.PagesRead ?? 0,
                CompletionPercentage = uc?.CompletionPercentage ?? 0,
                CompletedAt = uc?.CompletedAt
            };
        }).ToList();
        return Ok(ApiResponse<List<ChallengeProgressDto>>.Ok(result));
    }

    [HttpPost("challenges/{id:long}/progress")]
    [ProducesResponseType(typeof(ApiResponse<UserChallenge>), StatusCodes.Status200OK)]
    public async Task<IActionResult> UpdateChallengeProgress(long id, [FromBody] UpdateChallengeProgressRequest request)
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized(ApiResponse.Fail("Invalid token.", 401));
        if (request.BooksDelta < 0 || request.PagesDelta < 0)
            return BadRequest(ApiResponse.Fail("Deltas must be non-negative."));

        var ch = await _db.ReadingChallenges.FindAsync(id);
        if (ch is null) return NotFound(ApiResponse.Fail("Challenge not found.", 404));

        var uc = await _db.UserChallenges.FindAsync(userId.Value, id);
        var wasCompleted = uc?.CompletedAt is not null;
        if (uc is null)
        {
            uc = new UserChallenge { UserId = userId.Value, ChallengeId = id, LastUpdated = DateTime.UtcNow };
            _db.UserChallenges.Add(uc);
        }

        uc.BooksCompleted += request.BooksDelta;
        uc.PagesRead += request.PagesDelta;

        var bookPct = ch.TargetBooks is > 0 ? Math.Min(100.0, uc.BooksCompleted * 100.0 / ch.TargetBooks.Value) : (double?)null;
        var pagePct = ch.TargetPages is > 0 ? Math.Min(100.0, uc.PagesRead * 100.0 / ch.TargetPages.Value) : (double?)null;
        uc.CompletionPercentage = Math.Round(Math.Max(bookPct ?? 0, pagePct ?? 0), 1);
        uc.LastUpdated = DateTime.UtcNow;

        if (!wasCompleted && uc.CompletionPercentage >= 100.0)
        {
            uc.CompletedAt = DateTime.UtcNow;
            await AwardPointsAsync(userId.Value, ch.BonusXp, "challenge_completed", "reading_challenge", ch.Id, $"Completed {ch.Name}");
        }

        await _db.SaveChangesAsync();
        return Ok(ApiResponse<UserChallenge>.Ok(uc, uc.CompletedAt is not null && !wasCompleted ? "Challenge completed! Bonus XP awarded." : "Challenge progress updated."));
    }

    [HttpGet("activity/streak")]
    [ProducesResponseType(typeof(ApiResponse<StreakStatusDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetStreak()
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized(ApiResponse.Fail("Invalid token.", 401));

        var streak = await _db.UserStreaks.AsNoTracking().FirstOrDefaultAsync(s => s.UserId == userId.Value)
            ?? new UserStreak { UserId = userId.Value };
        var since = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(-30));
        var calendar = await _db.UserDailyActivities.AsNoTracking()
            .Where(a => a.UserId == userId.Value && a.ActivityDate >= since)
            .OrderByDescending(a => a.ActivityDate)
            .ToListAsync();

        return Ok(ApiResponse<StreakStatusDto>.Ok(new StreakStatusDto { Streak = streak, RecentActivity = calendar }));
    }

    [HttpPost("activity/log")]
    [ProducesResponseType(typeof(ApiResponse<LoggedActivityDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> LogActivity([FromBody] LogReadingActivityRequest request)
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized(ApiResponse.Fail("Invalid token.", 401));
        if (request.MinutesRead < 0 || request.PagesRead < 0 || request.SessionsCount < 0)
            return BadRequest(ApiResponse.Fail("Activity values must be non-negative."));

        var date = request.ActivityDate ?? MyApi.Services.ReaderMetricsHelper.GetCairoToday();
        var activity = await _db.UserDailyActivities.FindAsync(userId.Value, date);
        if (activity is null)
        {
            activity = new UserDailyActivity
            {
                UserId = userId.Value,
                ActivityDate = date,
                MinutesRead = request.MinutesRead,
                PagesRead = request.PagesRead,
                SessionsCount = request.SessionsCount,
                GoalMet = request.PagesRead >= 35 || request.MinutesRead >= 20,
                UpdatedAt = DateTime.UtcNow
            };
            _db.UserDailyActivities.Add(activity);
        }
        else
        {
            activity.MinutesRead += request.MinutesRead;
            activity.PagesRead += request.PagesRead;
            activity.SessionsCount += request.SessionsCount;
            activity.GoalMet = activity.GoalMet || activity.PagesRead >= 35 || activity.MinutesRead >= 20;
            activity.UpdatedAt = DateTime.UtcNow;
        }

        // Update streak counter
        var streak = await _db.UserStreaks.FindAsync(userId.Value);
        if (streak is null)
        {
            streak = new UserStreak
            {
                UserId = userId.Value,
                CurrentStreakDays = 1,
                LongestStreakDays = 1,
                LastActiveDate = date,
                StreakStartedDate = date,
                UpdatedAt = DateTime.UtcNow
            };
            _db.UserStreaks.Add(streak);
        }
        else if (streak.LastActiveDate is null || date > streak.LastActiveDate.Value)
        {
            if (streak.LastActiveDate.HasValue && date == streak.LastActiveDate.Value.AddDays(1))
                streak.CurrentStreakDays++;
            else
            {
                streak.CurrentStreakDays = 1;
                streak.StreakStartedDate = date;
            }
            streak.LastActiveDate = date;
            if (streak.CurrentStreakDays > streak.LongestStreakDays)
                streak.LongestStreakDays = streak.CurrentStreakDays;
            streak.UpdatedAt = DateTime.UtcNow;
        }

        var xpEarned = Math.Min(50, Math.Max(5, request.PagesRead / 2));
        await AwardPointsAsync(userId.Value, xpEarned, "daily_reading", "user_daily_activity", null, $"Logged {request.PagesRead} pages on {date}");
        await _db.SaveChangesAsync();

        // Check streak badge unlocks
        await EvaluateStreakBadgesAsync(userId.Value, streak.CurrentStreakDays);
        await _db.SaveChangesAsync();

        return Ok(ApiResponse<LoggedActivityDto>.Ok(
            new LoggedActivityDto { Activity = activity, Streak = streak, XpEarned = xpEarned },
            "Reading activity logged."));
    }

    [HttpGet("activity/points")]
    [ProducesResponseType(typeof(ApiResponse<PointsHistoryDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetPointsHistory()
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized(ApiResponse.Fail("Invalid token.", 401));

        var user = await _db.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == userId.Value);
        var tx = await _db.PointTransactions.AsNoTracking()
            .Where(p => p.UserId == userId.Value)
            .OrderByDescending(p => p.CreatedAt)
            .Take(50)
            .ToListAsync();
        return Ok(ApiResponse<PointsHistoryDto>.Ok(
            new PointsHistoryDto { Balance = user?.Points ?? 0, Tier = user?.TierLevel, Transactions = tx }));
    }

    private async Task AwardPointsAsync(long userId, int delta, string reason, string? refType, long? refId, string notes)
    {
        if (delta <= 0) return;
        var user = await _db.Users.FindAsync(userId);
        if (user is null) return;
        user.Points += delta;
        user.LevelNumber = Math.Max(1, (user.Points / 500) + 1);
        var thresholds = await _db.TierThresholds.AsNoTracking().OrderBy(t => t.MinPoints).ToListAsync();
        user.TierLevel = MyApi.Services.ReaderMetricsHelper.ResolveTierCode(user.Points, thresholds);
        user.UpdatedAt = DateTime.UtcNow;
        _db.PointTransactions.Add(new PointTransaction
        {
            UserId = userId,
            DeltaPoints = delta,
            BalanceAfter = user.Points,
            ReasonCode = reason,
            ReferenceType = refType,
            ReferenceId = refId,
            Notes = notes,
            CreatedAt = DateTime.UtcNow
        });
    }

    private async Task EvaluateStreakBadgesAsync(long userId, int streakDays)
    {
        var candidates = await _db.Achievements.Include(a => a.Requirements)
            .Where(a => a.Category == "consistency" && a.IsActive)
            .ToListAsync();

        foreach (var badge in candidates)
        {
            var req = badge.Requirements.FirstOrDefault(r => r.MetricType == "streak_days");
            if (req is null) continue;
            var ua = await _db.UserAchievements.FindAsync(userId, badge.Id);
            if (ua is null)
            {
                ua = new UserAchievement { UserId = userId, AchievementId = badge.Id, ProgressTarget = req.TargetValue };
                _db.UserAchievements.Add(ua);
            }
            ua.ProgressValue = Math.Max(ua.ProgressValue, streakDays);
            if (!ua.IsUnlocked && streakDays >= req.TargetValue)
            {
                ua.IsUnlocked = true;
                ua.UnlockedAt = DateTime.UtcNow;
                await AwardPointsAsync(userId, badge.XpReward, "achievement_unlocked", "achievement", badge.Id, $"Unlocked {badge.Name}");
            }
        }
    }

    private long? GetUserId()
    {
        var claim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        return claim is not null && long.TryParse(claim, out var id) ? id : null;
    }
}
