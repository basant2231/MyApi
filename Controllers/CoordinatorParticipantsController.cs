using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MyApi.Data;
using MyApi.Models;
using MyApi.Models.DTOs;
using MyApi.Services;

namespace MyApi.Controllers;

/// <summary>
/// Coordinator Dashboard Overview KPIs, Participants Directory, 360° Participant Dossier,
/// and all 5 official administrative action levers (edit credentials, notify, reclassify,
/// suspend/reactivate, export accredited portfolio).
/// </summary>
[ApiController]
[Route("api/coordinator")]
[Tags("Coordinator")]
[Authorize(Policy = "RequireCoordinatorOrAdmin")]
[Produces("application/json")]
public class CoordinatorParticipantsController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly IAuditService _audit;

    public CoordinatorParticipantsController(AppDbContext db, IAuditService audit)
    {
        _db = db;
        _audit = audit;
    }

    [HttpGet("overview")]
    [ProducesResponseType(typeof(ApiResponse<CoordinatorOverviewResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetOverview([FromQuery] long? seasonId = null)
    {
        var season = seasonId.HasValue
            ? await _db.CompetitionSeasons.AsNoTracking().FirstOrDefaultAsync(s => s.Id == seasonId.Value)
            : await _db.CompetitionSeasons.AsNoTracking()
                .OrderByDescending(s => s.Status == "open").ThenByDescending(s => s.StartDate).FirstOrDefaultAsync();

        var totalGovs = await _db.Governorates.CountAsync();
        var govStats = await _db.GovernoratePerformances.AsNoTracking().ToListAsync();
        var coveredGovs = govStats.Count(g => g.RegisteredParticipants > 0);
        var activeParticipants = govStats.Sum(g => g.ActiveParticipants);
        var totalParticipants = await _db.Users.CountAsync(u => u.UserType == "participant");
        var totalBooksApproved = await _db.Books.CountAsync(b => !b.IsDeleted && b.ApprovalStatus == "approved");
        var totalBooksSubmitted = await _db.CompetitionSubmissions.SumAsync(s => (long)s.BooksSubmittedCount);
        var pendingSubs = await _db.BookSubmissions.CountAsync(s => !s.IsDeleted && s.SubmissionStatus == "pending");
        var openComplaints = await _db.Complaints.CountAsync(c => c.Status != "resolved" && c.Status != "closed");
        var urgentComplaints = await _db.Complaints.CountAsync(c => c.Priority == "urgent" && c.Status != "resolved" && c.Status != "closed");

        var regQuery = _db.CompetitionRegistrations.AsNoTracking().AsQueryable();
        if (season is not null) regQuery = regQuery.Where(r => r.SeasonId == season.Id);

        var countsByCat = await regQuery
            .GroupBy(r => r.CategoryId)
            .Select(g => new { g.Key, Count = g.LongCount() })
            .ToDictionaryAsync(x => x.Key, x => x.Count);

        var categories = await _db.CompetitionCategories.AsNoTracking().OrderBy(c => c.Id).ToListAsync();
        var breakdown = categories.Select(c => new CategoryParticipationBreakdownDto
        {
            CategoryId = c.Id,
            Code = c.Code,
            NameEn = c.NameEn,
            NameAr = c.NameAr,
            RegisteredCount = countsByCat.GetValueOrDefault(c.Id)
        }).ToList();

        var targetBooks = season?.TargetTotalBooks ?? 0;
        var dialPct = targetBooks > 0
            ? Math.Round(Math.Min(100.0, (double)totalBooksSubmitted / targetBooks * 100.0), 1)
            : 0.0;

        return Ok(ApiResponse<CoordinatorOverviewResponse>.Ok(new CoordinatorOverviewResponse
        {
            TotalParticipants = totalParticipants,
            ActiveParticipants = activeParticipants,
            TotalBooksApproved = totalBooksApproved,
            TotalBooksSubmitted = totalBooksSubmitted,
            PendingBookSubmissions = pendingSubs,
            TotalGovernorates = totalGovs,
            CoveredGovernorates = coveredGovs,
            OpenComplaints = openComplaints,
            UrgentComplaints = urgentComplaints,
            CompletionDialPercent = dialPct,
            ActiveSeasonId = season?.Id,
            ActiveSeasonCode = season?.Code,
            LoggingDeadlineAt = season?.LoggingDeadlineAt,
            CategoryBreakdown = breakdown
        }));
    }

    [HttpGet("participants")]
    [ProducesResponseType(typeof(ApiResponse<PaginatedResponse<ParticipantDirectoryItemDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> ListParticipants(
        [FromQuery] string? search = null,
        [FromQuery] long? governorateId = null,
        [FromQuery] long? categoryId = null,
        [FromQuery] string? accountStatus = null,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 100);

        var usersQ = _db.Users.AsNoTracking().Where(u => u.UserType == "participant");

        if (!string.IsNullOrWhiteSpace(search))
        {
            var pattern = $"%{search.Trim()}%";
            usersQ = usersQ.Where(u =>
                EF.Functions.ILike(u.Username, pattern) ||
                EF.Functions.ILike(u.Email, pattern) ||
                (u.FullName != null && EF.Functions.ILike(u.FullName, pattern)));
        }

        if (governorateId.HasValue)
            usersQ = usersQ.Where(u => u.PrimaryGovernorateId == governorateId.Value);

        if (!string.IsNullOrWhiteSpace(accountStatus))
            usersQ = usersQ.Where(u => u.AccountStatus == accountStatus.Trim().ToLowerInvariant());

        if (categoryId.HasValue)
        {
            var matchingIds = _db.CompetitionRegistrations
                .Where(r => r.CategoryId == categoryId.Value)
                .Select(r => r.UserId);
            usersQ = usersQ.Where(u => matchingIds.Contains(u.Id));
        }

        var total = await usersQ.CountAsync();
        var totalPages = (int)Math.Ceiling(total / (double)pageSize);
        var users = await usersQ
            .OrderByDescending(u => u.Points).ThenBy(u => u.Id)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .ToListAsync();

        var userIds = users.Select(u => u.Id).ToList();
        var govMap = await _db.Governorates.AsNoTracking().ToDictionaryAsync(g => g.Id, g => g.Name);
        var instIds = users.Where(u => u.PrimaryInstitutionId.HasValue).Select(u => u.PrimaryInstitutionId!.Value).Distinct().ToList();
        var instMap = instIds.Count == 0
            ? new Dictionary<long, string>()
            : await _db.EducationalInstitutions.AsNoTracking().Where(i => instIds.Contains(i.Id)).ToDictionaryAsync(i => i.Id, i => i.Name);

        var regs = await _db.CompetitionRegistrations.AsNoTracking()
            .Where(r => userIds.Contains(r.UserId))
            .OrderByDescending(r => r.RegisteredAt)
            .ToListAsync();
        var regByUser = regs.GroupBy(r => r.UserId).ToDictionary(g => g.Key, g => g.First());

        var portfolios = await _db.CompetitionSubmissions.AsNoTracking()
            .Where(p => userIds.Contains(p.UserId))
            .OrderByDescending(p => p.CreatedAt)
            .ToListAsync();
        var portByUser = portfolios.GroupBy(p => p.UserId).ToDictionary(g => g.Key, g => g.First());

        var catMap = await _db.CompetitionCategories.AsNoTracking().ToDictionaryAsync(c => c.Id);

        var items = users.Select(u =>
        {
            regByUser.TryGetValue(u.Id, out var reg);
            portByUser.TryGetValue(u.Id, out var port);
            CompetitionCategory? cat = reg is not null && catMap.TryGetValue(reg.CategoryId, out var c) ? c : null;

            return new ParticipantDirectoryItemDto
            {
                UserId = u.Id,
                Username = u.Username,
                FullName = u.FullName,
                Email = u.Email,
                AccountStatus = u.AccountStatus,
                IsActive = u.IsActive,
                GovernorateId = u.PrimaryGovernorateId ?? reg?.GovernorateId,
                GovernorateName = (u.PrimaryGovernorateId ?? reg?.GovernorateId) is long gid ? govMap.GetValueOrDefault(gid) : null,
                InstitutionId = u.PrimaryInstitutionId,
                InstitutionName = u.PrimaryInstitutionId is long iid ? instMap.GetValueOrDefault(iid) : null,
                CategoryCode = cat?.Code,
                CategoryNameAr = cat?.NameAr,
                TierLevel = u.TierLevel,
                Points = u.Points,
                LevelNumber = u.LevelNumber,
                BooksSubmittedCount = port?.BooksSubmittedCount ?? 0,
                PagesSubmittedCount = port?.PagesSubmittedCount ?? 0,
                LastActive = u.LastActive
            };
        }).ToList();

        return Ok(ApiResponse<PaginatedResponse<ParticipantDirectoryItemDto>>.Ok(new PaginatedResponse<ParticipantDirectoryItemDto>
        {
            Items = items,
            Page = page,
            PageSize = pageSize,
            TotalCount = total,
            TotalPages = totalPages,
            HasPreviousPage = page > 1,
            HasNextPage = page < totalPages
        }));
    }

    [HttpGet("participants/{userId:long}")]
    [ProducesResponseType(typeof(ApiResponse<ParticipantDossierResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetParticipantDossier(long userId)
    {
        var user = await _db.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == userId);
        if (user is null) return NotFound(ApiResponse.Fail("Participant not found.", 404));

        var govName = user.PrimaryGovernorateId.HasValue
            ? await _db.Governorates.Where(g => g.Id == user.PrimaryGovernorateId.Value).Select(g => g.Name).FirstOrDefaultAsync()
            : null;
        var instName = user.PrimaryInstitutionId.HasValue
            ? await _db.EducationalInstitutions.Where(i => i.Id == user.PrimaryInstitutionId.Value).Select(i => i.Name).FirstOrDefaultAsync()
            : null;

        var reg = await _db.CompetitionRegistrations.AsNoTracking()
            .Where(r => r.UserId == userId).OrderByDescending(r => r.RegisteredAt).FirstOrDefaultAsync();
        var port = await _db.CompetitionSubmissions.AsNoTracking()
            .Where(p => p.UserId == userId).OrderByDescending(p => p.CreatedAt).FirstOrDefaultAsync();
        var cat = reg is not null
            ? await _db.CompetitionCategories.AsNoTracking().FirstOrDefaultAsync(c => c.Id == reg.CategoryId)
            : null;

        var totalMinutes = await _db.UserDailyActivities.AsNoTracking()
            .Where(a => a.UserId == userId).SumAsync(a => a.MinutesRead);
        var since7 = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(-6));
        var last7 = await _db.UserDailyActivities.AsNoTracking()
            .Where(a => a.UserId == userId && a.ActivityDate >= since7)
            .OrderBy(a => a.ActivityDate)
            .Select(a => new WeeklyActivityPointDto
            {
                ActivityDate = a.ActivityDate,
                MinutesRead = a.MinutesRead,
                PagesRead = a.PagesRead,
                SessionsCount = a.SessionsCount
            }).ToListAsync();

        var catDist = await ComputeCategoryDistributionAsync(userId);
        var rank = reg is not null
            ? await _db.SeasonCategoryRankingsMv.AsNoTracking()
                .Where(r => r.SeasonId == reg.SeasonId && r.CategoryId == reg.CategoryId && r.UserId == userId)
                .Select(r => (int?)r.ComputedRank).FirstOrDefaultAsync()
            : null;

        var maskedNrp = string.IsNullOrEmpty(user.NationalNrpCodeHash)
            ? null
            : $"NRP-****-{user.NationalNrpCodeHash[^4..]}";

        return Ok(ApiResponse<ParticipantDossierResponse>.Ok(new ParticipantDossierResponse
        {
            UserId = user.Id,
            Username = user.Username,
            FullName = user.FullName,
            Email = user.Email,
            Phone = user.Phone,
            AccountStatus = user.AccountStatus,
            IsActive = user.IsActive,
            MaskedNrpCode = maskedNrp,
            GovernorateId = user.PrimaryGovernorateId,
            GovernorateName = govName,
            InstitutionId = user.PrimaryInstitutionId,
            InstitutionName = instName,
            EducationalStage = user.EducationalStage,
            AcademicGrade = user.AcademicGrade,
            TierLevel = user.TierLevel,
            Points = user.Points,
            LevelNumber = user.LevelNumber,
            RegistrationId = reg?.Id,
            SeasonId = reg?.SeasonId,
            CategoryId = reg?.CategoryId,
            CategoryCode = cat?.Code,
            CategoryNameAr = cat?.NameAr,
            DossierStatus = port?.DossierStatus,
            TotalBooksLogged = port?.BooksSubmittedCount ?? 0,
            TotalPagesLogged = port?.PagesSubmittedCount ?? 0,
            TotalReadingHours = Math.Round(totalMinutes / 60.0, 1),
            NationalRank = rank,
            Last7DaysActivity = last7,
            CategoryDistribution = catDist
        }));
    }

    // ── Lever 1: Edit Official Registration Credentials ──
    [HttpPut("participants/{userId:long}/credentials")]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status200OK)]
    public async Task<IActionResult> UpdateCredentials(long userId, [FromBody] UpdateParticipantCredentialsRequest request)
    {
        var user = await _db.Users.FindAsync(userId);
        if (user is null) return NotFound(ApiResponse.Fail("Participant not found.", 404));

        if (!string.IsNullOrWhiteSpace(request.Email))
        {
            var normalizedEmail = request.Email.Trim().ToLowerInvariant();
            if (await _db.Users.AnyAsync(u => u.Id != userId && u.Email == normalizedEmail))
                return Conflict(ApiResponse.Fail("Email is already in use by another account.", 409));
            user.Email = normalizedEmail;
        }
        if (request.PrimaryGovernorateId.HasValue && !await _db.Governorates.AnyAsync(g => g.Id == request.PrimaryGovernorateId.Value))
            return BadRequest(ApiResponse.Fail("Invalid primaryGovernorateId."));
        if (request.PrimaryInstitutionId.HasValue)
        {
            var inst = await _db.EducationalInstitutions.FindAsync(request.PrimaryInstitutionId.Value);
            if (inst is null) return BadRequest(ApiResponse.Fail("Invalid primaryInstitutionId."));
            if (request.PrimaryGovernorateId.HasValue && inst.GovernorateId != request.PrimaryGovernorateId.Value)
                return BadRequest(ApiResponse.Fail("Institution does not belong to the selected governorate."));
            user.PrimaryInstitutionId = inst.Id;
            user.PrimaryGovernorateId = inst.GovernorateId;
        }
        else if (request.PrimaryGovernorateId.HasValue)
        {
            user.PrimaryGovernorateId = request.PrimaryGovernorateId.Value;
        }
        if (request.FullName is not null) user.FullName = request.FullName.Trim();
        if (request.Phone is not null) user.Phone = request.Phone.Trim();
        if (request.EducationalStage is not null) user.EducationalStage = request.EducationalStage.Trim();
        if (request.AcademicGrade is not null) user.AcademicGrade = request.AcademicGrade.Trim();
        user.UpdatedAt = DateTime.UtcNow;

        await _db.SaveChangesAsync();
        await _audit.LogAsync(GetUserId(), "PARTICIPANT_CREDENTIALS_UPDATED", "users", userId.ToString(),
            new { user.PrimaryGovernorateId, user.PrimaryInstitutionId, user.EducationalStage },
            HttpContext.Connection.RemoteIpAddress?.ToString(), Request.Headers.UserAgent.ToString());

        return Ok(ApiResponse.Ok("Participant credentials updated."));
    }

    // ── Lever 2: Dispatch Direct In-App Notification ──
    [HttpPost("participants/{userId:long}/notify")]
    [ProducesResponseType(typeof(ApiResponse<Notification>), StatusCodes.Status201Created)]
    public async Task<IActionResult> NotifyParticipant(long userId, [FromBody] NotifyParticipantRequest request)
    {
        if (!await _db.Users.AnyAsync(u => u.Id == userId))
            return NotFound(ApiResponse.Fail("Participant not found.", 404));

        var n = new Notification
        {
            UserId = userId,
            Type = request.Type.Trim(),
            Title = request.Title.Trim(),
            Body = request.Body.Trim(),
            ReferenceType = "coordinator_action",
            ReferenceId = GetUserId(),
            IsRead = false,
            CreatedAt = DateTime.UtcNow
        };
        _db.Notifications.Add(n);
        await _db.SaveChangesAsync();

        await _audit.LogAsync(GetUserId(), "PARTICIPANT_NOTIFIED", "notifications", n.Id.ToString(),
            new { targetUserId = userId, n.Type },
            HttpContext.Connection.RemoteIpAddress?.ToString(), Request.Headers.UserAgent.ToString());

        return StatusCode(201, ApiResponse<Notification>.Created(n, "Notification dispatched to participant."));
    }

    // ── Lever 3: Elevate or Reclassify Competitive Category Tier ──
    [HttpPatch("participants/{userId:long}/reclassify")]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status200OK)]
    public async Task<IActionResult> ReclassifyParticipant(long userId, [FromBody] ReclassifyParticipantRequest request)
    {
        var user = await _db.Users.FindAsync(userId);
        if (user is null) return NotFound(ApiResponse.Fail("Participant not found.", 404));
        if (!await _db.CompetitionCategories.AnyAsync(c => c.Id == request.CategoryId && c.IsActive))
            return BadRequest(ApiResponse.Fail("Invalid competition category."));

        var regQ = _db.CompetitionRegistrations.Where(r => r.UserId == userId);
        if (request.SeasonId.HasValue) regQ = regQ.Where(r => r.SeasonId == request.SeasonId.Value);
        var reg = await regQ.OrderByDescending(r => r.RegisteredAt).FirstOrDefaultAsync();
        if (reg is null) return NotFound(ApiResponse.Fail("Participant has no competition registration.", 404));

        var oldCategory = reg.CategoryId;
        var oldTier = user.TierLevel;

        await using var tx = await _db.Database.BeginTransactionAsync();
        reg.CategoryId = request.CategoryId;
        reg.Version++;

        var port = await _db.CompetitionSubmissions.FirstOrDefaultAsync(p => p.RegistrationId == reg.Id);
        if (port is not null)
        {
            port.CategoryId = request.CategoryId;
            port.Version++;
            port.UpdatedAt = DateTime.UtcNow;
        }

        if (!string.IsNullOrWhiteSpace(request.TierLevel))
        {
            user.TierLevel = request.TierLevel.Trim();
            user.UpdatedAt = DateTime.UtcNow;
        }

        await _db.SaveChangesAsync();
        await tx.CommitAsync();

        await _audit.LogAsync(GetUserId(), "PARTICIPANT_RECLASSIFIED", "competition_registrations", reg.Id.ToString(),
            new { userId, oldCategory, newCategory = request.CategoryId, oldTier, newTier = user.TierLevel, request.Reason },
            HttpContext.Connection.RemoteIpAddress?.ToString(), Request.Headers.UserAgent.ToString());

        return Ok(ApiResponse.Ok("Participant reclassified successfully."));
    }

    // ── Lever 4: Temporary Account Suspension / Reactivation ──
    [HttpPatch("participants/{userId:long}/status")]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status200OK)]
    public async Task<IActionResult> UpdateAccountStatus(long userId, [FromBody] UpdateParticipantStatusRequest request)
    {
        var user = await _db.Users.FindAsync(userId);
        if (user is null) return NotFound(ApiResponse.Fail("Participant not found.", 404));
        if (user.UserType == "admin")
            return StatusCode(403, ApiResponse.Fail("Admin accounts cannot be suspended via coordinator controls.", 403));

        var status = request.AccountStatus.Trim().ToLowerInvariant();
        user.AccountStatus = status;
        user.IsActive = status == "active";
        user.UpdatedAt = DateTime.UtcNow;

        if (status == "suspended")
        {
            var tokens = await _db.RefreshTokens
                .Where(t => t.UserId == userId && t.RevokedAt == null)
                .ToListAsync();
            foreach (var rt in tokens)
                rt.RevokedAt = DateTime.UtcNow;
        }

        await _db.SaveChangesAsync();
        await _audit.LogAsync(GetUserId(), status == "suspended" ? "PARTICIPANT_SUSPENDED" : "PARTICIPANT_REACTIVATED",
            "users", userId.ToString(), new { status, request.Reason },
            HttpContext.Connection.RemoteIpAddress?.ToString(), Request.Headers.UserAgent.ToString());

        return Ok(ApiResponse.Ok($"Participant account status set to '{status}'."));
    }

    // ── Lever 5: Export Complete Accredited Reading Portfolio to Jury Panels ──
    [HttpGet("participants/{userId:long}/portfolio/export")]
    [Produces("application/json", "text/csv")]
    public async Task<IActionResult> ExportPortfolio(long userId, [FromQuery] string format = "csv")
    {
        var user = await _db.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == userId);
        if (user is null) return NotFound(ApiResponse.Fail("Participant not found.", 404));

        var portfolio = await _db.CompetitionSubmissions.AsNoTracking()
            .Where(p => p.UserId == userId)
            .OrderByDescending(p => p.CreatedAt)
            .FirstOrDefaultAsync();
        if (portfolio is null) return NotFound(ApiResponse.Fail("No competition portfolio found for this participant.", 404));

        var rows = await (from i in _db.CompetitionSubmissionItems.AsNoTracking()
                          join b in _db.Books.AsNoTracking() on i.BookId equals b.Id
                          where i.PortfolioId == portfolio.Id
                          orderby i.AddedAt
                          select new
                          {
                              i.BookId,
                              b.Title,
                              Author = b.Author != null ? b.Author.Name : string.Empty,
                              b.Publisher,
                              b.PageCount,
                              i.WordCount,
                              i.VerificationStatus,
                              i.AddedAt,
                              i.SummaryText
                          }).ToListAsync();

        var fmt = format.Trim().ToLowerInvariant();
        if (fmt == "json")
            return Ok(ApiResponse<object>.Ok(new
            {
                user.Id,
                user.FullName,
                user.Username,
                portfolio.DossierStatus,
                portfolio.BooksSubmittedCount,
                portfolio.PagesSubmittedCount,
                Items = rows
            }));

        if (fmt != "csv")
            return BadRequest(ApiResponse.Fail("Format must be 'csv' or 'json'."));

        var sb = new StringBuilder();
        sb.AppendLine("book_id,title,author,publisher,page_count,word_count,verification_status,added_at,summary_text");
        foreach (var r in rows)
        {
            static string Esc(string? v) => $"\"{(v ?? string.Empty).Replace("\"", "\"\"")}\"";
            sb.AppendLine($"{r.BookId},{Esc(r.Title)},{Esc(r.Author)},{Esc(r.Publisher)},{r.PageCount ?? 0},{r.WordCount},{Esc(r.VerificationStatus)},{r.AddedAt:O},{Esc(r.SummaryText)}");
        }
        return File(Encoding.UTF8.GetBytes(sb.ToString()), "text/csv; charset=utf-8", $"nrp-portfolio-{userId}.csv");
    }

    private async Task<List<CategoryShareDto>> ComputeCategoryDistributionAsync(long userId)
    {
        var bookIds = await _db.UserBooks.AsNoTracking()
            .Where(ub => ub.UserId == userId && !ub.IsDeleted)
            .Select(ub => ub.BookId)
            .ToListAsync();
        if (bookIds.Count == 0) return [];

        var groups = await _db.BookCategories.AsNoTracking()
            .Where(bc => bookIds.Contains(bc.BookId))
            .GroupBy(bc => new { bc.CategoryId, bc.Category.Name, bc.Category.NameAr })
            .Select(g => new { g.Key.CategoryId, g.Key.Name, g.Key.NameAr, Count = g.Count() })
            .OrderByDescending(g => g.Count)
            .ToListAsync();

        var total = groups.Sum(g => g.Count);
        if (total == 0) return [];

        return groups.Select(g => new CategoryShareDto
        {
            CategoryId = g.CategoryId,
            Name = g.Name,
            NameAr = g.NameAr,
            BookCount = g.Count,
            Percentage = Math.Round((double)g.Count / total * 100.0, 1)
        }).ToList();
    }

    private long? GetUserId()
    {
        var claim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        return claim is not null && long.TryParse(claim, out var id) ? id : null;
    }
}
