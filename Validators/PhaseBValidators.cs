using FluentValidation;
using MyApi.Models.DTOs;

namespace MyApi.Validators;

public class CreateCategoryRequestValidator : AbstractValidator<CreateCategoryRequest>
{
    public CreateCategoryRequestValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(100);
        RuleFor(x => x.Priority).GreaterThanOrEqualTo(0);
        RuleFor(x => x.SortOrder).GreaterThanOrEqualTo(0);
    }
}

public class UpdateCategoryRequestValidator : AbstractValidator<UpdateCategoryRequest>
{
    public UpdateCategoryRequestValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(100).When(x => x.Name is not null);
        RuleFor(x => x.Priority).GreaterThanOrEqualTo(0).When(x => x.Priority.HasValue);
        RuleFor(x => x.SortOrder).GreaterThanOrEqualTo(0).When(x => x.SortOrder.HasValue);
    }
}

public class UpdateUserSettingsRequestValidator : AbstractValidator<UpdateUserSettingsRequest>
{
    public UpdateUserSettingsRequestValidator()
    {
        RuleFor(x => x.Language)
            .Must(l => l is "ar" or "en").WithMessage("Language must be 'ar' or 'en'.")
            .When(x => x.Language is not null);

        RuleFor(x => x.ProfileVisibility)
            .Must(v => v is "public" or "participants" or "private")
            .WithMessage("ProfileVisibility must be 'public', 'participants', or 'private'.")
            .When(x => x.ProfileVisibility is not null);

        RuleFor(x => x.FontScale)
            .InclusiveBetween(0.80m, 1.50m)
            .When(x => x.FontScale.HasValue);
    }
}

public class CreateBookCommentRequestValidator : AbstractValidator<CreateBookCommentRequest>
{
    public CreateBookCommentRequestValidator()
    {
        RuleFor(x => x.Content).NotEmpty().MaximumLength(2000);
    }
}

public class CreateBookSubmissionRequestValidator : AbstractValidator<CreateBookSubmissionRequest>
{
    public CreateBookSubmissionRequestValidator()
    {
        RuleFor(x => x.Title).NotEmpty().MaximumLength(200);
        RuleFor(x => x.AuthorName).NotEmpty().MaximumLength(150);
        RuleFor(x => x.Publisher).MaximumLength(150).When(x => x.Publisher is not null);
        RuleFor(x => x.PublishedYear).InclusiveBetween(1000, 2200).When(x => x.PublishedYear.HasValue);
        RuleFor(x => x.PageCount).InclusiveBetween(1, 50000);
        RuleFor(x => x.CategoryId).GreaterThan(0).When(x => x.CategoryId.HasValue);
        RuleFor(x => x.SeasonId).GreaterThan(0).When(x => x.SeasonId.HasValue);
        RuleFor(x => x.Summary).NotEmpty().When(x => !x.IsDraft);
        RuleFor(x => x.Summary).MaximumLength(10000);
        RuleFor(x => x.KeyInsights).NotEmpty().When(x => !x.IsDraft);
        RuleFor(x => x.KeyInsights).MaximumLength(5000);
        RuleFor(x => x.FrontCoverUrl).Must(u => Uri.TryCreate(u, UriKind.Absolute, out _))
            .WithMessage("FrontCoverUrl must be a valid URL.").When(x => !string.IsNullOrEmpty(x.FrontCoverUrl));
        RuleFor(x => x.CopyrightPageUrl).Must(u => Uri.TryCreate(u, UriKind.Absolute, out _))
            .WithMessage("CopyrightPageUrl must be a valid URL.").When(x => !string.IsNullOrEmpty(x.CopyrightPageUrl));
        RuleFor(x => x.FrontCoverAssetId).GreaterThan(0).When(x => x.FrontCoverAssetId.HasValue);
        RuleFor(x => x.CopyrightPageAssetId).GreaterThan(0).When(x => x.CopyrightPageAssetId.HasValue);
    }
}

