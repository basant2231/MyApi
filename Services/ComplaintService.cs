using System.Security.Cryptography;
using Microsoft.EntityFrameworkCore;
using MyApi.Data;
using MyApi.Models;
using MyApi.Models.DTOs;

namespace MyApi.Services;

public interface IComplaintService
{
    Task<ComplaintResponse> CreateAsync(CreateComplaintRequest request, long userId);
    Task<List<ComplaintResponse>> GetMyAsync(long userId);
    Task<ComplaintResponse> GetByIdAsync(long id, long userId, string userType);
    Task<List<ComplaintResponse>> GetQueueAsync(string? status, string? priority);
    Task<ComplaintResponse> UpdateStatusAsync(long id, UpdateComplaintStatusRequest request, long staffUserId);
}

public class ComplaintService : IComplaintService
{
    private readonly AppDbContext _db;

    public ComplaintService(AppDbContext db) => _db = db;

    public async Task<ComplaintResponse> CreateAsync(CreateComplaintRequest request, long userId)
    {
        Asset? attachment = null;
        if (!string.IsNullOrWhiteSpace(request.AttachmentUrl))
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
            Priority = request.Priority,
            Subject = request.Subject.Trim(),
            Description = request.Description.Trim(),
            AttachmentAsset = attachment,
            Status = "open",
            SlaDueAt = now.AddDays(5),
            CreatedAt = now,
            UpdatedAt = now
        };

        complaint.Updates.Add(new ComplaintUpdate
        {
            AuthorUserId = userId,
            StatusSnapshot = "open",
            Message = "Complaint submitted and assigned to review queue.",
            CreatedAt = now
        });

        _db.Complaints.Add(complaint);
        await _db.SaveChangesAsync();

        return Map(complaint);
    }

    public async Task<List<ComplaintResponse>> GetMyAsync(long userId)
    {
        var rows = await _db.Complaints.AsNoTracking()
            .Include(c => c.AttachmentAsset)
            .Include(c => c.Updates.OrderBy(u => u.CreatedAt))
            .Where(c => c.UserId == userId)
            .OrderByDescending(c => c.CreatedAt)
            .ToListAsync();
        return rows.Select(Map).ToList();
    }

    public async Task<ComplaintResponse> GetByIdAsync(long id, long userId, string userType)
    {
        var complaint = await _db.Complaints.AsNoTracking()
            .Include(c => c.AttachmentAsset)
            .Include(c => c.Updates.OrderBy(u => u.CreatedAt))
            .FirstOrDefaultAsync(c => c.Id == id)
            ?? throw new KeyNotFoundException("Complaint not found.");

        if (complaint.UserId != userId && userType is not ("admin" or "coordinator" or "auditor"))
            throw new KeyNotFoundException("Complaint not found.");

        return Map(complaint);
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
        return rows.Select(Map).ToList();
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

        complaint.Status = request.Status;
        if (request.OfficialResolutionDecision is not null)
            complaint.OfficialResolutionDecision = request.OfficialResolutionDecision.Trim();
        if (request.AssignedCoordinatorId.HasValue)
            complaint.AssignedCoordinatorId = request.AssignedCoordinatorId;
        if (request.Status is "resolved" or "closed")
            complaint.ResolvedAt = DateTime.UtcNow;

        complaint.Version++;
        complaint.UpdatedAt = DateTime.UtcNow;

        complaint.Updates.Add(new ComplaintUpdate
        {
            ComplaintId = complaint.Id,
            AuthorUserId = staffUserId,
            PreviousStatus = prevStatus,
            StatusSnapshot = complaint.Status,
            PreviousAssignedCoordinatorId = prevCoord,
            NewAssignedCoordinatorId = complaint.AssignedCoordinatorId,
            Message = request.Message.Trim(),
            CreatedAt = DateTime.UtcNow
        });

        await _db.SaveChangesAsync();
        return Map(complaint);
    }

    private static ComplaintResponse Map(Complaint c) => new()
    {
        Id = c.Id,
        TicketNumber = c.TicketNumber,
        UserId = c.UserId,
        SeasonId = c.SeasonId,
        ComplaintType = c.ComplaintType,
        Priority = c.Priority,
        Subject = c.Subject,
        Description = c.Description,
        AttachmentUrl = c.AttachmentAsset?.Url,
        OfficialResolutionDecision = c.OfficialResolutionDecision,
        Status = c.Status,
        AssignedCoordinatorId = c.AssignedCoordinatorId,
        SlaDueAt = c.SlaDueAt,
        ResolvedAt = c.ResolvedAt,
        CreatedAt = c.CreatedAt,
        UpdatedAt = c.UpdatedAt,
        Updates = c.Updates.OrderBy(u => u.CreatedAt).Select(u => new ComplaintUpdateResponse
        {
            Id = u.Id,
            PreviousStatus = u.PreviousStatus,
            StatusSnapshot = u.StatusSnapshot,
            AuthorUserId = u.AuthorUserId,
            Message = u.Message,
            CreatedAt = u.CreatedAt
        }).ToList()
    };
}
