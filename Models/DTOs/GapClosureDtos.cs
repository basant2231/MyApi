namespace MyApi.Models.DTOs;

// ── Dashboard Overview & Bulk Governorate Stats ──
public class CoordinatorOverviewResponse
{
    public long TotalParticipants { get; set; }
    public long ActiveParticipants { get; set; }
    public long TotalBooksApproved { get; set; }
    public long TotalBooksSubmitted { get; set; }
    public long PendingBookSubmissions { get; set; }
    public int TotalGovernorates { get; set; }
    public int CoveredGovernorates { get; set; }
    public long OpenComplaints { get; set; }
    public long UrgentComplaints { get; set; }
    public double CompletionDialPercent { get; set; }
    public long? ActiveSeasonId { get; set; }
    public string? ActiveSeasonCode { get; set; }
    public DateTime? LoggingDeadlineAt { get; set; }
    public List<CategoryParticipationBreakdownDto> CategoryBreakdown { get; set; } = [];
}

public class CategoryParticipationBreakdownDto
{
    public long CategoryId { get; set; }
    public string Code { get; set; } = string.Empty;
    public string NameEn { get; set; } = string.Empty;
    public string NameAr { get; set; } = string.Empty;
    public long RegisteredCount { get; set; }
}

public class GovernorateStatsSummaryDto
{
    public long GovernorateId { get; set; }
    public string Code { get; set; } = string.Empty;
    public string SvgRegionId { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string? NameAr { get; set; }
    public string? EconomicZone { get; set; }
    public long RegisteredParticipants { get; set; }
    public long ActiveParticipants { get; set; }
    public long BooksSubmittedTotal { get; set; }
    public long WinnersCount { get; set; }
    public long TotalPrizesEgp { get; set; }
    public int Tier { get; set; } // 1 (Very High) .. 6 (Very Low)
    public int RankPosition { get; set; }
    public string TrendDirection { get; set; } = "flat"; // up | down | flat
    public int TrendDelta { get; set; }
    public long PointsToNextRank { get; set; }
    public double NextRankProgressPercent { get; set; }
}

// ── Participants Directory & 360° Dossier + 5 Action Levers ──
public class ParticipantDirectoryItemDto
{
    public long UserId { get; set; }
    public string Username { get; set; } = string.Empty;
    public string? FullName { get; set; }
    public string Email { get; set; } = string.Empty;
    public string AccountStatus { get; set; } = "active";
    public bool IsActive { get; set; }
    public long? GovernorateId { get; set; }
    public string? GovernorateName { get; set; }
    public long? InstitutionId { get; set; }
    public string? InstitutionName { get; set; }
    public string? CategoryCode { get; set; }
    public string? CategoryNameAr { get; set; }
    public string TierLevel { get; set; } = "beginner";
    public int Points { get; set; }
    public int LevelNumber { get; set; }
    public int BooksSubmittedCount { get; set; }
    public int PagesSubmittedCount { get; set; }
    public DateTime? LastActive { get; set; }
}

public class WeeklyActivityPointDto
{
    public DateOnly ActivityDate { get; set; }
    public int MinutesRead { get; set; }
    public int PagesRead { get; set; }
    public int SessionsCount { get; set; }
}

public class CategoryShareDto
{
    public long CategoryId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? NameAr { get; set; }
    public int BookCount { get; set; }
    public double Percentage { get; set; }
}

public class ParticipantDossierResponse
{
    public long UserId { get; set; }
    public string Username { get; set; } = string.Empty;
    public string? FullName { get; set; }
    public string Email { get; set; } = string.Empty;
    public string? Phone { get; set; }
    public string AccountStatus { get; set; } = "active";
    public bool IsActive { get; set; }
    public string? MaskedNrpCode { get; set; }
    public long? GovernorateId { get; set; }
    public string? GovernorateName { get; set; }
    public long? InstitutionId { get; set; }
    public string? InstitutionName { get; set; }
    public string? EducationalStage { get; set; }
    public string? AcademicGrade { get; set; }
    public string TierLevel { get; set; } = "beginner";
    public int Points { get; set; }
    public int LevelNumber { get; set; }
    public long? RegistrationId { get; set; }
    public long? SeasonId { get; set; }
    public long? CategoryId { get; set; }
    public string? CategoryCode { get; set; }
    public string? CategoryNameAr { get; set; }
    public string? DossierStatus { get; set; }
    public int TotalBooksLogged { get; set; }
    public int TotalPagesLogged { get; set; }
    public double TotalReadingHours { get; set; }
    public int? NationalRank { get; set; }
    public List<WeeklyActivityPointDto> Last7DaysActivity { get; set; } = [];
    public List<CategoryShareDto> CategoryDistribution { get; set; } = [];
}

public class UpdateParticipantCredentialsRequest
{
    public string? FullName { get; set; }
    public string? Email { get; set; }
    public string? Phone { get; set; }
    public long? PrimaryGovernorateId { get; set; }
    public long? PrimaryInstitutionId { get; set; }
    public string? EducationalStage { get; set; }
    public string? AcademicGrade { get; set; }
}

public class NotifyParticipantRequest
{
    public string Title { get; set; } = string.Empty;
    public string Body { get; set; } = string.Empty;
    public string Type { get; set; } = "coordinator_message";
}

public class ReclassifyParticipantRequest
{
    public long? SeasonId { get; set; }
    public long CategoryId { get; set; }
    public string? TierLevel { get; set; }
    public string? Reason { get; set; }
}

public class UpdateParticipantStatusRequest
{
    public string AccountStatus { get; set; } = "active"; // active | suspended
    public string? Reason { get; set; }
}

// ── Stage Lock & Deadlines (System Controls Slider) ──
public class UpdateSeasonStageRequest
{
    public bool? IsLocked { get; set; }
    public DateTime? StartsAt { get; set; }
    public DateTime? EndsAt { get; set; }
    public int? ExtendDays { get; set; }
}

public class UpdateSeasonDeadlinesRequest
{
    public DateTime? RegistrationClosesAt { get; set; }
    public DateTime? LoggingDeadlineAt { get; set; }
    public DateTime? SemiFinalsDeadlineAt { get; set; }
    public DateTime? FinalsDeadlineAt { get; set; }
    public int? ExtendLoggingDays { get; set; }
}

// ── Mobile Profile / Favorites / Reader DNA ──
public class UpdateUserInterestsRequest
{
    public List<long> CategoryIds { get; set; } = [];
}

public class ReorderFavoritesRequest
{
    public int? ExpectedVersion { get; set; }
    public List<long> OrderedBookIds { get; set; } = [];
}

public class AdventureMilestoneDto
{
    public int TargetBooks { get; set; }
    public string Label { get; set; } = string.Empty;
    public string LabelAr { get; set; } = string.Empty;
    public bool IsReached { get; set; }
    public bool IsLocked { get; set; }
    public string State { get; set; } = "locked"; // completed | current | locked
}

public class TierProgressDto
{
    public string CurrentTier { get; set; } = "beginner";
    public string NameAr { get; set; } = string.Empty;
    public string NameEn { get; set; } = string.Empty;
    public int Points { get; set; }
    public string? NextTier { get; set; }
    public int? NextTierThreshold { get; set; }
    public int PointsRemainingToNextTier { get; set; }
    public int PointsRemainingToLegendary { get; set; }
    public double ProgressPercent { get; set; }
}

public class AdventureMapDto
{
    public int StreakDays { get; set; }
    public int BooksFinished { get; set; }
    public int CurrentTargetBooks { get; set; }
    public int BooksRemainingToNextTarget { get; set; }
    public List<AdventureMilestoneDto> Milestones { get; set; } = [];
}

public class HeatmapDayDto
{
    public DateOnly Date { get; set; }
    public int MinutesRead { get; set; }
    public int PagesRead { get; set; }
    public int IntensityLevel { get; set; } // 0..4
}

public class Heatmap16WeeksDto
{
    public string Timezone { get; set; } = "Africa/Cairo";
    public int TotalActiveDays { get; set; }
    public double HoursThisYear { get; set; }
    public List<HeatmapDayDto> Days { get; set; } = [];
}

public class ReaderDnaBreakdownDto
{
    public int SumPercent { get; set; }
    public bool IsEmpty { get; set; }
    public List<CategoryShareDto> Categories { get; set; } = [];
}

public class ReaderDnaResponse
{
    public long UserId { get; set; }
    public string? FullName { get; set; }
    public string Username { get; set; } = string.Empty;
    public int Points { get; set; }
    public int LevelNumber { get; set; }
    public string TierLevel { get; set; } = "beginner";
    public int BooksCount { get; set; }
    public double TotalReadingHours { get; set; }
    public int NextTierPointsTarget { get; set; }
    public List<CategoryShareDto> CategoryDistribution { get; set; } = [];
    public List<AdventureMilestoneDto> JourneyMilestones { get; set; } = [];
    public List<WeeklyActivityPointDto> Last16WeeksActivity { get; set; } = [];

    // Authoritative nested structures (Screen 1 — Account / Reader Identity Hub)
    public TierProgressDto Tier { get; set; } = new();
    public AdventureMapDto AdventureMap { get; set; } = new();
    public Heatmap16WeeksDto Heatmap16Weeks { get; set; } = new();
    public ReaderDnaBreakdownDto ReaderDna { get; set; } = new();
}
