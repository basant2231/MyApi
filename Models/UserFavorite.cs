namespace MyApi.Models;

/// <summary>
/// Maps to PostgreSQL `user_favorite_books` table.
/// </summary>
public class UserFavorite
{
    public long Id { get; set; }
    public long UserId { get; set; }
    public User User { get; set; } = null!;
    public long BookId { get; set; }
    public Book Book { get; set; } = null!;
    public int DisplayOrder { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
