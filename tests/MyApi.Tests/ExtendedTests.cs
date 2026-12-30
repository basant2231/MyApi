using System.IO.Compression;
using System.Text;
using FluentValidation;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging.Abstractions;
using MyApi.Middleware;
using MyApi.Models;
using MyApi.Models.DTOs;
using MyApi.Services;
using MyApi.Validators;
using Xunit;

namespace MyApi.Tests;

public class ExtendedTests
{
    private sealed class FakeHostEnv(string root) : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = Environments.Development;
        public string ApplicationName { get; set; } = "MyApi.Tests";
        public string ContentRootPath { get; set; } = root;
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
    }

    [Fact]
    public void ReportRenderer_GeneratesValidCsvPdfAndXlsx()
    {
        var renderer = new ReportRenderer();
        var rows = new List<GovernoratePerformance>
        {
            new()
            {
                GovernorateId = 1,
                Code = "CAI",
                Name = "Cairo & \"East\"",
                RegisteredParticipants = 120,
                ActiveParticipants = 95,
                BooksSubmittedTotal = 340,
                WinnersCount = 4,
                TotalPrizesEgp = 150000
            }
        };

        var (csvBytes, csvType, csvExt) = renderer.RenderGovernorateReport(rows, "csv", "Summary");
        Assert.Equal("csv", csvExt);
        Assert.StartsWith("text/csv", csvType);
        var csv = Encoding.UTF8.GetString(csvBytes);
        Assert.Contains("governorate_id,code,name", csv);
        Assert.Contains("\"Cairo & \"\"East\"\"\"", csv);

        var (pdfBytes, pdfType, pdfExt) = renderer.RenderGovernorateReport(rows, "pdf", "Summary");
        Assert.Equal("pdf", pdfExt);
        Assert.Equal("application/pdf", pdfType);
        var pdf = Encoding.ASCII.GetString(pdfBytes);
        Assert.StartsWith("%PDF-1.4", pdf);
        Assert.Contains("xref", pdf);
        Assert.EndsWith("%%EOF\n", pdf);

        var (xlsxBytes, xlsxType, xlsxExt) = renderer.RenderGovernorateReport(rows, "xlsx", "Summary");
        Assert.Equal("xlsx", xlsxExt);
        Assert.Contains("spreadsheetml", xlsxType);
        using var ms = new MemoryStream(xlsxBytes);
        using var zip = new ZipArchive(ms, ZipArchiveMode.Read);
        Assert.NotNull(zip.GetEntry("[Content_Types].xml"));
        Assert.NotNull(zip.GetEntry("xl/workbook.xml"));
        var sheetEntry = zip.GetEntry("xl/worksheets/sheet1.xml");
        Assert.NotNull(sheetEntry);
        using var sr = new StreamReader(sheetEntry.Open());
        var sheetXml = sr.ReadToEnd();
        Assert.Contains("Cairo &amp; &quot;East&quot;", sheetXml);
        Assert.Contains("<v>150000</v>", sheetXml);

        Assert.Throws<InvalidOperationException>(() => renderer.RenderGovernorateReport(rows, "docx", "Summary"));
    }

    [Fact]
    public async Task LocalFileStorageService_RoundTrips_AndBlocksTraversal()
    {
        var tempRoot = Path.Combine(Path.GetTempPath(), $"nrp_storage_test_{Guid.NewGuid():N}");
        Directory.CreateDirectory(tempRoot);
        try
        {
            var storage = new LocalFileStorageService(new FakeHostEnv(tempRoot));
            var payload = "hello-nrp-storage"u8.ToArray();

            await using (var ms = new MemoryStream(payload))
            {
                var saved = await storage.SaveAsync("sample.txt", ms);
                Assert.Equal("sample.txt", saved);
            }

            await using (var readStream = await storage.OpenReadAsync("sample.txt"))
            {
                Assert.NotNull(readStream);
                using var copy = new MemoryStream();
                await readStream.CopyToAsync(copy);
                Assert.Equal(payload, copy.ToArray());
            }

            await Assert.ThrowsAsync<InvalidOperationException>(() => storage.SaveAsync("../escape.txt", new MemoryStream(payload)));
            Assert.Null(await storage.OpenReadAsync("../escape.txt"));
            Assert.Null(await storage.OpenReadAsync("sub/file.txt"));
            Assert.Null(await storage.OpenReadAsync("missing.txt"));
        }
        finally
        {
            if (Directory.Exists(tempRoot)) Directory.Delete(tempRoot, recursive: true);
        }
    }

    [Fact]
    public void SmtpOtpDeliveryService_DetectsConfiguration()
    {
        var empty = new ConfigurationBuilder().Build();
        var configured = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Smtp:Host"] = "smtp.example.com",
            ["Smtp:From"] = "noreply@example.com"
        }).Build();

        Assert.False(new SmtpOtpDeliveryService(empty, NullLogger<SmtpOtpDeliveryService>.Instance).IsConfigured);
        Assert.True(new SmtpOtpDeliveryService(configured, NullLogger<SmtpOtpDeliveryService>.Instance).IsConfigured);
    }

    [Fact]
    public void ExtendedValidators_EnforceSchemaRules()
    {
        Assert.False(new MfaLoginVerifyRequestValidator().Validate(new MfaLoginVerifyRequest { ChallengeId = 0, ChallengeToken = "", Code = "12ab" }).IsValid);
        Assert.True(new MfaLoginVerifyRequestValidator().Validate(new MfaLoginVerifyRequest { ChallengeId = 1, ChallengeToken = "tok", Code = "123456" }).IsValid);

        Assert.False(new AcceptTermsRequestValidator().Validate(new AcceptTermsRequest { TermsVersion = "" }).IsValid);
        Assert.True(new AcceptTermsRequestValidator().Validate(new AcceptTermsRequest { TermsVersion = "v1.0" }).IsValid);

        Assert.False(new CreateAnnotationRequestValidator().Validate(new CreateAnnotationRequest { BookId = 1, PageNumber = 0, AnnotationType = "bad" }).IsValid);
        Assert.True(new CreateAnnotationRequestValidator().Validate(new CreateAnnotationRequest { BookId = 1, PageNumber = 5, AnnotationType = "highlight", Color = "#FFD54F" }).IsValid);

        Assert.False(new CreateReviewRequestValidator().Validate(new CreateReviewRequest { Rating = 6, Content = "" }).IsValid);
        Assert.True(new CreateReviewRequestValidator().Validate(new CreateReviewRequest { Rating = 5, Content = "Excellent book" }).IsValid);

        Assert.False(new CreateRubricRequestValidator().Validate(new CreateRubricRequest { SeasonId = 1, CategoryId = 1, StageId = 1, Name = "R", MaxTotalScore = 100, PassingScore = 120 }).IsValid);
        Assert.True(new CreateRubricRequestValidator().Validate(new CreateRubricRequest { SeasonId = 1, CategoryId = 1, StageId = 1, Name = "R", MaxTotalScore = 100, PassingScore = 60 }).IsValid);

        Assert.False(new CreatePollRequestValidator().Validate(new CreatePollRequest { Question = "Book?", Options = [new() { OptionText = "Only one" }] }).IsValid);
        Assert.True(new CreatePollRequestValidator().Validate(new CreatePollRequest { Question = "Book?", Options = [new() { OptionText = "A" }, new() { OptionText = "B" }] }).IsValid);

        Assert.False(new CreateContentReportRequestValidator().Validate(new CreateContentReportRequest { TargetType = "invalid", TargetId = 0, Reason = "" }).IsValid);
        Assert.True(new CreateContentReportRequestValidator().Validate(new CreateContentReportRequest { TargetType = "post", TargetId = 10, Reason = "Spam" }).IsValid);

        Assert.False(new UpdateGovernorateLegacyStatsRequestValidator().Validate(new UpdateGovernorateLegacyStatsRequest { CompletionRate = 101 }).IsValid);
        Assert.True(new UpdateGovernorateLegacyStatsRequestValidator().Validate(new UpdateGovernorateLegacyStatsRequest { CompletionRate = 82.5 }).IsValid);

        Assert.False(new RecoverStreakRequestValidator().Validate(new RecoverStreakRequest { RecoveryReason = "free" }).IsValid);
        Assert.True(new RecoverStreakRequestValidator().Validate(new RecoverStreakRequest { RecoveryReason = "xp_spend" }).IsValid);
    }

    [Fact]
    public async Task ValidationActionFilter_ShortCircuitsInvalidDto_AndPassesValidDto()
    {
        var services = new ServiceCollection();
        services.AddValidatorsFromAssemblyContaining<CreateReviewRequestValidator>();
        var sp = services.BuildServiceProvider();

        var filter = new ValidationActionFilter();

        var badHttp = new DefaultHttpContext { RequestServices = sp };
        var badCtx = new ActionExecutingContext(
            new ActionContext(badHttp, new RouteData(), new ActionDescriptor()),
            [],
            new Dictionary<string, object?> { ["request"] = new CreateReviewRequest { Rating = 9, Content = "" } },
            controller: new object());

        var nextCalled = false;
        await filter.OnActionExecutionAsync(badCtx, () =>
        {
            nextCalled = true;
            return Task.FromResult(new ActionExecutedContext(badCtx, [], new object()));
        });

        Assert.False(nextCalled);
        var badResult = Assert.IsType<BadRequestObjectResult>(badCtx.Result);
        var body = Assert.IsType<ApiResponse>(badResult.Value);
        Assert.False(body.Success);
        Assert.Equal(400, body.StatusCode);

        var okHttp = new DefaultHttpContext { RequestServices = sp };
        var okCtx = new ActionExecutingContext(
            new ActionContext(okHttp, new RouteData(), new ActionDescriptor()),
            [],
            new Dictionary<string, object?> { ["request"] = new CreateReviewRequest { Rating = 4, Content = "Solid read" } },
            controller: new object());

        await filter.OnActionExecutionAsync(okCtx, () =>
        {
            nextCalled = true;
            return Task.FromResult(new ActionExecutedContext(okCtx, [], new object()));
        });

        Assert.True(nextCalled);
        Assert.Null(okCtx.Result);
    }

    [Fact]
    public void QaRegressionValidators_EnforceBookAndCommunityRules()
    {
        var bookValidator = new CreateBookRequestValidator();
        Assert.True(bookValidator.Validate(new CreateBookRequest
        {
            Title = "Valid", Author = "Author", Isbn = "978-977-09-1234-5",
            CoverImageUrl = "https://example.com/cover.jpg", EstimatedHours = 4.5, DifficultyLevel = "intermediate"
        }).IsValid);
        Assert.False(bookValidator.Validate(new CreateBookRequest
        {
            Title = "Bad Url", Author = "Author", CoverImageUrl = "not-a-url"
        }).IsValid);
        Assert.False(bookValidator.Validate(new CreateBookRequest
        {
            Title = "Bad Hours", Author = "Author", EstimatedHours = -2
        }).IsValid);
        Assert.False(bookValidator.Validate(new CreateBookRequest
        {
            Title = "Bad Diff", Author = "Author", DifficultyLevel = "expert"
        }).IsValid);

        var commValidator = new CreateCommunityRequestValidator();
        Assert.False(commValidator.Validate(new CreateCommunityRequest { Name = "Test", JoinRequirement = "INVALID" }).IsValid);
        Assert.True(commValidator.Validate(new CreateCommunityRequest { Name = "Test", JoinRequirement = "moderated" }).IsValid);
        Assert.True(commValidator.Validate(new CreateCommunityRequest { Name = "Test", JoinRequirement = "invite_only" }).IsValid);
    }

    [Fact]
    public void CompetitionBookValidators_EnforceDraftBulkAndQuotaRules()
    {
        var subVal = new CreateBookSubmissionRequestValidator();
        Assert.True(subVal.Validate(new CreateBookSubmissionRequest
        {
            Title = "Draft Book", AuthorName = "Author", PageCount = 150, IsDraft = true, Summary = "", KeyInsights = ""
        }).IsValid);
        Assert.False(subVal.Validate(new CreateBookSubmissionRequest
        {
            Title = "Final Book", AuthorName = "Author", PageCount = 150, IsDraft = false, Summary = "", KeyInsights = ""
        }).IsValid);

        var bulkSubVal = new BulkCreateBookSubmissionsRequestValidator();
        Assert.False(bulkSubVal.Validate(new BulkCreateBookSubmissionsRequest { Items = [] }).IsValid);
        Assert.False(bulkSubVal.Validate(new BulkCreateBookSubmissionsRequest
        {
            Items = Enumerable.Range(1, 101).Select(i => new CreateBookSubmissionRequest
            {
                Title = $"B{i}", AuthorName = "A", PageCount = 100, IsDraft = true
            }).ToList()
        }).IsValid);
        Assert.True(bulkSubVal.Validate(new BulkCreateBookSubmissionsRequest
        {
            Items = Enumerable.Range(1, 100).Select(i => new CreateBookSubmissionRequest
            {
                Title = $"B{i}", AuthorName = "A", PageCount = 100, IsDraft = true
            }).ToList()
        }).IsValid);

        var bulkPortVal = new BulkAddPortfolioItemsRequestValidator();
        Assert.False(bulkPortVal.Validate(new BulkAddPortfolioItemsRequest { Items = [] }).IsValid);
        Assert.False(bulkPortVal.Validate(new BulkAddPortfolioItemsRequest
        {
            Items = Enumerable.Range(1, 101).Select(i => new AddPortfolioItemRequest
            {
                BookId = i, SummaryText = "Valid summary"
            }).ToList()
        }).IsValid);
        Assert.True(bulkPortVal.Validate(new BulkAddPortfolioItemsRequest
        {
            Items = Enumerable.Range(1, 50).Select(i => new AddPortfolioItemRequest
            {
                BookId = i, SummaryText = "Valid summary"
            }).ToList()
        }).IsValid);

        var quotaVal = new UpsertSeasonQuotaRequestValidator();
        Assert.False(quotaVal.Validate(new UpsertSeasonQuotaRequest
        {
            CategoryId = 1, RequiredBooksCount = 30, MaxBooksCount = 20
        }).IsValid);
        Assert.True(quotaVal.Validate(new UpsertSeasonQuotaRequest
        {
            CategoryId = 1, RequiredBooksCount = 30, MaxBooksCount = null
        }).IsValid);
        Assert.True(quotaVal.Validate(new UpsertSeasonQuotaRequest
        {
            CategoryId = 1, RequiredBooksCount = 50, MaxBooksCount = 100
        }).IsValid);

        Assert.False(new AddPortfolioItemRequestValidator().Validate(new AddPortfolioItemRequest { BookId = 1, SummaryText = "" }).IsValid);
        Assert.False(new UpdatePortfolioItemRequestValidator().Validate(new UpdatePortfolioItemRequest { SummaryText = "" }).IsValid);
    }

    [Fact]
    public void GapClosureValidators_EnforceCoordinatorInterestsAndReorderRules()
    {
        Assert.False(new UpdateUserInterestsRequestValidator().Validate(new UpdateUserInterestsRequest { CategoryIds = [1, 2] }).IsValid);
        Assert.False(new UpdateUserInterestsRequestValidator().Validate(new UpdateUserInterestsRequest { CategoryIds = [1, 1, 2] }).IsValid);
        Assert.True(new UpdateUserInterestsRequestValidator().Validate(new UpdateUserInterestsRequest { CategoryIds = [1, 2, 3] }).IsValid);

        Assert.False(new ReorderFavoritesRequestValidator().Validate(new ReorderFavoritesRequest { OrderedBookIds = [] }).IsValid);
        Assert.True(new ReorderFavoritesRequestValidator().Validate(new ReorderFavoritesRequest { OrderedBookIds = [5, 2, 9] }).IsValid);

        Assert.False(new UpdateParticipantStatusRequestValidator().Validate(new UpdateParticipantStatusRequest { AccountStatus = "suspended", Reason = "" }).IsValid);
        Assert.True(new UpdateParticipantStatusRequestValidator().Validate(new UpdateParticipantStatusRequest { AccountStatus = "suspended", Reason = "Integrity review" }).IsValid);
        Assert.True(new UpdateParticipantStatusRequestValidator().Validate(new UpdateParticipantStatusRequest { AccountStatus = "active" }).IsValid);
        Assert.False(new UpdateParticipantStatusRequestValidator().Validate(new UpdateParticipantStatusRequest { AccountStatus = "banned" }).IsValid);

        Assert.False(new NotifyParticipantRequestValidator().Validate(new NotifyParticipantRequest { Title = "", Body = "Hi" }).IsValid);
        Assert.True(new NotifyParticipantRequestValidator().Validate(new NotifyParticipantRequest { Title = "Update", Body = "Welcome" }).IsValid);

        Assert.False(new UpdateSeasonStageRequestValidator().Validate(new UpdateSeasonStageRequest { ExtendDays = 999 }).IsValid);
        Assert.True(new UpdateSeasonStageRequestValidator().Validate(new UpdateSeasonStageRequest { IsLocked = true, ExtendDays = 7 }).IsValid);

        Assert.False(new UpdateParticipantCredentialsRequestValidator().Validate(new UpdateParticipantCredentialsRequest { Email = "not-email" }).IsValid);
        Assert.True(new UpdateParticipantCredentialsRequestValidator().Validate(new UpdateParticipantCredentialsRequest { FullName = "Ahmed", Email = "ahmed@example.com" }).IsValid);
    }

    [Fact]
    public void ReaderMetricsHelper_And_FavoritesValidators_ComputeAuthoritativeMetrics()
    {
        // Tier & XP (9750 -> Diamond, 250 remaining to Legend)
        var tier9750 = ReaderMetricsHelper.ComputeTierProgress(9750);
        Assert.Equal("diamond", tier9750.CurrentTier);
        Assert.Equal("legend", tier9750.NextTier);
        Assert.Equal(250, tier9750.PointsRemainingToNextTier);
        Assert.Equal(250, tier9750.PointsRemainingToLegendary);
        Assert.Equal(93.8, tier9750.ProgressPercent);
        Assert.Equal("legend", ReaderMetricsHelper.ResolveTierCode(10000));

        // Adventure Map at 24 finished books: nodes 1, 10, 30(current), 50(locked), 100(locked)
        var map = ReaderMetricsHelper.ComputeAdventureMap(24, 12);
        Assert.Equal(12, map.StreakDays);
        Assert.Equal(30, map.CurrentTargetBooks);
        Assert.Equal(6, map.BooksRemainingToNextTarget);
        Assert.Equal([1, 10, 30, 50, 100], map.Milestones.Select(m => m.TargetBooks).ToArray());
        Assert.Equal(["completed", "completed", "current", "locked", "locked"], map.Milestones.Select(m => m.State).ToArray());
        Assert.Equal([false, false, false, true, true], map.Milestones.Select(m => m.IsLocked).ToArray());

        // Reader DNA largest-remainder sums to 100 exactly
        var dna3 = ReaderMetricsHelper.ComputeLargestRemainderPercentages([
            (1, "Literature", "الأدب", 1),
            (2, "Science", "العلوم", 1),
            (3, "History", "التاريخ", 1)
        ]);
        Assert.Equal(100, dna3.Sum(c => (int)c.Percentage));
        Assert.Empty(ReaderMetricsHelper.ComputeLargestRemainderPercentages([]));

        // Africa/Cairo midnight rollover: 2026-12-30T22:30:00Z -> 2026-12-31 in Cairo (UTC+2)
        var cairoDate = ReaderMetricsHelper.GetCairoToday(new DateTime(2026, 12, 30, 22, 30, 0, DateTimeKind.Utc));
        Assert.Equal(new DateOnly(2026, 12, 31), cairoDate);

        // 16-week heatmap always produces 112 contiguous days
        var hm = ReaderMetricsHelper.Build16WeekHeatmap([
            new UserDailyActivity { ActivityDate = cairoDate, MinutesRead = 65, PagesRead = 40 }
        ], cairoDate, 153.0);
        Assert.Equal(112, hm.Days.Count);
        Assert.Equal(1, hm.TotalActiveDays);
        Assert.Equal(4, hm.Days[^1].IntensityLevel);
        Assert.Equal(153.0, hm.HoursThisYear);

        // Favorites validators reject duplicates & non-positive move ranks
        Assert.False(new ReorderFavoritesRequestValidator().Validate(new ReorderFavoritesRequest { OrderedBookIds = [1, 1, 2] }).IsValid);
        Assert.True(new ReorderFavoritesRequestValidator().Validate(new ReorderFavoritesRequest { ExpectedVersion = 3, OrderedBookIds = [3, 1, 2] }).IsValid);
        Assert.False(new MoveFavoriteRequestValidator().Validate(new MoveFavoriteRequest { ExpectedVersion = 1, BookId = 5, ToRank = 0 }).IsValid);
        Assert.True(new MoveFavoriteRequestValidator().Validate(new MoveFavoriteRequest { ExpectedVersion = 1, BookId = 5, ToRank = 2 }).IsValid);
    }

    [Fact]
    public void HomeLibraryHelper_ComputesLabelsCountdownsFiltersAndRankings()
    {
        // Compact read count labels
        Assert.Equal("0", HomeLibraryHelper.FormatCompactCount(-5));
        Assert.Equal("999", HomeLibraryHelper.FormatCompactCount(999));
        Assert.Equal("1K", HomeLibraryHelper.FormatCompactCount(1000));
        Assert.Equal("8.5K", HomeLibraryHelper.FormatCompactCount(8500));
        Assert.Equal("12K", HomeLibraryHelper.FormatCompactCount(12000));
        Assert.Equal("1.5M", HomeLibraryHelper.FormatCompactCount(1_500_000));

        // Server-clock countdown
        var now = new DateTime(2026, 9, 2, 12, 0, 0, DateTimeKind.Utc);
        Assert.Equal(43, HomeLibraryHelper.ComputeDaysRemaining(now.AddDays(42.5), now));
        Assert.Equal(0, HomeLibraryHelper.ComputeDaysRemaining(now.AddHours(-1), now));

        // Active filter badge count
        Assert.Equal(0, HomeLibraryHelper.ComputeActiveFilterCount(null, null, null, null, null, null, null, null, null, null, null, null));
        Assert.Equal(2, HomeLibraryHelper.ComputeActiveFilterCount("cairo", null, 3, null, null, null, null, null, null, null, null, null));
        Assert.Equal(4, HomeLibraryHelper.ComputeActiveFilterCount(null, "history", null, 4.0, 100, 500, null, null, "ar", null, null, null));

        // Governorate rankings, trend arrows, gap to next rank
        var rows = new List<GovernorateStatsSummaryDto>
        {
            new() { GovernorateId = 1, Name = "Cairo", BooksSubmittedTotal = 100, RegisteredParticipants = 50 },
            new() { GovernorateId = 2, Name = "Alex", BooksSubmittedTotal = 80, RegisteredParticipants = 40 },
            new() { GovernorateId = 3, Name = "Giza", BooksSubmittedTotal = 40, RegisteredParticipants = 20 }
        };
        var prev = new Dictionary<long, int> { [1] = 2, [2] = 1, [3] = 3 };
        HomeLibraryHelper.ApplyGovernorateRankings(rows, prev);

        var cairo = rows.First(r => r.GovernorateId == 1);
        Assert.Equal(1, cairo.RankPosition);
        Assert.Equal("up", cairo.TrendDirection);
        Assert.Equal(1, cairo.TrendDelta);
        Assert.Equal(0, cairo.PointsToNextRank);
        Assert.Equal(100.0, cairo.NextRankProgressPercent);

        var alex = rows.First(r => r.GovernorateId == 2);
        Assert.Equal(2, alex.RankPosition);
        Assert.Equal("down", alex.TrendDirection);
        Assert.Equal(-1, alex.TrendDelta);
        Assert.Equal(20, alex.PointsToNextRank);
        Assert.Equal(80.0, alex.NextRankProgressPercent);

        var giza = rows.First(r => r.GovernorateId == 3);
        Assert.Equal(3, giza.RankPosition);
        Assert.Equal("flat", giza.TrendDirection);
        Assert.Equal(0, giza.TrendDelta);
        Assert.Equal(40, giza.PointsToNextRank);
        Assert.Equal(50.0, giza.NextRankProgressPercent);
    }

    [Fact]
    public void SocialLookupHelper_And_PostValidators_WorkCorrectly()
    {
        // Arabic labels
        Assert.Equal("متوسط", SocialLookupHelper.GetDifficultyLabelAr("intermediate"));
        Assert.Equal("ملهم", SocialLookupHelper.GetMoodLabelAr("inspiring"));
        Assert.Null(SocialLookupHelper.GetMoodLabelAr("unknown"));

        // Trending threshold
        Assert.False(SocialLookupHelper.ComputeIsPostTrending(false, 5, 10));
        Assert.True(SocialLookupHelper.ComputeIsPostTrending(false, 12, 8));
        Assert.True(SocialLookupHelper.ComputeIsPostTrending(true, 0, 0));

        // Tag normalization (strips #, lowercases, deduplicates, caps at 10)
        var tags = SocialLookupHelper.NormalizeTagNames(["#سياسة", " فكر ", "سياسة", "   ", "#Demo", "demo"]);
        Assert.Equal(["سياسة", "فكر", "demo"], tags);

        // Nested comment tree
        var now = DateTime.UtcNow;
        var flat = new List<DiscussionThread>
        {
            new() { Id = 1, PostId = 10, UserId = 100, Content = "Root", LikeCount = 3, CreatedAt = now },
            new() { Id = 2, PostId = 10, UserId = 101, ParentThreadId = 1, Content = "Reply", LikeCount = 1, CreatedAt = now.AddMinutes(1) }
        };
        var authors = new Dictionary<long, PublicAuthorCardDto>
        {
            [100] = new() { UserId = 100, Username = "a", DisplayName = "Nora" },
            [101] = new() { UserId = 101, Username = "b", DisplayName = "Tarek" }
        };
        var tree = SocialLookupHelper.BuildThreadTree(flat, authors, new Dictionary<long, short> { [1] = 1 }, viewerId: 101, isStaff: false);
        Assert.Single(tree);
        Assert.True(tree[0].IsLikedByMe);
        Assert.False(tree[0].CanDelete);
        Assert.Single(tree[0].Replies);
        Assert.Equal("Tarek", tree[0].Replies[0].Author.DisplayName);
        Assert.True(tree[0].Replies[0].CanDelete);

        // Post validators
        var createVal = new CreateCommunityPostRequestValidator();
        Assert.True(createVal.Validate(new CreateCommunityPostRequest
        {
            Content = "Great book!",
            Visibility = "public",
            MoodTag = "inspiring",
            LinkUrl = "https://example.com/article",
            TagNames = ["#سياسة", "#فكر"]
        }).IsValid);
        Assert.False(createVal.Validate(new CreateCommunityPostRequest { Content = "Bad", Visibility = "secret" }).IsValid);
        Assert.False(createVal.Validate(new CreateCommunityPostRequest { Content = "Bad", MoodTag = "angry" }).IsValid);
        Assert.False(createVal.Validate(new CreateCommunityPostRequest { Content = "Bad", LinkUrl = "javascript:alert(1)" }).IsValid);
        Assert.False(createVal.Validate(new CreateCommunityPostRequest
        {
            Content = "Too many tags",
            TagNames = Enumerable.Range(1, 11).Select(i => $"tag{i}").ToList()
        }).IsValid);

        var updateVal = new UpdateCommunityPostRequestValidator();
        Assert.True(updateVal.Validate(new UpdateCommunityPostRequest { Visibility = "followers", MoodTag = "academic" }).IsValid);
        Assert.False(updateVal.Validate(new UpdateCommunityPostRequest { Visibility = "invalid" }).IsValid);
    }

    [Fact]
    public void OnboardingHelper_And_SelectCategoryValidator_WorkCorrectly()
    {
        Assert.Equal("choose_category", OnboardingHelper.ResolveNextStep(null, 0, false));
        Assert.Equal("choose_category", OnboardingHelper.ResolveNextStep(null, 5, true));
        Assert.Equal("choose_interests", OnboardingHelper.ResolveNextStep(1, 0, false));
        Assert.Equal("choose_interests", OnboardingHelper.ResolveNextStep(1, 2, false));
        Assert.Equal("complete", OnboardingHelper.ResolveNextStep(1, 3, false));
        Assert.Equal("complete", OnboardingHelper.ResolveNextStep(1, 0, true));

        Assert.False(OnboardingHelper.IsCompleted(1, 2, false));
        Assert.True(OnboardingHelper.IsCompleted(1, 3, false));
        Assert.True(OnboardingHelper.IsCompleted(1, 0, true));

        Assert.Equal("قريباً", OnboardingHelper.FormatArabicBookCountLabel(0));
        Assert.Equal("كتاب واحد", OnboardingHelper.FormatArabicBookCountLabel(1));
        Assert.Equal("كتابان", OnboardingHelper.FormatArabicBookCountLabel(2));
        Assert.Equal("5 كتب", OnboardingHelper.FormatArabicBookCountLabel(5));
        Assert.Equal("25 كتاب", OnboardingHelper.FormatArabicBookCountLabel(25));

        var catVal = new SelectCategoryRequestValidator();
        Assert.False(catVal.Validate(new SelectCategoryRequest { CategoryId = 0 }).IsValid);
        Assert.True(catVal.Validate(new SelectCategoryRequest { CategoryId = 2 }).IsValid);
    }

    [Fact]
    public void CommunityMessageValidators_EnforceTypePayloadAndReactions()
    {
        var msgVal = new CreateCommunityMessageRequestValidator();
        Assert.False(msgVal.Validate(new CreateCommunityMessageRequest { MessageType = "invalid", Content = "hi" }).IsValid);
        Assert.False(msgVal.Validate(new CreateCommunityMessageRequest { MessageType = "text", Content = "   " }).IsValid);
        Assert.False(msgVal.Validate(new CreateCommunityMessageRequest { MessageType = "progress_share", BookId = 5, ProgressPercent = 120 }).IsValid);
        Assert.False(msgVal.Validate(new CreateCommunityMessageRequest { MessageType = "progress_share", BookId = 5, PagesRead = -1 }).IsValid);
        Assert.True(msgVal.Validate(new CreateCommunityMessageRequest { MessageType = "text", Content = "Hello community!" }).IsValid);
        Assert.True(msgVal.Validate(new CreateCommunityMessageRequest { MessageType = "progress_share", BookId = 5, ProgressPercent = 72, PagesRead = 140 }).IsValid);
        Assert.True(msgVal.Validate(new CreateCommunityMessageRequest { MessageType = "quote", QuoteId = 1 }).IsValid);

        var rxVal = new ReactCommunityMessageRequestValidator();
        Assert.False(rxVal.Validate(new ReactCommunityMessageRequest { ReactionType = "angry" }).IsValid);
        Assert.True(rxVal.Validate(new ReactCommunityMessageRequest { ReactionType = "fire" }).IsValid);
        Assert.True(rxVal.Validate(new ReactCommunityMessageRequest { ReactionType = "love" }).IsValid);
        Assert.True(rxVal.Validate(new ReactCommunityMessageRequest { ReactionType = "sparkle" }).IsValid);
    }

    [Fact]
    public void WinnersHelper_ComputesProgressRingLabelsAndDivisions()
    {
        // Matches Figma hero card: 67/100 Gold -> 33 remaining to Diamond
        var p67 = WinnersHelper.ComputeBookTierProgress(67, 100, myRank: 1);
        Assert.Equal("gold", p67.CurrentTier);
        Assert.Equal("المستوى الذهبي", p67.CurrentTierLabelAr);
        Assert.Equal("diamond", p67.NextTier);
        Assert.Equal(33, p67.BooksRemainingToNextTier);
        Assert.Equal(67.0, p67.ProgressPercent);
        Assert.Equal(1, p67.MyRankPosition);

        var p100 = WinnersHelper.ComputeBookTierProgress(100, 100);
        Assert.Equal("diamond", p100.CurrentTier);
        Assert.Null(p100.NextTier);
        Assert.Equal(0, p100.BooksRemainingToNextTier);

        var p5 = WinnersHelper.ComputeBookTierProgress(5, 100);
        Assert.Equal("beginner", p5.CurrentTier);
        Assert.Equal(10, p5.TargetBooks);
        Assert.Equal(5, p5.BooksRemainingToNextTier);

        Assert.Equal("01", WinnersHelper.FormatRankLabel(1));
        Assert.Equal("03", WinnersHelper.FormatRankLabel(3));
        Assert.Equal("12", WinnersHelper.FormatRankLabel(12));
        Assert.Equal("100 كتاب", WinnersHelper.FormatBooksCountLabel(100));

        Assert.Equal("regular", WinnersHelper.NormalizeDivisionQuery(null));
        Assert.Equal("azhar", WinnersHelper.NormalizeDivisionQuery("AZHAR"));
        Assert.Throws<InvalidOperationException>(() => WinnersHelper.NormalizeDivisionQuery("vip"));
    }

    [Fact]
    public void GovernoratesHubHelper_ComputesTiersCompletionGapAndContribution()
    {
        Assert.Equal((1, "ممتاز", "teal"), GovernoratesHubHelper.ClassifyHeatmapTier(900, 1000));
        Assert.Equal((2, "جيد جداً", "green"), GovernoratesHubHelper.ClassifyHeatmapTier(600, 1000));
        Assert.Equal((3, "جيد", "yellow"), GovernoratesHubHelper.ClassifyHeatmapTier(300, 1000));
        Assert.Equal((4, "متوسط", "orange"), GovernoratesHubHelper.ClassifyHeatmapTier(100, 1000));

        Assert.Equal(0.0, GovernoratesHubHelper.ComputeCompletionRate(0, 0));
        Assert.Equal(95.0, GovernoratesHubHelper.ComputeCompletionRate(950, 1000));

        var (pct1, behind1, msg1) = GovernoratesHubHelper.ComputeGapToFirst(1, 500, 500, "الجيزة");
        Assert.Equal(100.0, pct1);
        Assert.Equal(0, behind1);
        Assert.Contains("المركز الأول", msg1);

        var (pct2, behind2, msg2) = GovernoratesHubHelper.ComputeGapToFirst(2, 420, 500, "الجيزة");
        Assert.Equal(84.0, pct2);
        Assert.Equal(80, behind2);
        Assert.Contains("الجيزة", msg2);

        var contrib = GovernoratesHubHelper.ComputeContribution(12, 12000, "القاهرة");
        Assert.Equal(0.1, contrib.ContributionPercent);
        Assert.Contains("القاهرة", contrib.ContributionMessageAr);
    }

    [Fact]
    public void ComplaintsHelper_And_Validators_EnforceSlaTimelineAndRules()
    {
        // Thu 2026-10-01 + 1 Egypt business day skips Fri/Sat -> Sun 2026-10-04
        var thu = new DateTime(2026, 10, 1, 10, 0, 0, DateTimeKind.Utc);
        Assert.Equal(DayOfWeek.Sunday, ComplaintsHelper.AddEgyptBusinessDays(thu, 1).DayOfWeek);
        // Thu + 5 business days -> Thu 2026-10-08
        Assert.Equal(new DateTime(2026, 10, 8, 10, 0, 0, DateTimeKind.Utc), ComplaintsHelper.AddEgyptBusinessDays(thu, 5));

        // Labels & filters
        Assert.Equal("قيد المراجعة", ComplaintsHelper.GetStatusLabelAr("under_review"));
        Assert.Equal("مهم", ComplaintsHelper.GetPriorityLabelAr("important"));
        Assert.Equal("مشكلة تقنية", ComplaintsHelper.GetComplaintTypeLabelAr("technical"));
        Assert.Equal("open", ComplaintsHelper.NormalizeFilter(" OPEN "));
        Assert.Throws<ArgumentException>(() => ComplaintsHelper.NormalizeFilter("archived"));

        // Empty follow-up messages
        Assert.Equal(ComplaintsHelper.DefaultUnassignedEmptyMessageAr, ComplaintsHelper.BuildEmptyFollowUpMessage(false, true));
        Assert.Equal(ComplaintsHelper.DefaultAssignedEmptyMessageAr, ComplaintsHelper.BuildEmptyFollowUpMessage(false, false));
        Assert.Null(ComplaintsHelper.BuildEmptyFollowUpMessage(true, true));

        // 4-step timeline: open unassigned -> submitted done, received current
        var openC = new Complaint { Id = 1, UserId = 10, Status = "open", CreatedAt = thu, UpdatedAt = thu };
        var openSteps = ComplaintsHelper.BuildTimeline(openC, []);
        Assert.Equal(4, openSteps.Count);
        Assert.True(openSteps[0].IsCompleted);
        Assert.True(openSteps[1].IsCurrent);
        Assert.False(openSteps[2].IsCompleted);
        Assert.False(openSteps[3].IsCompleted);

        // Under review with staff reply -> submitted & received done, under_review current
        var reviewC = new Complaint { Id = 2, UserId = 10, Status = "under_review", AssignedCoordinatorId = 99, CreatedAt = thu, UpdatedAt = thu.AddHours(2) };
        var reviewSteps = ComplaintsHelper.BuildTimeline(reviewC, [
            new ComplaintUpdate { AuthorUserId = 99, StatusSnapshot = "under_review", CreatedAt = thu.AddMinutes(30) }
        ]);
        Assert.True(reviewSteps[0].IsCompleted);
        Assert.True(reviewSteps[1].IsCompleted);
        Assert.True(reviewSteps[2].IsCurrent);
        Assert.False(reviewSteps[3].IsCompleted);

        // Resolved -> all 4 done
        var doneC = new Complaint { Id = 3, UserId = 10, Status = "resolved", ResolvedAt = thu.AddDays(1), OfficialResolutionDecision = "Fixed", CreatedAt = thu, UpdatedAt = thu.AddDays(1) };
        Assert.All(ComplaintsHelper.BuildTimeline(doneC, []), s => Assert.True(s.IsCompleted));

        // Filename fallback
        Assert.Equal("screenshot_error.png", ComplaintsHelper.ExtractFileName(new Asset { AltText = "screenshot_error.png", Url = "/api/files/1/content?ref=abc.png" }));
        Assert.Equal("abc.png", ComplaintsHelper.ExtractFileName(new Asset { Url = "/api/files/1/content?ref=abc.png" }));

        // Validators
        Assert.False(new CreateComplaintRequestValidator().Validate(new CreateComplaintRequest
        {
            ComplaintType = "technical", Priority = "important", Subject = "S", Description = "D", AttachmentAssetId = 0
        }).IsValid);
        Assert.False(new ReplyComplaintRequestValidator().Validate(new ReplyComplaintRequest { Message = "" }).IsValid);
        Assert.False(new ReplyComplaintRequestValidator().Validate(new ReplyComplaintRequest { Message = "Hi", Status = "invalid" }).IsValid);
        Assert.True(new ReplyComplaintRequestValidator().Validate(new ReplyComplaintRequest { Message = "Investigating", Status = "in_progress" }).IsValid);
        Assert.False(new EscalateComplaintRequestValidator().Validate(new EscalateComplaintRequest { AssignedCoordinatorId = -1 }).IsValid);
        Assert.True(new EscalateComplaintRequestValidator().Validate(new EscalateComplaintRequest()).IsValid);
        Assert.False(new CloseComplaintRequestValidator().Validate(new CloseComplaintRequest { Message = "Done", Status = "open" }).IsValid);
        Assert.True(new CloseComplaintRequestValidator().Validate(new CloseComplaintRequest { Message = "Resolved", Status = "resolved" }).IsValid);
    }
}
