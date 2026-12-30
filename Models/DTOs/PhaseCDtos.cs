namespace MyApi.Models.DTOs;

// ── Profile Linking ──
public class UpdateInstitutionalProfileRequest
{
    public string? FullName { get; set; }
    public string? Bio { get; set; }
    public long? ProfilePictureId { get; set; }
    public string? Phone { get; set; }
    public long? PrimaryGovernorateId { get; set; }
    public long? PrimaryInstitutionId { get; set; }
    public string? EducationalStage { get; set; }
    public string? AcademicGrade { get; set; }
    public DateOnly? DateOfBirth { get; set; }
}

// ── Password Reset & MFA ──
public class ForgotPasswordRequest
{
    public string Email { get; set; } = string.Empty;
}

public class ResetPasswordRequest
{
    public string Email { get; set; } = string.Empty;
    public string Otp { get; set; } = string.Empty;
    public string NewPassword { get; set; } = string.Empty;
}

public class VerifyMfaCodeRequest
{
    public long MethodId { get; set; }
    public string Code { get; set; } = string.Empty;
}

public class MfaEnrollResponse
{
    public long MethodId { get; set; }
    public string MethodType { get; set; } = "totp";
    public string SecretBase32 { get; set; } = string.Empty;
    public string OtpAuthUri { get; set; } = string.Empty;
}

// ── Competition Core ──
public class RegisterCompetitionRequest
{
    public long SeasonId { get; set; }
    public long CategoryId { get; set; }
    public long GovernorateId { get; set; }
    public long? InstitutionId { get; set; }
    public string Division { get; set; } = "regular"; // regular | azhar | special_needs
}

public class AddPortfolioItemRequest
{
    public long? SeasonId { get; set; }
    public long? PortfolioId { get; set; }
    public long BookId { get; set; }
    public long? BookSubmissionId { get; set; }
    public string SummaryText { get; set; } = string.Empty;
}

public class UpdatePortfolioItemRequest
{
    public string SummaryText { get; set; } = string.Empty;
}

public class BulkAddPortfolioItemsRequest
{
    public long? SeasonId { get; set; }
    public long? PortfolioId { get; set; }
    public bool AllOrNothing { get; set; }
    public List<AddPortfolioItemRequest> Items { get; set; } = [];
}

public class PortfolioSummaryResponse
{
    public long PortfolioId { get; set; }
    public long SeasonId { get; set; }
    public long CategoryId { get; set; }
    public string CategoryCode { get; set; } = string.Empty;
    public string CategoryNameAr { get; set; } = string.Empty;
    public string CategoryNameEn { get; set; } = string.Empty;
    public string DossierStatus { get; set; } = "draft";
    public int BooksSubmittedCount { get; set; }
    public int PagesSubmittedCount { get; set; }
    public int RequiredBooksCount { get; set; }
    public int? MaxBooksCount { get; set; }
    public int? RequiredPagesCount { get; set; }
    public int MinSummaryWordCount { get; set; }
    public double CompletionPercent { get; set; }
    public bool IsQuotaMet { get; set; }
    public DateTime LoggingDeadlineAt { get; set; }
    public bool IsLoggingOpen { get; set; }
}

public class PortfolioItemDetailResponse
{
    public long Id { get; set; }
    public long PortfolioId { get; set; }
    public long BookId { get; set; }
    public long? BookSubmissionId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Author { get; set; } = string.Empty;
    public string? Publisher { get; set; }
    public int? PageCount { get; set; }
    public string? CoverImageUrl { get; set; }
    public long? CategoryId { get; set; }
    public string? CategoryName { get; set; }
    public string? CategoryNameAr { get; set; }
    public string SummaryText { get; set; } = string.Empty;
    public int WordCount { get; set; }
    public string VerificationStatus { get; set; } = "pending";
    public DateTime AddedAt { get; set; }
}

// ── Engagement & Gamification ──
public class LogReadingActivityRequest
{
    public DateOnly? ActivityDate { get; set; }
    public int MinutesRead { get; set; }
    public int PagesRead { get; set; }
    public int SessionsCount { get; set; } = 1;
}

