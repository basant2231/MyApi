using System.Security.Cryptography;
using Microsoft.EntityFrameworkCore;
using MyApi.Data;
using MyApi.Models;
using MyApi.Models.DTOs;

namespace MyApi.Services;

public interface IComplaintService
{
    Task<ComplaintResponse> CreateAsync(CreateComplaintRequest request, long userId);
    Task<List<ComplaintResponse>> GetMyAsync(long userId, string? filter = "all");
    Task<ComplaintMySummaryResponse> GetMySummaryAsync(long userId, string? filter = "all");
    Task<ComplaintResponse> GetByIdAsync(long id, long userId, string userType);
    Task<List<ComplaintResponse>> GetQueueAsync(string? status, string? priority);
    Task<ComplaintResponse> UpdateStatusAsync(long id, UpdateComplaintStatusRequest request, long staffUserId);
    Task<ComplaintResponse> ReplyAsync(long id, ReplyComplaintRequest request, long staffUserId, string staffUserType);
    Task<ComplaintResponse> EscalateAsync(long id, EscalateComplaintRequest request, long staffUserId);
    Task<ComplaintResponse> CloseAsync(long id, CloseComplaintRequest request, long staffUserId, string staffUserType);
}

public class ComplaintService : IComplaintService
{
    private readonly AppDbContext _db;

    public ComplaintService(AppDbContext db) => _db = db;

    public async Task<ComplaintResponse> CreateAsync(CreateComplaintRequest request, long userId)
    {
        Asset? attachment = null;
        if (request.AttachmentAssetId.HasValue)
        {
            attachment = await ValidateOwnedComplaintAssetAsync(request.AttachmentAssetId.Value, userId, isAdmin: false);
        }
        else if (!string.IsNullOrWhiteSpace(request.AttachmentUrl))
        {
            attachment = new Asset
            {
                Url = request.AttachmentUrl.Trim(),
                Type = "complaint_attachment",
                OwnerUserId = userId,
                CreatedAt = DateTime.UtcNow
            };
            _db.Assets.Add(attachment);
        }

        var ticket = $"NRP-{DateTime.UtcNow.Year}-{Convert.ToHexString(RandomNumberGenerator.GetBytes(3))}";
        var now = DateTime.UtcNow;

        var complaint = new Complaint
        {
            TicketNumber = ticket,
            UserId = userId,
            SeasonId = request.SeasonId,
            ParentAppealComplaintId = request.ParentAppealComplaintId,
            ComplaintType = request.ComplaintType.Trim(),
            Priority = request.Priority.Trim().ToLowerInvariant(),
            Subject = request.Subject.Trim(),
            Description = request.Description.Trim(),
            AttachmentAssetId = attachment?.Id > 0 ? attachment.Id : null,
            AttachmentAsset = attachment?.Id > 0 ? null : attachment,
            Status = "open",
            SlaDueAt = ComplaintsHelper.AddEgyptBusinessDays(now, 5),
            CreatedAt = now,
            UpdatedAt = now
        };

        complaint.Updates.Add(new ComplaintUpdate
        {
            AuthorUserId = userId,
            StatusSnapshot = "open",
            Message = "تم تسجيل الشكوى بنجاح وإحالتها إلى قائمة المراجعة.",
            CreatedAt = now
        });

        _db.Complaints.Add(complaint);
        await _db.SaveChangesAsync();

        if (attachment is not null)
            complaint.AttachmentAsset = attachment;

        return (await MapManyAsync([complaint], isStaff: false))[0];
    }

