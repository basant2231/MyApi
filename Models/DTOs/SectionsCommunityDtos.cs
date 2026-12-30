namespace MyApi.Models.DTOs;

// ── Knowledge Sections (`الدين والدراسات الإسلامية`, `الفلسفة`, `الشعر`, etc.) ──
public class QuoteDetailDto
{
    public long Id { get; set; }
    public long UserId { get; set; }
    public long? BookId { get; set; }
    public string? BookTitle { get; set; }
    public long? AuthorId { get; set; }
    public string? AuthorName { get; set; }
    public string Text { get; set; } = string.Empty;
    public int? PageNumber { get; set; }
    public int LikeCount { get; set; }
    public long ShareCount { get; set; }
    public bool IsLikedByMe { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class QuoteLikeToggleResponse
{
    public long QuoteId { get; set; }
    public bool IsLiked { get; set; }
    public int LikeCount { get; set; }
}

public class KnowledgeSectionSummaryDto
{
    public long CategoryId { get; set; }
    public string Slug { get; set; } = string.Empty;
    public string TitleAr { get; set; } = string.Empty;
    public string TitleEn { get; set; } = string.Empty;
    public string? HeroSubtitleAr { get; set; }
    public string? HeroImageUrl { get; set; }
    public string AccentColor { get; set; } = "teal";
    public string RouteTarget { get; set; } = "/sections/library";
    public int BookCount { get; set; }
    public int ReaderCount { get; set; }
    public long? LinkedCommunityId { get; set; }
    public bool IsJoinedCommunity { get; set; }
}

public class KnowledgeSectionDetailResponse : KnowledgeSectionSummaryDto
{
    public string ReaderCountLabel { get; set; } = "0";
    public List<QuoteDetailDto> PopularQuotes { get; set; } = [];
    public List<CommunityPostDetailDto> ReaderDiscussions { get; set; } = [];
    public List<BookResponse> TopBooks { get; set; } = [];
}

// ── Community Hub (`المجتمع` — Champions + Active Groups Grid) ──
public class ReadingChampionDto
{
    public int Rank { get; set; }
    public long UserId { get; set; }
    public string Username { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public string? AvatarUrl { get; set; }
    public long BooksFinishedCount { get; set; }
    public long PagesRead { get; set; }
    public long MinutesRead { get; set; }
}

public class ActiveGroupCardDto
{
    public long Id { get; set; }
    public long? LinkedCategoryId { get; set; }
    public string? LinkedCategorySlug { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? CurrentTopic { get; set; }
    public string? CoverUrl { get; set; }
    public string AccentColor { get; set; } = "teal";
    public int MemberCount { get; set; }
    public List<string> SampleAvatarUrls { get; set; } = [];
    public int OverflowCount { get; set; }
    public bool IsActiveNow { get; set; }
    public bool IsJoined { get; set; }
    public long? PinnedBookId { get; set; }
    public string? PinnedBookTitle { get; set; }
}

public class CommunityHubResponse
{
    public List<ReadingChampionDto> WeeklyChampions { get; set; } = [];
    public FeaturedBookClubDto? FeaturedClub { get; set; }
    public List<ActiveGroupCardDto> ActiveGroups { get; set; } = [];
}

// ── Community Group Chat / Stream (`الشعر و الأدب الشعري`) ──
public class PinnedBookBannerDto
{
    public long BookId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Author { get; set; } = string.Empty;
    public string? CoverImageUrl { get; set; }
    public long TotalMembers { get; set; }
    public long FinishedCount { get; set; }
    public double PercentCompleted { get; set; }
}

public class PollOptionWithPctDto
{
    public long Id { get; set; }
    public long? BookId { get; set; }
    public string OptionText { get; set; } = string.Empty;
    public int VoteCount { get; set; }
    public double Percentage { get; set; }
}

public class EmbeddedPollDto
{
    public long PollId { get; set; }
    public string Question { get; set; } = string.Empty;
    public bool AllowMultipleChoices { get; set; }
    public int TotalVotes { get; set; }
    public DateTime? ClosesAt { get; set; }
    public List<PollOptionWithPctDto> Options { get; set; } = [];
}

public class MessageReactionCountDto
{
    public string ReactionType { get; set; } = "like";
    public int Count { get; set; }
    public bool ReactedByMe { get; set; }
}

public class CommunityMessageDto
{
    public long Id { get; set; }
    public long CommunityId { get; set; }
    public long SenderUserId { get; set; }
    public PublicAuthorCardDto Sender { get; set; } = new();
    public string MessageType { get; set; } = "text";
    public string? Content { get; set; }
    public PostAttachedBookDto? Book { get; set; }
    public QuoteDetailDto? Quote { get; set; }
    public EmbeddedPollDto? Poll { get; set; }
    public long? ChallengeId { get; set; }
    public string? AttachmentUrl { get; set; }
    public double? ProgressPercent { get; set; }
    public int? PagesRead { get; set; }
    public List<MessageReactionCountDto> Reactions { get; set; } = [];
    public bool IsMine { get; set; }
    public bool CanDelete { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class CommunityChatStreamResponse
{
    public long CommunityId { get; set; }
    public string Name { get; set; } = string.Empty;
    public int BookCount { get; set; }
    public int MemberCount { get; set; }
    public bool IsJoined { get; set; }
    public PinnedBookBannerDto? PinnedBook { get; set; }
    public List<CommunityMessageDto> Messages { get; set; } = [];
}

public class CreateCommunityMessageRequest
{
    public string MessageType { get; set; } = "text";
    public string? Content { get; set; }
    public long? BookId { get; set; }
    public long? QuoteId { get; set; }
    public long? PollId { get; set; }
    public long? ChallengeId { get; set; }
    public long? AttachmentAssetId { get; set; }
    public double? ProgressPercent { get; set; }
    public int? PagesRead { get; set; }
}

public class ReactCommunityMessageRequest
{
    public string ReactionType { get; set; } = "like";
}

public class PinCommunityBookRequest
{
    public long? BookId { get; set; }
}
