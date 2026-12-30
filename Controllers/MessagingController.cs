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
[Tags("Messaging")]
[Authorize]
[Produces("application/json")]
public class MessagingController : ControllerBase
{
    private readonly AppDbContext _db;

    public MessagingController(AppDbContext db) => _db = db;

    // ── Notifications ──
    [HttpGet("notifications")]
    [ProducesResponseType(typeof(ApiResponse<List<Notification>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetNotifications([FromQuery] bool unreadOnly = false)
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized(ApiResponse.Fail("Invalid token.", 401));

        var q = _db.Notifications.AsNoTracking().Where(n => n.UserId == userId.Value);
        if (unreadOnly) q = q.Where(n => !n.IsRead);
        var items = await q.OrderByDescending(n => n.CreatedAt).Take(100).ToListAsync();
        return Ok(ApiResponse<List<Notification>>.Ok(items));
    }

    [HttpGet("notifications/unread-count")]
    [ProducesResponseType(typeof(ApiResponse<UnreadNotificationsCountDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetUnreadCount()
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized(ApiResponse.Fail("Invalid token.", 401));

        var count = await _db.Notifications.AsNoTracking()
            .CountAsync(n => n.UserId == userId.Value && !n.IsRead);
        return Ok(ApiResponse<UnreadNotificationsCountDto>.Ok(
            new UnreadNotificationsCountDto { UnreadCount = count, HasUnread = count > 0 }));
    }

    [HttpPatch("notifications/{id:long}/read")]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status200OK)]
    public async Task<IActionResult> MarkRead(long id)
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized(ApiResponse.Fail("Invalid token.", 401));

        var n = await _db.Notifications.FirstOrDefaultAsync(x => x.Id == id && x.UserId == userId.Value);
        if (n is null) return NotFound(ApiResponse.Fail("Notification not found.", 404));
        n.IsRead = true;
        await _db.SaveChangesAsync();
        return Ok(ApiResponse.Ok("Notification marked as read."));
    }

    [HttpPost("notifications/read-all")]
    [ProducesResponseType(typeof(ApiResponse<MarkedReadCountDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> MarkAllRead()
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized(ApiResponse.Fail("Invalid token.", 401));

        var unread = await _db.Notifications.Where(n => n.UserId == userId.Value && !n.IsRead).ToListAsync();
        foreach (var n in unread) n.IsRead = true;
        await _db.SaveChangesAsync();
        return Ok(ApiResponse<MarkedReadCountDto>.Ok(new MarkedReadCountDto { MarkedCount = unread.Count }, "All notifications marked as read."));
    }

    // ── Conversations & Direct Messages ──
    [HttpPost("conversations")]
    [ProducesResponseType(typeof(ApiResponse<Conversation>), StatusCodes.Status201Created)]
    public async Task<IActionResult> CreateConversation([FromBody] CreateConversationRequest request)
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized(ApiResponse.Fail("Invalid token.", 401));
        if (request.ConversationType is not ("support" or "coordinator_direct" or "school_channel"))
            return BadRequest(ApiResponse.Fail("Invalid conversationType."));

        var conv = new Conversation
        {
            ConversationType = request.ConversationType,
            Subject = request.Subject?.Trim(),
            CreatedByUserId = userId.Value,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };
        _db.Conversations.Add(conv);
        await _db.SaveChangesAsync();

        var ids = request.ParticipantUserIds.Append(userId.Value).Distinct();
        foreach (var pid in ids)
        {
            _db.ConversationParticipants.Add(new ConversationParticipant
            {
                ConversationId = conv.Id,
                UserId = pid,
                ParticipantRole = pid == userId.Value ? "member" : "coordinator",
                JoinedAt = DateTime.UtcNow
            });
        }
        await _db.SaveChangesAsync();
        return StatusCode(201, ApiResponse<Conversation>.Created(conv, "Conversation created."));
    }

    [HttpGet("conversations")]
    [ProducesResponseType(typeof(ApiResponse<List<Conversation>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetMyConversations()
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized(ApiResponse.Fail("Invalid token.", 401));
        var rows = await _db.Conversations.AsNoTracking()
            .OrderByDescending(c => c.UpdatedAt).Take(50).ToListAsync();
        return Ok(ApiResponse<List<Conversation>>.Ok(rows));
    }

    [HttpGet("conversations/{id:long}/messages")]
    [ProducesResponseType(typeof(ApiResponse<List<DirectMessage>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetMessages(long id)
    {
        if (!await _db.Conversations.AnyAsync(c => c.Id == id))
            return NotFound(ApiResponse.Fail("Conversation not found.", 404));

        var msgs = await _db.DirectMessages.AsNoTracking()
            .Where(m => m.ConversationId == id && !m.IsDeleted)
            .OrderBy(m => m.CreatedAt).ToListAsync();
        return Ok(ApiResponse<List<DirectMessage>>.Ok(msgs));
    }

    [HttpPost("conversations/{id:long}/messages")]
    [ProducesResponseType(typeof(ApiResponse<DirectMessage>), StatusCodes.Status201Created)]
    public async Task<IActionResult> SendMessage(long id, [FromBody] SendDirectMessageRequest request)
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized(ApiResponse.Fail("Invalid token.", 401));
        if (string.IsNullOrWhiteSpace(request.Content))
            return BadRequest(ApiResponse.Fail("Content is required."));

        var conv = await _db.Conversations.FindAsync(id);
        if (conv is null) return NotFound(ApiResponse.Fail("Conversation not found.", 404));
        if (conv.IsClosed) return BadRequest(ApiResponse.Fail("Conversation is closed."));

        var msg = new DirectMessage
        {
            ConversationId = id,
            SenderUserId = userId.Value,
            Content = request.Content.Trim(),
            DeliveredAt = DateTime.UtcNow,
            CreatedAt = DateTime.UtcNow
        };
        _db.DirectMessages.Add(msg);
        conv.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();
        return StatusCode(201, ApiResponse<DirectMessage>.Created(msg, "Message sent."));
    }

    // ── Broadcast Campaigns (Coordinator/Admin targeted fan-out) ──
    [HttpGet("broadcasts")]
    [ProducesResponseType(typeof(ApiResponse<List<BroadcastCampaign>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetBroadcasts()
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized(ApiResponse.Fail("Invalid token.", 401));

        var isStaff = User.FindFirst("user_type")?.Value is "admin" or "coordinator" or "auditor";
        if (isStaff)
        {
            return Ok(ApiResponse<List<BroadcastCampaign>>.Ok(
                await _db.BroadcastCampaigns.AsNoTracking().OrderByDescending(b => b.CreatedAt).Take(50).ToListAsync()));
        }

        var recipientCampaignIds = _db.BroadcastRecipients.AsNoTracking()
            .Where(r => r.UserId == userId.Value)
            .Select(r => r.BroadcastId);

        var rows = await _db.BroadcastCampaigns.AsNoTracking()
            .Where(b => recipientCampaignIds.Contains(b.Id))
            .OrderByDescending(b => b.CreatedAt)
            .Take(50)
            .ToListAsync();
        return Ok(ApiResponse<List<BroadcastCampaign>>.Ok(rows));
    }

    [Authorize(Policy = "RequireCoordinatorOrAdmin")]
    [HttpPost("broadcasts")]
    [ProducesResponseType(typeof(ApiResponse<BroadcastDispatchedDto>), StatusCodes.Status201Created)]
    public async Task<IActionResult> SendBroadcast([FromBody] CreateBroadcastRequest request)
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized(ApiResponse.Fail("Invalid token.", 401));
        if (string.IsNullOrWhiteSpace(request.Title) || string.IsNullOrWhiteSpace(request.Message))
            return BadRequest(ApiResponse.Fail("Title and Message are required."));

        var campaign = new BroadcastCampaign
        {
            CreatedByUserId = userId.Value,
            SeasonId = request.SeasonId,
            Title = request.Title.Trim(),
            Message = request.Message.Trim(),
            Priority = request.Priority,
            TargetGovernorateId = request.TargetGovernorateId,
            TargetAdministrationId = request.TargetAdministrationId,
            TargetCategoryId = request.TargetCategoryId,
            TargetUserType = request.TargetUserType,
            SentAt = DateTime.UtcNow,
            CreatedAt = DateTime.UtcNow
        };
        _db.BroadcastCampaigns.Add(campaign);
        await _db.SaveChangesAsync();

        var targets = _db.Users.AsNoTracking().Where(u => u.IsActive);
        if (request.TargetGovernorateId.HasValue)
            targets = targets.Where(u => u.PrimaryGovernorateId == request.TargetGovernorateId.Value);
        if (request.TargetUserType != "all")
            targets = targets.Where(u => u.UserType == request.TargetUserType);

        var targetIds = await targets.Select(u => u.Id).ToListAsync();
        foreach (var tid in targetIds)
        {
            _db.BroadcastRecipients.Add(new BroadcastRecipient
            {
                BroadcastId = campaign.Id,
                UserId = tid,
                DeliveryStatus = "sent",
                CreatedAt = DateTime.UtcNow
            });
            _db.Notifications.Add(new Notification
            {
                UserId = tid,
                Type = "broadcast",
                Title = campaign.Title,
                Body = campaign.Message,
                ReferenceType = "broadcast_campaign",
                ReferenceId = campaign.Id,
                CreatedAt = DateTime.UtcNow
            });
        }
        await _db.SaveChangesAsync();

        return StatusCode(201, ApiResponse<BroadcastDispatchedDto>.Created(
            new BroadcastDispatchedDto { Campaign = campaign, RecipientCount = targetIds.Count },
            "Broadcast dispatched."));
    }

    private long? GetUserId()
    {
        var claim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        return claim is not null && long.TryParse(claim, out var id) ? id : null;
    }
}
