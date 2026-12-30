namespace MyApi.Models.DTOs;

// ── Authors ──
public class AuthorSummaryDto
{
    public long Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Bio { get; set; }
    public DateOnly? BirthDate { get; set; }
    public string? Nationality { get; set; }
    public long? ProfilePictureId { get; set; }
    public int BooksCount { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}

public class UpsertAuthorRequest
{
    public string Name { get; set; } = string.Empty;
    public string? Bio { get; set; }
    public DateOnly? BirthDate { get; set; }
    public string? Nationality { get; set; }
    public long? ProfilePictureId { get; set; }
}

// ── Annotations ──
public class CreateAnnotationRequest
{
    public long BookId { get; set; }
    public int PageNumber { get; set; } = 1;
    public string AnnotationType { get; set; } = "note";
    public string? Text { get; set; }
    public string? Color { get; set; }
}

public class UpdateAnnotationRequest
{
    public int? PageNumber { get; set; }
    public string? Text { get; set; }
    public string? Color { get; set; }
}

// ── Reviews ──
public class CreateReviewRequest
{
    public short Rating { get; set; }
    public string Content { get; set; } = string.Empty;
    public bool WouldRecommend { get; set; } = true;
    public string? MoodTag { get; set; }
    public string? DifficultyLevel { get; set; }
    public bool IsSpoiler { get; set; }
}

public class UpdateReviewRequest
{
    public short? Rating { get; set; }
    public string? Content { get; set; }
    public bool? WouldRecommend { get; set; }
    public string? MoodTag { get; set; }
    public string? DifficultyLevel { get; set; }
    public bool? IsSpoiler { get; set; }
}

public class ReviewDto
{
    public long Id { get; set; }
    public long UserId { get; set; }
    public string Username { get; set; } = string.Empty;
    public string? FullName { get; set; }
    public string DisplayName { get; set; } = string.Empty;
    public string? AvatarUrl { get; set; }
    public string? GovernorateName { get; set; }
    public long BookId { get; set; }
    public short Rating { get; set; }
    public string Content { get; set; } = string.Empty;
    public bool WouldRecommend { get; set; }
    public string? MoodTag { get; set; }
    public string? DifficultyLevel { get; set; }
    public bool IsSpoiler { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}

// ── Book Shelves ──
public class CreateShelfRequest
{
    public string Name { get; set; } = string.Empty;
    public int SortOrder { get; set; }
}

public class UpdateShelfRequest
{
    public string? Name { get; set; }
    public int? SortOrder { get; set; }
}

public class AssignBookShelfRequest
{
    public long? ShelfId { get; set; }
}

// ── Seasons, Stage History & Official Results ──
public class CreateSeasonRequest
{
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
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
}

public class UpdateSeasonRequest
{
    public string? Name { get; set; }
    public string? Description { get; set; }
    public string? Status { get; set; }
    public int? TargetTotalParticipants { get; set; }
    public long? TargetTotalBooks { get; set; }
}

public class CreateSeasonStageRequest
{
    public int StageOrder { get; set; }
    public string StageCode { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public DateTime StartsAt { get; set; }
    public DateTime EndsAt { get; set; }
    public bool IsLocked { get; set; }
}

public class UpsertSeasonQuotaRequest
{
    public long CategoryId { get; set; }
    public int RequiredBooksCount { get; set; }
    public int? MaxBooksCount { get; set; }
    public int? RequiredPagesCount { get; set; }
    public int MinSummaryWordCount { get; set; }
    public int PrizeDiamondEgp { get; set; }
    public int PrizeGoldEgp { get; set; }
    public int PrizeSilverEgp { get; set; }
}

public class RecordStageDecisionRequest
{
    public long ToStageId { get; set; }
    public string Decision { get; set; } = "promoted";
    public string? Notes { get; set; }
}

public class CreateCompetitionResultRequest
{
    public long RegistrationId { get; set; }
    public double FinalScore { get; set; }
    public int? NationalRank { get; set; }
    public int? GovernorateRank { get; set; }
    public string TierAwarded { get; set; } = "none";
}

public class ApproveResultRequest
{
    public bool Publish { get; set; } = true;
}

// ── Official Judging / Evaluations ──
public class CreateCommitteeRequest
{
    public long SeasonId { get; set; }
    public long StageId { get; set; }
    public long? GovernorateId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string CommitteeLevel { get; set; } = "governorate";
}

public class AddCommitteeMemberRequest
{
    public long UserId { get; set; }
    public string MemberRole { get; set; } = "judge";
}

public class CreateRubricRequest
{
    public long SeasonId { get; set; }
    public long CategoryId { get; set; }
    public long StageId { get; set; }
    public string Name { get; set; } = string.Empty;
    public double MaxTotalScore { get; set; } = 100;
    public double PassingScore { get; set; } = 60;
}

public class CreateCriterionRequest
{
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public double WeightPercent { get; set; }
    public double MaxScore { get; set; }
    public int SortOrder { get; set; }
}

public class CreateEvaluationAssignmentRequest
{
    public long PortfolioId { get; set; }
    public long StageId { get; set; }
    public long? CommitteeId { get; set; }
    public long EvaluatorUserId { get; set; }
    public DateTime? DueAt { get; set; }
}

public class CreateEvaluationRequest
{
    public long AssignmentId { get; set; }
    public long RubricId { get; set; }
    public string? OverallComments { get; set; }
    public string Recommendation { get; set; } = "hold";
    public bool IsAppealReevaluation { get; set; }
    public long? ParentEvaluationId { get; set; }
}

public class EvaluationScoreInput
{
    public long CriterionId { get; set; }
    public double Score { get; set; }
    public string? Comments { get; set; }
}

public class SubmitEvaluationScoresRequest
{
    public List<EvaluationScoreInput> Scores { get; set; } = [];
    public string? OverallComments { get; set; }
    public string? Recommendation { get; set; }
}

public class EvaluationDetailDto
{
    public Models.Evaluation Evaluation { get; set; } = null!;
    public List<Models.EvaluationScore> Scores { get; set; } = [];
}

// ── Social Extras ──
public class CreateBookClubRequest
{
    public long CommunityId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public DateOnly? StartDate { get; set; }
    public DateOnly? EndDate { get; set; }
    public string? MeetingFrequency { get; set; }
    public long? CurrentBookId { get; set; }
}

public class CreateClubSessionRequest
{
    public long? BookId { get; set; }
    public DateTime ScheduledDate { get; set; }
    public string? DiscussionTopic { get; set; }
}

public class CreatePollRequest
{
    public string Question { get; set; } = string.Empty;
    public bool AllowMultipleChoices { get; set; }
    public DateTime? ClosesAt { get; set; }
    public List<PollOptionInput> Options { get; set; } = [];
}

public class PollOptionInput
{
    public string OptionText { get; set; } = string.Empty;
    public long? BookId { get; set; }
}

public class VotePollRequest
{
    public long OptionId { get; set; }
}

public class PollDetailDto
{
    public Models.Poll Poll { get; set; } = null!;
    public List<Models.PollOption> Options { get; set; } = [];
}

public class CreateTagRequest
{
    public string Name { get; set; } = string.Empty;
}

public class AttachPostTagRequest
{
    public long TagId { get; set; }
}

public class CreateSocialShareRequest
{
    public string ShareType { get; set; } = "book";
    public long? BookId { get; set; }
    public long? PostId { get; set; }
    public long? QuoteId { get; set; }
    public double? ProgressPercent { get; set; }
    public string? Caption { get; set; }
}

// ── Moderation, Catalog & Streak Extras ──
public class CreateContentReportRequest
{
    public string TargetType { get; set; } = "post";
    public long TargetId { get; set; }
    public string Reason { get; set; } = string.Empty;
    public string? Details { get; set; }
}

public class UpdateContentReportRequest
{
    public string Status { get; set; } = "reviewing";
}

public class RecoverStreakRequest
{
    public DateOnly MissedDate { get; set; }
    public string RecoveryReason { get; set; } = "freeze_token";
}

public class CreateBookExternalSyncRequest
{
    public string Provider { get; set; } = "google_books";
    public string ExternalId { get; set; } = string.Empty;
    public string SyncStatus { get; set; } = "synced";
}

public class RegisterLargeAssetRequest
{
    public string OriginalName { get; set; } = string.Empty;
    public string ContentType { get; set; } = "application/pdf";
    public long SizeBytes { get; set; }
    public string StoragePath { get; set; } = string.Empty;
}

public class UpdateLargeAssetStatusRequest
{
    public string ProcessingStatus { get; set; } = "completed";
    public string? ProcessingError { get; set; }
}

// ── Offline Sync, API Keys, Telemetry & Ops ──
public class RecordOfflineChangeRequest
{
    public string TableName { get; set; } = string.Empty;
    public string RecordId { get; set; } = string.Empty;
    public string ChangeType { get; set; } = "update";
    public string? OldData { get; set; }
    public string? NewData { get; set; }
}

public class ResolveSyncConflictRequest
{
    public string ResolutionStatus { get; set; } = "merged";
}

public class CreateApiKeyRequest
{
    public string Service { get; set; } = string.Empty;
}

public class CreatedApiKeyResponse
{
    public long Id { get; set; }
    public string Service { get; set; } = string.Empty;
    public string KeyPrefix { get; set; } = string.Empty;
    public string PlainTextKey { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
}

public class RecordAnalyticsEventRequest
{
    public string EventType { get; set; } = string.Empty;
    public long? BookId { get; set; }
    public long? CommunityId { get; set; }
    public string? EventPropertiesJson { get; set; }
}

public class CreateRecommendationLogRequest
{
    public long UserId { get; set; }
    public long BookId { get; set; }
    public string RecommendationType { get; set; } = "similar_genre";
    public double Score { get; set; }
    public string? ReasonSummary { get; set; }
}

public class UpdateGovernorateLegacyStatsRequest
{
    public int ActiveParticipants { get; set; }
    public int BooksRead { get; set; }
    public double CompletionRate { get; set; }
    public int RankPosition { get; set; }
    public double GrowthRate { get; set; }
}

// ── Typed wrappers replacing anonymous Swagger payloads ──
public class RefreshViewsResultDto
{
    public string ViewName { get; set; } = string.Empty;
    public DateTime RefreshedAt { get; set; }
}

public class ActivityStatsCombinedDto
{
    public Models.UserReadingStatsViewRow Stats { get; set; } = null!;
    public Models.UserReadingActivityMvRow? CachedActivity { get; set; }
}

public class AuditLogListItemDto
{
    public long Id { get; set; }
    public long? ActorUserId { get; set; }
    public string Action { get; set; } = string.Empty;
    public string EntityType { get; set; } = string.Empty;
    public string EntityId { get; set; } = string.Empty;
    public string? NewValues { get; set; }
    public string? IpAddress { get; set; }
    public string? UserAgent { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class CategoryFavoriteToggleDto
{
    public long CategoryId { get; set; }
    public bool IsFavorited { get; set; }
}

public class MfaMethodSummaryDto
{
    public long Id { get; set; }
    public string MethodType { get; set; } = string.Empty;
    public string? DestinationMasked { get; set; }
    public bool IsPrimary { get; set; }
    public bool IsVerified { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class InstitutionSearchItemDto
{
    public long Id { get; set; }
    public string? Code { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? FacultyName { get; set; }
    public string? Address { get; set; }
    public bool IsVerified { get; set; }
    public long GovernorateId { get; set; }
    public long? AdministrationId { get; set; }
    public long InstitutionTypeId { get; set; }
    public string TypeCode { get; set; } = string.Empty;
    public string TypeNameEn { get; set; } = string.Empty;
    public string TypeNameAr { get; set; } = string.Empty;
}

public class InstitutionSearchPageDto
{
    public List<InstitutionSearchItemDto> Items { get; set; } = [];
    public int Page { get; set; }
    public int PageSize { get; set; }
    public int TotalCount { get; set; }
}

public class RegisterCompetitionResultDto
{
    public Models.CompetitionRegistration Registration { get; set; } = null!;
    public long PortfolioId { get; set; }
}

public class AchievementProgressDto
{
    public long Id { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string Category { get; set; } = string.Empty;
    public int XpReward { get; set; }
    public int TargetValue { get; set; }
    public int ProgressValue { get; set; }
    public bool IsUnlocked { get; set; }
    public DateTime? UnlockedAt { get; set; }
}

public class ChallengeProgressDto
{
    public long Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string ChallengeCadence { get; set; } = string.Empty;
    public DateOnly? StartDate { get; set; }
    public DateOnly? EndDate { get; set; }
    public string Goal { get; set; } = string.Empty;
    public int? TargetBooks { get; set; }
    public int? TargetPages { get; set; }
    public int BonusXp { get; set; }
    public int BooksCompleted { get; set; }
    public int PagesRead { get; set; }
    public double CompletionPercentage { get; set; }
    public DateTime? CompletedAt { get; set; }
}

public class StreakStatusDto
{
    public Models.UserStreak Streak { get; set; } = null!;
    public List<Models.UserDailyActivity> RecentActivity { get; set; } = [];
}

public class LoggedActivityDto
{
    public Models.UserDailyActivity Activity { get; set; } = null!;
    public Models.UserStreak Streak { get; set; } = null!;
    public int XpEarned { get; set; }
}

public class PointsHistoryDto
{
    public int Balance { get; set; }
    public string? Tier { get; set; }
    public List<Models.PointTransaction> Transactions { get; set; } = [];
}

public class MarkedReadCountDto
{
    public int MarkedCount { get; set; }
}

public class BroadcastDispatchedDto
{
    public Models.BroadcastCampaign Campaign { get; set; } = null!;
    public int RecipientCount { get; set; }
}

public class PostReactionToggleDto
{
    public long PostId { get; set; }
    public string Type { get; set; } = string.Empty;
    public bool Active { get; set; }
    public int LikeCount { get; set; }
}

public class ThreadVoteResultDto
{
    public long ThreadId { get; set; }
    public int LikeCount { get; set; }
}

public class AiSessionStartDto
{
    public Models.AiInterviewSession Session { get; set; } = null!;
    public List<Models.AiInterviewQuestion> Questions { get; set; } = [];
}

public class AiSessionDetailDto
{
    public Models.AiInterviewSession Session { get; set; } = null!;
    public List<Models.AiInterviewQuestion> Questions { get; set; } = [];
    public List<Models.AiInterviewAnswer> Answers { get; set; } = [];
    public List<Models.AiMessage> Messages { get; set; } = [];
    public Models.AiEvaluation? Evaluation { get; set; }
    public List<Models.AiEvaluationScore> Scores { get; set; } = [];
    public Models.AiImprovementPlan? ImprovementPlan { get; set; }
    public List<Models.AiRecommendation> Recommendations { get; set; } = [];
}

public class AiEvaluationResultDto
{
    public Models.AiEvaluation Evaluation { get; set; } = null!;
    public List<Models.AiEvaluationScore> Scores { get; set; } = [];
    public Models.AiImprovementPlan ImprovementPlan { get; set; } = null!;
    public List<Models.AiRecommendation> Recommendations { get; set; } = [];
}

public class ApiKeySummaryDto
{
    public long Id { get; set; }
    public string Service { get; set; } = string.Empty;
    public string KeyPrefix { get; set; } = string.Empty;
    public bool IsActive { get; set; }
    public DateTime? LastUsedAt { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class FollowsSummaryDto
{
    public int FollowingCount { get; set; }
    public int FollowerCount { get; set; }
    public List<long> FollowingUserIds { get; set; } = [];
    public List<long> FollowerUserIds { get; set; } = [];
}
