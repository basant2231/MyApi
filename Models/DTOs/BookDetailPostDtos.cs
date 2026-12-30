namespace MyApi.Models.DTOs;

public class PublicAuthorCardDto
{
    public long UserId { get; set; }
    public string Username { get; set; } = string.Empty;
    public string? FullName { get; set; }
    public string DisplayName { get; set; } = string.Empty;
    public string? AvatarUrl { get; set; }
    public string? GovernorateName { get; set; }
    public string? EducationalStage { get; set; }
    public string? CategoryNameAr { get; set; }
}

public class PostAttachedBookDto
{
    public long Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Author { get; set; } = string.Empty;
    public string? CoverImageUrl { get; set; }
    public bool HasCover { get; set; }
    public string CoverFallbackColorKey { get; set; } = "teal";
}

public class PostTagDto
{
    public long Id { get; set; }
    public string Name { get; set; } = string.Empty;
}

public class UpdateCommunityPostRequest
{
    public string? Title { get; set; }
    public string? Content { get; set; }
    public string? Visibility { get; set; }
    public string? MoodTag { get; set; }
    public bool ClearMoodTag { get; set; }
    public long? BookId { get; set; }
    public bool ClearBook { get; set; }
    public long? AttachmentAssetId { get; set; }
    public bool ClearAttachment { get; set; }
    public string? LinkUrl { get; set; }
    public List<string>? TagNames { get; set; }
}

public class CommunityPostDetailDto
{
    public long Id { get; set; }
    public long CommunityId { get; set; }
    public long UserId { get; set; }
    public PublicAuthorCardDto Author { get; set; } = new();
    public long? BookId { get; set; }
    public PostAttachedBookDto? Book { get; set; }
    public string? Title { get; set; }
    public string Content { get; set; } = string.Empty;
    public string Visibility { get; set; } = "public";
    public string? MoodTag { get; set; }
    public string? MoodLabelAr { get; set; }
    public long? AttachmentAssetId { get; set; }
    public string? AttachmentUrl { get; set; }
    public string? LinkUrl { get; set; }
    public List<PostTagDto> Tags { get; set; } = [];
    public int LikeCount { get; set; }
    public int CommentCount { get; set; }
    public long ShareCount { get; set; }
    public bool IsLikedByMe { get; set; }
    public List<string> MyReactionTypes { get; set; } = [];
    public bool IsTrending { get; set; }
    public long? ParentPostId { get; set; }
    public string ModerationStatus { get; set; } = "approved";
    public bool IsApproved { get; set; }
    public bool CanEdit { get; set; }
    public bool CanDelete { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public DateTime ServerTimeUtc { get; set; }
}

public class DiscussionThreadDto
{
    public long Id { get; set; }
    public long PostId { get; set; }
    public long UserId { get; set; }
    public PublicAuthorCardDto Author { get; set; } = new();
    public long? ParentThreadId { get; set; }
    public string Content { get; set; } = string.Empty;
    public int LikeCount { get; set; }
    public bool IsLikedByMe { get; set; }
    public short MyVoteValue { get; set; }
    public bool CanDelete { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public List<DiscussionThreadDto> Replies { get; set; } = [];
}
