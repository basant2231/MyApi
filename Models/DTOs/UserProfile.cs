namespace MyApi.Models.DTOs;

/// <summary>
/// Safe user data to return (never expose password hash).
/// </summary>
public class UserProfile
{
    public long Id { get; set; }
    public string Username { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string UserType { get; set; } = "participant";
    public string? FullName { get; set; }
    public string? Bio { get; set; }
    public long? ProfilePictureId { get; set; }
    public string? AvatarUrl { get; set; }
    public long? ActiveBadgeId { get; set; }
    public int FavoritesVersion { get; set; } = 1;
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
    public long? SelectedCategoryId { get; set; }
    public int InterestsCount { get; set; }
    public bool InterestsSkipped { get; set; }
    public bool OnboardingCompleted { get; set; }
    public DateTime? OnboardingCompletedAt { get; set; }
    public string NextStep { get; set; } = "choose_category";
    public DateTime CreatedAt { get; set; }
}

