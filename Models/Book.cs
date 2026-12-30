namespace MyApi.Models;

/// <summary>
/// Maps to PostgreSQL `books` table (NRP v5.0 catalog with approval workflow &amp; priority).
/// </summary>
public class Book
{
    public long Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public long? AuthorId { get; set; }
    public Author? Author { get; set; }
    public string? Isbn { get; set; }
    public long? CoverAssetId { get; set; }
    public Asset? CoverAsset { get; set; }
    public long? FullPdfAssetId { get; set; }
    public string? Publisher { get; set; }
    public int? PublishedYear { get; set; }
    public string Language { get; set; } = "ar";
    public bool IsRtl { get; set; } = true;
    public double? AverageRating { get; set; }
    public int? PageCount { get; set; }
    public double? EstimatedHours { get; set; }
    public string? DifficultyLevel { get; set; }
    public string? Description { get; set; }
    public string? HistoricalContext { get; set; }
    public int Priority { get; set; }
    public string ApprovalStatus { get; set; } = "pending_review";
    public long? ApprovedByUserId { get; set; }
    public DateTime? ApprovedAt { get; set; }
    public int ReadCount { get; set; }
    public bool IsTrending { get; set; }
    public bool IsRising { get; set; }
    public long? AddedByUserId { get; set; }
    public User? AddedByUser { get; set; }
    public long? UpdatedByUserId { get; set; }
    public bool IsDeleted { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    public List<BookCategory> BookCategories { get; set; } = [];
    public List<UserFavorite> FavoritedBy { get; set; } = [];
    public List<UserBook> UserBooks { get; set; } = [];
    public List<BookReview> Reviews { get; set; } = [];
}
