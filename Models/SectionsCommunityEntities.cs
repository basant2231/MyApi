namespace MyApi.Models;

/// <summary>
/// Maps to PostgreSQL `quote_likes` (FORCE RLS; trigger syncs `quotes.like_count`).
/// </summary>
public class QuoteLike
{
    public long QuoteId { get; set; }
    public long UserId { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

/// <summary>
/// Maps to PostgreSQL `community_messages` (rich typed group chat stream).
/// </summary>
public class CommunityMessage
{
    public long Id { get; set; }
    public long CommunityId { get; set; }
    public long SenderUserId { get; set; }
    public string MessageType { get; set; } = "text";
    public string? Content { get; set; }
    public long? BookId { get; set; }
    public long? QuoteId { get; set; }
    public long? PollId { get; set; }
    public long? ChallengeId { get; set; }
    public long? AttachmentAssetId { get; set; }
    public double? ProgressPercent { get; set; }
    public int? PagesRead { get; set; }
    public bool IsDeleted { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

/// <summary>
/// Maps to PostgreSQL `community_message_reactions`.
/// </summary>
public class CommunityMessageReaction
{
    public long MessageId { get; set; }
    public long UserId { get; set; }
    public string ReactionType { get; set; } = "like";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
