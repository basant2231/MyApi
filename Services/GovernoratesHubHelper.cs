using MyApi.Models.DTOs;

namespace MyApi.Services;

/// <summary>
/// Pure deterministic helpers for the Governorates Competition Hub (`المحافظات`).
/// </summary>
public static class GovernoratesHubHelper
{
    public static IReadOnlyList<GovernorateMapLegendItemDto> GetLegend() =>
    [
        new() { Tier = 1, LabelAr = "ممتاز", ColorKey = "teal" },
        new() { Tier = 2, LabelAr = "جيد جداً", ColorKey = "green" },
        new() { Tier = 3, LabelAr = "جيد", ColorKey = "yellow" },
        new() { Tier = 4, LabelAr = "متوسط", ColorKey = "orange" }
    ];

    public static (int Tier, string LabelAr, string ColorKey) ClassifyHeatmapTier(long booksTotal, long maxBooks)
    {
        if (maxBooks <= 0 || booksTotal <= 0)
            return (4, "متوسط", "orange");

        var ratio = (double)booksTotal / maxBooks;
        if (ratio >= 0.75) return (1, "ممتاز", "teal");
        if (ratio >= 0.50) return (2, "جيد جداً", "green");
        if (ratio >= 0.25) return (3, "جيد", "yellow");
        return (4, "متوسط", "orange");
    }

    public static double ComputeCompletionRate(long activeParticipants, long registeredParticipants)
    {
        if (registeredParticipants <= 0) return 0.0;
        return Math.Round(Math.Clamp((double)activeParticipants / registeredParticipants * 100.0, 0.0, 100.0), 1);
    }

    public static (double ProgressPct, long BooksBehind, string GapMessageAr) ComputeGapToFirst(
        int rankPosition, long myGovBooks, long firstPlaceBooks, string firstPlaceNameAr)
    {
        if (rankPosition <= 1)
            return (100.0, 0, "محافظتك في المركز الأول!");

        if (firstPlaceBooks <= 0)
            return (0.0, 0, $"ابدأ القراءة لترفع ترتيب محافظتك نحو {firstPlaceNameAr}");

        var behind = Math.Max(0, firstPlaceBooks - myGovBooks);
        var pct = Math.Round(Math.Clamp((double)myGovBooks / firstPlaceBooks * 100.0, 0.0, 99.9), 1);
        var msg = behind == 0
            ? $"متعادل مع {firstPlaceNameAr} في المركز الأول!"
            : $"يفصلك {behind:N0} كتاب عن {firstPlaceNameAr}";
        return (pct, behind, msg);
    }

    public static MyGovernorateContributionDto ComputeContribution(int myBooks, long govBooks, string govNameAr)
    {
        var pct = govBooks <= 0 ? 0.0 : Math.Round(Math.Clamp((double)myBooks / govBooks * 100.0, 0.0, 100.0), 3);
        return new MyGovernorateContributionDto
        {
            BooksRead = Math.Max(0, myBooks),
            ContributionPercent = pct,
            ContributionMessageAr = $"ساهمت بـ {pct:0.###}% من إنجاز {govNameAr}"
        };
    }
}