public class UpdateChallengeProgressRequest
{
    public int BooksDelta { get; set; }
    public int PagesDelta { get; set; }
}

// ── Notifications, Conversations & Broadcasts ──
public class CreateConversationRequest
{
    public string ConversationType { get; set; } = "support";
    public string? Subject { get; set; }
    public List<long> ParticipantUserIds { get; set; } = [];
}

public class SendDirectMessageRequest
{
    public string Content { get; set; } = string.Empty;
}

public class CreateBroadcastRequest
{
    public long? SeasonId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public string Priority { get; set; } = "normal";
    public long? TargetGovernorateId { get; set; }
    public long? TargetAdministrationId { get; set; }
    public long? TargetCategoryId { get; set; }
    public string TargetUserType { get; set; } = "all";
}

// ── Community & Quotes ──
public class CreateCommunityRequest
{
    public long? LinkedCategoryId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string JoinRequirement { get; set; } = "open";
}

public class CreateCommunityPostRequest
{
    public long? BookId { get; set; }
    public string? Title { get; set; }
    public string Content { get; set; } = string.Empty;
    public long? ParentPostId { get; set; }
    public string Visibility { get; set; } = "public";
    public string? MoodTag { get; set; }
    public long? AttachmentAssetId { get; set; }
    public string? LinkUrl { get; set; }
    public List<long>? TagIds { get; set; }
    public List<string>? TagNames { get; set; }
}

public class ReactPostRequest
{
    public string Type { get; set; } = "like";
}

public class CreateThreadRequest
{
    public string Content { get; set; } = string.Empty;
    public long? ParentThreadId { get; set; }
}

public class VoteThreadRequest
{
    public short VoteValue { get; set; }
}

public class CreateQuoteRequest
{
    public long? BookId { get; set; }
    public long? AuthorId { get; set; }
    public string Text { get; set; } = string.Empty;
    public int? PageNumber { get; set; }
}

// ── AI Interview Simulator ──
public class StartAiSessionRequest
{
    public long? BookId { get; set; }
    public string Mode { get; set; } = "trainer";
    public string InputMode { get; set; } = "text";
}

public class SubmitAiAnswerRequest
{
    public long QuestionId { get; set; }
    public string AnswerText { get; set; } = string.Empty;
    public double? TranscriptConfidence { get; set; }
    public int? ResponseTimeSeconds { get; set; }
}

public class SendAiMessageRequest
{
    public string Content { get; set; } = string.Empty;
    public string? PromptAction { get; set; }
}

// ── Coordinator Ops ──
public class UpsertCoordinatorProfileRequest
{
    public string JobTitle { get; set; } = string.Empty;
    public string? InviteCode { get; set; }
    public DateOnly? HireDate { get; set; }
    public long? AssignedGovernorateId { get; set; }
}

public class CreateCoordinatorVerificationRequest
{
    public string? RequestedScopeType { get; set; }
    public long? RequestedGovernorateId { get; set; }
    public long? RequestedInstitutionId { get; set; }
    public string? DocumentUrl { get; set; }
}

public class ReviewCoordinatorVerificationRequest
{
    public string Decision { get; set; } = string.Empty;
    public string? RejectionReason { get; set; }
}

public class CreateCoordinatorAssignmentRequest
{
    public long UserId { get; set; }
    public string ScopeType { get; set; } = "governorate";
    public long? GovernorateId { get; set; }
    public long? AdministrationId { get; set; }
    public long? InstitutionId { get; set; }
    public bool CanManageParticipants { get; set; }
    public bool CanApproveSubmissions { get; set; }
    public bool CanEvaluate { get; set; }
    public DateTime? ValidTo { get; set; }
}

public class CreateReportExportRequest
{
    public long? SeasonId { get; set; }
    public long? GovernorateId { get; set; }
    public string ReportType { get; set; } = "governorate_summary";
    public string ExportFormat { get; set; } = "csv";
}
