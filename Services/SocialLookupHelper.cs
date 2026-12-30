using Microsoft.EntityFrameworkCore;
using MyApi.Data;
using MyApi.Models;
using MyApi.Models.DTOs;
using Npgsql;
using NpgsqlTypes;

namespace MyApi.Services;

/// <summary>
/// Shared zero-PII lookup &amp; pure formatting helpers for Book Detail, New Post Composer,
/// and Post Detail / Thread screens.
/// </summary>
public static class SocialLookupHelper
{
    public const int TrendingEngagementThreshold = 20;

    public static string? GetDifficultyLabelAr(string? level) => level?.Trim().ToLowerInvariant() switch
    {
        "beginner" => "مبتدئ",
        "intermediate" => "متوسط",
        "advanced" => "متقدم",
        _ => null
    };

    public static string? GetMoodLabelAr(string? moodTag) => moodTag?.Trim().ToLowerInvariant() switch
    {
        "inspiring" => "ملهم",
        "thought_provoking" => "يستحق التأمل",
        "moving" => "مؤثر",
        "academic" => "أكاديمي",
        "entertaining" => "ممتع",
        "challenging" => "مثير للتفكير",
        _ => null
    };

    public static bool ComputeIsPostTrending(bool editorialFlag, int likeCount, int commentCount)
        => editorialFlag || (likeCount + commentCount) >= TrendingEngagementThreshold;

    public static List<string> NormalizeTagNames(IEnumerable<string>? rawTags)
    {
        if (rawTags is null) return [];
        return rawTags
            .Select(t => t.Trim().TrimStart('#').ToLowerInvariant())
            .Where(t => t.Length is > 0 and <= 40)
            .Distinct()
            .Take(10)
            .ToList();
    }

    public static List<DiscussionThreadDto> BuildThreadTree(
        IReadOnlyList<DiscussionThread> flatRows,
        IReadOnlyDictionary<long, PublicAuthorCardDto> authors,
        IReadOnlyDictionary<long, short> myVotes,
        long? viewerId,
        bool isStaff)
    {
        var nodes = new Dictionary<long, DiscussionThreadDto>(flatRows.Count);
        foreach (var t in flatRows)
        {
            myVotes.TryGetValue(t.Id, out var vote);
            var author = authors.TryGetValue(t.UserId, out var card)
                ? card
                : new PublicAuthorCardDto { UserId = t.UserId, Username = $"reader_{t.UserId}", DisplayName = $"Reader #{t.UserId}" };

            nodes[t.Id] = new DiscussionThreadDto
            {
                Id = t.Id,
                PostId = t.PostId,
                UserId = t.UserId,
                Author = author,
                ParentThreadId = t.ParentThreadId,
                Content = t.Content,
                LikeCount = t.LikeCount,
                IsLikedByMe = vote == 1,
                MyVoteValue = vote,
                CanDelete = viewerId.HasValue && (t.UserId == viewerId.Value || isStaff),
                CreatedAt = t.CreatedAt,
                UpdatedAt = t.UpdatedAt
            };
        }

        var roots = new List<DiscussionThreadDto>();
        foreach (var t in flatRows.OrderBy(r => r.CreatedAt).ThenBy(r => r.Id))
        {
            var node = nodes[t.Id];
            if (t.ParentThreadId.HasValue && nodes.TryGetValue(t.ParentThreadId.Value, out var parent))
                parent.Replies.Add(node);
            else
                roots.Add(node);
        }
        return roots;
    }

    public static async Task<Dictionary<long, PublicAuthorCardDto>> LoadAuthorCardsAsync(
        AppDbContext db,
        long[] userIds,
        CancellationToken ct = default)
    {
        var map = new Dictionary<long, PublicAuthorCardDto>();
        if (userIds.Length == 0) return map;

        await db.Database.OpenConnectionAsync(ct);
        try
        {
            var conn = db.Database.GetDbConnection();
            await using var cmd = conn.CreateCommand();
            cmd.CommandText = """
                SELECT user_id, username, full_name, avatar_url, governorate_name, educational_stage, category_name_ar
                FROM nrp_get_public_author_cards(@ids);
                """;
            cmd.Parameters.Add(new NpgsqlParameter("@ids", NpgsqlDbType.Array | NpgsqlDbType.Bigint) { Value = userIds });
            await using var r = await cmd.ExecuteReaderAsync(ct);
            while (await r.ReadAsync(ct))
            {
                var uid = r.GetInt64(0);
                var username = r.GetString(1);
                var fullName = r.IsDBNull(2) ? null : r.GetString(2);
                map[uid] = new PublicAuthorCardDto
                {
                    UserId = uid,
                    Username = username,
                    FullName = fullName,
                    DisplayName = !string.IsNullOrWhiteSpace(fullName) ? fullName : username,
                    AvatarUrl = r.IsDBNull(3) ? null : r.GetString(3),
                    GovernorateName = r.IsDBNull(4) ? null : r.GetString(4),
                    EducationalStage = r.IsDBNull(5) ? null : r.GetString(5),
                    CategoryNameAr = r.IsDBNull(6) ? null : r.GetString(6)
                };
            }
        }
        finally
        {
            await db.Database.CloseConnectionAsync();
        }
        return map;
    }

    public static async Task<Dictionary<long, long>> LoadShareCountsAsync(
        AppDbContext db,
        string shareType,
        long[] targetIds,
        CancellationToken ct = default)
    {
        var map = new Dictionary<long, long>();
        if (targetIds.Length == 0) return map;

        await db.Database.OpenConnectionAsync(ct);
        try
        {
            var conn = db.Database.GetDbConnection();
            await using var cmd = conn.CreateCommand();
            cmd.CommandText = "SELECT target_id, share_count FROM nrp_get_share_counts(@stype, @ids);";
            cmd.Parameters.Add(new NpgsqlParameter("@stype", NpgsqlDbType.Varchar) { Value = shareType });
            cmd.Parameters.Add(new NpgsqlParameter("@ids", NpgsqlDbType.Array | NpgsqlDbType.Bigint) { Value = targetIds });
            await using var r = await cmd.ExecuteReaderAsync(ct);
            while (await r.ReadAsync(ct))
            {
                if (!r.IsDBNull(0)) map[r.GetInt64(0)] = r.GetInt64(1);
            }
        }
        finally
        {
            await db.Database.CloseConnectionAsync();
        }
        return map;
    }
}
