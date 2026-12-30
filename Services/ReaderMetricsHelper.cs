using MyApi.Models;
using MyApi.Models.DTOs;

namespace MyApi.Services;

/// <summary>
/// Pure, deterministic server-authoritative calculations for Account Hub (`Reader DNA`,
/// `Tier &amp; XP`, `Adventure Map`, `16-week Africa/Cairo Heatmap`) and Favorites fallback colors.
/// </summary>
public static class ReaderMetricsHelper
{
    private static readonly Lazy<TimeZoneInfo> CairoTz = new(() =>
    {
        foreach (var id in new[] { "Africa/Cairo", "Egypt Standard Time" })
        {
            try { return TimeZoneInfo.FindSystemTimeZoneById(id); }
            catch (TimeZoneNotFoundException) { }
            catch (InvalidTimeZoneException) { }
        }
        return TimeZoneInfo.Utc;
    });

    private static readonly string[] CoverPalette = ["pink", "green", "amber", "teal", "orange"];

    public static readonly IReadOnlyList<TierThreshold> DefaultTierThresholds =
    [
        new() { TierCode = "beginner", NameAr = "مبتدئ",            NameEn = "Beginner", MinPoints = 0,     SortOrder = 1 },
        new() { TierCode = "bronze",   NameAr = "المستوى البرونزي", NameEn = "Bronze",   MinPoints = 500,   SortOrder = 2 },
        new() { TierCode = "silver",   NameAr = "المستوى الفضي",    NameEn = "Silver",   MinPoints = 1500,  SortOrder = 3 },
        new() { TierCode = "gold",     NameAr = "المستوى الذهبي",   NameEn = "Gold",     MinPoints = 3000,  SortOrder = 4 },
        new() { TierCode = "diamond",  NameAr = "المستوى الماسي",   NameEn = "Diamond",  MinPoints = 6000,  SortOrder = 5 },
        new() { TierCode = "legend",   NameAr = "المستوى الأسطوري", NameEn = "Legend",   MinPoints = 10000, SortOrder = 6 }
    ];

    public static DateOnly GetCairoToday(DateTime? utcNow = null)
    {
        var utc = DateTime.SpecifyKind(utcNow ?? DateTime.UtcNow, DateTimeKind.Utc);
        var cairo = TimeZoneInfo.ConvertTimeFromUtc(utc, CairoTz.Value);
        return DateOnly.FromDateTime(cairo);
    }

    public static string ResolveTierCode(int points, IReadOnlyList<TierThreshold>? thresholds = null)
    {
        var ordered = (thresholds is { Count: > 0 } ? thresholds : DefaultTierThresholds)
            .OrderBy(t => t.MinPoints)
            .ToList();
        var current = ordered[0];
        foreach (var t in ordered)
        {
            if (points >= t.MinPoints) current = t;
            else break;
        }
        return current.TierCode;
    }

    public static TierProgressDto ComputeTierProgress(int points, IReadOnlyList<TierThreshold>? thresholds = null)
    {
        var ordered = (thresholds is { Count: > 0 } ? thresholds : DefaultTierThresholds)
            .OrderBy(t => t.MinPoints)
            .ToList();

        var currentIdx = 0;
        for (var i = 0; i < ordered.Count; i++)
        {
            if (points >= ordered[i].MinPoints) currentIdx = i;
            else break;
        }

        var current = ordered[currentIdx];
        var next = currentIdx < ordered.Count - 1 ? ordered[currentIdx + 1] : null;
        var legend = ordered.FirstOrDefault(t => t.TierCode == "legend") ?? ordered[^1];

        var remainingNext = next is null ? 0 : Math.Max(0, next.MinPoints - points);
        var remainingLegend = Math.Max(0, legend.MinPoints - points);
        double pct;
        if (next is null)
        {
            pct = 100.0;
        }
        else
        {
            var span = Math.Max(1, next.MinPoints - current.MinPoints);
            pct = Math.Round(Math.Clamp((double)(points - current.MinPoints) / span * 100.0, 0.0, 100.0), 1);
        }

        return new TierProgressDto
        {
            CurrentTier = current.TierCode,
            NameAr = current.NameAr,
            NameEn = current.NameEn,
            Points = points,
            NextTier = next?.TierCode,
            NextTierThreshold = next?.MinPoints,
            PointsRemainingToNextTier = remainingNext,
            PointsRemainingToLegendary = remainingLegend,
            ProgressPercent = pct
        };
    }

