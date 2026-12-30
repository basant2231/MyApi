using System.Net;

namespace MyApi.Models;

/// <summary>
/// Maps to PostgreSQL `users` table (NRP v5.0 single-tenant identity).
/// </summary>
public class User
{
    public long Id { get; set; }
    public string Username { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public string? FullName { get; set; }
    public string? Phone { get; set; }
    public string? Bio { get; set; }
    public long? ProfilePictureId { get; set; }
    public string UserType { get; set; } = "participant";
    public long? PrimaryGovernorateId { get; set; }
    public long? PrimaryInstitutionId { get; set; }
    public string? EducationalStage { get; set; }
    public string? AcademicGrade { get; set; }
    public DateOnly? DateOfBirth { get; set; }
    public DateTime? TermsAcceptedAt { get; set; }
    public string? TermsVersion { get; set; }
    public int Points { get; set; }
    public string TierLevel { get; set; } = "beginner";
    public int LevelNumber { get; set; } = 1;
    public long? ActiveBadgeId { get; set; }
    public int FavoritesVersion { get; set; } = 1;
    public long? SelectedCategoryId { get; set; }
    public bool InterestsSkipped { get; set; }
    public DateTime? OnboardingCompletedAt { get; set; }
    public string? NationalNrpCodeHash { get; set; }
    public byte[]? NationalNrpCodeEncrypted { get; set; }
    public string AccountStatus { get; set; } = "active";
    public bool IsActive { get; set; } = true;
    public int FailedLoginAttempts { get; set; }
    public DateTime? LockoutEnd { get; set; }
    public IPAddress? LastLoginIp { get; set; }
    public DateTime? LastActive { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    public UserSettings? Settings { get; set; }
    public List<RefreshToken> RefreshTokens { get; set; } = [];

    public bool IsLockedOut => LockoutEnd.HasValue && LockoutEnd.Value > DateTime.UtcNow;
}
