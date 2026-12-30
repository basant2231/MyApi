using System.Text.Json.Serialization;

namespace MyApi.Models;

// ── 1. Institutions & Administrations ──
public class InstitutionType
{
    public long Id { get; set; }
    public string Code { get; set; } = string.Empty;
    public string NameAr { get; set; } = string.Empty;
    public string NameEn { get; set; } = string.Empty;
    public string EducationLevel { get; set; } = string.Empty;
}

public class EducationalAdministration
{
    public long Id { get; set; }
    public long GovernorateId { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}

public class EducationalInstitution
{
    public long Id { get; set; }
    public long GovernorateId { get; set; }
    public long? AdministrationId { get; set; }
    public long InstitutionTypeId { get; set; }
    public InstitutionType InstitutionType { get; set; } = null!;
    public string? Code { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? FacultyName { get; set; }
    public string? Address { get; set; }
    public bool IsVerified { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}

// ── 2. Password Reset & MFA ──
public class PasswordResetToken
{
    public long Id { get; set; }
    public long UserId { get; set; }
    public string Purpose { get; set; } = "password_reset";
    public string OtpHash { get; set; } = string.Empty;
    public string? ResetTokenHash { get; set; }
    public DateTime ExpiresAt { get; set; }
    public int Attempts { get; set; }
    public DateTime? UsedAt { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public class MfaMethod
{
    public long Id { get; set; }
    public long UserId { get; set; }
    public string MethodType { get; set; } = "totp";
    public byte[] SecretEncrypted { get; set; } = [];
    public string? DestinationMasked { get; set; }
    public bool IsPrimary { get; set; }
    public bool IsVerified { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public class MfaChallenge
{
    public long Id { get; set; }
    public long UserId { get; set; }
    public long MfaMethodId { get; set; }
    public string OtpHash { get; set; } = string.Empty;
    public DateTime ExpiresAt { get; set; }
    public int Attempts { get; set; }
    public DateTime? VerifiedAt { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

// ── 3. Competition Core ──
public class CompetitionRegistration
{
    public long Id { get; set; }
    public long SeasonId { get; set; }
    public long UserId { get; set; }
    public long CategoryId { get; set; }
    public long GovernorateId { get; set; }
    public long? InstitutionId { get; set; }
    public string Division { get; set; } = "regular";
    public string EligibilityStatus { get; set; } = "pending";
    public long? EligibilityCheckedByUserId { get; set; }
    public DateTime? EligibilityCheckedAt { get; set; }
    public long? CurrentStageId { get; set; }
    public string Status { get; set; } = "active";
    public int Version { get; set; } = 1;
    public DateTime RegisteredAt { get; set; } = DateTime.UtcNow;
}

public class CompetitionSubmission
{
    public long Id { get; set; }
    public long RegistrationId { get; set; }
    public long SeasonId { get; set; }
    public long UserId { get; set; }
    public long CategoryId { get; set; }
    public long CurrentStageId { get; set; }
    public int BooksSubmittedCount { get; set; }
    public int PagesSubmittedCount { get; set; }
    public string DossierStatus { get; set; } = "draft";
    public DateTime? SubmittedAt { get; set; }
    public DateTime? LockedAt { get; set; }
    public int Version { get; set; } = 1;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    public List<CompetitionSubmissionItem> Items { get; set; } = [];
}

public class CompetitionSubmissionItem
{
    public long Id { get; set; }
    public long PortfolioId { get; set; }
    [JsonIgnore]
    public CompetitionSubmission Portfolio { get; set; } = null!;
    public long UserId { get; set; }
    public long BookId { get; set; }
    public long? BookSubmissionId { get; set; }
    public string SummaryText { get; set; } = string.Empty;
    public int WordCount { get; set; }
    public string VerificationStatus { get; set; } = "pending";
    public int Version { get; set; } = 1;
    public DateTime AddedAt { get; set; } = DateTime.UtcNow;
}

public class CompetitionWinner
{
    public long Id { get; set; }
    public long ResultId { get; set; }
    public long SeasonId { get; set; }
    public long UserId { get; set; }
    public long CategoryId { get; set; }
    public long GovernorateId { get; set; }
    public long? InstitutionId { get; set; }
    public string RankTier { get; set; } = "honorable";
    public int RankPosition { get; set; }
    public int PrizeAmountEgp { get; set; }
    public DateTime AwardedAt { get; set; }
    public List<CompetitionWinnerBook> WinningBooks { get; set; } = [];
}

public class CompetitionWinnerBook
{
    public long WinnerId { get; set; }
    public long BookId { get; set; }
    public int DisplayOrder { get; set; }
}

// ── 4. Engagement & Gamification ──
public class Achievement
{
    public long Id { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string Category { get; set; } = string.Empty;
    public long? IconAssetId { get; set; }
    public int XpReward { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public List<AchievementRequirement> Requirements { get; set; } = [];
}

public class AchievementRequirement
{
    public long Id { get; set; }
    public long AchievementId { get; set; }
    public string MetricType { get; set; } = string.Empty;
    public string ComparisonOperator { get; set; } = ">=";
    public int TargetValue { get; set; }
    public int SortOrder { get; set; }
}

public class UserAchievement
{
    public long UserId { get; set; }
    public long AchievementId { get; set; }
    public int ProgressValue { get; set; }
    public int ProgressTarget { get; set; } = 1;
    public bool IsUnlocked { get; set; }
    public DateTime? UnlockedAt { get; set; }
}

public class ReadingChallenge
{
    public long Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string ChallengeCadence { get; set; } = "weekly";
    public DateOnly? StartDate { get; set; }
    public DateOnly? EndDate { get; set; }
    public string Goal { get; set; } = string.Empty;
    public int? TargetBooks { get; set; }
    public int? TargetPages { get; set; }
    public int BonusXp { get; set; }
    public long? CreatorId { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}

public class UserChallenge
{
    public long UserId { get; set; }
    public long ChallengeId { get; set; }
    public int BooksCompleted { get; set; }
    public int PagesRead { get; set; }
    public double CompletionPercentage { get; set; }
    public DateTime? CompletedAt { get; set; }
    public DateTime LastUpdated { get; set; } = DateTime.UtcNow;
}

public class UserDailyActivity
{
    public long UserId { get; set; }
    public DateOnly ActivityDate { get; set; }
    public int MinutesRead { get; set; }
    public int PagesRead { get; set; }
    public int SessionsCount { get; set; }
    public bool GoalMet { get; set; }
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}

public class UserStreak
{
    public long UserId { get; set; }
    public int CurrentStreakDays { get; set; }
    public int LongestStreakDays { get; set; }
    public DateOnly? LastActiveDate { get; set; }
    public DateOnly? StreakStartedDate { get; set; }
    public int FreezesAvailable { get; set; }
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}

public class PointTransaction
{
    public long Id { get; set; }
    public long UserId { get; set; }
    public int DeltaPoints { get; set; }
    public int BalanceAfter { get; set; }
    public string ReasonCode { get; set; } = string.Empty;
    public string? ReferenceType { get; set; }
    public long? ReferenceId { get; set; }
    public long? AwardedByUserId { get; set; }
    public string? Notes { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

// ── 5. Notifications, Messaging & Broadcasts ──
public class Notification
{
    public long Id { get; set; }
    public long UserId { get; set; }
    public string Type { get; set; } = "system";
    public string Title { get; set; } = string.Empty;
    public string Body { get; set; } = string.Empty;
    public string? ReferenceType { get; set; }
    public long? ReferenceId { get; set; }
    public string? PayloadJson { get; set; }
    public bool IsRead { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public class Conversation
{
    public long Id { get; set; }
    public string ConversationType { get; set; } = "support";
    public string? Subject { get; set; }
    public long CreatedByUserId { get; set; }
    public bool IsClosed { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}

public class ConversationParticipant
{
    public long ConversationId { get; set; }
    public long UserId { get; set; }
    public string ParticipantRole { get; set; } = "member";
    public DateTime? LastReadAt { get; set; }
    public bool IsMuted { get; set; }
    public DateTime JoinedAt { get; set; } = DateTime.UtcNow;
}

public class DirectMessage
{
    public long Id { get; set; }
    public long ConversationId { get; set; }
    public long SenderUserId { get; set; }
    public string Content { get; set; } = string.Empty;
    public long? AttachmentAssetId { get; set; }
    public DateTime? DeliveredAt { get; set; }
    public bool IsPinned { get; set; }
    public bool IsDeleted { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public class BroadcastCampaign
{
    public long Id { get; set; }
    public long CreatedByUserId { get; set; }
    public long? SeasonId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public string Priority { get; set; } = "normal";
    public long? TargetGovernorateId { get; set; }
    public long? TargetAdministrationId { get; set; }
    public long? TargetCategoryId { get; set; }
    public string TargetUserType { get; set; } = "all";
    public DateTime? ScheduledAt { get; set; }
    public DateTime? SentAt { get; set; }
    public DateTime? ExpiresAt { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public class BroadcastRecipient
{
    public long BroadcastId { get; set; }
    public long UserId { get; set; }
    public string DeliveryStatus { get; set; } = "sent";
    public DateTime? ReadAt { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

// ── 6. Community & Quotes ──
public class Community
{
    public long Id { get; set; }
    public long? LinkedCategoryId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public long OwnerId { get; set; }
    public string JoinRequirement { get; set; } = "open";
    public bool RestrictedToLinkedCategory { get; set; }
    public long? CoverAssetId { get; set; }
    public string AccentColor { get; set; } = "teal";
    public string? CurrentTopic { get; set; }
    public long? PinnedBookId { get; set; }
    public int MemberCount { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}

public class CommunityMember
{
    public long UserId { get; set; }
    public long CommunityId { get; set; }
    public DateTime JoinedAt { get; set; } = DateTime.UtcNow;
    public string Role { get; set; } = "member";
    public string Status { get; set; } = "active";
}

public class CommunityPost
{
    public long Id { get; set; }
    public long CommunityId { get; set; }
    public long UserId { get; set; }
    public long? BookId { get; set; }
    public string? Title { get; set; }
    public string Content { get; set; } = string.Empty;
    public string Visibility { get; set; } = "public";
    public string? MoodTag { get; set; }
    public long? AttachmentAssetId { get; set; }
    public string? LinkUrl { get; set; }
    public bool IsTrending { get; set; }
    public int LikeCount { get; set; }
    public int CommentCount { get; set; }
    public long? ParentPostId { get; set; }
    public string ModerationStatus { get; set; } = "approved";
    public bool IsApproved { get; set; } = true;
    public long? ModeratedByUserId { get; set; }
    public DateTime? ModeratedAt { get; set; }
    public bool IsDeleted { get; set; }
    public long? UpdatedByUserId { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}

public class PostReaction
{
    public long Id { get; set; }
    public long PostId { get; set; }
    public long UserId { get; set; }
    public string Type { get; set; } = "like";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public class DiscussionThread
{
    public long Id { get; set; }
    public long PostId { get; set; }
    public long UserId { get; set; }
    public string Content { get; set; } = string.Empty;
    public int LikeCount { get; set; }
    public long? ParentThreadId { get; set; }
    public bool IsDeleted { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}

public class ThreadVote
{
    public long ThreadId { get; set; }
    public long UserId { get; set; }
    public short VoteValue { get; set; }
    public DateTime VotedAt { get; set; } = DateTime.UtcNow;
}

public class Quote
{
    public long Id { get; set; }
    public long UserId { get; set; }
    public long? BookId { get; set; }
    public long? AuthorId { get; set; }
    public string Text { get; set; } = string.Empty;
    public int? PageNumber { get; set; }
    public int LikeCount { get; set; }
    public bool IsDeleted { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}

// ── 7. AI Interview Simulator ──
public class AiInterviewSession
{
    public long Id { get; set; }
    public long UserId { get; set; }
    public long? BookId { get; set; }
    public string Mode { get; set; } = "trainer";
    public string InputMode { get; set; } = "text";
    public int AttemptNumber { get; set; } = 1;
    public int DurationSeconds { get; set; }
    public string Status { get; set; } = "active";
    public string ModelProvider { get; set; } = "local_rubric";
    public string ModelName { get; set; } = "nrp-rubric-v1";
    public string ModelVersion { get; set; } = "1.0";
    public string PromptTemplateVersion { get; set; } = "v1";
    public int RetryCount { get; set; }
    public string? LastErrorCode { get; set; }
    public string? LastErrorMessage { get; set; }
    public DateTime StartedAt { get; set; } = DateTime.UtcNow;
    public DateTime? EndedAt { get; set; }
}

public class AiInterviewQuestion
{
    public long Id { get; set; }
    public long AiSessionId { get; set; }
    public int SequenceNo { get; set; }
    public string RubricDimension { get; set; } = "intellectual_grasp";
    public string QuestionText { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public class AiInterviewAnswer
{
    public long Id { get; set; }
    public long AiSessionId { get; set; }
    public long QuestionId { get; set; }
    public string AnswerText { get; set; } = string.Empty;
    public double? TranscriptConfidence { get; set; }
    public int? ResponseTimeSeconds { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public class AiMessage
{
    public long Id { get; set; }
    public long UserId { get; set; }
    public long? BookId { get; set; }
    public long? AiSessionId { get; set; }
    public string Role { get; set; } = "user";
    public string? PromptAction { get; set; }
    public string Content { get; set; } = string.Empty;
    public int EnergyDelta { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public class AiEvaluation
{
    public long Id { get; set; }
    public long AiSessionId { get; set; }
    public int EvaluationVersion { get; set; } = 1;
    public bool IsLatest { get; set; } = true;
    public double OverallScore { get; set; }
    public string DiagnosticSummary { get; set; } = string.Empty;
    public string ModelProvider { get; set; } = "local_rubric";
    public string ModelName { get; set; } = "nrp-rubric-v1";
    public string ModelVersion { get; set; } = "1.0";
    public string PromptTemplateVersion { get; set; } = "v1";
    public string EvaluationStatus { get; set; } = "completed";
    public int RetryCount { get; set; }
    public string? ErrorCode { get; set; }
    public string? ErrorMessage { get; set; }
    public DateTime EvaluatedAt { get; set; } = DateTime.UtcNow;
}

public class AiEvaluationScore
{
    public long Id { get; set; }
    public long AiEvaluationId { get; set; }
    public string DimensionCode { get; set; } = string.Empty;
    public double Score { get; set; }
    public double MaxScore { get; set; } = 25;
    public string? FeedbackNotes { get; set; }
}

public class AiImprovementPlan
{
    public long Id { get; set; }
    public long AiEvaluationId { get; set; }
    public long UserId { get; set; }
    public string SummaryNotes { get; set; } = string.Empty;
    public string ModelVersion { get; set; } = "1.0";
    public string PromptTemplateVersion { get; set; } = "v1";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public class AiRecommendation
{
    public long Id { get; set; }
    public long PlanId { get; set; }
    public string RecommendationType { get; set; } = "exercise";
    public long? RecommendedBookId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public int PriorityOrder { get; set; }
    public bool IsCompleted { get; set; }
}

// ── 8. Coordinator Ops ──
public class CoordinatorProfile
{
    public long UserId { get; set; }
    public string? InviteCode { get; set; }
    public string JobTitle { get; set; } = string.Empty;
    public DateOnly? HireDate { get; set; }
    public long? AssignedGovernorateId { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}

public class CoordinatorVerification
{
    public long Id { get; set; }
    public long UserId { get; set; }
    public long? DocumentAssetId { get; set; }
    public string? RequestedScopeType { get; set; }
    public long? RequestedGovernorateId { get; set; }
    public long? RequestedInstitutionId { get; set; }
    public string Status { get; set; } = "pending";
    public long? VerifiedByUserId { get; set; }
    public DateTime? VerifiedAt { get; set; }
    public string? RejectionReason { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public class CoordinatorAssignment
{
    public long Id { get; set; }
    public long UserId { get; set; }
    public string ScopeType { get; set; } = "governorate";
    public long? GovernorateId { get; set; }
    public long? AdministrationId { get; set; }
    public long? InstitutionId { get; set; }
    public bool CanManageParticipants { get; set; }
    public bool CanApproveSubmissions { get; set; }
    public bool CanEvaluate { get; set; }
    public long AssignedByUserId { get; set; }
    public DateTime ValidFrom { get; set; } = DateTime.UtcNow;
    public DateTime? ValidTo { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public class ReportExport
{
    public long Id { get; set; }
    public long CoordinatorUserId { get; set; }
    public long? SeasonId { get; set; }
    public long? GovernorateId { get; set; }
    public string ReportType { get; set; } = string.Empty;
    public string ExportFormat { get; set; } = "csv";
    public string? FilterCriteriaJson { get; set; }
    public string? IncludedSectionsJson { get; set; }
    public DateOnly? DateFrom { get; set; }
    public DateOnly? DateTo { get; set; }
    public string Status { get; set; } = "pending";
    public string? FileUrl { get; set; }
    public DateTime? CompletedAt { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