    public static AdventureMapDto ComputeAdventureMap(int booksFinished, int streakDays)
    {
        var targets = new (int Target, string LabelEn, string LabelAr)[]
        {
            (1,   "Start",            "البداية"),
            (10,  "10 Books",         "10 كتب"),
            (30,  "Current Target",   "الهدف الحالي"),
            (50,  "50 Books",         "50 كتاب"),
            (100, "Legend 100 Books", "أسطورة 100 كتاب")
        };

        var currentTarget = targets.FirstOrDefault(t => booksFinished < t.Target).Target;
        if (currentTarget == 0) currentTarget = 100;

        var nodes = targets.Select(t =>
        {
            string state;
            bool isLocked;
            if (booksFinished >= t.Target)
            {
                state = "completed";
                isLocked = false;
            }
            else if (t.Target == currentTarget)
            {
                state = "current";
                isLocked = false;
            }
            else
            {
                state = "locked";
                isLocked = true;
            }

            return new AdventureMilestoneDto
            {
                TargetBooks = t.Target,
                Label = t.LabelEn,
                LabelAr = t.LabelAr,
                IsReached = booksFinished >= t.Target,
                IsLocked = isLocked,
                State = state
            };
        }).ToList();

        return new AdventureMapDto
        {
            StreakDays = streakDays,
            BooksFinished = booksFinished,
            CurrentTargetBooks = currentTarget,
            BooksRemainingToNextTarget = Math.Max(0, currentTarget - booksFinished),
            Milestones = nodes
        };
    }

    /// <summary>
    /// Largest-remainder integer rounding guaranteeing sum(percentage) == 100 when non-empty.
    /// </summary>
    public static List<CategoryShareDto> ComputeLargestRemainderPercentages(
        IReadOnlyList<(long CategoryId, string Name, string? NameAr, int BookCount)> groups)
    {
        var positive = groups.Where(g => g.BookCount > 0).OrderByDescending(g => g.BookCount).ThenBy(g => g.CategoryId).ToList();
        var total = positive.Sum(g => g.BookCount);
        if (total == 0) return [];

        var exact = positive.Select((g, idx) =>
        {
            var raw = (double)g.BookCount / total * 100.0;
            var floor = (int)Math.Floor(raw);
            return new { Index = idx, Group = g, Floor = floor, Remainder = raw - floor };
        }).ToList();

        var allocated = exact.Sum(e => e.Floor);
        var leftover = 100 - allocated;
        var winnerIndices = exact
            .OrderByDescending(e => e.Remainder)
            .ThenByDescending(e => e.Group.BookCount)
            .ThenBy(e => e.Group.CategoryId)
            .Take(Math.Max(0, leftover))
            .Select(e => e.Index)
            .ToHashSet();

        return exact.Select(e => new CategoryShareDto
        {
            CategoryId = e.Group.CategoryId,
            Name = e.Group.Name,
            NameAr = e.Group.NameAr,
            BookCount = e.Group.BookCount,
            Percentage = e.Floor + (winnerIndices.Contains(e.Index) ? 1 : 0)
        }).ToList();
    }

    public static Heatmap16WeeksDto Build16WeekHeatmap(
        IReadOnlyList<UserDailyActivity> activities,
        DateOnly cairoToday,
        double hoursThisYear)
    {
        var byDate = activities.ToDictionary(a => a.ActivityDate);
        var start = cairoToday.AddDays(-111); // 112 contiguous days (16 weeks x 7 days)
        var days = new List<HeatmapDayDto>(112);
        var activeDays = 0;

        for (var i = 0; i < 112; i++)
        {
            var d = start.AddDays(i);
            var mins = 0;
            var pages = 0;
            if (byDate.TryGetValue(d, out var row))
            {
                mins = row.MinutesRead;
                pages = row.PagesRead;
                if (mins > 0 || pages > 0) activeDays++;
            }

            var intensity = mins == 0 && pages == 0 ? 0
                : mins < 15 && pages < 15 ? 1
                : mins < 30 && pages < 30 ? 2
                : mins < 60 && pages < 60 ? 3
                : 4;

            days.Add(new HeatmapDayDto
            {
                Date = d,
                MinutesRead = mins,
                PagesRead = pages,
                IntensityLevel = intensity
            });
        }

        return new Heatmap16WeeksDto
        {
            Timezone = "Africa/Cairo",
            TotalActiveDays = activeDays,
            HoursThisYear = Math.Round(hoursThisYear, 1),
            Days = days
        };
    }

    public static string PickCoverFallbackColorKey(long bookId)
        => CoverPalette[(int)(Math.Abs(bookId) % CoverPalette.Length)];
}
