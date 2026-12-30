namespace MyApi.Models.DTOs;

/// <summary>
/// Book data returned to the client.
/// </summary>
public class BookResponse
{
    public long Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Author { get; set; } = string.Empty;
    public string? Publisher { get; set; }
    public string? Description { get; set; }
    public string? Isbn { get; set; }
    public string? CoverImageUrl { get; set; }
    public long? FullPdfAssetId { get; set; }
    public int? PageCount { get; set; }
    public double? EstimatedHours { get; set; }
    public string? DifficultyLevel { get; set; }
    public string? Genre { get; set; }
    public string? Language { get; set; }
    public DateTime? PublishedDate { get; set; }
    public double? Rating { get; set; }
    public int Priority { get; set; }
    public string ApprovalStatus { get; set; } = "approved";
    public DateTime CreatedAt { get; set; }
    public string AddedByUsername { get; set; } = string.Empty;
    public bool IsFavorited { get; set; }
    public int FavoriteCount { get; set; }
    public int? FavoriteRank { get; set; }
    public int ReadCount { get; set; }
    public string ReadCountLabel { get; set; } = "0";
    public bool IsTrending { get; set; }
    public bool IsRising { get; set; }
    public bool HasCover { get; set; }
    public string CoverFallbackColorKey { get; set; } = "teal";
    public ReadingProgressResponse? MyReadingProgress { get; set; }
}

