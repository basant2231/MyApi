namespace MyApi.Models.DTOs;

public class ScholarBadgeDto
{
    public long Id { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
}

public class FollowStateDto
{
    public bool IsFollowing { get; set; }
    public long FollowerCount { get; set; }
    public long FollowingCount { get; set; }
    public bool CanFollow { get; set; }
}

public class FollowActionResponse
{
    public long TargetUserId { get; set; }
    public bool IsFollowing { get; set; }
    public long FollowerCount { get; set; }
}

public class FavoritesAndOpinionsCountDto
{
    public long FavoritesCount { get; set; }
    public long ReviewsCount { get; set; }
    public long CommentsCount { get; set; }
    public long QuotesCount { get; set; }
}

public class PublicProfileInterestDto
{
    public long CategoryId { get; set; }
    public string NameEn { get; set; } = string.Empty;
    public string? NameAr { get; set; }
}

public class PublicProfileResponse
{
    public long UserId { get; set; }
    public string Username { get; set; } = string.Empty;
    public string? FullName { get; set; }
    public string? Bio { get; set; }
    public string? AvatarUrl { get; set; }
    public int LevelNumber { get; set; }
    public string TierLevel { get; set; } = "beginner";
    public int Points { get; set; }
    public ScholarBadgeDto? ScholarBadge { get; set; }
    public FollowStateDto FollowState { get; set; } = new();
    public FavoritesAndOpinionsCountDto FavoritesAndOpinions { get; set; } = new();
    public List<PublicProfileInterestDto> Interests { get; set; } = [];
}

public class EquipBadgeRequest
{
    public long? AchievementId { get; set; }
}

public class OpinionItemDto
{
    public string Type { get; set; } = string.Empty; // review | comment | quote
    public long Id { get; set; }
    public long? BookId { get; set; }
    public string? BookTitle { get; set; }
    public short? Rating { get; set; }
    public string Content { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
}

public class OrderedFavoriteItemDto
{
    public long BookId { get; set; }
    public int Rank { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Author { get; set; } = string.Empty;
    public string? CoverUrl { get; set; }
    public bool HasCover { get; set; }
    public string CoverFallbackColorKey { get; set; } = "teal";
}

public class OrderedFavoritesResponse
{
    public int Version { get; set; }
    public List<OrderedFavoriteItemDto> Items { get; set; } = [];
}

public class MoveFavoriteRequest
{
    public int ExpectedVersion { get; set; }
    public long BookId { get; set; }
    public int ToRank { get; set; }
}
