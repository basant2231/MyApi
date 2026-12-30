namespace MyApi.Models;

// ════════════════════════════════════════════════════════════════════════════
// Judging & Formal Evaluation (9 tables — strictly isolated from AI practice)
// ════════════════════════════════════════════════════════════════════════════

public class EvaluationCommittee
{
    public long Id { get; set; }
    public long SeasonId { get; set; }
    public long StageId { get; set; }
    public long? GovernorateId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string CommitteeLevel { get; set; } = "governorate";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public class CommitteeMember
{
    public long CommitteeId { get; set; }
    public long UserId { get; set; }
    public string MemberRole { get; set; } = "judge";
    public DateTime AssignedAt { get; set; } = DateTime.UtcNow;
    public bool IsActive { get; set; } = true;
}

public class EvaluationRubric
{
    public long Id { get; set; }
    public long SeasonId { get; set; }
    public long CategoryId { get; set; }
    public long StageId { get; set; }
    public string Name { get; set; } = string.Empty;
    public double MaxTotalScore { get; set; }
    public double PassingScore { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public class EvaluationCriterion
{
    public long Id { get; set; }
    public long RubricId { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public double WeightPercent { get; set; }
    public double MaxScore { get; set; }
    public int SortOrder { get; set; }
}

public class EvaluationAssignment
{
    public long Id { get; set; }
    public long PortfolioId { get; set; }
    public long SeasonId { get; set; }
    public long StageId { get; set; }
    public long? CommitteeId { get; set; }
    public long EvaluatorUserId { get; set; }
    public long AssignedByUserId { get; set; }
    public DateTime AssignedAt { get; set; } = DateTime.UtcNow;
    public DateTime? DueAt { get; set; }
    public string Status { get; set; } = "assigned";
    public int Version { get; set; } = 1;
}

public class Evaluation
{
    public long Id { get; set; }
    public long AssignmentId { get; set; }
    public long PortfolioId { get; set; }
    public long SeasonId { get; set; }
    public long StageId { get; set; }
    public long RubricId { get; set; }
    public long EvaluatorUserId { get; set; }
    public double TotalScore { get; set; }
    public string? OverallComments { get; set; }
    public string Recommendation { get; set; } = "hold";
    public string EvaluationStatus { get; set; } = "draft";
    public bool IsAppealReevaluation { get; set; }
    public long? ParentEvaluationId { get; set; }
    public DateTime? SubmittedAt { get; set; }
    public int Version { get; set; } = 1;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public class EvaluationScore
{
    public long Id { get; set; }
    public long EvaluationId { get; set; }
    public long RubricId { get; set; }
    public long CriterionId { get; set; }
    public double Score { get; set; }
    public string? Comments { get; set; }
}

public class CompetitionStageHistory
{
    public long Id { get; set; }
    public long RegistrationId { get; set; }
    public long SeasonId { get; set; }
    public long? FromStageId { get; set; }
    public long ToStageId { get; set; }
    public string Decision { get; set; } = "promoted";
    public long? DecidedByUserId { get; set; }
    public string? Notes { get; set; }
    public DateTime DecidedAt { get; set; } = DateTime.UtcNow;
}

public class CompetitionResult
{
    public long Id { get; set; }
    public long SeasonId { get; set; }
    public long RegistrationId { get; set; }
    public long UserId { get; set; }
    public long CategoryId { get; set; }
    public long GovernorateId { get; set; }
    public double FinalScore { get; set; }
    public int? NationalRank { get; set; }
    public int? GovernorateRank { get; set; }
    public string TierAwarded { get; set; } = "none";
    public bool IsApproved { get; set; }
    public long? ApprovedByUserId { get; set; }
    public DateTime? ApprovedAt { get; set; }
    public DateTime? PublishedAt { get; set; }
    public int Version { get; set; } = 1;
}

// ════════════════════════════════════════════════════════════════════════════
// Social Extras: Clubs, Polls, Tags, Shares, Follows (10 tables)
// ════════════════════════════════════════════════════════════════════════════

public class BookClub
{
    public long Id { get; set; }
    public long CommunityId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public DateOnly? StartDate { get; set; }
    public DateOnly? EndDate { get; set; }
    public string? MeetingFrequency { get; set; }
    public long? CurrentBookId { get; set; }
    public long? CoverAssetId { get; set; }
    public bool IsFeatured { get; set; }
    public DateTime? FeaturedFrom { get; set; }
    public DateTime? FeaturedUntil { get; set; }
    public int MemberCount { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}

public class ClubSession
{
    public long Id { get; set; }
    public long ClubId { get; set; }
    public long? BookId { get; set; }
    public DateTime ScheduledDate { get; set; }
    public string? DiscussionTopic { get; set; }
    public int AttendeeCount { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public class UserClubMembership
{
    public long UserId { get; set; }
    public long ClubId { get; set; }
    public DateTime JoinedAt { get; set; } = DateTime.UtcNow;
    public bool IsActive { get; set; } = true;
}

public class Poll
{
    public long Id { get; set; }
    public long CommunityId { get; set; }
    public long CreatorUserId { get; set; }
    public string Question { get; set; } = string.Empty;
    public bool AllowMultipleChoices { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? ClosesAt { get; set; }
}

public class PollOption
{
    public long Id { get; set; }
    public long PollId { get; set; }
    public long? BookId { get; set; }
    public string OptionText { get; set; } = string.Empty;
    public int VoteCount { get; set; }
}

public class PollVote
{
    public long PollId { get; set; }
    public long OptionId { get; set; }
    public long UserId { get; set; }
    public bool AllowMultipleChoices { get; set; }
    public DateTime VotedAt { get; set; } = DateTime.UtcNow;
}

public class Tag
{
    public long Id { get; set; }
    public string Name { get; set; } = string.Empty;
}

public class PostTag
{
    public long PostId { get; set; }
    public long TagId { get; set; }
}

public class SocialShare
{
    public long Id { get; set; }
    public long UserId { get; set; }
    public string ShareType { get; set; } = "book";
    public long? BookId { get; set; }
    public long? PostId { get; set; }
    public long? QuoteId { get; set; }
    public double? ProgressPercent { get; set; }
    public string? Caption { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public class UserFollow
{
    public long FollowerId { get; set; }
    public long FollowingId { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

// ════════════════════════════════════════════════════════════════════════════
// Catalog, UX & Moderation Extras (5 tables)
// ════════════════════════════════════════════════════════════════════════════

public class BookExternalSync
{
    public long Id { get; set; }
    public long BookId { get; set; }
    public string Provider { get; set; } = "google_books";
    public string ExternalId { get; set; } = string.Empty;
    public string SyncStatus { get; set; } = "synced";
    public DateTime LastSyncedAt { get; set; } = DateTime.UtcNow;
}

public class BookShelf
{
    public long Id { get; set; }
    public long UserId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string ShelfType { get; set; } = "custom";
    public int SortOrder { get; set; }
    public bool IsSystem { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}

public class ContentReport
{
    public long Id { get; set; }
    public long ReporterUserId { get; set; }
    public string TargetType { get; set; } = "post";
    public long TargetId { get; set; }
    public string Reason { get; set; } = string.Empty;
    public string? Details { get; set; }
    public string Status { get; set; } = "open";
    public long? ReviewedById { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}

public class StreakRecoveryEvent
{
    public long Id { get; set; }
    public long UserId { get; set; }
    public DateOnly MissedDate { get; set; }
    public string RecoveryReason { get; set; } = "freeze_token";
    public int PointsSpent { get; set; }
    public long? ApprovedByUserId { get; set; }
    public DateTime RecoveredAt { get; set; } = DateTime.UtcNow;
}

public class LargeAsset
{
    public long Id { get; set; }
    public long? UploadedByUserId { get; set; }
    public string OriginalName { get; set; } = string.Empty;
    public string ContentType { get; set; } = "application/pdf";
    public long SizeBytes { get; set; }
    public string StoragePath { get; set; } = string.Empty;
    public bool IsProcessed { get; set; }
    public string ProcessingStatus { get; set; } = "pending";
    public string? ProcessingError { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? ProcessedAt { get; set; }
}

// ════════════════════════════════════════════════════════════════════════════
// Ops, Telemetry, Offline Sync & Legacy Stats (10 tables)
// ════════════════════════════════════════════════════════════════════════════

public class AiRequestLog
{
    public long Id { get; set; }
    public long? UserId { get; set; }
    public long? AiSessionId { get; set; }
    public string OperationType { get; set; } = string.Empty;
    public string ModelProvider { get; set; } = string.Empty;
    public string ModelName { get; set; } = string.Empty;
    public string ModelVersion { get; set; } = string.Empty;
    public string PromptTemplateVersion { get; set; } = string.Empty;
    public int AttemptNo { get; set; } = 1;
    public string RequestStatus { get; set; } = "success";
    public int? LatencyMs { get; set; }
    public int? PromptTokens { get; set; }
    public int? CompletionTokens { get; set; }
    public string? ErrorCode { get; set; }
    public string? ErrorMessage { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public class AnalyticsEvent
{
    public long Id { get; set; }
    public string EventType { get; set; } = string.Empty;
    public long? UserId { get; set; }
    public long? BookId { get; set; }
    public long? CommunityId { get; set; }
    public string? EventPropertiesJson { get; set; }
    public DateTime EventTimestamp { get; set; } = DateTime.UtcNow;
    public bool Processed { get; set; }
}

public class ApiKey
{
    public long Id { get; set; }
    public long UserId { get; set; }
    public string Service { get; set; } = string.Empty;
    public string KeyPrefix { get; set; } = string.Empty;
    public string KeyHash { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;
    public DateTime? LastUsedAt { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public class BroadcastDeliveryAttempt
{
    public long Id { get; set; }
    public long BroadcastId { get; set; }
    public long UserId { get; set; }
    public int AttemptNo { get; set; } = 1;
    public string Channel { get; set; } = "in_app";
    public string Status { get; set; } = "sent";
    public string? ErrorMessage { get; set; }
    public DateTime AttemptedAt { get; set; } = DateTime.UtcNow;
}

public class OfflineChange
{
    public long Id { get; set; }
    public string TableName { get; set; } = string.Empty;
    public string RecordId { get; set; } = string.Empty;
    public long UserId { get; set; }
    public string ChangeType { get; set; } = "update";
    public string? OldData { get; set; }
    public string? NewData { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? SyncedAt { get; set; }
    public string SyncStatus { get; set; } = "pending";
    public int SyncAttempts { get; set; }
}

public class GovernorateStats
{
    public long GovernorateId { get; set; }
    public int ActiveParticipants { get; set; }
    public int BooksRead { get; set; }
    public double CompletionRate { get; set; }
    public int RankPosition { get; set; }
    public double GrowthRate { get; set; }
    public int PrimarySchoolParticipants { get; set; }
    public int SecondaryUniversityParticipants { get; set; }
    public int EducatorsParticipants { get; set; }
    public int InstitutionParticipants { get; set; }
    public int BeginnerCount { get; set; }
    public int IntermediateCount { get; set; }
    public int AdvancedCount { get; set; }
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}

public class MaintenanceLog
{
    public long Id { get; set; }
    public string ActionType { get; set; } = string.Empty;
    public string TableName { get; set; } = string.Empty;
    public int RecordCount { get; set; }
    public DateTime ExecutedAt { get; set; } = DateTime.UtcNow;
    public long? ExecutedBy { get; set; }
    public string Status { get; set; } = "completed";
}

public class NotificationAudit
{
    public long Id { get; set; }
    public long NotificationId { get; set; }
    public long UserId { get; set; }
    public string Type { get; set; } = string.Empty;
    public string TitleMasked { get; set; } = string.Empty;
    public string BodyMasked { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public class RecommendationLog
{
    public long Id { get; set; }
    public long UserId { get; set; }
    public long BookId { get; set; }
    public string RecommendationType { get; set; } = string.Empty;
    public double Score { get; set; }
    public string? ReasonSummary { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public class SyncConflict
{
    public long Id { get; set; }
    public string TableName { get; set; } = string.Empty;
    public string RecordId { get; set; } = string.Empty;
    public long UserId { get; set; }
    public string FieldName { get; set; } = string.Empty;
    public string? LocalValue { get; set; }
    public string? RemoteValue { get; set; }
    public string ResolutionStatus { get; set; } = "open";
    public long? ResolvedByUserId { get; set; }
    public DateTime? ResolvedAt { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

// ════════════════════════════════════════════════════════════════════════════
// Read-only Views & Materialized Views (10 previously unused objects)
// ════════════════════════════════════════════════════════════════════════════

public abstract class AnnotationViewBase
{
    public long Id { get; set; }
    public long UserId { get; set; }
    public long BookId { get; set; }
    public int PageNumber { get; set; }
    public string? Text { get; set; }
    public string? Color { get; set; }
    public int Version { get; set; }
    public DateTime UpdatedAt { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class BookmarkViewRow : AnnotationViewBase { }
public class HighlightViewRow : AnnotationViewBase { }
public class NoteViewRow : AnnotationViewBase { }

public class BookCatalogViewRow
{
    public long Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Isbn { get; set; }
    public string? AuthorName { get; set; }
    public string? CoverUrl { get; set; }
    public string? Publisher { get; set; }
    public int? PublishedYear { get; set; }
    public string Language { get; set; } = "ar";
    public bool IsRtl { get; set; }
    public double? AverageRating { get; set; }
    public int? PageCount { get; set; }
    public double? EstimatedHours { get; set; }
    public string? DifficultyLevel { get; set; }
    public int Priority { get; set; }
    public int ReadCount { get; set; }
    public bool IsTrending { get; set; }
    public bool IsRising { get; set; }
    public string[] Categories { get; set; } = [];
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}

public class CommunityActivityViewRow
{
    public long CommunityId { get; set; }
    public string Name { get; set; } = string.Empty;
    public long? LinkedCategoryId { get; set; }
    public int MemberCount { get; set; }
    public long ActivePostsCount { get; set; }
    public long BookClubsCount { get; set; }
    public DateTime? LastPostAt { get; set; }
    public bool IsActive { get; set; }
}

public class UserReadingStatsViewRow
{
    public long UserId { get; set; }
    public long LibraryBooksCount { get; set; }
    public long FinishedBooksCount { get; set; }
    public long CompletedSessions { get; set; }
    public long TotalPagesRead { get; set; }
    public double TotalReadingHours { get; set; }
    public int CurrentStreakDays { get; set; }
    public int LongestStreakDays { get; set; }
}

public class UserReadingActivityMvRow
{
    public long UserId { get; set; }
    public long CompletedSessions { get; set; }
    public long TotalPagesRead { get; set; }
    public double TotalReadingHours { get; set; }
    public DateTime? LastSessionAt { get; set; }
}

public class SeasonCategoryRankingMvRow
{
    public long SeasonId { get; set; }
    public long CategoryId { get; set; }
    public long UserId { get; set; }
    public long GovernorateId { get; set; }
    public double FinalScore { get; set; }
    public long ComputedRank { get; set; }
    public string TierAwarded { get; set; } = "none";
    public bool IsApproved { get; set; }
}

public class EvaluationStatisticMvRow
{
    public long SeasonId { get; set; }
    public long StageId { get; set; }
    public long RubricId { get; set; }
    public long EvaluationsCount { get; set; }
    public double? AvgScore { get; set; }
    public double? MinScore { get; set; }
    public double? MaxScore { get; set; }
}

public class HistoricalSeasonResultMvRow
{
    public long WinnerId { get; set; }
    public long SeasonId { get; set; }
    public string SeasonCode { get; set; } = string.Empty;
    public long CategoryId { get; set; }
    public string CategoryCode { get; set; } = string.Empty;
    public long UserId { get; set; }
    public long GovernorateId { get; set; }
    public string RankTier { get; set; } = string.Empty;
    public int RankPosition { get; set; }
    public int PrizeAmountEgp { get; set; }
    public DateTime AwardedAt { get; set; }
}
