namespace MyApi.Models.DTOs;

public class GovernorateMapLegendItemDto
{
    public int Tier { get; set; }
    public string LabelAr { get; set; } = string.Empty;
    public string ColorKey { get; set; } = "teal";
}

public class MyGovernorateContributionDto
{
    public int BooksRead { get; set; }
    public double ContributionPercent { get; set; }
    public string ContributionMessageAr { get; set; } = string.Empty;
}

public class MyGovernorateHeroDto
{
    public long GovernorateId { get; set; }
    public string Code { get; set; } = string.Empty;
    public string NameEn { get; set; } = string.Empty;
    public string NameAr { get; set; } = string.Empty;
    public int RankPosition { get; set; }
    public string RankLabel { get; set; } = "#1";
    public long RegisteredParticipants { get; set; }
    public string ParticipantsLabel { get; set; } = "0";
    public long BooksTotal { get; set; }
    public string BooksLabel { get; set; } = "0";
    public double CompletionRate { get; set; }
    public double ProgressToFirstPercent { get; set; }
    public long BooksBehindFirst { get; set; }
    public string? FirstPlaceGovernorateNameAr { get; set; }
    public string GapMessageAr { get; set; } = string.Empty;
    public MyGovernorateContributionDto? MyContribution { get; set; }
    public string CtaTitleAr { get; set; } = string.Empty;
    public string CtaSubtitleAr { get; set; } = "كل كتاب تقرأه يقرب محافظتك من الفوز.";
    public string CtaRoute { get; set; } = "/add-book";
}

public class GovernorateRankEntryDto
{
    public long GovernorateId { get; set; }
    public string Code { get; set; } = string.Empty;
    public string SvgRegionId { get; set; } = string.Empty;
    public string NameEn { get; set; } = string.Empty;
    public string NameAr { get; set; } = string.Empty;
    public string? EconomicZone { get; set; }
    public int RankPosition { get; set; }
    public long RegisteredParticipants { get; set; }
    public long ActiveParticipants { get; set; }
    public long BooksTotal { get; set; }
    public string BooksLabel { get; set; } = "0 كتاب";
    public double CompletionRate { get; set; }
    public int Tier { get; set; }
    public string TierLabelAr { get; set; } = "متوسط";
    public string ColorKey { get; set; } = "orange";
    public bool IsMyGovernorate { get; set; }
}

public class GovernoratesHubResponse
{
    public MyGovernorateHeroDto MyGovernorate { get; set; } = new();
    public List<GovernorateMapLegendItemDto> Legend { get; set; } = [];
    public List<GovernorateRankEntryDto> TopRankings { get; set; } = [];
    public List<GovernorateRankEntryDto> MapRegions { get; set; } = [];
}
