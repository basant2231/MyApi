namespace MyApi.Models;

/// <summary>
/// Maps to PostgreSQL `user_settings` table (1:1 with `users`, no theme fields).
/// </summary>
public class UserSettings
{
    public long UserId { get; set; }
    public User User { get; set; } = null!;
    public string Language { get; set; } = "ar";
    public bool PushNotificationsEnabled { get; set; } = true;
    public string ProfileVisibility { get; set; } = "public";
    public bool ShowReadingActivity { get; set; } = true;
    public bool ShowInLeaderboards { get; set; } = true;
    public decimal FontScale { get; set; } = 1.00m;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}
