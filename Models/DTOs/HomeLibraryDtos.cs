namespace MyApi.Models.DTOs;

// ── Season Prizes ──
public class SeasonPrizeDto
{
    public long CategoryId { get; set; }
    public string CategoryCode { get; set; } = string.Empty;
    public int RankPosition { get; set; }
    public string TierLabel { get; set; } = "honorable";
    public int RequiredBooks { get; set; }
    public int PrizeEgp { get; set; }
}

// ── Digital Library Facets & Shelves ──
public class BookReadStatusFacetsDto
{
    public int Finished { get; set; }
    public int Reading { get; set; }
    public int ToRead { get; set; }
    public int Dropped { get; set; }
}

public class BookLibraryPageResponse : PaginatedResponse<BookResponse>
{
    public int ActiveFilterCount { get; set; }
    public BookReadStatusFacetsDto? Facets { get; set; }
}

public class CuratedBookShelfDto
{
    public long CategoryId { get; set; }
    public string Slug { get; set; } = string.Empty;
    public string TitleEn { get; set; } = string.Empty;
    public string TitleAr { get; set; } = string.Empty;
    public string RouteTarget { get; set; } = "/sections/library";
    public string ViewAllQuery { get; set; } = string.Empty;
    public List<BookResponse> Books { get; set; } = [];
}

public class BookShelvesResponse
{
    public bool DeduplicatedAcrossShelves { get; set; }
    public List<CuratedBookShelfDto> Shelves { get; set; } = [];
}

// ── Notifications & AI Health Chrome ──
public class UnreadNotificationsCountDto
{
    public int UnreadCount { get; set; }
    public bool HasUnread { get; set; }
}

public class AiStatusDto
{
    public bool Available { get; set; }
    public string Provider { get; set; } = "local_rubric";
    public string ModelName { get; set; } = string.Empty;
    public bool VoiceSttAvailable { get; set; }
    public int MaxDailySessions { get; set; } = 10;
    public int SessionsUsedToday { get; set; }
    public int RemainingSessionsToday { get; set; }
    public string RouteTarget { get; set; } = "/ai-trainer";
}

// ── Featured Reading Clubs & Bookmarking ──
public class FeaturedBookClubDto
{
    public long Id { get; set; }
    public long CommunityId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? CoverUrl { get; set; }
    public string? MeetingFrequency { get; set; }
    public long? CurrentBookId { get; set; }
    public string? CurrentBookTitle { get; set; }
    public int MemberCount { get; set; }
    public List<string> SampleAvatarUrls { get; set; } = [];
    public int OverflowCount { get; set; }
    public bool IsJoined { get; set; }
    public bool IsBookmarked { get; set; }
    public bool IsFeatured { get; set; }
    public DateTime? FeaturedUntil { get; set; }
}

public class ClubMembershipActionResponse
{
    public long ClubId { get; set; }
    public bool IsJoined { get; set; }
    public bool IsAlreadyMember { get; set; }
    public int MemberCount { get; set; }
}

public class ClubBookmarkActionResponse
{
    public long ClubId { get; set; }
    public bool IsBookmarked { get; set; }
}

// ── Omnisearch ──
public class OmnisearchGroupItemDto
{
    public long Id { get; set; }
    public string ItemType { get; set; } = "community"; // community | club
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public int MemberCount { get; set; }
    public bool IsFeatured { get; set; }
}

public class OmnisearchAuthorItemDto
{
    public long Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Nationality { get; set; }
    public int BooksCount { get; set; }
}

public class OmnisearchCategoryItemDto
{
    public long Id { get; set; }
    public string Slug { get; set; } = string.Empty;
    public string NameEn { get; set; } = string.Empty;
    public string? NameAr { get; set; }
    public string? RouteTarget { get; set; }
    public int BookCount { get; set; }
}

public class OmnisearchResponse
{
    public string Query { get; set; } = string.Empty;
    public string Type { get; set; } = "all";
    public int Page { get; set; }
    public int PageSize { get; set; }
    public int TotalBooks { get; set; }
    public int TotalGroups { get; set; }
    public int TotalAuthors { get; set; }
    public int TotalCategories { get; set; }
    public List<BookResponse> Books { get; set; } = [];
    public List<OmnisearchGroupItemDto> Groups { get; set; } = [];
    public List<OmnisearchAuthorItemDto> Authors { get; set; } = [];
    public List<OmnisearchCategoryItemDto> Categories { get; set; } = [];
}

// ── Home Hub Summary ──
public class HomeGovernorateRankDto
{
    public long GovernorateId { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public int RankPosition { get; set; }
    public int TotalGovernorates { get; set; }
    public long RegisteredParticipants { get; set; }
    public long BooksSubmittedTotal { get; set; }
    public string TrendDirection { get; set; } = "flat";
    public int TrendDelta { get; set; }
    public long PointsToNextRank { get; set; }
    public double NextRankProgressPercent { get; set; }
    public string RouteTarget { get; set; } = "/governorates";
}

public class HomeHallOfFameSummaryDto
{
    public long? SeasonId { get; set; }
    public string? SeasonCode { get; set; }
    public string? SeasonName { get; set; }
    public int WinnersCount { get; set; }
    public bool HasUnseenWinners { get; set; }
    public List<CompetitionWinner> TopWinners { get; set; } = [];
    public string RouteTarget { get; set; } = "/winners";
}

public class HomeSummaryResponse
{
    public DateTime ServerTimeUtc { get; set; }
    public ActiveSeasonResponse? ActiveSeason { get; set; }
    public HomeGovernorateRankDto? GovernorateRank { get; set; }
    public HomeHallOfFameSummaryDto HallOfFame { get; set; } = new();
    public List<CategoryResponse> Categories { get; set; } = [];
    public List<CuratedBookShelfDto> CuratedShelves { get; set; } = [];
    public AiStatusDto AiStatus { get; set; } = new();
    public int UnreadNotificationsCount { get; set; }
    public bool HasUnreadNotifications { get; set; }
    public int StreakDays { get; set; }
    public Heatmap16WeeksDto? ReadingActivity { get; set; }
}
