namespace MyApi.Models;

/// <summary>
/// Maps to PostgreSQL `assets`, `authors`, `categories`, and `book_categories` tables.
/// </summary>
public class Asset
{
    public long Id { get; set; }
    public string Url { get; set; } = string.Empty;
    public string Type { get; set; } = "cover";
    public string? AltText { get; set; }
    public string? MimeType { get; set; }
    public long? FileSizeBytes { get; set; }
    public double? Width { get; set; }
    public double? Height { get; set; }
    public long? OwnerUserId { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public class Author
{
    public long Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Bio { get; set; }
    public DateOnly? BirthDate { get; set; }
    public string? Nationality { get; set; }
    public long? ProfilePictureId { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    public List<Book> Books { get; set; } = [];
}

public class Category
{
    public long Id { get; set; }
    public long? ParentCategoryId { get; set; }
    public Category? ParentCategory { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Slug { get; set; } = string.Empty;
    public string? NameAr { get; set; }
    public string? NameEn { get; set; }
    public string? Description { get; set; }
    public long? IconAssetId { get; set; }
    public Asset? IconAsset { get; set; }
    public string? RouteTarget { get; set; }
    public string? HeroSubtitleAr { get; set; }
    public long? HeroImageAssetId { get; set; }
    public Asset? HeroImageAsset { get; set; }
    public string AccentColor { get; set; } = "teal";
    public bool IsVisible { get; set; } = true;
    public bool IsOnboardingInterest { get; set; }
    public short? OnboardingOrder { get; set; }
    public int Priority { get; set; }
    public int SortOrder { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    public List<BookCategory> BookCategories { get; set; } = [];
}

public class BookCategory
{
    public long BookId { get; set; }
    public Book Book { get; set; } = null!;
    public long CategoryId { get; set; }
    public Category Category { get; set; } = null!;
    public int SortOrder { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
