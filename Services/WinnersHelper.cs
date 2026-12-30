using MyApi.Models.DTOs;

namespace MyApi.Services;

/// <summary>
/// Pure deterministic helpers for the Winners Hub (`الفائزين`) progress ring,
/// Arabic labels (`01`, `100 كتاب`, `المستوى الذهبي`), and division options.
/// </summary>
public static class WinnersHelper
{
    public static readonly IReadOnlyList<string> ValidDivisions = ["regular", "azhar", "special_needs"];

    public static IReadOnlyList<WinnersDivisionOptionDto> GetDivisionOptions() =>
    [
        new() { Code = "regular", LabelAr = "عادي", LabelEn = "Regular" },
        new() { Code = "azhar", LabelAr = "أزهري", LabelEn = "Al-Azhar" },
        new() { Code = "special_needs", LabelAr = "ذوي الهمم", LabelEn = "Special Needs" },
        new() { Code = "all", LabelAr = "الكل", LabelEn = "All" }
    ];

    public static string NormalizeDivisionQuery(string? raw)
    {
        var v = (raw ?? "regular").Trim().ToLowerInvariant();
        return v is "all" or "regular" or "azhar" or "special_needs"
            ? v
            : throw new InvalidOperationException("division must be 'regular', 'azhar', 'special_needs', or 'all'.");
    }

    public static string FormatRankLabel(int rank) => Math.Max(1, rank).ToString("D2");

    public static string FormatBooksCountLabel(int booksCount) => $"{Math.Max(0, booksCount)} كتاب";

    /// <summary>
    /// Computes the caller's hero progress ring (`67/100 خطوة`) and next-tier motivational banner.
    /// Book tiers align with NRP reading milestones: 10 (Bronze), 30 (Silver), 50 (Gold), 100 (Diamond).
    /// </summary>
    public static WinnersMyProgressDto ComputeBookTierProgress(int booksCompleted, int targetBooksOverride = 100, int? myRank = null)
    {
        var completed = Math.Max(0, booksCompleted);
        var target = Math.Max(1, targetBooksOverride);

        string currentTier;
        string currentAr;
        string? nextTier;
        string? nextAr;
        int nextThreshold;

        if (completed >= 100)
        {
            currentTier = "diamond";
            currentAr = "المستوى الماسي";
            nextTier = null;
            nextAr = null;
            nextThreshold = Math.Max(target, 100);
        }
        else if (completed >= 50)
        {
            currentTier = "gold";
            currentAr = "المستوى الذهبي";
            nextTier = "diamond";
            nextAr = "المستوى الماسي";
            nextThreshold = Math.Max(target, 100);
        }
        else if (completed >= 30)
        {
            currentTier = "silver";
            currentAr = "المستوى الفضي";
            nextTier = "gold";
            nextAr = "المستوى الذهبي";
            nextThreshold = 50;
        }
        else if (completed >= 10)
        {
            currentTier = "bronze";
            currentAr = "المستوى البرونزي";
            nextTier = "silver";
            nextAr = "المستوى الفضي";
            nextThreshold = 30;
        }
        else
        {
            currentTier = "beginner";
            currentAr = "مبتدئ";
            nextTier = "bronze";
            nextAr = "المستوى البرونزي";
            nextThreshold = 10;
        }

        var remaining = nextTier is null ? 0 : Math.Max(0, nextThreshold - completed);
        var pct = Math.Round(Math.Clamp((double)completed / nextThreshold * 100.0, 0.0, 100.0), 1);
        var msg = nextTier is null
            ? "تهانينا! لقد بلغت المستوى الماسي"
            : $"{remaining} كتاب للوصول إلى {nextAr}";

        return new WinnersMyProgressDto
        {
            BooksCompleted = completed,
            TargetBooks = nextThreshold,
            BooksRemainingToNextTier = remaining,
            ProgressPercent = pct,
            CurrentTier = currentTier,
            CurrentTierLabelAr = currentAr,
            NextTier = nextTier,
            NextTierLabelAr = nextAr,
            MotivationalMessageAr = msg,
            MyRankPosition = myRank
        };
    }
}
