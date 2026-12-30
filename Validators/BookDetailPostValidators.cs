using FluentValidation;
using MyApi.Models.DTOs;

namespace MyApi.Validators;

public class CreateCommunityPostRequestValidator : AbstractValidator<CreateCommunityPostRequest>
{
    private static readonly string[] AllowedVisibilities = ["public", "community", "followers", "private"];
    private static readonly string[] AllowedMoods = ["inspiring", "thought_provoking", "moving", "academic", "entertaining", "challenging"];

    public CreateCommunityPostRequestValidator()
    {
        RuleFor(x => x.Content)
            .NotEmpty().WithMessage("Content is required.")
            .MaximumLength(5000).WithMessage("Content cannot exceed 5000 characters.");
        RuleFor(x => x.Title).MaximumLength(200).When(x => x.Title is not null);
        RuleFor(x => x.Visibility)
            .Must(v => AllowedVisibilities.Contains(v.Trim().ToLowerInvariant()))
            .WithMessage("Visibility must be 'public', 'community', 'followers', or 'private'.");
        RuleFor(x => x.MoodTag)
            .Must(m => m is null || AllowedMoods.Contains(m.Trim().ToLowerInvariant()))
            .WithMessage("MoodTag must be inspiring, thought_provoking, moving, academic, entertaining, or challenging.");
        RuleFor(x => x.LinkUrl)
            .MaximumLength(500)
            .Must(BeValidHttpUrl).WithMessage("LinkUrl must be a valid http or https URL.")
            .When(x => !string.IsNullOrWhiteSpace(x.LinkUrl));
        RuleFor(x => x.TagNames)
            .Must(tags => tags is null || tags.Count <= 10)
            .WithMessage("A post can have at most 10 tags.");
        RuleForEach(x => x.TagNames!)
            .MaximumLength(40).WithMessage("Each tag cannot exceed 40 characters.")
            .When(x => x.TagNames is not null);
    }

    internal static bool BeValidHttpUrl(string? url)
        => Uri.TryCreate(url, UriKind.Absolute, out var uri)
           && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps);
}

public class UpdateCommunityPostRequestValidator : AbstractValidator<UpdateCommunityPostRequest>
{
    private static readonly string[] AllowedVisibilities = ["public", "community", "followers", "private"];
    private static readonly string[] AllowedMoods = ["inspiring", "thought_provoking", "moving", "academic", "entertaining", "challenging"];

    public UpdateCommunityPostRequestValidator()
    {
        RuleFor(x => x.Content)
            .NotEmpty().MaximumLength(5000)
            .When(x => x.Content is not null);
        RuleFor(x => x.Title).MaximumLength(200).When(x => x.Title is not null);
        RuleFor(x => x.Visibility)
            .Must(v => AllowedVisibilities.Contains(v!.Trim().ToLowerInvariant()))
            .WithMessage("Visibility must be 'public', 'community', 'followers', or 'private'.")
            .When(x => x.Visibility is not null);
        RuleFor(x => x.MoodTag)
            .Must(m => AllowedMoods.Contains(m!.Trim().ToLowerInvariant()))
            .WithMessage("MoodTag must be inspiring, thought_provoking, moving, academic, entertaining, or challenging.")
            .When(x => x.MoodTag is not null);
        RuleFor(x => x.LinkUrl)
            .MaximumLength(500)
            .Must(CreateCommunityPostRequestValidator.BeValidHttpUrl).WithMessage("LinkUrl must be a valid http or https URL.")
            .When(x => !string.IsNullOrWhiteSpace(x.LinkUrl));
        RuleFor(x => x.TagNames)
            .Must(tags => tags is null || tags.Count <= 10)
            .WithMessage("A post can have at most 10 tags.");
    }
}