    public async Task<List<ComplaintResponse>> GetMyAsync(long userId, string? filter = "all")
    {
        var normalizedFilter = ComplaintsHelper.NormalizeFilter(filter);
        var query = _db.Complaints.AsNoTracking()
            .Include(c => c.AttachmentAsset)
            .Include(c => c.Updates.OrderBy(u => u.CreatedAt))
            .Where(c => c.UserId == userId);

        query = normalizedFilter switch
        {
            "open" => query.Where(c => c.Status == "open" || c.Status == "under_review" || c.Status == "in_progress"),
            "closed" => query.Where(c => c.Status == "resolved" || c.Status == "closed"),
            _ => query
        };

        var rows = await query.OrderByDescending(c => c.CreatedAt).ToListAsync();
        return await MapManyAsync(rows, isStaff: false);
    }

    public async Task<ComplaintMySummaryResponse> GetMySummaryAsync(long userId, string? filter = "all")
    {
        var normalizedFilter = ComplaintsHelper.NormalizeFilter(filter);
        var allRows = await _db.Complaints.AsNoTracking()
            .Include(c => c.AttachmentAsset)
            .Include(c => c.Updates.OrderBy(u => u.CreatedAt))
            .Where(c => c.UserId == userId)
            .OrderByDescending(c => c.CreatedAt)
            .ToListAsync();

        var openCount = allRows.Count(c => !ComplaintsHelper.IsClosedStatus(c.Status));
        var closedCount = allRows.Count - openCount;

        var filtered = normalizedFilter switch
        {
            "open" => allRows.Where(c => !ComplaintsHelper.IsClosedStatus(c.Status)).ToList(),
            "closed" => allRows.Where(c => ComplaintsHelper.IsClosedStatus(c.Status)).ToList(),
            _ => allRows
        };

        return new ComplaintMySummaryResponse
        {
            AllCount = allRows.Count,
            OpenCount = openCount,
            ClosedCount = closedCount,
            ActiveFilter = normalizedFilter,
            SlaTextAr = ComplaintsHelper.DefaultSlaTextAr,
            Items = await MapManyAsync(filtered, isStaff: false)
        };
    }

    public async Task<ComplaintResponse> GetByIdAsync(long id, long userId, string userType)
    {
        var complaint = await _db.Complaints.AsNoTracking()
            .Include(c => c.AttachmentAsset)
            .Include(c => c.Updates.OrderBy(u => u.CreatedAt))
            .FirstOrDefaultAsync(c => c.Id == id)
            ?? throw new KeyNotFoundException("Complaint not found.");

        var isStaff = userType is "admin" or "coordinator" or "auditor";
        if (complaint.UserId != userId && !isStaff)
            throw new KeyNotFoundException("Complaint not found.");

        return (await MapManyAsync([complaint], isStaff))[0];
    }

    public async Task<List<ComplaintResponse>> GetQueueAsync(string? status, string? priority)
    {
        var query = _db.Complaints.AsNoTracking()
            .Include(c => c.AttachmentAsset)
            .Include(c => c.Updates.OrderBy(u => u.CreatedAt))
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(status))
            query = query.Where(c => c.Status == status.Trim().ToLowerInvariant());
        if (!string.IsNullOrWhiteSpace(priority))
            query = query.Where(c => c.Priority == priority.Trim().ToLowerInvariant());

