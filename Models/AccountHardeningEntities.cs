namespace MyApi.Models;

/// <summary>
/// Maps to PostgreSQL `user_interests` (separate from catalog `user_favorite_categories`).
/// </summary>
public class UserInterest
{
    public long UserId { get; set; }
    public long CategoryId { get; set; }
    public Category Category { get; set; } = null!;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

/// <summary>
/// Maps to PostgreSQL `tier_thresholds` (single source of truth for XP -> Tier mapping).
/// </summary>
public class TierThreshold
{
    public string TierCode { get; set; } = string.Empty;
    public string NameAr { get; set; } = string.Empty;
    public string NameEn { get; set; } = string.Empty;
    public int MinPoints { get; set; }
    public short SortOrder { get; set; }
}
