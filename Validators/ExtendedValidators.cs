using FluentValidation;
using MyApi.Models.DTOs;

namespace MyApi.Validators;

public class AcceptTermsRequestValidator : AbstractValidator<AcceptTermsRequest>
{
    public AcceptTermsRequestValidator()
    {
        RuleFor(x => x.TermsVersion).NotEmpty().MaximumLength(20);
    }
}

public class MfaLoginVerifyRequestValidator : AbstractValidator<MfaLoginVerifyRequest>
{
    public MfaLoginVerifyRequestValidator()
    {
        RuleFor(x => x.ChallengeId).GreaterThan(0);
        RuleFor(x => x.ChallengeToken).NotEmpty();
        RuleFor(x => x.Code).NotEmpty().Length(6).Matches(@"^\d{6}$")
            .WithMessage("Code must be a 6-digit numeric TOTP code.");
    }
}

public class UpsertAuthorRequestValidator : AbstractValidator<UpsertAuthorRequest>
{
    public UpsertAuthorRequestValidator()
    {
        // Name required on POST is enforced by controller so partial PUT omits Name cleanly.
        RuleFor(x => x.Name).MaximumLength(150).When(x => x.Name is not null);
        RuleFor(x => x.Nationality).MaximumLength(80).When(x => x.Nationality is not null);
    }
}

public class CreateAnnotationRequestValidator : AbstractValidator<CreateAnnotationRequest>
{
    public CreateAnnotationRequestValidator()
    {
        RuleFor(x => x.BookId).GreaterThan(0);
        RuleFor(x => x.PageNumber).GreaterThanOrEqualTo(1);
        RuleFor(x => x.AnnotationType)
            .Must(t => t.Trim().ToLowerInvariant() is "bookmark" or "highlight" or "note")
            .WithMessage("AnnotationType must be 'bookmark', 'highlight', or 'note'.");
        RuleFor(x => x.Color).MaximumLength(32).When(x => x.Color is not null);
    }
}

public class UpdateAnnotationRequestValidator : AbstractValidator<UpdateAnnotationRequest>
{
    public UpdateAnnotationRequestValidator()
    {
        RuleFor(x => x.PageNumber).GreaterThanOrEqualTo(1).When(x => x.PageNumber.HasValue);
        RuleFor(x => x.Color).MaximumLength(32).When(x => x.Color is not null);
    }
}

public class CreateReviewRequestValidator : AbstractValidator<CreateReviewRequest>
{
    public CreateReviewRequestValidator()
    {
        RuleFor(x => x.Rating).InclusiveBetween((short)1, (short)5);
        RuleFor(x => x.Content).NotEmpty().MaximumLength(5000);
        RuleFor(x => x.MoodTag).MaximumLength(50).When(x => x.MoodTag is not null);
        RuleFor(x => x.DifficultyLevel).MaximumLength(50).When(x => x.DifficultyLevel is not null);
    }
}

public class UpdateReviewRequestValidator : AbstractValidator<UpdateReviewRequest>
{
    public UpdateReviewRequestValidator()
    {
        RuleFor(x => x.Rating).InclusiveBetween((short)1, (short)5).When(x => x.Rating.HasValue);
        RuleFor(x => x.Content).NotEmpty().MaximumLength(5000).When(x => x.Content is not null);
        RuleFor(x => x.MoodTag).MaximumLength(50).When(x => x.MoodTag is not null);
        RuleFor(x => x.DifficultyLevel).MaximumLength(50).When(x => x.DifficultyLevel is not null);
    }
}

public class CreateShelfRequestValidator : AbstractValidator<CreateShelfRequest>
{
    public CreateShelfRequestValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(120);
        RuleFor(x => x.SortOrder).GreaterThanOrEqualTo(0);
    }
}

public class UpdateShelfRequestValidator : AbstractValidator<UpdateShelfRequest>
{
    public UpdateShelfRequestValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(120).When(x => x.Name is not null);
        RuleFor(x => x.SortOrder).GreaterThanOrEqualTo(0).When(x => x.SortOrder.HasValue);
    }
}

public class CreateSeasonRequestValidator : AbstractValidator<CreateSeasonRequest>
{
    public CreateSeasonRequestValidator()
    {
        RuleFor(x => x.Code).NotEmpty().MaximumLength(40);
        RuleFor(x => x.Name).NotEmpty().MaximumLength(150);
        RuleFor(x => x.EndDate).GreaterThanOrEqualTo(x => x.StartDate);
        RuleFor(x => x.Status)
            .Must(s => s is "draft" or "open" or "evaluation" or "completed" or "archived")
            .WithMessage("Invalid season status.");
    }
}