        var rows = await query.OrderBy(c => c.SlaDueAt).ToListAsync();
        return await MapManyAsync(rows, isStaff: true);
    }

    public async Task<ComplaintResponse> UpdateStatusAsync(long id, UpdateComplaintStatusRequest request, long staffUserId)
    {
        var complaint = await _db.Complaints
            .Include(c => c.AttachmentAsset)
            .Include(c => c.Updates)
            .FirstOrDefaultAsync(c => c.Id == id)
            ?? throw new KeyNotFoundException("Complaint not found.");

        var prevStatus = complaint.Status;
        var prevCoord = complaint.AssignedCoordinatorId;
        var now = DateTime.UtcNow;

        complaint.Status = request.Status;
        if (request.OfficialResolutionDecision is not null)
            complaint.OfficialResolutionDecision = request.OfficialResolutionDecision.Trim();
        if (request.AssignedCoordinatorId.HasValue)
        {
            var coordExists = await _db.Users.AsNoTracking().AnyAsync(u => u.Id == request.AssignedCoordinatorId.Value);
            if (!coordExists)
                throw new KeyNotFoundException("Assigned coordinator not found.");
            complaint.AssignedCoordinatorId = request.AssignedCoordinatorId;
        }
        if (ComplaintsHelper.IsClosedStatus(request.Status))
            complaint.ResolvedAt = now;

        complaint.Version++;
        complaint.UpdatedAt = now;

        complaint.Updates.Add(new ComplaintUpdate
        {
            ComplaintId = complaint.Id,
            AuthorUserId = staffUserId,
            PreviousStatus = prevStatus,
            StatusSnapshot = complaint.Status,
            PreviousAssignedCoordinatorId = prevCoord,
            NewAssignedCoordinatorId = complaint.AssignedCoordinatorId,
            Message = request.Message.Trim(),
            CreatedAt = now
        });

        await _db.SaveChangesAsync();
        return (await MapManyAsync([complaint], isStaff: true))[0];
    }

    public async Task<ComplaintResponse> ReplyAsync(long id, ReplyComplaintRequest request, long staffUserId, string staffUserType)
    {
        var complaint = await _db.Complaints
            .Include(c => c.AttachmentAsset)
            .Include(c => c.Updates)
            .FirstOrDefaultAsync(c => c.Id == id)
            ?? throw new KeyNotFoundException("Complaint not found.");

        if (request.AttachmentAssetId.HasValue)
            await ValidateOwnedComplaintAssetAsync(request.AttachmentAssetId.Value, staffUserId, staffUserType == "admin");

        var prevStatus = complaint.Status;
        var prevCoord = complaint.AssignedCoordinatorId;
        var now = DateTime.UtcNow;

        if (!complaint.AssignedCoordinatorId.HasValue)
            complaint.AssignedCoordinatorId = staffUserId;

        if (!string.IsNullOrWhiteSpace(request.Status))
            complaint.Status = request.Status.Trim().ToLowerInvariant();
        else if (complaint.Status == "open")
            complaint.Status = "under_review";

        if (ComplaintsHelper.IsClosedStatus(complaint.Status) && !complaint.ResolvedAt.HasValue)
            complaint.ResolvedAt = now;

        complaint.Version++;
        complaint.UpdatedAt = now;

        complaint.Updates.Add(new ComplaintUpdate
        {
            ComplaintId = complaint.Id,
            AuthorUserId = staffUserId,
            PreviousStatus = prevStatus,
            StatusSnapshot = complaint.Status,
            PreviousAssignedCoordinatorId = prevCoord,
            NewAssignedCoordinatorId = complaint.AssignedCoordinatorId,
            AttachmentAssetId = request.AttachmentAssetId,
            Message = request.Message.Trim(),
            CreatedAt = now
        });

        await _db.SaveChangesAsync();
        return (await MapManyAsync([complaint], isStaff: true))[0];
    }

    public async Task<ComplaintResponse> EscalateAsync(long id, EscalateComplaintRequest request, long staffUserId)
    {
        var complaint = await _db.Complaints
            .Include(c => c.AttachmentAsset)
            .Include(c => c.Updates)
            .FirstOrDefaultAsync(c => c.Id == id)
            ?? throw new KeyNotFoundException("Complaint not found.");

        if (ComplaintsHelper.IsClosedStatus(complaint.Status))
            throw new InvalidOperationException("Cannot escalate a resolved or closed complaint.");

        var prevStatus = complaint.Status;
        var prevCoord = complaint.AssignedCoordinatorId;
        var now = DateTime.UtcNow;

        complaint.Priority = "urgent";
        if (request.AssignedCoordinatorId.HasValue)
        {
            var coordExists = await _db.Users.AsNoTracking().AnyAsync(u => u.Id == request.AssignedCoordinatorId.Value);
            if (!coordExists)
                throw new KeyNotFoundException("Assigned coordinator not found.");
            complaint.AssignedCoordinatorId = request.AssignedCoordinatorId.Value;
        }
        else if (!complaint.AssignedCoordinatorId.HasValue)
        {
            complaint.AssignedCoordinatorId = staffUserId;
        }

        if (complaint.Status == "open")
            complaint.Status = "under_review";

        complaint.Version++;
        complaint.UpdatedAt = now;

        complaint.Updates.Add(new ComplaintUpdate
        {
            ComplaintId = complaint.Id,
            AuthorUserId = staffUserId,
            PreviousStatus = prevStatus,
            StatusSnapshot = complaint.Status,
            PreviousAssignedCoordinatorId = prevCoord,
            NewAssignedCoordinatorId = complaint.AssignedCoordinatorId,
            Message = string.IsNullOrWhiteSpace(request.Message)
                ? ComplaintsHelper.DefaultEscalationMessageAr
                : request.Message.Trim(),
            CreatedAt = now
        });

        await _db.SaveChangesAsync();
        return (await MapManyAsync([complaint], isStaff: true))[0];
    }

    public async Task<ComplaintResponse> CloseAsync(long id, CloseComplaintRequest request, long staffUserId, string staffUserType)
    {
        var complaint = await _db.Complaints
            .Include(c => c.AttachmentAsset)
            .Include(c => c.Updates)
            .FirstOrDefaultAsync(c => c.Id == id)
            ?? throw new KeyNotFoundException("Complaint not found.");

        if (request.ResolutionAttachmentAssetId.HasValue)
            await ValidateOwnedComplaintAssetAsync(request.ResolutionAttachmentAssetId.Value, staffUserId, staffUserType == "admin");

        var prevStatus = complaint.Status;
        var prevCoord = complaint.AssignedCoordinatorId;
        var now = DateTime.UtcNow;

        complaint.Status = request.Status.Trim().ToLowerInvariant();
        if (!complaint.AssignedCoordinatorId.HasValue)
            complaint.AssignedCoordinatorId = staffUserId;
        if (!string.IsNullOrWhiteSpace(request.OfficialResolutionDecision))
            complaint.OfficialResolutionDecision = request.OfficialResolutionDecision.Trim();
        if (request.ResolutionAttachmentAssetId.HasValue)
            complaint.ResolutionAttachmentAssetId = request.ResolutionAttachmentAssetId.Value;

        complaint.ResolvedAt = now;
        complaint.Version++;
        complaint.UpdatedAt = now;

        complaint.Updates.Add(new ComplaintUpdate
        {
            ComplaintId = complaint.Id,
            AuthorUserId = staffUserId,
            PreviousStatus = prevStatus,
            StatusSnapshot = complaint.Status,
            PreviousAssignedCoordinatorId = prevCoord,
            NewAssignedCoordinatorId = complaint.AssignedCoordinatorId,
            AttachmentAssetId = request.ResolutionAttachmentAssetId,
            Message = request.Message.Trim(),
            CreatedAt = now
        });

        await _db.SaveChangesAsync();
        return (await MapManyAsync([complaint], isStaff: true))[0];
    }

    private async Task<Asset> ValidateOwnedComplaintAssetAsync(long assetId, long callerUserId, bool isAdmin)
    {
        var asset = await _db.Assets.AsNoTracking().FirstOrDefaultAsync(a => a.Id == assetId)
            ?? throw new KeyNotFoundException("Attachment asset not found.");

        if (!isAdmin && asset.OwnerUserId != callerUserId)
            throw new UnauthorizedAccessException("You cannot attach a file owned by another user.");

        if (!string.Equals(asset.Type, "complaint_attachment", StringComparison.OrdinalIgnoreCase))
            throw new ArgumentException("Asset must be uploaded with type 'complaint_attachment'.", nameof(assetId));

        return asset;
    }

    private async Task<List<ComplaintResponse>> MapManyAsync(IReadOnlyList<Complaint> rows, bool isStaff)
    {
        if (rows.Count == 0) return [];

        // Batch-load extra assets (resolution attachments + update attachments)
        var extraAssetIds = rows
            .Select(c => c.ResolutionAttachmentAssetId)
            .Concat(rows.SelectMany(c => c.Updates).Select(u => u.AttachmentAssetId))
            .Where(id => id.HasValue)
            .Select(id => id!.Value)
            .Distinct()
            .ToArray();

        var assetMap = extraAssetIds.Length == 0
            ? new Dictionary<long, Asset>()
            : await _db.Assets.AsNoTracking()
                .Where(a => extraAssetIds.Contains(a.Id))
                .ToDictionaryAsync(a => a.Id);

        // Zero-PII public display names for assigned coordinators & update authors (safe for participants)
        var displayUserIds = rows
            .Select(c => c.AssignedCoordinatorId)
            .Concat(rows.SelectMany(c => c.Updates).Select(u => u.AuthorUserId))
            .Where(id => id.HasValue)
            .Select(id => id!.Value)
            .Distinct()
            .ToArray();

        var authorCards = await SocialLookupHelper.LoadAuthorCardsAsync(_db, displayUserIds);

        // Staff-only reporter card (NEVER loaded or returned for participants!)
        var reporterMap = new Dictionary<long, ComplaintReporterCardDto>();
        if (isStaff)
        {
            var reporterIds = rows.Select(c => c.UserId).Distinct().ToArray();
            var users = await _db.Users.AsNoTracking()
                .Where(u => reporterIds.Contains(u.Id))
                .Select(u => new { u.Id, u.FullName, u.Username, u.Phone, u.PrimaryGovernorateId, u.SelectedCategoryId })
                .ToListAsync();

            var govIds = users.Where(u => u.PrimaryGovernorateId.HasValue).Select(u => u.PrimaryGovernorateId!.Value).Distinct().ToArray();
            var catIds = users.Where(u => u.SelectedCategoryId.HasValue).Select(u => u.SelectedCategoryId!.Value).Distinct().ToArray();

            var govNames = govIds.Length == 0
                ? new Dictionary<long, string>()
                : await _db.Governorates.AsNoTracking()
                    .Where(g => govIds.Contains(g.Id))
                    .ToDictionaryAsync(g => g.Id, g => g.NameAr ?? g.Name);

            var catNames = catIds.Length == 0
                ? new Dictionary<long, string>()
                : await _db.CompetitionCategories.AsNoTracking()
                    .Where(c => catIds.Contains(c.Id))
                    .ToDictionaryAsync(c => c.Id, c => c.CardTitleAr ?? c.NameAr);

            foreach (var u in users)
            {
                reporterMap[u.Id] = new ComplaintReporterCardDto
                {
                    UserId = u.Id,
                    FullName = !string.IsNullOrWhiteSpace(u.FullName) ? u.FullName! : u.Username,
                    Phone = u.Phone,
                    GovernorateNameAr = u.PrimaryGovernorateId.HasValue && govNames.TryGetValue(u.PrimaryGovernorateId.Value, out var gn) ? gn : null,
                    CategoryTitleAr = u.SelectedCategoryId.HasValue && catNames.TryGetValue(u.SelectedCategoryId.Value, out var cn) ? cn : null
                };
            }
        }

        var result = new List<ComplaintResponse>(rows.Count);
        foreach (var c in rows)
        {
            var orderedUpdates = c.Updates.OrderBy(u => u.CreatedAt).ThenBy(u => u.Id).ToList();
            var mappedUpdates = orderedUpdates.Select(u =>
            {
                var isStaffReply = u.AuthorUserId.HasValue && u.AuthorUserId.Value != c.UserId;
                string? authorName = null;
                if (u.AuthorUserId.HasValue && authorCards.TryGetValue(u.AuthorUserId.Value, out var card))
                    authorName = card.DisplayName;
                string? uAttachUrl = null;
                if (u.AttachmentAssetId.HasValue && assetMap.TryGetValue(u.AttachmentAssetId.Value, out var ua))
                    uAttachUrl = ua.Url;

                return new ComplaintUpdateResponse
                {
                    Id = u.Id,
                    PreviousStatus = u.PreviousStatus,
                    StatusSnapshot = u.StatusSnapshot,
                    StatusLabelAr = ComplaintsHelper.GetStatusLabelAr(u.StatusSnapshot),
                    AuthorUserId = u.AuthorUserId,
                    AuthorName = authorName,
                    IsStaffReply = isStaffReply,
                    AttachmentAssetId = u.AttachmentAssetId,
                    AttachmentUrl = uAttachUrl,
                    Message = u.Message,
                    CreatedAt = u.CreatedAt
                };
            }).ToList();

            var latestStaffReply = mappedUpdates.LastOrDefault(u => u.IsStaffReply);
            var hasStaffReplies = latestStaffReply is not null;
            var isUnassigned = !c.AssignedCoordinatorId.HasValue;

            string? assignedCoordName = null;
            if (c.AssignedCoordinatorId.HasValue && authorCards.TryGetValue(c.AssignedCoordinatorId.Value, out var coordCard))
                assignedCoordName = coordCard.DisplayName;

            Asset? resAsset = null;
            if (c.ResolutionAttachmentAssetId.HasValue)
                assetMap.TryGetValue(c.ResolutionAttachmentAssetId.Value, out resAsset);

            result.Add(new ComplaintResponse
            {
                Id = c.Id,
                TicketNumber = c.TicketNumber,
                UserId = c.UserId,
                SeasonId = c.SeasonId,
                ComplaintType = c.ComplaintType,
                ComplaintTypeLabelAr = ComplaintsHelper.GetComplaintTypeLabelAr(c.ComplaintType),
                Priority = c.Priority,
                PriorityLabelAr = ComplaintsHelper.GetPriorityLabelAr(c.Priority),
                Subject = c.Subject,
                Description = c.Description,
                AttachmentAssetId = c.AttachmentAssetId ?? c.AttachmentAsset?.Id,
                AttachmentUrl = c.AttachmentAsset?.Url,
                AttachmentFileName = ComplaintsHelper.ExtractFileName(c.AttachmentAsset),
                AttachmentMimeType = c.AttachmentAsset?.MimeType,
                AttachmentSizeBytes = c.AttachmentAsset?.FileSizeBytes,
                ResolutionAttachmentAssetId = c.ResolutionAttachmentAssetId,
                ResolutionAttachmentUrl = resAsset?.Url,
                OfficialResolutionDecision = c.OfficialResolutionDecision,
                Status = c.Status,
                StatusLabelAr = ComplaintsHelper.GetStatusLabelAr(c.Status),
                SlaTextAr = ComplaintsHelper.DefaultSlaTextAr,
                AssignedCoordinatorId = c.AssignedCoordinatorId,
                AssignedCoordinatorName = assignedCoordName,
                IsUnassigned = isUnassigned,
                HasStaffReplies = hasStaffReplies,
                EmptyFollowUpMessageAr = ComplaintsHelper.BuildEmptyFollowUpMessage(hasStaffReplies, isUnassigned),
                LatestStaffReply = latestStaffReply,
                Reporter = isStaff && reporterMap.TryGetValue(c.UserId, out var rep) ? rep : null,
                Timeline = ComplaintsHelper.BuildTimeline(c, orderedUpdates),
                SlaDueAt = c.SlaDueAt,
                ResolvedAt = c.ResolvedAt,
                CreatedAt = c.CreatedAt,
                UpdatedAt = c.UpdatedAt,
                Updates = mappedUpdates
            });
        }

        return result;
    }
}
