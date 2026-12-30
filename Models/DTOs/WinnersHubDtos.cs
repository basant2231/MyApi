namespace MyApi.Models.DTOs;

public class WinnersSeasonOptionDto
{
    public long Id { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string NameAr { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
}

public class WinnersCategoryOptionDto
{
    public long Id { get; set; }
    public string Code { get; set; } = string.Empty;
    public string CardTitleAr { get; set; } = string.Empty;
    public string NameAr { get; set; } = string.Empty;
    public string NameEn { get; set; } = string.Empty;
}

public class WinnersDivisionOptionDto
{
    public string Code { get; set; } = "regular";
    public string LabelAr { get; set; } = "عادي";
    public string LabelEn { get; set; } = "Regular";
}

public class WinnersFilterOptionsDto
{
    public List<WinnersSeasonOptionDto> Seasons { get; set; } = [];
    public List<WinnersCategoryOptionDto> Categories { get; set; } = [];
    public List<WinnersDivisionOptionDto> Divisions { get; set; } = [];
}

public class WinnersAppliedFiltersDto
{
    public long SeasonId { get; set; }
    public long? CategoryId { get; set; }
    public string Division { get; set; } = "regular";
}

public class WinnersMyProgressDto
{
    public int BooksCompleted { get; set; }
    public int TargetBooks { get; set; }
    public int BooksRemainingToNextTier { get; set; }
    public double ProgressPercent { get; set; }
    public string CurrentTier { get; set; } = "beginner";
    public string CurrentTierLabelAr { get; set; } = "مبتدئ";
    public string? NextTier { get; set; }
    public string? NextTierLabelAr { get; set; }
    public string MotivationalMessageAr { get; set; } = string.Empty;
    public int? MyRankPosition { get; set; }
}

public class WinnerEntryDto
{
    public int RankPosition { get; set; }
    public string RankLabel { get; set; } = "01";
    public long UserId { get; set; }
    public string Username { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public string? AvatarUrl { get; set; }
    public string? GovernorateName { get; set; }
    public string Division { get; set; } = "regular";
    public string RankTier { get; set; } = "beginner";
    public int BooksCount { get; set; }
    public string BooksCountLabel { get; set; } = "0 كتاب";
    public int PrizeAmountEgp { get; set; }
    public bool IsCurrentUser { get; set; }
    public List<long> WinningBookIds { get; set; } = [];
}

public class WinnersHubResponse
{
    public string Source { get; set; } = "live_standings"; // official_winners | live_standings
    public WinnersFilterOptionsDto Filters { get; set; } = new();
    public WinnersAppliedFiltersDto AppliedFilters { get; set; } = new();
    public WinnersMyProgressDto? MyProgress { get; set; }
    public List<WinnerEntryDto> Entries { get; set; } = [];
}