public class UpdateSeasonRequestValidator : AbstractValidator<UpdateSeasonRequest>
{
    public UpdateSeasonRequestValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(150).When(x => x.Name is not null);
        RuleFor(x => x.Status)
            .Must(s => s!.Trim().ToLowerInvariant() is "draft" or "open" or "evaluation" or "completed" or "archived")
            .WithMessage("Invalid season status.")
            .When(x => !string.IsNullOrWhiteSpace(x.Status));
    }
}

public class CreateSeasonStageRequestValidator : AbstractValidator<CreateSeasonStageRequest>
{
    public CreateSeasonStageRequestValidator()
    {
        RuleFor(x => x.StageOrder).GreaterThanOrEqualTo(1);
        RuleFor(x => x.StageCode).NotEmpty().MaximumLength(30);
        RuleFor(x => x.Name).NotEmpty().MaximumLength(120);
        RuleFor(x => x.EndsAt).GreaterThanOrEqualTo(x => x.StartsAt);
    }
}

public class RecordStageDecisionRequestValidator : AbstractValidator<RecordStageDecisionRequest>
{
    public RecordStageDecisionRequestValidator()
    {
        RuleFor(x => x.ToStageId).GreaterThan(0);
        RuleFor(x => x.Decision)
            .Must(d => d is "promoted" or "held" or "eliminated" or "reinstated")
            .WithMessage("Decision must be 'promoted', 'held', 'eliminated', or 'reinstated'.");
    }
}

public class CreateCompetitionResultRequestValidator : AbstractValidator<CreateCompetitionResultRequest>
{
    public CreateCompetitionResultRequestValidator()
    {
        RuleFor(x => x.RegistrationId).GreaterThan(0);
        RuleFor(x => x.FinalScore).GreaterThanOrEqualTo(0);
        RuleFor(x => x.TierAwarded)
            .Must(t => t is "none" or "bronze" or "silver" or "gold" or "diamond" or "champion")
            .WithMessage("Invalid tierAwarded.");
    }
}

public class CreateCommitteeRequestValidator : AbstractValidator<CreateCommitteeRequest>
{
    public CreateCommitteeRequestValidator()
    {
        RuleFor(x => x.SeasonId).GreaterThan(0);
        RuleFor(x => x.StageId).GreaterThan(0);
        RuleFor(x => x.Name).NotEmpty().MaximumLength(150);
        RuleFor(x => x.CommitteeLevel)
            .Must(l => l is "school" or "administration" or "governorate" or "national")
            .WithMessage("Invalid committeeLevel.");
    }
}

public class AddCommitteeMemberRequestValidator : AbstractValidator<AddCommitteeMemberRequest>
{
    public AddCommitteeMemberRequestValidator()
    {
        RuleFor(x => x.UserId).GreaterThan(0);
        RuleFor(x => x.MemberRole)
            .Must(r => r is "chair" or "judge" or "observer" or "secretary")
            .WithMessage("Invalid memberRole.");
    }
}

public class CreateRubricRequestValidator : AbstractValidator<CreateRubricRequest>
{
    public CreateRubricRequestValidator()
    {
        RuleFor(x => x.SeasonId).GreaterThan(0);
        RuleFor(x => x.CategoryId).GreaterThan(0);
        RuleFor(x => x.StageId).GreaterThan(0);
        RuleFor(x => x.Name).NotEmpty().MaximumLength(150);
        RuleFor(x => x.MaxTotalScore).GreaterThan(0);
        RuleFor(x => x.PassingScore).GreaterThanOrEqualTo(0).LessThanOrEqualTo(x => x.MaxTotalScore);
    }
}

public class CreateCriterionRequestValidator : AbstractValidator<CreateCriterionRequest>
{
    public CreateCriterionRequestValidator()
    {
        RuleFor(x => x.Code).NotEmpty().MaximumLength(40);
        RuleFor(x => x.Name).NotEmpty().MaximumLength(120);
        RuleFor(x => x.WeightPercent).GreaterThan(0).LessThanOrEqualTo(100);
        RuleFor(x => x.MaxScore).GreaterThan(0);
        RuleFor(x => x.SortOrder).GreaterThanOrEqualTo(0);
    }
}

public class CreateEvaluationRequestValidator : AbstractValidator<CreateEvaluationRequest>
{
    public CreateEvaluationRequestValidator()
    {
        RuleFor(x => x.AssignmentId).GreaterThan(0);
        RuleFor(x => x.RubricId).GreaterThan(0);
        RuleFor(x => x.Recommendation)
            .Must(r => r is "advance" or "hold" or "reject" or "winner")
            .WithMessage("Invalid recommendation.");
    }
}

