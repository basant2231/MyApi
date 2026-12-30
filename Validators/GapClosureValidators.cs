using FluentValidation;
using MyApi.Models.DTOs;

namespace MyApi.Validators;

public class UpdateParticipantCredentialsRequestValidator : AbstractValidator<UpdateParticipantCredentialsRequest>
{
    public UpdateParticipantCredentialsRequestValidator()
    {
        RuleFor(x => x.FullName).MaximumLength(150).When(x => x.FullName is not null);
        RuleFor(x => x.Email).EmailAddress().MaximumLength(254).When(x => !string.IsNullOrWhiteSpace(x.Email));
        RuleFor(x => x.Phone).MaximumLength(30).When(x => x.Phone is not null);
        RuleFor(x => x.PrimaryGovernorateId).GreaterThan(0).When(x => x.PrimaryGovernorateId.HasValue);
        RuleFor(x => x.PrimaryInstitutionId).GreaterThan(0).When(x => x.PrimaryInstitutionId.HasValue);
    }
}

public class NotifyParticipantRequestValidator : AbstractValidator<NotifyParticipantRequest>
{
    public NotifyParticipantRequestValidator()
    {
        RuleFor(x => x.Title).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Body).NotEmpty().MaximumLength(2000);
        RuleFor(x => x.Type).NotEmpty().MaximumLength(50);
    }
}

public class ReclassifyParticipantRequestValidator : AbstractValidator<ReclassifyParticipantRequest>
{
    public ReclassifyParticipantRequestValidator()
    {
        RuleFor(x => x.CategoryId).GreaterThan(0);
        RuleFor(x => x.SeasonId).GreaterThan(0).When(x => x.SeasonId.HasValue);
        RuleFor(x => x.TierLevel).MaximumLength(40).When(x => x.TierLevel is not null);
    }
}

public class UpdateParticipantStatusRequestValidator : AbstractValidator<UpdateParticipantStatusRequest>
{
    public UpdateParticipantStatusRequestValidator()
    {
        RuleFor(x => x.AccountStatus)
            .Must(s => s is "active" or "suspended")
            .WithMessage("AccountStatus must be 'active' or 'suspended'.");
        RuleFor(x => x.Reason)
            .NotEmpty().WithMessage("Reason is required when suspending an account.")
            .When(x => x.AccountStatus == "suspended");
    }
}

public class UpdateSeasonStageRequestValidator : AbstractValidator<UpdateSeasonStageRequest>
{
    public UpdateSeasonStageRequestValidator()
    {
        RuleFor(x => x.ExtendDays)
            .InclusiveBetween(-365, 365)
            .When(x => x.ExtendDays.HasValue);
    }
}

public class UpdateSeasonDeadlinesRequestValidator : AbstractValidator<UpdateSeasonDeadlinesRequest>
{
    public UpdateSeasonDeadlinesRequestValidator()
    {
        RuleFor(x => x.ExtendLoggingDays)
            .InclusiveBetween(-365, 365)
            .When(x => x.ExtendLoggingDays.HasValue);
    }
}

public class UpdateUserInterestsRequestValidator : AbstractValidator<UpdateUserInterestsRequest>
{
    public UpdateUserInterestsRequestValidator()
    {
        RuleFor(x => x.CategoryIds)
            .NotNull()
            .Must(ids => ids.Distinct().Count() >= 3)
            .WithMessage("Please select at least 3 distinct interest categories.");
        RuleForEach(x => x.CategoryIds).GreaterThan(0);
    }
}

public class ReorderFavoritesRequestValidator : AbstractValidator<ReorderFavoritesRequest>
{
    public ReorderFavoritesRequestValidator()
    {
        RuleFor(x => x.ExpectedVersion)
            .GreaterThanOrEqualTo(1)
            .When(x => x.ExpectedVersion.HasValue);
        RuleFor(x => x.OrderedBookIds)
            .NotNull()
            .Must(ids => ids.Count is >= 1 and <= 200)
            .WithMessage("OrderedBookIds must contain between 1 and 200 book IDs.")
            .Must(ids => ids.Distinct().Count() == ids.Count)
            .WithMessage("OrderedBookIds must not contain duplicate book IDs.");
        RuleForEach(x => x.OrderedBookIds).GreaterThan(0);
    }
}

public class MoveFavoriteRequestValidator : AbstractValidator<MoveFavoriteRequest>
{
    public MoveFavoriteRequestValidator()
    {
        RuleFor(x => x.ExpectedVersion).GreaterThanOrEqualTo(1);
        RuleFor(x => x.BookId).GreaterThan(0);
        RuleFor(x => x.ToRank).GreaterThanOrEqualTo(1);
    }
}

public class EquipBadgeRequestValidator : AbstractValidator<EquipBadgeRequest>
{
    public EquipBadgeRequestValidator()
    {
        RuleFor(x => x.AchievementId).GreaterThan(0).When(x => x.AchievementId.HasValue);
    }
}
