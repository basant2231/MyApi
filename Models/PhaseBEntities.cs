namespace MyApi.Models;

/// <summary>
/// Maps to PostgreSQL `user_favorite_categories`.
/// </summary>
public class UserFavoriteCategory
{
    public long Id { get; set; }
    public long UserId { get; set; }
    public User User { get; set; } = null!;
    public long CategoryId { get; set; }
    public Category Category { get; set; } = null!;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

/// <summary>
/// Maps to PostgreSQL `book_comments` (threaded comments, separate from `reviews`).
/// </summary>
public class BookComment
{
    public long Id { get; set; }
    public long BookId { get; set; }
    public Book Book { get; set; } = null!;
    public long UserId { get; set; }
    public User User { get; set; } = null!;
    public long? ParentCommentId { get; set; }
    public BookComment? ParentComment { get; set; }
    public string Content { get; set; } = string.Empty;
    public string Status { get; set; } = "visible";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}

/// <summary>
/// Maps to PostgreSQL `book_submissions` and `book_submission_assets`.
/// </summary>
public class BookSubmission
{
    public long Id { get; set; }
    public long UserId { get; set; }
    public long? BookId { get; set; }
    public long? CategoryId { get; set; }
    public Category? Category { get; set; }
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
    public bool IsDeleted { get; set; }
    public DateTime SubmittedAt { get; set; } = DateTime.UtcNow;
    public long? ReviewedBy { get; set; }
    public DateTime? ReviewedAt { get; set; }
    public string? RejectionReason { get; set; }
    public int Version { get; set; } = 1;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    public List<BookSubmissionAsset> Assets { get; set; } = [];
}

public class BookSubmissionAsset
{
    public long Id { get; set; }
    public long SubmissionId { get; set; }
    public BookSubmission Submission { get; set; } = null!;
    public long AssetId { get; set; }
    public Asset Asset { get; set; } = null!;
    public string AssetRole { get; set; } = "front_cover";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

/// <summary>
/// Maps to PostgreSQL `complaints` and `complaint_updates`.
/// </summary>
public class Complaint
{
    public long Id { get; set; }
    public string TicketNumber { get; set; } = string.Empty;
    public long UserId { get; set; }
    public long? SeasonId { get; set; }
    public long? ParentAppealComplaintId { get; set; }
    public string ComplaintType { get; set; } = string.Empty;
    public string Priority { get; set; } = "normal";
    public string Subject { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public long? AttachmentAssetId { get; set; }
    public Asset? AttachmentAsset { get; set; }
    public long? ResolutionAttachmentAssetId { get; set; }
    public string? OfficialResolutionDecision { get; set; }
    public string Status { get; set; } = "open";
    public long? AssignedCoordinatorId { get; set; }
    public DateTime SlaDueAt { get; set; }
    public DateTime? ResolvedAt { get; set; }
    public int Version { get; set; } = 1;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    public List<ComplaintUpdate> Updates { get; set; } = [];
}

public class ComplaintUpdate
{
    public long Id { get; set; }
    public long ComplaintId { get; set; }
    public Complaint Complaint { get; set; } = null!;
    public long? AuthorUserId { get; set; }
    public string? PreviousStatus { get; set; }
    public string StatusSnapshot { get; set; } = "open";
    public long? PreviousAssignedCoordinatorId { get; set; }
    public long? NewAssignedCoordinatorId { get; set; }
    public long? AttachmentAssetId { get; set; }
    public string Message { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

/// <summary>
/// Maps to PostgreSQL `governorates_regions`, `faqs`, and `mv_governorate_competition_performance`.
/// </summary>
public class Governorate
{
    public long Id { get; set; }
    public string Code { get; set; } = string.Empty;
    public string SvgRegionId { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string? NameAr { get; set; }
    public string? EconomicZone { get; set; }
    public string? Description { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}

public class GovernoratePerformance
{
    public long GovernorateId { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public long RegisteredParticipants { get; set; }
    public long ActiveParticipants { get; set; }
    public long BooksSubmittedTotal { get; set; }
    public long WinnersCount { get; set; }
    public long TotalPrizesEgp { get; set; }
}

public class Faq
{
    public long Id { get; set; }
    public string Category { get; set; } = "general";
    public string Question { get; set; } = string.Empty;
    public string Answer { get; set; } = string.Empty;
    public int HelpfulYesCount { get; set; }
    public int HelpfulNoCount { get; set; }
    public int SortOrder { get; set; }
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}

/// <summary>
/// Maps to PostgreSQL `competition_seasons`, `competition_categories`, `competition_stages`, `competition_quotas`.
/// </summary>
public class CompetitionSeason
{
    public long Id { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string? NameAr { get; set; }
    public string? Description { get; set; }
    public DateOnly StartDate { get; set; }
    public DateOnly EndDate { get; set; }
    public DateTime RegistrationOpensAt { get; set; }
    public DateTime RegistrationClosesAt { get; set; }
    public DateTime LoggingDeadlineAt { get; set; }
    public DateTime SemiFinalsDeadlineAt { get; set; }
    public DateTime FinalsDeadlineAt { get; set; }
    public int? TargetTotalParticipants { get; set; }
    public long? TargetTotalBooks { get; set; }
    public string Status { get; set; } = "draft";
    public long? CreatedByUserId { get; set; }
    public int Version { get; set; } = 1;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    public List<CompetitionStage> Stages { get; set; } = [];
    public List<CompetitionQuota> Quotas { get; set; } = [];
}

public class CompetitionCategory
{
    public long Id { get; set; }
    public string Code { get; set; } = string.Empty;
    public string NameAr { get; set; } = string.Empty;
    public string NameEn { get; set; } = string.Empty;
    public string? CardTitleAr { get; set; }
    public string? CardSubtitleAr { get; set; }
    public string AccentColor { get; set; } = "teal";
    public string IconKey { get; set; } = "graduation_cap";
    public short DisplayOrder { get; set; } = 1;
    public string? Description { get; set; }
    public string EligibilityRules { get; set; } = string.Empty;
    public int? MinAge { get; set; }
    public int? MaxAge { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public class CompetitionStage
{
    public long Id { get; set; }
    public long SeasonId { get; set; }
    public int StageOrder { get; set; }
    public string StageCode { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public DateTime StartsAt { get; set; }
    public DateTime EndsAt { get; set; }
    public bool IsLocked { get; set; }
}

public class CompetitionQuota
{
    public long Id { get; set; }
    public long SeasonId { get; set; }
    public long CategoryId { get; set; }
    public CompetitionCategory Category { get; set; } = null!;
    public int RequiredBooksCount { get; set; }
    public int? MaxBooksCount { get; set; }
    public int? RequiredPagesCount { get; set; }
    public int MinSummaryWordCount { get; set; }
    public int PrizeDiamondEgp { get; set; }
    public int PrizeGoldEgp { get; set; }
    public int PrizeSilverEgp { get; set; }
}
