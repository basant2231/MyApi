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
[Route("api/coordinator")]
[Tags("Coordinator")]
[Authorize]
[Produces("application/json")]
public class CoordinatorController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly IReportRenderer _renderer;

    public CoordinatorController(AppDbContext db, IReportRenderer renderer)
    {
        _db = db;
        _renderer = renderer;
    }

    [Authorize(Policy = "RequireCoordinatorOrAdmin")]
    [HttpGet("profile")]
    [ProducesResponseType(typeof(ApiResponse<CoordinatorProfile>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetProfile()
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized(ApiResponse.Fail("Invalid token.", 401));

        var profile = await _db.CoordinatorProfiles.AsNoTracking().FirstOrDefaultAsync(p => p.UserId == userId.Value);
        if (profile is null) return NotFound(ApiResponse.Fail("Coordinator profile not found.", 404));
        return Ok(ApiResponse<CoordinatorProfile>.Ok(profile));
    }

    [Authorize(Policy = "RequireCoordinatorOrAdmin")]
    [HttpPut("profile")]
    [ProducesResponseType(typeof(ApiResponse<CoordinatorProfile>), StatusCodes.Status200OK)]
    public async Task<IActionResult> UpsertProfile([FromBody] UpsertCoordinatorProfileRequest request)
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized(ApiResponse.Fail("Invalid token.", 401));
        if (string.IsNullOrWhiteSpace(request.JobTitle))
            return BadRequest(ApiResponse.Fail("JobTitle is required."));

        var profile = await _db.CoordinatorProfiles.FindAsync(userId.Value);
        if (profile is null)
        {
            profile = new CoordinatorProfile
            {
                UserId = userId.Value,
                JobTitle = request.JobTitle.Trim(),
                InviteCode = request.InviteCode?.Trim(),
                HireDate = request.HireDate,
                AssignedGovernorateId = request.AssignedGovernorateId,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };
            _db.CoordinatorProfiles.Add(profile);
        }
        else
        {
            profile.JobTitle = request.JobTitle.Trim();
            if (request.InviteCode is not null) profile.InviteCode = request.InviteCode.Trim();
            if (request.HireDate.HasValue) profile.HireDate = request.HireDate;
            if (request.AssignedGovernorateId.HasValue) profile.AssignedGovernorateId = request.AssignedGovernorateId;
            profile.UpdatedAt = DateTime.UtcNow;
        }

        await _db.SaveChangesAsync();
        return Ok(ApiResponse<CoordinatorProfile>.Ok(profile, "Coordinator profile saved."));
    }

    [HttpPost("verifications")]
    [ProducesResponseType(typeof(ApiResponse<CoordinatorVerification>), StatusCodes.Status201Created)]
    public async Task<IActionResult> RequestVerification([FromBody] CreateCoordinatorVerificationRequest request)
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized(ApiResponse.Fail("Invalid token.", 401));

        Asset? doc = null;
        if (!string.IsNullOrWhiteSpace(request.DocumentUrl))
        {
            doc = new Asset
            {
                Url = request.DocumentUrl.Trim(),
                Type = "verification_doc",
                OwnerUserId = userId.Value,
                CreatedAt = DateTime.UtcNow
            };
            _db.Assets.Add(doc);
            await _db.SaveChangesAsync();
        }

        var v = new CoordinatorVerification
        {
            UserId = userId.Value,
            DocumentAssetId = doc?.Id,
            RequestedScopeType = request.RequestedScopeType,
            RequestedGovernorateId = request.RequestedGovernorateId,
            RequestedInstitutionId = request.RequestedInstitutionId,
            Status = "pending",
            CreatedAt = DateTime.UtcNow
        };
        _db.CoordinatorVerifications.Add(v);
        await _db.SaveChangesAsync();
        return StatusCode(201, ApiResponse<CoordinatorVerification>.Created(v, "Verification request submitted."));
    }

    [HttpGet("verifications/my")]
    [ProducesResponseType(typeof(ApiResponse<List<CoordinatorVerification>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetMyVerifications()
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized(ApiResponse.Fail("Invalid token.", 401));
        var rows = await _db.CoordinatorVerifications.AsNoTracking()
            .Where(v => v.UserId == userId.Value).OrderByDescending(v => v.CreatedAt).ToListAsync();
        return Ok(ApiResponse<List<CoordinatorVerification>>.Ok(rows));
    }

    [Authorize(Policy = "RequireAdmin")]
    [HttpGet("verifications")]
    [ProducesResponseType(typeof(ApiResponse<List<CoordinatorVerification>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> ListVerifications([FromQuery] string? status = null)
    {
        var q = _db.CoordinatorVerifications.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(status)) q = q.Where(v => v.Status == status.Trim().ToLowerInvariant());
        return Ok(ApiResponse<List<CoordinatorVerification>>.Ok(await q.OrderByDescending(v => v.CreatedAt).ToListAsync()));
    }

    [Authorize(Policy = "RequireAdmin")]
    [HttpPatch("verifications/{id:long}/review")]
    [ProducesResponseType(typeof(ApiResponse<CoordinatorVerification>), StatusCodes.Status200OK)]
    public async Task<IActionResult> ReviewVerification(long id, [FromBody] ReviewCoordinatorVerificationRequest request)
    {
        var adminId = GetUserId();
        if (adminId is null) return Unauthorized(ApiResponse.Fail("Invalid token.", 401));
        if (request.Decision is not ("approved" or "rejected"))
            return BadRequest(ApiResponse.Fail("Decision must be 'approved' or 'rejected'."));

        var v = await _db.CoordinatorVerifications.FindAsync(id);
        if (v is null) return NotFound(ApiResponse.Fail("Verification request not found.", 404));

        v.Status = request.Decision;
        v.VerifiedByUserId = adminId.Value;
        v.VerifiedAt = DateTime.UtcNow;
        v.RejectionReason = request.Decision == "rejected" ? request.RejectionReason?.Trim() : null;
        await _db.SaveChangesAsync();
        return Ok(ApiResponse<CoordinatorVerification>.Ok(v, $"Verification {v.Status}."));
    }

    [Authorize(Policy = "RequireAdmin")]
    [HttpPost("assignments")]
    [ProducesResponseType(typeof(ApiResponse<CoordinatorAssignment>), StatusCodes.Status201Created)]
    public async Task<IActionResult> CreateAssignment([FromBody] CreateCoordinatorAssignmentRequest request)
    {
        var adminId = GetUserId();
        if (adminId is null) return Unauthorized(ApiResponse.Fail("Invalid token.", 401));

        var assignment = new CoordinatorAssignment
        {
            UserId = request.UserId,
            ScopeType = request.ScopeType,
            GovernorateId = request.GovernorateId,
            AdministrationId = request.AdministrationId,
            InstitutionId = request.InstitutionId,
            CanManageParticipants = request.CanManageParticipants,
            CanApproveSubmissions = request.CanApproveSubmissions,
            CanEvaluate = request.CanEvaluate,
            AssignedByUserId = adminId.Value,
            ValidFrom = DateTime.UtcNow,
            ValidTo = request.ValidTo,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };
        _db.CoordinatorAssignments.Add(assignment);
        await _db.SaveChangesAsync();
        return StatusCode(201, ApiResponse<CoordinatorAssignment>.Created(assignment, "Coordinator assignment created."));
    }

    [Authorize(Policy = "RequireCoordinatorOrAdmin")]
    [HttpGet("assignments")]
    [ProducesResponseType(typeof(ApiResponse<List<CoordinatorAssignment>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAssignments()
        => Ok(ApiResponse<List<CoordinatorAssignment>>.Ok(
            await _db.CoordinatorAssignments.AsNoTracking().OrderByDescending(a => a.CreatedAt).ToListAsync()));

    [Authorize(Policy = "RequireCoordinatorOrAdmin")]
    [HttpPost("reports")]
    [ProducesResponseType(typeof(ApiResponse<ReportExport>), StatusCodes.Status201Created)]
    public async Task<IActionResult> CreateReport([FromBody] CreateReportExportRequest request)
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized(ApiResponse.Fail("Invalid token.", 401));
        var fmt = request.ExportFormat.Trim().ToLowerInvariant();
        if (fmt is not ("csv" or "pdf" or "xlsx"))
            return BadRequest(ApiResponse.Fail("ExportFormat must be 'csv', 'pdf', or 'xlsx'."));

        var export = new ReportExport
        {
            CoordinatorUserId = userId.Value,
            SeasonId = request.SeasonId,
            GovernorateId = request.GovernorateId,
            ReportType = request.ReportType.Trim(),
            ExportFormat = fmt,
            Status = "completed",
            CompletedAt = DateTime.UtcNow,
            CreatedAt = DateTime.UtcNow
        };
        _db.ReportExports.Add(export);
        await _db.SaveChangesAsync();
        export.FileUrl = $"/api/coordinator/reports/{export.Id}/download";
        await _db.SaveChangesAsync();

        return StatusCode(201, ApiResponse<ReportExport>.Created(export, "Report export ready for download."));
    }

    [Authorize(Policy = "RequireCoordinatorOrAdmin")]
    [HttpGet("reports")]
    [ProducesResponseType(typeof(ApiResponse<List<ReportExport>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> ListReports()
        => Ok(ApiResponse<List<ReportExport>>.Ok(
            await _db.ReportExports.AsNoTracking().OrderByDescending(r => r.CreatedAt).ToListAsync()));

    [Authorize(Policy = "RequireCoordinatorOrAdmin")]
    [HttpGet("reports/{id:long}/download")]
    [Produces("text/csv", "application/pdf", "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet")]
    [ProducesResponseType(typeof(FileContentResult), StatusCodes.Status200OK)]
    public async Task<IActionResult> DownloadReport(long id)
    {
        var export = await _db.ReportExports.AsNoTracking().FirstOrDefaultAsync(r => r.Id == id);
        if (export is null) return NotFound(ApiResponse.Fail("Report export not found.", 404));

        var query = _db.GovernoratePerformances.AsNoTracking().AsQueryable();
        if (export.GovernorateId.HasValue)
            query = query.Where(g => g.GovernorateId == export.GovernorateId.Value);

        var rows = await query.OrderBy(g => g.Name).ToListAsync();
        var (bytes, contentType, ext) = _renderer.RenderGovernorateReport(rows, export.ExportFormat, export.ReportType);
        return File(bytes, contentType, $"nrp-report-{export.Id}.{ext}");
    }

    private long? GetUserId()
    {
        var claim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        return claim is not null && long.TryParse(claim, out var id) ? id : null;
    }
}