public class UpdateBookSubmissionRequestValidator : AbstractValidator<UpdateBookSubmissionRequest>
{
    public UpdateBookSubmissionRequestValidator()
    {
        RuleFor(x => x.Title).NotEmpty().MaximumLength(200).When(x => x.Title is not null);
        RuleFor(x => x.AuthorName).NotEmpty().MaximumLength(150).When(x => x.AuthorName is not null);
        RuleFor(x => x.Publisher).MaximumLength(150).When(x => x.Publisher is not null);
        RuleFor(x => x.PublishedYear).InclusiveBetween(1000, 2200).When(x => x.PublishedYear.HasValue);
        RuleFor(x => x.PageCount).InclusiveBetween(1, 50000).When(x => x.PageCount.HasValue);
        RuleFor(x => x.CategoryId).GreaterThan(0).When(x => x.CategoryId.HasValue);
        RuleFor(x => x.Summary).MaximumLength(10000).When(x => x.Summary is not null);
        RuleFor(x => x.KeyInsights).MaximumLength(5000).When(x => x.KeyInsights is not null);
        RuleFor(x => x.FrontCoverUrl).Must(u => Uri.TryCreate(u, UriKind.Absolute, out _))
            .WithMessage("FrontCoverUrl must be a valid URL.").When(x => !string.IsNullOrEmpty(x.FrontCoverUrl));
        RuleFor(x => x.CopyrightPageUrl).Must(u => Uri.TryCreate(u, UriKind.Absolute, out _))
            .WithMessage("CopyrightPageUrl must be a valid URL.").When(x => !string.IsNullOrEmpty(x.CopyrightPageUrl));
        RuleFor(x => x.FrontCoverAssetId).GreaterThan(0).When(x => x.FrontCoverAssetId.HasValue);
        RuleFor(x => x.CopyrightPageAssetId).GreaterThan(0).When(x => x.CopyrightPageAssetId.HasValue);
    }
}

public class BulkCreateBookSubmissionsRequestValidator : AbstractValidator<BulkCreateBookSubmissionsRequest>
{
    public BulkCreateBookSubmissionsRequestValidator()
    {
        RuleFor(x => x.Items)
            .NotNull()
            .Must(items => items.Count is >= 1 and <= 100)
            .WithMessage("Bulk submission accepts between 1 and 100 books per request.");
        RuleForEach(x => x.Items).SetValidator(new CreateBookSubmissionRequestValidator());
    }
}

public class ReviewBookSubmissionRequestValidator : AbstractValidator<ReviewBookSubmissionRequest>
{
    public ReviewBookSubmissionRequestValidator()
    {
        RuleFor(x => x.Decision)
            .Must(d => d is "approved" or "rejected")
            .WithMessage("Decision must be 'approved' or 'rejected'.");

        RuleFor(x => x.RejectionReason)
            .NotEmpty().WithMessage("RejectionReason is required when rejecting a submission.")
            .When(x => x.Decision == "rejected");
    }
}

public class CreateComplaintRequestValidator : AbstractValidator<CreateComplaintRequest>
{
    public CreateComplaintRequestValidator()
    {
        RuleFor(x => x.ComplaintType).NotEmpty().MaximumLength(80);
        RuleFor(x => x.Priority)
            .Must(p => p is "normal" or "important" or "urgent")
            .WithMessage("Priority must be 'normal', 'important', or 'urgent'.");
        RuleFor(x => x.Subject).NotEmpty().MaximumLength(250);
        RuleFor(x => x.Description).NotEmpty().MaximumLength(500)
            .WithMessage("Description must not exceed 500 characters per NRP specification.");
        RuleFor(x => x.AttachmentAssetId).GreaterThan(0).When(x => x.AttachmentAssetId.HasValue);
        RuleFor(x => x.AttachmentUrl).Must(u => Uri.TryCreate(u, UriKind.Absolute, out _))
            .WithMessage("AttachmentUrl must be a valid URL.").When(x => !string.IsNullOrEmpty(x.AttachmentUrl));
    }
}

public class UpdateComplaintStatusRequestValidator : AbstractValidator<UpdateComplaintStatusRequest>
{
    public UpdateComplaintStatusRequestValidator()
    {
        RuleFor(x => x.Status)
            .Must(s => s is "open" or "under_review" or "in_progress" or "resolved" or "closed")
            .WithMessage("Invalid complaint status.");
        RuleFor(x => x.Message).NotEmpty().MaximumLength(2000);
    }
}
