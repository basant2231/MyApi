using FluentValidation;
using MyApi.Models.DTOs;

namespace MyApi.Validators;

public class CreateCommunityMessageRequestValidator : AbstractValidator<CreateCommunityMessageRequest>
{
    private static readonly string[] AllowedTypes =
        ["text", "book_share", "quote", "poll", "progress_share", "milestone", "challenge"];

    public CreateCommunityMessageRequestValidator()
    {
        RuleFor(x => x.MessageType)
            .Must(t => AllowedTypes.Contains(t.Trim().ToLowerInvariant()))
            .WithMessage("MessageType must be text, book_share, quote, poll, progress_share, milestone, or challenge.");
        RuleFor(x => x.Content).MaximumLength(3000).When(x => x.Content is not null);
        RuleFor(x => x.ProgressPercent)
            .InclusiveBetween(0, 100)
            .When(x => x.ProgressPercent.HasValue);
        RuleFor(x => x.PagesRead)
            .GreaterThanOrEqualTo(0)
            .When(x => x.PagesRead.HasValue);
        RuleFor(x => x)
            .Must(x => !string.IsNullOrWhiteSpace(x.Content) || x.BookId.HasValue || x.QuoteId.HasValue || x.PollId.HasValue || x.ChallengeId.HasValue || x.AttachmentAssetId.HasValue)
            .WithMessage("Message must include content or an attached book, quote, poll, challenge, or file.");
    }
}

public class ReactCommunityMessageRequestValidator : AbstractValidator<ReactCommunityMessageRequest>
{
    private static readonly string[] AllowedReactions = ["fire", "love", "sparkle", "like"];

    public ReactCommunityMessageRequestValidator()
    {
        RuleFor(x => x.ReactionType)
            .Must(r => AllowedReactions.Contains(r.Trim().ToLowerInvariant()))
            .WithMessage("ReactionType must be 'fire', 'love', 'sparkle', or 'like'.");
    }
}
