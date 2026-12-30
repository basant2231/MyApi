using MyApi.Models.DTOs;

namespace MyApi.Services;

/// <summary>
/// Pure, deterministic server-authoritative helpers for the Home (`الرئيسية`)
/// and Digital Library (`المكتبة`) hubs.
/// </summary>
public static class HomeLibraryHelper
{
    public static string FormatCompactCount(int count)
    {
        if (count < 0) count = 0;
        if (count < 1_000) return count.ToString();
        if (count < 1_000_000)
        {
            var k = count / 1_000.0;
            return k >= 100 || Math.Abs(k - Math.Round(k)) < 0.05
                ? $"{Math.Round(k):0}K"
                : $"{Math.Round(k, 1):0.0}K";
        }

        var m = count / 1_000_000.0;
        return m >= 100 || Math.Abs(m - Math.Round(m)) < 0.05
            ? $"{Math.Round(m):0}M"
            : $"{Math.Round(m, 1):0.0}M";
    }

    public static int ComputeDaysRemaining(DateTime targetUtc, DateTime serverTimeUtc)
    {
        var diff = targetUtc.ToUniversalTime() - serverTimeUtc.ToUniversalTime();
        if (diff <= TimeSpan.Zero) return 0;
        return (int)Math.Ceiling(diff.TotalDays);
    }

    public static int ComputeActiveFilterCount(
        string? search,
        string? genre,
        long? categoryId,
        double? minRating,
        int? minPages,
        int? maxPages,
        int? yearFrom,
        int? yearTo,
        string? language,
        string? readStatus,
        DateOnly? fromDate,
        DateOnly? toDate)
    {
        var count = 0;
        if (!string.IsNullOrWhiteSpace(search)) count++;
        if (!string.IsNullOrWhiteSpace(genre)) count++;
        if (categoryId.HasValue) count++;
        if (minRating.HasValue) count++;
        if (minPages.HasValue || maxPages.HasValue) count++;
        if (yearFrom.HasValue || yearTo.HasValue) count++;
        if (!string.IsNullOrWhiteSpace(language)) count++;
        if (!string.IsNullOrWhiteSpace(readStatus)) count++;
        if (fromDate.HasValue || toDate.HasValue) count++;
        return count;
    }

    /// <summary>
    /// Computes canonical 1..N governorate ranks by submitted books, registered participants,
    /// then name, along with trend direction/delta against a prior snapshot and gap to next rank.
    /// </summary>
    public static void ApplyGovernorateRankings(
        List<GovernorateStatsSummaryDto> rows,
        IReadOnlyDictionary<long, int>? previousRanks = null)
    {
        if (rows.Count == 0) return;

        var ranked = rows
            .OrderByDescending(r => r.BooksSubmittedTotal)
            .ThenByDescending(r => r.RegisteredParticipants)
            .ThenBy(r => r.Name, StringComparer.OrdinalIgnoreCase)
            .ToList();

        for (var i = 0; i < ranked.Count; i++)
        {
            var current = ranked[i];
            var rank = i + 1;
            current.RankPosition = rank;

            if (previousRanks is not null && previousRanks.TryGetValue(current.GovernorateId, out var prevRank) && prevRank > 0)
            {
                var delta = prevRank - rank; // positive means climbed up (e.g. 26 -> 24 = +2)
                current.TrendDelta = delta;
                current.TrendDirection = delta > 0 ? "up" : delta < 0 ? "down" : "flat";
            }
            else
            {
                current.TrendDelta = 0;
                current.TrendDirection = "flat";
            }

            if (i == 0)
            {
                current.PointsToNextRank = 0;
                current.NextRankProgressPercent = 100.0;
            }
            else
            {
                var above = ranked[i - 1];
                var metricCurrent = current.BooksSubmittedTotal > 0 || above.BooksSubmittedTotal > 0
                    ? current.BooksSubmittedTotal
                    : current.RegisteredParticipants;
                var metricAbove = current.BooksSubmittedTotal > 0 || above.BooksSubmittedTotal > 0
                    ? above.BooksSubmittedTotal
                    : above.RegisteredParticipants;

                if (metricAbove <= 0)
                {
                    current.PointsToNextRank = 1;
                    current.NextRankProgressPercent = 0.0;
                }
                else
                {
                    var gap = Math.Max(0, metricAbove - metricCurrent);
                    current.PointsToNextRank = gap == 0 ? 1 : gap;
                    current.NextRankProgressPercent = Math.Round(Math.Clamp((double)metricCurrent / metricAbove * 100.0, 0.0, 99.9), 1);
                }
            }
        }
    }
}