public class CreateBookClubRequestValidator : AbstractValidator<CreateBookClubRequest>
{
    public CreateBookClubRequestValidator()
    {
        RuleFor(x => x.CommunityId).GreaterThan(0);
        RuleFor(x => x.Name).NotEmpty().MaximumLength(150);
        RuleFor(x => x.EndDate).GreaterThanOrEqualTo(x => x.StartDate!.Value)
            .When(x => x.StartDate.HasValue && x.EndDate.HasValue);
    }
}

public class CreatePollRequestValidator : AbstractValidator<CreatePollRequest>
{
    public CreatePollRequestValidator()
    {
        RuleFor(x => x.Question).NotEmpty();
        RuleFor(x => x.Options).NotNull().Must(o => o.Count >= 2)
            .WithMessage("At least 2 poll options are required.");
        RuleForEach(x => x.Options).ChildRules(o =>
            o.RuleFor(i => i.OptionText).NotEmpty().MaximumLength(200));
    }
}

public class CreateTagRequestValidator : AbstractValidator<CreateTagRequest>
{
    public CreateTagRequestValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(80);
    }
}

public class CreateSocialShareRequestValidator : AbstractValidator<CreateSocialShareRequest>
{
    public CreateSocialShareRequestValidator()
    {
        RuleFor(x => x.ShareType)
            .Must(t => t is "book" or "post" or "quote" or "shelf" or "achievement" or "streak")
            .WithMessage("Invalid shareType.");
        RuleFor(x => x.ProgressPercent).InclusiveBetween(0, 100).When(x => x.ProgressPercent.HasValue);
    }
}

public class CreateContentReportRequestValidator : AbstractValidator<CreateContentReportRequest>
{
    public CreateContentReportRequestValidator()
    {
        RuleFor(x => x.TargetType)
            .Must(t => t is "post" or "thread" or "comment" or "review" or "quote" or "user")
            .WithMessage("Invalid targetType.");
        RuleFor(x => x.TargetId).GreaterThan(0);
        RuleFor(x => x.Reason).NotEmpty().MaximumLength(150);
    }
}

public class UpdateContentReportRequestValidator : AbstractValidator<UpdateContentReportRequest>
{
    public UpdateContentReportRequestValidator()
    {
        RuleFor(x => x.Status)
            .Must(s => s is "open" or "reviewing" or "actioned" or "dismissed")
            .WithMessage("Invalid status.");
    }
}

public class RecoverStreakRequestValidator : AbstractValidator<RecoverStreakRequest>
{
    public RecoverStreakRequestValidator()
    {
        RuleFor(x => x.RecoveryReason)
            .Must(r => r is "freeze_token" or "xp_spend")
            .WithMessage("RecoveryReason must be 'freeze_token' or 'xp_spend'.");
    }
}

public class CreateBookExternalSyncRequestValidator : AbstractValidator<CreateBookExternalSyncRequest>
{
    public CreateBookExternalSyncRequestValidator()
    {
        RuleFor(x => x.Provider)
            .Must(p => p is "google_books" or "open_library" or "isbn_agency" or "other")
            .WithMessage("Invalid provider.");
        RuleFor(x => x.ExternalId).NotEmpty().MaximumLength(120);
        RuleFor(x => x.SyncStatus)
            .Must(s => s is "pending" or "synced" or "failed")
            .WithMessage("Invalid syncStatus.");
    }
}

public class RegisterLargeAssetRequestValidator : AbstractValidator<RegisterLargeAssetRequest>
{
    public RegisterLargeAssetRequestValidator()
    {
        RuleFor(x => x.OriginalName).NotEmpty().MaximumLength(255);
        RuleFor(x => x.ContentType).NotEmpty().MaximumLength(100);
        RuleFor(x => x.SizeBytes).GreaterThanOrEqualTo(0);
        RuleFor(x => x.StoragePath).NotEmpty();
    }
}

public class UpdateLargeAssetStatusRequestValidator : AbstractValidator<UpdateLargeAssetStatusRequest>
{
    public UpdateLargeAssetStatusRequestValidator()
    {
        RuleFor(x => x.ProcessingStatus)
            .Must(s => s is "pending" or "processing" or "completed" or "failed")
            .WithMessage("Invalid processingStatus.");
    }
}

public class RecordOfflineChangeRequestValidator : AbstractValidator<RecordOfflineChangeRequest>
{
    public RecordOfflineChangeRequestValidator()
    {
        RuleFor(x => x.TableName).NotEmpty().MaximumLength(50);
        RuleFor(x => x.RecordId).NotEmpty().MaximumLength(64);
        RuleFor(x => x.ChangeType)
            .Must(c => c is "insert" or "update" or "delete")
            .WithMessage("ChangeType must be 'insert', 'update', or 'delete'.");
    }
}

