namespace MyApi.Models;

/// <summary>
/// Maps to PostgreSQL `user_bookmarked_clubs` (saved reading clubs, FORCE RLS).
/// </summary>
public class UserBookmarkedClub
{
    public long UserId { get; set; }
    public long ClubId { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

/// <summary>
/// Maps to PostgreSQL `competition_prizes` (DB-driven podium Ranks 1..20 per season &amp; category).
/// </summary>
public class CompetitionPrize
{
    public long Id { get; set; }
    public long SeasonId { get; set; }
    public long CategoryId { get; set; }
    public short RankPosition { get; set; }
    public string TierLabel { get; set; } = "honorable";
    public int RequiredBooks { get; set; }
    public int PrizeEgp { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

/// <summary>
/// Maps to PostgreSQL `governorate_rank_snapshots` (daily historical ranks for trend arrows &amp; deltas).
/// </summary>
public class GovernorateRankSnapshot
{
    public DateOnly SnapshotDate { get; set; }
    public long SeasonId { get; set; }
    public long GovernorateId { get; set; }
    public short RankPosition { get; set; }
    public int TotalBooksSubmitted { get; set; }
    public int TotalParticipants { get; set; }
}
