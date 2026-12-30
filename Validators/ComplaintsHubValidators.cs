using FluentValidation;
using MyApi.Models.DTOs;

namespace MyApi.Validators;

public class ReplyComplaintRequestValidator : AbstractValidator<ReplyComplaintRequest>
{
    public ReplyComplaintRequestValidator()
    {
        RuleFor(x => x.Message).NotEmpty().MaximumLength(2000);
        RuleFor(x => x.AttachmentAssetId).GreaterThan(0).When(x => x.AttachmentAssetId.HasValue);
        RuleFor(x => x.Status)
            .Must(s => s is "open" or "under_review" or "in_progress" or "resolved" or "closed")
            .WithMessage("Status must be 'open', 'under_review', 'in_progress', 'resolved', or 'closed'.")
            .When(x => !string.IsNullOrWhiteSpace(x.Status));
    }
}

public class EscalateComplaintRequestValidator : AbstractValidator<EscalateComplaintRequest>
{
    public EscalateComplaintRequestValidator()
    {
        RuleFor(x => x.Message).MaximumLength(2000).When(x => x.Message is not null);
        RuleFor(x => x.AssignedCoordinatorId).GreaterThan(0).When(x => x.AssignedCoordinatorId.HasValue);
    }
}

public class CloseComplaintRequestValidator : AbstractValidator<CloseComplaintRequest>
{
    public CloseComplaintRequestValidator()
    {
        RuleFor(x => x.Message).NotEmpty().MaximumLength(2000);
        RuleFor(x => x.Status)
            .Must(s => s is "resolved" or "closed")
            .WithMessage("Status must be 'resolved' or 'closed'.");
        RuleFor(x => x.OfficialResolutionDecision).MaximumLength(2000).When(x => x.OfficialResolutionDecision is not null);
        RuleFor(x => x.ResolutionAttachmentAssetId).GreaterThan(0).When(x => x.ResolutionAttachmentAssetId.HasValue);
    }
}
