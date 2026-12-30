namespace MyApi.Models.DTOs;

public class ComplaintTimelineStepDto
{
    public string StepKey { get; set; } = string.Empty;
    public string TitleAr { get; set; } = string.Empty;
    public string DescriptionAr { get; set; } = string.Empty;
    public bool IsCompleted { get; set; }
    public bool IsCurrent { get; set; }
    public DateTime? CompletedAt { get; set; }
}

/// <summary>
/// Staff-only reporter summary for the Coordinator Complaint Details modal.
/// Never populated on participant-facing responses.
/// </summary>
public class ComplaintReporterCardDto
{
    public long UserId { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string? Phone { get; set; }
    public string? GovernorateNameAr { get; set; }
    public string? CategoryTitleAr { get; set; }
}

public class ComplaintMySummaryResponse
{
    public int AllCount { get; set; }
    public int OpenCount { get; set; }
    public int ClosedCount { get; set; }
    public string ActiveFilter { get; set; } = "all";
    public string SlaTextAr { get; set; } = "سيتم الرد على شكواك خلال 3-5 أيام عمل";
    public List<ComplaintResponse> Items { get; set; } = [];
}

public class ReplyComplaintRequest
{
    public string Message { get; set; } = string.Empty;
    public long? AttachmentAssetId { get; set; }
    public string? Status { get; set; }
}

public class EscalateComplaintRequest
{
    public string? Message { get; set; }
    public long? AssignedCoordinatorId { get; set; }
}

public class CloseComplaintRequest
{
    public string Message { get; set; } = string.Empty;
    public string Status { get; set; } = "resolved";
    public string? OfficialResolutionDecision { get; set; }
    public long? ResolutionAttachmentAssetId { get; set; }
}
