using System.Net;

namespace MyApi.Models;

/// <summary>
/// Maps to PostgreSQL `refresh_tokens` table. Only SHA-256 `token_hash` is persisted.
/// </summary>
public class RefreshToken
{
    public long Id { get; set; }
    public long UserId { get; set; }
    public User User { get; set; } = null!;
    public string TokenHash { get; set; } = string.Empty;
    public DateTime ExpiresAt { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public IPAddress? CreatedByIp { get; set; }
    public string? UserAgent { get; set; }
    public DateTime? RevokedAt { get; set; }
    public IPAddress? RevokedByIp { get; set; }
    public string? ReplacedByTokenHash { get; set; }

    /// <summary>Raw token returned to the client once on issuance; never mapped to DB.</summary>
    public string PlainTextToken { get; set; } = string.Empty;

    public bool IsExpired => DateTime.UtcNow >= ExpiresAt;
    public bool IsRevoked => RevokedAt is not null;
    public bool IsActive => !IsRevoked && !IsExpired;
}
