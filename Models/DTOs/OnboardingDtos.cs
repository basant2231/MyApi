namespace MyApi.Models.DTOs;

public class SelectCategoryRequest
{
    public long CategoryId { get; set; }
}

public class OnboardingCategoryCardDto
{
    public long Id { get; set; }
    public string Code { get; set; } = string.Empty;
    public string NameAr { get; set; } = string.Empty;
    public string NameEn { get; set; } = string.Empty;
    public string CardTitleAr { get; set; } = string.Empty;
    public string CardSubtitleAr { get; set; } = string.Empty;
    public string AccentColor { get; set; } = "teal";
    public string IconKey { get; set; } = "graduation_cap";
    public short DisplayOrder { get; set; }
    public int? MinAge { get; set; }
    public int? MaxAge { get; set; }
    public int? RequiredBooksCount { get; set; }
    public bool IsSelected { get; set; }
}

public class OnboardingInterestOptionDto
{
    public long CategoryId { get; set; }
    public string Slug { get; set; } = string.Empty;
    public string NameAr { get; set; } = string.Empty;
    public string NameEn { get; set; } = string.Empty;
    public string? IconUrl { get; set; }
    public string RouteTarget { get; set; } = "/sections/library";
    public int BookCount { get; set; }
    public string BookCountLabel { get; set; } = "قريباً";
    public short OnboardingOrder { get; set; }
    public bool IsSelected { get; set; }
}

public class OnboardingOptionsResponse
{
    public int MinInterestsRequired { get; set; } = 3;
    public bool CanSkipInterests { get; set; } = true;
    public List<OnboardingCategoryCardDto> Categories { get; set; } = [];
    public List<OnboardingInterestOptionDto> Interests { get; set; } = [];
}

public class OnboardingStatusResponse
{
    public long? SelectedCategoryId { get; set; }
    public string? SelectedCategoryCode { get; set; }
    public string? SelectedCategoryTitleAr { get; set; }
    public int InterestsCount { get; set; }
    public bool InterestsSkipped { get; set; }
    public bool OnboardingCompleted { get; set; }
    public DateTime? OnboardingCompletedAt { get; set; }
    public string NextStep { get; set; } = "choose_category"; // choose_category | choose_interests | complete
    public int MinInterestsRequired { get; set; } = 3;
    public bool CanSkipInterests { get; set; } = true;
}
