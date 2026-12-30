using System.Security.Claims;
using System.Security.Cryptography;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MyApi.Data;
using MyApi.Models;
using MyApi.Models.DTOs;
using MyApi.Services;

namespace MyApi.Controllers;

[ApiController]
[Route("api")]
[Produces("application/json")]
public class ExtrasController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly ITokenService _tokens;

    public ExtrasController(AppDbContext db, ITokenService tokens)
    {
        _db = db;
        _tokens = tokens;
    }

    // ── Views: Catalog, Activity Stats, Community Activity ──
    [HttpGet("books/catalog")]
    [Tags("Books")]
    [ProducesResponseType(typeof(ApiResponse<List<BookCatalogViewRow>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetBooksCatalogView([FromQuery] string? search = null, [FromQuery] int limit = 50)
    {
        limit = Math.Clamp(limit, 1, 200);
        var q = _db.BooksCatalogView.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(search))
            q = q.Where(b => EF.Functions.ILike(b.Title, $"%{search.Trim()}%"));
        return Ok(ApiResponse<List<BookCatalogViewRow>>.Ok(
            await q.OrderByDescending(b => b.Priority).ThenByDescending(b => b.ReadCount).Take(limit).ToListAsync()));
    }

    [HttpGet("communities/activity")]
    [Tags("Community")]
    [ProducesResponseType(typeof(ApiResponse<List<CommunityActivityViewRow>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetCommunityActivityView()
        => Ok(ApiResponse<List<CommunityActivityViewRow>>.Ok(
            await _db.CommunityActivityView.AsNoTracking().Where(c => c.IsActive).OrderByDescending(c => c.MemberCount).ToListAsync()));

    [Authorize]
    [HttpGet("activity/stats")]
    [Tags("Engagement")]
    [ProducesResponseType(typeof(ApiResponse<ActivityStatsCombinedDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetMyReadingStats()
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized(ApiResponse.Fail("Invalid token.", 401));
        var stats = await _db.UserReadingStatsView.AsNoTracking().FirstOrDefaultAsync(s => s.UserId == userId.Value)
            ?? new UserReadingStatsViewRow { UserId = userId.Value };
        var cached = await _db.UserReadingActivityMv.AsNoTracking().FirstOrDefaultAsync(s => s.UserId == userId.Value);
        return Ok(ApiResponse<ActivityStatsCombinedDto>.Ok(new ActivityStatsCombinedDto { Stats = stats, CachedActivity = cached }));
    }

    [Authorize]
    [HttpGet("activity/reader-dna")]
    [Tags("Engagement")]
    [ProducesResponseType(typeof(ApiResponse<ReaderDnaResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetMyReaderDna()
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized(ApiResponse.Fail("Invalid token.", 401));

        var user = await _db.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == userId.Value);
        if (user is null) return NotFound(ApiResponse.Fail("User not found.", 404));

        var thresholds = await _db.TierThresholds.AsNoTracking().OrderBy(t => t.MinPoints).ToListAsync();
        var tierProgress = ReaderMetricsHelper.ComputeTierProgress(user.Points, thresholds);

        // Count ONLY finished books for Adventure Map & primary-category Reader DNA
        var finishedBookIds = await _db.UserBooks.AsNoTracking()
            .Where(ub => ub.UserId == userId.Value && !ub.IsDeleted && ub.ReadStatus == "finished")
            .Select(ub => ub.BookId)
            .ToListAsync();

        var primaryCategories = new List<(long CategoryId, string Name, string? NameAr, int BookCount)>();
        if (finishedBookIds.Count > 0)
        {
            var bookPrimaryCats = await _db.BookCategories.AsNoTracking()
                .Where(bc => finishedBookIds.Contains(bc.BookId))
                .Select(bc => new { bc.BookId, bc.SortOrder, bc.CategoryId, bc.Category.Name, bc.Category.NameAr })
                .ToListAsync();

            // Pick ONE primary category per finished book so multi-tag books never inflate totals
            primaryCategories = bookPrimaryCats
                .GroupBy(x => x.BookId)
                .Select(g => g.OrderBy(x => x.SortOrder).ThenBy(x => x.CategoryId).First())
                .GroupBy(x => new { x.CategoryId, x.Name, x.NameAr })
                .Select(g => (g.Key.CategoryId, g.Key.Name, g.Key.NameAr, g.Count()))
                .ToList();
        }

        var dnaCategories = ReaderMetricsHelper.ComputeLargestRemainderPercentages(primaryCategories);
        var dnaSum = dnaCategories.Sum(c => (int)c.Percentage);

        var streakDays = await _db.UserStreaks.AsNoTracking()
            .Where(s => s.UserId == userId.Value)
            .Select(s => s.CurrentStreakDays)
            .FirstOrDefaultAsync();
        var adventureMap = ReaderMetricsHelper.ComputeAdventureMap(finishedBookIds.Count, streakDays);

        // Africa/Cairo calendar boundaries for 16-week grid + current-year hours ("153 ساعة هذا العام")
        var cairoToday = ReaderMetricsHelper.GetCairoToday();
        var start16Weeks = cairoToday.AddDays(-111);
        var yearStart = new DateOnly(cairoToday.Year, 1, 1);

        var recentRows = await _db.UserDailyActivities.AsNoTracking()
            .Where(a => a.UserId == userId.Value && a.ActivityDate >= start16Weeks && a.ActivityDate <= cairoToday)
            .OrderBy(a => a.ActivityDate)
            .ToListAsync();

        var ytdMinutes = await _db.UserDailyActivities.AsNoTracking()
            .Where(a => a.UserId == userId.Value && a.ActivityDate >= yearStart && a.ActivityDate <= cairoToday)
            .SumAsync(a => a.MinutesRead);
        var hoursThisYear = Math.Round(ytdMinutes / 60.0, 1);
        var heatmap = ReaderMetricsHelper.Build16WeekHeatmap(recentRows, cairoToday, hoursThisYear);

        return Ok(ApiResponse<ReaderDnaResponse>.Ok(new ReaderDnaResponse
        {
            UserId = user.Id,
            FullName = user.FullName,
            Username = user.Username,
            Points = user.Points,
            LevelNumber = user.LevelNumber,
            TierLevel = tierProgress.CurrentTier,
            BooksCount = finishedBookIds.Count,
            TotalReadingHours = hoursThisYear,
            NextTierPointsTarget = tierProgress.NextTierThreshold ?? tierProgress.Points,
            CategoryDistribution = dnaCategories,
            JourneyMilestones = adventureMap.Milestones,
            Last16WeeksActivity = recentRows.Select(a => new WeeklyActivityPointDto
            {
                ActivityDate = a.ActivityDate,
                MinutesRead = a.MinutesRead,
                PagesRead = a.PagesRead,
                SessionsCount = a.SessionsCount
            }).ToList(),
            Tier = tierProgress,
            AdventureMap = adventureMap,
            Heatmap16Weeks = heatmap,
            ReaderDna = new ReaderDnaBreakdownDto
            {
                SumPercent = dnaSum,
                IsEmpty = dnaCategories.Count == 0,
                Categories = dnaCategories
            }
        }));
    }

    // ── Streak Recovery ──
    [Authorize]
    [HttpPost("activity/streak/recover")]
    [Tags("Engagement")]
    [ProducesResponseType(typeof(ApiResponse<StreakRecoveryEvent>), StatusCodes.Status201Created)]
    public async Task<IActionResult> RecoverStreak([FromBody] RecoverStreakRequest request)
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized(ApiResponse.Fail("Invalid token.", 401));
        if (request.RecoveryReason is not ("freeze_token" or "xp_spend"))
            return BadRequest(ApiResponse.Fail("RecoveryReason must be 'freeze_token' or 'xp_spend'."));
        if (await _db.StreakRecoveryEvents.AnyAsync(e => e.UserId == userId.Value && e.MissedDate == request.MissedDate))
            return BadRequest(ApiResponse.Fail("That date was already recovered."));

        var streak = await _db.UserStreaks.FindAsync(userId.Value);
        var pointsSpent = 0;
        if (request.RecoveryReason == "freeze_token")
        {
            if (streak is null || streak.FreezesAvailable <= 0)
                return BadRequest(ApiResponse.Fail("No streak freeze tokens available."));
            streak.FreezesAvailable--;
            streak.UpdatedAt = DateTime.UtcNow;
        }
        else
        {
            const int cost = 100;
            var user = await _db.Users.FindAsync(userId.Value);
            if (user is null || user.Points < cost)
                return BadRequest(ApiResponse.Fail($"Requires {cost} XP to recover a missed day."));
            user.Points -= cost;
            user.UpdatedAt = DateTime.UtcNow;
            pointsSpent = cost;
            _db.PointTransactions.Add(new PointTransaction
            {
                UserId = userId.Value,
                DeltaPoints = -cost,
                BalanceAfter = user.Points,
                ReasonCode = "streak_recovery",
                ReferenceType = "streak_recovery_event",
                Notes = $"Recovered missed date {request.MissedDate}",
                CreatedAt = DateTime.UtcNow
            });
        }

        var ev = new StreakRecoveryEvent
        {
            UserId = userId.Value,
            MissedDate = request.MissedDate,
            RecoveryReason = request.RecoveryReason,
            PointsSpent = pointsSpent,
            RecoveredAt = DateTime.UtcNow
        };
        _db.StreakRecoveryEvents.Add(ev);
        await _db.SaveChangesAsync();
        return StatusCode(201, ApiResponse<StreakRecoveryEvent>.Created(ev, "Streak day recovered."));
    }

    [Authorize]
    [HttpGet("activity/streak/recoveries")]
    [Tags("Engagement")]
    [ProducesResponseType(typeof(ApiResponse<List<StreakRecoveryEvent>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetMyStreakRecoveries()
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized(ApiResponse.Fail("Invalid token.", 401));
        return Ok(ApiResponse<List<StreakRecoveryEvent>>.Ok(
            await _db.StreakRecoveryEvents.AsNoTracking().Where(e => e.UserId == userId.Value).OrderByDescending(e => e.MissedDate).ToListAsync()));
    }

    // ── Content Reports / Moderation ──
    [Authorize]
    [HttpPost("reports")]
    [Tags("Moderation")]
    [ProducesResponseType(typeof(ApiResponse<ContentReport>), StatusCodes.Status201Created)]
    public async Task<IActionResult> CreateReport([FromBody] CreateContentReportRequest request)
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized(ApiResponse.Fail("Invalid token.", 401));
        if (request.TargetType is not ("post" or "thread" or "comment" or "review" or "quote" or "user"))
            return BadRequest(ApiResponse.Fail("Invalid targetType."));
        if (string.IsNullOrWhiteSpace(request.Reason)) return BadRequest(ApiResponse.Fail("Reason is required."));

        var report = new ContentReport
        {
            ReporterUserId = userId.Value,
            TargetType = request.TargetType,
            TargetId = request.TargetId,
            Reason = request.Reason.Trim(),
            Details = request.Details?.Trim(),
            Status = "open",
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };
        _db.ContentReports.Add(report);
        await _db.SaveChangesAsync();
        return StatusCode(201, ApiResponse<ContentReport>.Created(report, "Content report submitted."));
    }

    [Authorize]
    [HttpGet("reports/my")]
    [Tags("Moderation")]
    [ProducesResponseType(typeof(ApiResponse<List<ContentReport>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetMyReports()
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized(ApiResponse.Fail("Invalid token.", 401));
        return Ok(ApiResponse<List<ContentReport>>.Ok(
            await _db.ContentReports.AsNoTracking().Where(r => r.ReporterUserId == userId.Value).OrderByDescending(r => r.CreatedAt).ToListAsync()));
    }

    [Authorize(Policy = "RequireCoordinatorOrAdmin")]
    [HttpGet("reports")]
    [Tags("Moderation")]
    [ProducesResponseType(typeof(ApiResponse<List<ContentReport>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetReportQueue([FromQuery] string? status = null)
    {
        var q = _db.ContentReports.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(status)) q = q.Where(r => r.Status == status.Trim().ToLowerInvariant());
        return Ok(ApiResponse<List<ContentReport>>.Ok(await q.OrderByDescending(r => r.CreatedAt).ToListAsync()));
    }

    [Authorize(Policy = "RequireCoordinatorOrAdmin")]
    [HttpPatch("reports/{id:long}")]
    [Tags("Moderation")]
    [ProducesResponseType(typeof(ApiResponse<ContentReport>), StatusCodes.Status200OK)]
    public async Task<IActionResult> UpdateReport(long id, [FromBody] UpdateContentReportRequest request)
    {
        var actorId = GetUserId();
        if (actorId is null) return Unauthorized(ApiResponse.Fail("Invalid token.", 401));
        if (request.Status is not ("open" or "reviewing" or "actioned" or "dismissed"))
            return BadRequest(ApiResponse.Fail("Invalid status."));
        var report = await _db.ContentReports.FindAsync(id);
        if (report is null) return NotFound(ApiResponse.Fail("Report not found.", 404));

        report.Status = request.Status;
        report.ReviewedById = actorId.Value;
        report.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();
        return Ok(ApiResponse<ContentReport>.Ok(report, "Report updated."));
    }

    // ── Book External Sync & Large Assets ──
    [Authorize(Policy = "RequireCoordinatorOrAdmin")]
    [HttpGet("books/{bookId:long}/external-sync")]
    [Tags("Books")]
    [ProducesResponseType(typeof(ApiResponse<List<BookExternalSync>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetBookExternalSync(long bookId)
        => Ok(ApiResponse<List<BookExternalSync>>.Ok(
            await _db.BookExternalSyncs.AsNoTracking().Where(s => s.BookId == bookId).ToListAsync()));

    [Authorize(Policy = "RequireCoordinatorOrAdmin")]
    [HttpPost("books/{bookId:long}/external-sync")]
    [Tags("Books")]
    [ProducesResponseType(typeof(ApiResponse<BookExternalSync>), StatusCodes.Status201Created)]
    public async Task<IActionResult> UpsertBookExternalSync(long bookId, [FromBody] CreateBookExternalSyncRequest request)
    {
        if (request.Provider is not ("google_books" or "open_library" or "isbn_agency" or "other"))
            return BadRequest(ApiResponse.Fail("Invalid provider."));
        if (request.SyncStatus is not ("pending" or "synced" or "failed"))
            return BadRequest(ApiResponse.Fail("Invalid syncStatus."));
        if (!await _db.Books.AnyAsync(b => b.Id == bookId && !b.IsDeleted))
            return NotFound(ApiResponse.Fail("Book not found.", 404));

        var row = new BookExternalSync
        {
            BookId = bookId,
            Provider = request.Provider,
            ExternalId = request.ExternalId.Trim(),
            SyncStatus = request.SyncStatus,
            LastSyncedAt = DateTime.UtcNow
        };
        _db.BookExternalSyncs.Add(row);
        await _db.SaveChangesAsync();
        return StatusCode(201, ApiResponse<BookExternalSync>.Created(row, "External sync record saved."));
    }

    [Authorize]
    [HttpGet("files/large")]
    [Tags("Files")]
    [ProducesResponseType(typeof(ApiResponse<List<LargeAsset>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> ListLargeAssets()
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized(ApiResponse.Fail("Invalid token.", 401));

        var isStaff = User.FindFirst("user_type")?.Value is "admin" or "coordinator" or "auditor";
        var q = _db.LargeAssets.AsNoTracking().AsQueryable();
        if (!isStaff)
            q = q.Where(l => l.UploadedByUserId == userId.Value);

        return Ok(ApiResponse<List<LargeAsset>>.Ok(
            await q.OrderByDescending(l => l.CreatedAt).Take(50).ToListAsync()));
    }

    [Authorize]
    [HttpPost("files/large")]
    [Tags("Files")]
    [ProducesResponseType(typeof(ApiResponse<LargeAsset>), StatusCodes.Status201Created)]
    public async Task<IActionResult> RegisterLargeAsset([FromBody] RegisterLargeAssetRequest request)
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized(ApiResponse.Fail("Invalid token.", 401));
        if (string.IsNullOrWhiteSpace(request.OriginalName) || string.IsNullOrWhiteSpace(request.StoragePath) || request.SizeBytes < 0)
            return BadRequest(ApiResponse.Fail("OriginalName, StoragePath, and non-negative SizeBytes are required."));

        var asset = new LargeAsset
        {
            UploadedByUserId = userId.Value,
            OriginalName = request.OriginalName.Trim(),
            ContentType = request.ContentType.Trim(),
            SizeBytes = request.SizeBytes,
            StoragePath = request.StoragePath.Trim(),
            ProcessingStatus = "pending",
            CreatedAt = DateTime.UtcNow
        };
        _db.LargeAssets.Add(asset);
        await _db.SaveChangesAsync();
        return StatusCode(201, ApiResponse<LargeAsset>.Created(asset, "Large asset registered."));
    }

    [Authorize(Policy = "RequireCoordinatorOrAdmin")]
    [HttpPatch("files/large/{id:long}/status")]
    [Tags("Files")]
    [ProducesResponseType(typeof(ApiResponse<LargeAsset>), StatusCodes.Status200OK)]
    public async Task<IActionResult> UpdateLargeAssetStatus(long id, [FromBody] UpdateLargeAssetStatusRequest request)
    {
        if (request.ProcessingStatus is not ("pending" or "processing" or "completed" or "failed"))
            return BadRequest(ApiResponse.Fail("Invalid processingStatus."));
        var asset = await _db.LargeAssets.FindAsync(id);
        if (asset is null) return NotFound(ApiResponse.Fail("Large asset not found.", 404));

        asset.ProcessingStatus = request.ProcessingStatus;
        asset.ProcessingError = request.ProcessingError?.Trim();
        asset.IsProcessed = request.ProcessingStatus == "completed";
        if (asset.IsProcessed) asset.ProcessedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();
        return Ok(ApiResponse<LargeAsset>.Ok(asset, "Large asset status updated."));
    }

    // ── Offline Sync & Conflicts ──
    [Authorize]
    [HttpGet("sync/changes")]
    [Tags("Sync")]
    [ProducesResponseType(typeof(ApiResponse<List<OfflineChange>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetChanges([FromQuery] string? status = null)
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized(ApiResponse.Fail("Invalid token.", 401));
        var q = _db.OfflineChanges.AsNoTracking().Where(c => c.UserId == userId.Value);
        if (!string.IsNullOrWhiteSpace(status)) q = q.Where(c => c.SyncStatus == status.Trim().ToLowerInvariant());
        return Ok(ApiResponse<List<OfflineChange>>.Ok(await q.OrderByDescending(c => c.CreatedAt).Take(100).ToListAsync()));
    }

    [Authorize]
    [HttpPost("sync/changes")]
    [Tags("Sync")]
    [ProducesResponseType(typeof(ApiResponse<OfflineChange>), StatusCodes.Status201Created)]
    public async Task<IActionResult> RecordChange([FromBody] RecordOfflineChangeRequest request)
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized(ApiResponse.Fail("Invalid token.", 401));
        if (request.ChangeType is not ("insert" or "update" or "delete"))
            return BadRequest(ApiResponse.Fail("ChangeType must be 'insert', 'update', or 'delete'."));

        var row = new OfflineChange
        {
            TableName = request.TableName.Trim(),
            RecordId = request.RecordId.Trim(),
            UserId = userId.Value,
            ChangeType = request.ChangeType,
            OldData = request.OldData,
            NewData = request.NewData,
            SyncStatus = "pending",
            CreatedAt = DateTime.UtcNow
        };
        _db.OfflineChanges.Add(row);
        await _db.SaveChangesAsync();
        return StatusCode(201, ApiResponse<OfflineChange>.Created(row, "Offline change queued."));
    }

    [Authorize]
    [HttpGet("sync/conflicts")]
    [Tags("Sync")]
    [ProducesResponseType(typeof(ApiResponse<List<SyncConflict>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetConflicts()
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized(ApiResponse.Fail("Invalid token.", 401));
        return Ok(ApiResponse<List<SyncConflict>>.Ok(
            await _db.SyncConflicts.AsNoTracking().Where(c => c.UserId == userId.Value).OrderByDescending(c => c.CreatedAt).ToListAsync()));
    }

    [Authorize]
    [HttpPost("sync/conflicts/{id:long}/resolve")]
    [Tags("Sync")]
    [ProducesResponseType(typeof(ApiResponse<SyncConflict>), StatusCodes.Status200OK)]
    public async Task<IActionResult> ResolveConflict(long id, [FromBody] ResolveSyncConflictRequest request)
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized(ApiResponse.Fail("Invalid token.", 401));
        if (request.ResolutionStatus is not ("local_won" or "remote_won" or "merged"))
            return BadRequest(ApiResponse.Fail("ResolutionStatus must be 'local_won', 'remote_won', or 'merged'."));
        var c = await _db.SyncConflicts.FirstOrDefaultAsync(x => x.Id == id && x.UserId == userId.Value);
        if (c is null) return NotFound(ApiResponse.Fail("Sync conflict not found.", 404));

        c.ResolutionStatus = request.ResolutionStatus;
        c.ResolvedByUserId = userId.Value;
        c.ResolvedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();
        return Ok(ApiResponse<SyncConflict>.Ok(c, "Sync conflict resolved."));
    }

    // ── User API Keys ──
    [Authorize]
    [HttpGet("api-keys")]
    [Tags("ApiKeys")]
    [ProducesResponseType(typeof(ApiResponse<List<ApiKeySummaryDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetApiKeys()
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized(ApiResponse.Fail("Invalid token.", 401));
        var rows = await _db.ApiKeys.AsNoTracking()
            .Where(k => k.UserId == userId.Value)
            .OrderByDescending(k => k.CreatedAt)
            .Select(k => new ApiKeySummaryDto
            {
                Id = k.Id, Service = k.Service, KeyPrefix = k.KeyPrefix,
                IsActive = k.IsActive, LastUsedAt = k.LastUsedAt, CreatedAt = k.CreatedAt
            }).ToListAsync();
        return Ok(ApiResponse<List<ApiKeySummaryDto>>.Ok(rows));
    }

    [Authorize]
    [HttpPost("api-keys")]
    [Tags("ApiKeys")]
    [ProducesResponseType(typeof(ApiResponse<CreatedApiKeyResponse>), StatusCodes.Status201Created)]
    public async Task<IActionResult> CreateApiKey([FromBody] CreateApiKeyRequest request)
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized(ApiResponse.Fail("Invalid token.", 401));
        if (string.IsNullOrWhiteSpace(request.Service)) return BadRequest(ApiResponse.Fail("Service is required."));

        var raw = $"nrp_{Convert.ToHexString(RandomNumberGenerator.GetBytes(20)).ToLowerInvariant()}";
        var key = new ApiKey
        {
            UserId = userId.Value,
            Service = request.Service.Trim(),
            KeyPrefix = raw[..12],
            KeyHash = _tokens.HashToken(raw),
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };
        _db.ApiKeys.Add(key);
        await _db.SaveChangesAsync();

        return StatusCode(201, ApiResponse<CreatedApiKeyResponse>.Created(new CreatedApiKeyResponse
        {
            Id = key.Id, Service = key.Service, KeyPrefix = key.KeyPrefix, PlainTextKey = raw, CreatedAt = key.CreatedAt
        }, "API key created. Store it now — it will not be shown again."));
    }

    [Authorize]
    [HttpDelete("api-keys/{id:long}")]
    [Tags("ApiKeys")]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status200OK)]
    public async Task<IActionResult> RevokeApiKey(long id)
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized(ApiResponse.Fail("Invalid token.", 401));
        var key = await _db.ApiKeys.FirstOrDefaultAsync(k => k.Id == id && k.UserId == userId.Value);
        if (key is null) return NotFound(ApiResponse.Fail("API key not found.", 404));
        key.IsActive = false;
        await _db.SaveChangesAsync();
        return Ok(ApiResponse.Ok("API key revoked."));
    }

    // ── Analytics, Recommendations, Broadcast Attempts & Legacy Governorate Stats ──
    [Authorize]
    [HttpPost("analytics/events")]
    [Tags("Analytics")]
    [ProducesResponseType(typeof(ApiResponse<AnalyticsEvent>), StatusCodes.Status201Created)]
    public async Task<IActionResult> RecordEvent([FromBody] RecordAnalyticsEventRequest request)
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized(ApiResponse.Fail("Invalid token.", 401));
        if (string.IsNullOrWhiteSpace(request.EventType)) return BadRequest(ApiResponse.Fail("EventType is required."));

        var ev = new AnalyticsEvent
        {
            EventType = request.EventType.Trim(),
            UserId = userId.Value,
            BookId = request.BookId,
            CommunityId = request.CommunityId,
            EventPropertiesJson = request.EventPropertiesJson,
            EventTimestamp = DateTime.UtcNow,
            Processed = false
        };
        _db.AnalyticsEvents.Add(ev);
        await _db.SaveChangesAsync();
        return StatusCode(201, ApiResponse<AnalyticsEvent>.Created(ev, "Analytics event recorded."));
    }

    [Authorize(Policy = "RequireAdmin")]
    [HttpGet("analytics/events")]
    [Tags("Analytics")]
    [ProducesResponseType(typeof(ApiResponse<List<AnalyticsEvent>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> ListEvents([FromQuery] int limit = 100)
        => Ok(ApiResponse<List<AnalyticsEvent>>.Ok(
            await _db.AnalyticsEvents.AsNoTracking().OrderByDescending(e => e.EventTimestamp).Take(Math.Clamp(limit, 1, 500)).ToListAsync()));

    [Authorize]
    [HttpGet("ai/recommendations/logs")]
    [Tags("Ai")]
    [ProducesResponseType(typeof(ApiResponse<List<RecommendationLog>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetMyRecommendations()
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized(ApiResponse.Fail("Invalid token.", 401));
        return Ok(ApiResponse<List<RecommendationLog>>.Ok(
            await _db.RecommendationLogs.AsNoTracking().Where(r => r.UserId == userId.Value).OrderByDescending(r => r.CreatedAt).Take(50).ToListAsync()));
    }

    [Authorize(Policy = "RequireCoordinatorOrAdmin")]
    [HttpPost("ai/recommendations/logs")]
    [Tags("Ai")]
    [ProducesResponseType(typeof(ApiResponse<RecommendationLog>), StatusCodes.Status201Created)]
    public async Task<IActionResult> LogRecommendation([FromBody] CreateRecommendationLogRequest request)
    {
        var row = new RecommendationLog
        {
            UserId = request.UserId, BookId = request.BookId,
            RecommendationType = request.RecommendationType.Trim(),
            Score = request.Score, ReasonSummary = request.ReasonSummary?.Trim(),
            CreatedAt = DateTime.UtcNow
        };
        _db.RecommendationLogs.Add(row);
        await _db.SaveChangesAsync();
        return StatusCode(201, ApiResponse<RecommendationLog>.Created(row, "Recommendation logged."));
    }

    [Authorize(Policy = "RequireCoordinatorOrAdmin")]
    [HttpGet("broadcasts/{id:long}/delivery-attempts")]
    [Tags("Messaging")]
    [ProducesResponseType(typeof(ApiResponse<List<BroadcastDeliveryAttempt>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetBroadcastAttempts(long id)
        => Ok(ApiResponse<List<BroadcastDeliveryAttempt>>.Ok(
            await _db.BroadcastDeliveryAttempts.AsNoTracking().Where(a => a.BroadcastId == id).OrderByDescending(a => a.AttemptedAt).ToListAsync()));

    [HttpGet("governorates/{id:long}/legacy-stats")]
    [Tags("Reference")]
    [ProducesResponseType(typeof(ApiResponse<GovernorateStats>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetLegacyGovernorateStats(long id)
    {
        var row = await _db.GovernorateStats.AsNoTracking().FirstOrDefaultAsync(g => g.GovernorateId == id);
        if (row is null) return NotFound(ApiResponse.Fail("Legacy governorate stats not found.", 404));
        return Ok(ApiResponse<GovernorateStats>.Ok(row));
    }

    [Authorize(Policy = "RequireCoordinatorOrAdmin")]
    [HttpPut("governorates/{id:long}/legacy-stats")]
    [Tags("Reference")]
    [ProducesResponseType(typeof(ApiResponse<GovernorateStats>), StatusCodes.Status200OK)]
    public async Task<IActionResult> UpsertLegacyGovernorateStats(long id, [FromBody] UpdateGovernorateLegacyStatsRequest request)
    {
        if (!await _db.Governorates.AnyAsync(g => g.Id == id))
            return NotFound(ApiResponse.Fail("Governorate not found.", 404));
        var row = await _db.GovernorateStats.FindAsync(id);
        if (row is null)
        {
            row = new GovernorateStats { GovernorateId = id };
            _db.GovernorateStats.Add(row);
        }
        row.ActiveParticipants = Math.Max(0, request.ActiveParticipants);
        row.BooksRead = Math.Max(0, request.BooksRead);
        row.CompletionRate = Math.Clamp(request.CompletionRate, 0, 100);
        row.RankPosition = Math.Max(0, request.RankPosition);
        row.GrowthRate = request.GrowthRate;
        row.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();
        return Ok(ApiResponse<GovernorateStats>.Ok(row, "Legacy governorate stats saved."));
    }

    // ── Admin Ops Logs & Materialized View Refresh ──
    [Authorize(Policy = "RequireAdmin")]
    [HttpGet("admin/ai-request-logs")]
    [Tags("Admin")]
    [ProducesResponseType(typeof(ApiResponse<List<AiRequestLog>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAiRequestLogs([FromQuery] int limit = 100)
        => Ok(ApiResponse<List<AiRequestLog>>.Ok(
            await _db.AiRequestLogs.AsNoTracking().OrderByDescending(l => l.CreatedAt).Take(Math.Clamp(limit, 1, 500)).ToListAsync()));

    [Authorize(Policy = "RequireAdmin")]
    [HttpGet("admin/maintenance-logs")]
    [Tags("Admin")]
    [ProducesResponseType(typeof(ApiResponse<List<MaintenanceLog>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetMaintenanceLogs([FromQuery] int limit = 100)
        => Ok(ApiResponse<List<MaintenanceLog>>.Ok(
            await _db.MaintenanceLogs.AsNoTracking().OrderByDescending(l => l.ExecutedAt).Take(Math.Clamp(limit, 1, 500)).ToListAsync()));

    [Authorize(Policy = "RequireAdmin")]
    [HttpGet("admin/notification-audit")]
    [Tags("Admin")]
    [ProducesResponseType(typeof(ApiResponse<List<NotificationAudit>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetNotificationAudit([FromQuery] int limit = 100)
        => Ok(ApiResponse<List<NotificationAudit>>.Ok(
            await _db.NotificationAudits.AsNoTracking().OrderByDescending(l => l.CreatedAt).Take(Math.Clamp(limit, 1, 500)).ToListAsync()));

    [Authorize(Policy = "RequireAdmin")]
    [HttpPost("admin/views/refresh")]
    [Tags("Admin")]
    [ProducesResponseType(typeof(ApiResponse<List<RefreshViewsResultDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> RefreshMaterializedViews()
    {
        var results = new List<RefreshViewsResultDto>();
        await _db.Database.OpenConnectionAsync(HttpContext.RequestAborted);
        try
        {
            var conn = _db.Database.GetDbConnection();
            await using var cmd = conn.CreateCommand();
            cmd.CommandText = "SELECT view_name, refreshed_at FROM refresh_nrp_materialized_views();";
            await using var reader = await cmd.ExecuteReaderAsync(HttpContext.RequestAborted);
            while (await reader.ReadAsync(HttpContext.RequestAborted))
            {
                results.Add(new RefreshViewsResultDto
                {
                    ViewName = reader.GetString(0),
                    RefreshedAt = reader.GetDateTime(1)
                });
            }
        }
        finally
        {
            await _db.Database.CloseConnectionAsync();
        }
        return Ok(ApiResponse<List<RefreshViewsResultDto>>.Ok(results, "All materialized views refreshed."));
    }

    private long? GetUserId()
    {
        var claim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        return claim is not null && long.TryParse(claim, out var id) ? id : null;
    }
}
