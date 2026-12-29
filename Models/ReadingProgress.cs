namespace MyApi.Models;

/// <summary>
/// Maps to PostgreSQL `user_books`, `reading_sessions`, `reviews`, and `book_annotations`.
/// </summary>
public class UserBook
{
    public long UserId { get; set; }
    public User User { get; set; } = null!;
    public long BookId { get; set; }
    public Book Book { get; set; } = null!;
    public long? ShelfId { get; set; }
    public bool OwnsCopy { get; set; }
    public string ReadStatus { get; set; } = "to_read";
    public DateTime? StartDate { get; set; }
    public DateTime? EndDate { get; set; }
    public int DisplayOrder { get; set; }
    public string SyncStatus { get; set; } = "synced";
    public DateTime? LastSyncAttempt { get; set; }
    public int Version { get; set; } = 1;
    public int ConflictVersion { get; set; }
    public bool IsDeleted { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    public List<ReadingSession> ReadingSessions { get; set; } = [];
}

public class ReadingSession
{
    public long Id { get; set; }
    public long UserId { get; set; }
    public long BookId { get; set; }
    public UserBook UserBook { get; set; } = null!;
    public string SessionStatus { get; set; } = "active";
    public DateTime StartTime { get; set; } = DateTime.UtcNow;
    public DateTime? EndTime { get; set; }
    public int LastPage { get; set; } = 1;
    public int PagesReadInSession { get; set; }
    public string SyncStatus { get; set; } = "synced";
    public DateTime? LastSyncedAt { get; set; }
    public DateTime? LastSyncAttempt { get; set; }
    public int Version { get; set; } = 1;
    public int ConflictVersion { get; set; }
    public bool IsDeleted { get; set; }
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}

public class BookReview
{
    public long Id { get; set; }
    public long UserId { get; set; }
    public User User { get; set; } = null!;
    public long BookId { get; set; }
    public Book Book { get; set; } = null!;
    public short Rating { get; set; }
    public string Content { get; set; } = string.Empty;
    public bool WouldRecommend { get; set; } = true;
    public string? MoodTag { get; set; }
    public string? DifficultyLevel { get; set; }
    public bool IsSpoiler { get; set; }
    public bool IsDeleted { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}

public class BookAnnotation
{
    public long Id { get; set; }
    public long UserId { get; set; }
    public long BookId { get; set; }
    public int PageNumber { get; set; } = 1;
    public string AnnotationType { get; set; } = "note";
    public string? Text { get; set; }
    public string? Color { get; set; }
    public string SyncStatus { get; set; } = "synced";
    public DateTime? LastSyncAttempt { get; set; }
    public int Version { get; set; } = 1;
    public int ConflictVersion { get; set; }
    public bool IsDeleted { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}

public enum ReadingStatus
{
    WantToRead = 0,
    Reading = 1,
    Finished = 2,
    Dropped = 3
}
