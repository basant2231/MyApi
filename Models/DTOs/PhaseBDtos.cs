namespace MyApi.Models.DTOs;

// ── Categories ──
public class CategoryResponse
{
    public long Id { get; set; }
    public long? ParentCategoryId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Slug { get; set; } = string.Empty;
    public string? NameAr { get; set; }
    public string? NameEn { get; set; }
    public string? Description { get; set; }
    public string? IconUrl { get; set; }
    public string? RouteTarget { get; set; }
    public bool IsVisible { get; set; }
    public int Priority { get; set; }
    public int SortOrder { get; set; }
    public int BookCount { get; set; }
    public bool IsFavorited { get; set; }
}

public class CategoryTreeResponse : CategoryResponse
{
    public List<CategoryTreeResponse> Children { get; set; } = [];
}

public class CreateCategoryRequest
{
    public long? ParentCategoryId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public bool IsVisible { get; set; } = true;
    public int Priority { get; set; }
    public int SortOrder { get; set; }
}

public class UpdateCategoryRequest
{
    public long? ParentCategoryId { get; set; }
    public bool UpdateParent { get; set; }
    public string? Name { get; set; }
    public string? Description { get; set; }
    public bool? IsVisible { get; set; }
    public int? Priority { get; set; }
    public int? SortOrder { get; set; }
}

// ── User Settings (1:1, no theme fields) ──
public class UserSettingsResponse
{
    public string Language { get; set; } = "ar";
    public bool PushNotificationsEnabled { get; set; } = true;
    public bool StageQualificationAlerts { get; set; } = true;
    public bool CoordinatorMessageAlerts { get; set; } = true;
    public bool StreakAlerts { get; set; } = true;
    public bool LibraryUpdateAlerts { get; set; } = true;
    public bool CommunityAlerts { get; set; } = true;
    public bool BroadcastAlerts { get; set; } = true;
    public string ProfileVisibility { get; set; } = "public";
    public bool ShowReadingActivity { get; set; } = true;
    public bool ShowInLeaderboards { get; set; } = true;
    public decimal FontScale { get; set; } = 1.00m;
    public bool ReduceMotion { get; set; }
    public bool HighContrastText { get; set; }
    public bool ScreenReaderHints { get; set; }
    public DateTime UpdatedAt { get; set; }
}

public class UpdateUserSettingsRequest
{
    public string? Language { get; set; }
    public bool? PushNotificationsEnabled { get; set; }
    public bool? StageQualificationAlerts { get; set; }
    public bool? CoordinatorMessageAlerts { get; set; }
    public bool? StreakAlerts { get; set; }
    public bool? LibraryUpdateAlerts { get; set; }
    public bool? CommunityAlerts { get; set; }
    public bool? BroadcastAlerts { get; set; }
    public string? ProfileVisibility { get; set; }
    public bool? ShowReadingActivity { get; set; }
    public bool? ShowInLeaderboards { get; set; }
    public decimal? FontScale { get; set; }
    public bool? ReduceMotion { get; set; }
    public bool? HighContrastText { get; set; }
    public bool? ScreenReaderHints { get; set; }
}

// ── Book Comments (Threaded) ──
public class CreateBookCommentRequest
{
    public long? ParentCommentId { get; set; }
    public string Content { get; set; } = string.Empty;
}

public class BookCommentResponse
{
    public long Id { get; set; }
    public long BookId { get; set; }
    public long UserId { get; set; }
    public long? ParentCommentId { get; set; }
    public string Content { get; set; } = string.Empty;
    public string Status { get; set; } = "visible";
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public List<BookCommentResponse> Replies { get; set; } = [];
}

// ── Book Submissions ──
public class CreateBookSubmissionRequest
{
    public string Title { get; set; } = string.Empty;
    public string AuthorName { get; set; } = string.Empty;
    public string? Publisher { get; set; }
    public int? PublishedYear { get; set; }
    public int PageCount { get; set; }
    public long? CategoryId { get; set; }
    public DateOnly? ReadingCompletedAt { get; set; }
    public long? SeasonId { get; set; }
    public string Summary { get; set; } = string.Empty;
    public string KeyInsights { get; set; } = string.Empty;
    public string? FrontCoverUrl { get; set; }
    public string? CopyrightPageUrl { get; set; }
    public long? FrontCoverAssetId { get; set; }
    public long? CopyrightPageAssetId { get; set; }
    public bool IsDraft { get; set; }
}

public class UpdateBookSubmissionRequest
{
    public string? Title { get; set; }
    public string? AuthorName { get; set; }
    public string? Publisher { get; set; }
    public int? PublishedYear { get; set; }
    public int? PageCount { get; set; }
    public long? CategoryId { get; set; }
    public DateOnly? ReadingCompletedAt { get; set; }
    public string? Summary { get; set; }
    public string? KeyInsights { get; set; }
    public string? FrontCoverUrl { get; set; }
    public string? CopyrightPageUrl { get; set; }
    public long? FrontCoverAssetId { get; set; }
    public long? CopyrightPageAssetId { get; set; }
    public bool? IsDraft { get; set; }
}

public class BulkCreateBookSubmissionsRequest
{
    public bool AllOrNothing { get; set; }
    public List<CreateBookSubmissionRequest> Items { get; set; } = [];
}

public class BulkItemError
{
    public int Index { get; set; }
    public string Reference { get; set; } = string.Empty;
    public string Error { get; set; } = string.Empty;
}