public class ResolveSyncConflictRequestValidator : AbstractValidator<ResolveSyncConflictRequest>
{
    public ResolveSyncConflictRequestValidator()
    {
        RuleFor(x => x.ResolutionStatus)
            .Must(s => s is "local_won" or "remote_won" or "merged")
            .WithMessage("ResolutionStatus must be 'local_won', 'remote_won', or 'merged'.");
    }
}

public class CreateApiKeyRequestValidator : AbstractValidator<CreateApiKeyRequest>
{
    public CreateApiKeyRequestValidator()
    {
        RuleFor(x => x.Service).NotEmpty().MaximumLength(60);
    }
}

public class RecordAnalyticsEventRequestValidator : AbstractValidator<RecordAnalyticsEventRequest>
{
    public RecordAnalyticsEventRequestValidator()
    {
        RuleFor(x => x.EventType).NotEmpty().MaximumLength(100);
    }
}

public class CreateCommunityRequestValidator : AbstractValidator<CreateCommunityRequest>
{
    public CreateCommunityRequestValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(150);
        RuleFor(x => x.JoinRequirement)
            .Must(j => j is "open" or "moderated" or "invite_only")
            .WithMessage("JoinRequirement must be 'open', 'moderated', or 'invite_only'.");
    }
}

public class UpdateGovernorateLegacyStatsRequestValidator : AbstractValidator<UpdateGovernorateLegacyStatsRequest>
{
    public UpdateGovernorateLegacyStatsRequestValidator()
    {
        RuleFor(x => x.ActiveParticipants).GreaterThanOrEqualTo(0);
        RuleFor(x => x.BooksRead).GreaterThanOrEqualTo(0);
        RuleFor(x => x.CompletionRate).InclusiveBetween(0, 100);
        RuleFor(x => x.RankPosition).GreaterThanOrEqualTo(0);
    }
}

public class UpsertSeasonQuotaRequestValidator : AbstractValidator<UpsertSeasonQuotaRequest>
{
    public UpsertSeasonQuotaRequestValidator()
    {
        RuleFor(x => x.CategoryId).GreaterThan(0);
        RuleFor(x => x.RequiredBooksCount).GreaterThan(0);
        RuleFor(x => x.MaxBooksCount)
            .GreaterThanOrEqualTo(x => x.RequiredBooksCount)
            .WithMessage("MaxBooksCount must be greater than or equal to RequiredBooksCount.")
            .When(x => x.MaxBooksCount.HasValue);
        RuleFor(x => x.RequiredPagesCount).GreaterThan(0).When(x => x.RequiredPagesCount.HasValue);
        RuleFor(x => x.MinSummaryWordCount).GreaterThanOrEqualTo(0);
        RuleFor(x => x.PrizeDiamondEgp).GreaterThanOrEqualTo(0);
        RuleFor(x => x.PrizeGoldEgp).GreaterThanOrEqualTo(0);
        RuleFor(x => x.PrizeSilverEgp).GreaterThanOrEqualTo(0);
    }
}

public class AddPortfolioItemRequestValidator : AbstractValidator<AddPortfolioItemRequest>
{
    public AddPortfolioItemRequestValidator()
    {
        RuleFor(x => x.BookId).GreaterThan(0);
        RuleFor(x => x.SeasonId).GreaterThan(0).When(x => x.SeasonId.HasValue);
        RuleFor(x => x.PortfolioId).GreaterThan(0).When(x => x.PortfolioId.HasValue);
        RuleFor(x => x.BookSubmissionId).GreaterThan(0).When(x => x.BookSubmissionId.HasValue);
        RuleFor(x => x.SummaryText).NotEmpty().MaximumLength(10000);
    }
}

public class UpdatePortfolioItemRequestValidator : AbstractValidator<UpdatePortfolioItemRequest>
{
    public UpdatePortfolioItemRequestValidator()
    {
        RuleFor(x => x.SummaryText).NotEmpty().MaximumLength(10000);
    }
}

public class BulkAddPortfolioItemsRequestValidator : AbstractValidator<BulkAddPortfolioItemsRequest>
{
    public BulkAddPortfolioItemsRequestValidator()
    {
        RuleFor(x => x.SeasonId).GreaterThan(0).When(x => x.SeasonId.HasValue);
        RuleFor(x => x.PortfolioId).GreaterThan(0).When(x => x.PortfolioId.HasValue);
        RuleFor(x => x.Items)
            .NotNull()
            .Must(items => items.Count is >= 1 and <= 100)
            .WithMessage("Bulk portfolio add accepts between 1 and 100 books per request.");
        RuleForEach(x => x.Items).SetValidator(new AddPortfolioItemRequestValidator());
    }
}