public class BulkOperationResultResponse<T>
{
    public int RequestedCount { get; set; }
    public int CreatedCount { get; set; }
    public int FailedCount { get; set; }
    public List<T> Created { get; set; } = [];
    public List<BulkItemError> Errors { get; set; } = [];
}

public class ReviewBookSubmissionRequest
{
    public string Decision { get; set; } = string.Empty; // "approved" | "rejected"
    public string? RejectionReason { get; set; }
}

public class BookSubmissionResponse
{
    public long Id { get; set; }
    public long UserId { get; set; }
    public long? BookId { get; set; }
    public long? CategoryId { get; set; }
    public string? CategoryName { get; set; }
    public string? CategoryNameAr { get; set; }
    public long? SeasonId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string AuthorName { get; set; } = string.Empty;
    public string? Publisher { get; set; }
    public int? PublishedYear { get; set; }
    public int PageCount { get; set; }
    public DateOnly? ReadingCompletedAt { get; set; }
    public string Summary { get; set; } = string.Empty;
    public string KeyInsights { get; set; } = string.Empty;
    public int SummaryWordCount { get; set; }
    public string SubmissionStatus { get; set; } = "pending";
    public string? RejectionReason { get; set; }
    public DateTime SubmittedAt { get; set; }
    public DateTime? ReviewedAt { get; set; }
    public List<SubmissionAssetResponse> Assets { get; set; } = [];
}

public class SubmissionAssetResponse
{
    public long AssetId { get; set; }
    public string Role { get; set; } = string.Empty;
    public string Url { get; set; } = string.Empty;
}

// ── Complaints ──
public class CreateComplaintRequest
{
    public long? SeasonId { get; set; }
    public long? ParentAppealComplaintId { get; set; }
    public string ComplaintType { get; set; } = string.Empty;
    public string Priority { get; set; } = "normal";
    public string Subject { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public long? AttachmentAssetId { get; set; }
    public string? AttachmentUrl { get; set; }
}

public class UpdateComplaintStatusRequest
{
    public string Status { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public string? OfficialResolutionDecision { get; set; }
    public long? AssignedCoordinatorId { get; set; }
}

public class ComplaintUpdateResponse
{
    public long Id { get; set; }
    public string? PreviousStatus { get; set; }
    public string StatusSnapshot { get; set; } = string.Empty;
    public string StatusLabelAr { get; set; } = string.Empty;
    public long? AuthorUserId { get; set; }
    public string? AuthorName { get; set; }
    public bool IsStaffReply { get; set; }
    public long? AttachmentAssetId { get; set; }
    public string? AttachmentUrl { get; set; }
    public string Message { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
}

public class ComplaintResponse
{
    public long Id { get; set; }
    public string TicketNumber { get; set; } = string.Empty;
    public long UserId { get; set; }
    public long? SeasonId { get; set; }
    public string ComplaintType { get; set; } = string.Empty;
    public string ComplaintTypeLabelAr { get; set; } = string.Empty;
    public string Priority { get; set; } = "normal";
    public string PriorityLabelAr { get; set; } = string.Empty;
    public string Subject { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public long? AttachmentAssetId { get; set; }
    public string? AttachmentUrl { get; set; }
    public string? AttachmentFileName { get; set; }
    public string? AttachmentMimeType { get; set; }
    public long? AttachmentSizeBytes { get; set; }
    public long? ResolutionAttachmentAssetId { get; set; }
    public string? ResolutionAttachmentUrl { get; set; }
    public string? OfficialResolutionDecision { get; set; }
    public string Status { get; set; } = "open";
    public string StatusLabelAr { get; set; } = string.Empty;
    public string SlaTextAr { get; set; } = "سيتم الرد على شكواك خلال 3-5 أيام عمل";
    public long? AssignedCoordinatorId { get; set; }
    public string? AssignedCoordinatorName { get; set; }
    public bool IsUnassigned { get; set; }
    public bool HasStaffReplies { get; set; }
    public string? EmptyFollowUpMessageAr { get; set; }
    public ComplaintUpdateResponse? LatestStaffReply { get; set; }
    public ComplaintReporterCardDto? Reporter { get; set; }
    public List<ComplaintTimelineStepDto> Timeline { get; set; } = [];
    public DateTime SlaDueAt { get; set; }
    public DateTime? ResolvedAt { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public List<ComplaintUpdateResponse> Updates { get; set; } = [];
}

// ── Reference & Seasons ──
public class ActiveSeasonResponse
{
    public long Id { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public DateOnly StartDate { get; set; }
    public DateOnly EndDate { get; set; }
    public DateTime RegistrationClosesAt { get; set; }
    public DateTime LoggingDeadlineAt { get; set; }
    public DateTime ServerTimeUtc { get; set; }
    public int DaysRemaining { get; set; }
    public bool IsRegistered { get; set; }
    public string Status { get; set; } = string.Empty;
    public List<CompetitionStage> Stages { get; set; } = [];
    public List<SeasonQuotaResponse> Quotas { get; set; } = [];
    public List<SeasonPrizeDto> Prizes { get; set; } = [];
}

public class SeasonQuotaResponse
{
    public long CategoryId { get; set; }
    public string CategoryCode { get; set; } = string.Empty;
    public string NameAr { get; set; } = string.Empty;
    public string NameEn { get; set; } = string.Empty;
    public int RequiredBooksCount { get; set; }
    public int? MaxBooksCount { get; set; }
    public int? RequiredPagesCount { get; set; }
    public int MinSummaryWordCount { get; set; }
    public int PrizeDiamondEgp { get; set; }
    public int PrizeGoldEgp { get; set; }
    public int PrizeSilverEgp { get; set; }
}
