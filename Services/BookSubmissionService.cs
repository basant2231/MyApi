using Microsoft.EntityFrameworkCore;
using MyApi.Data;
using MyApi.Models;
using MyApi.Models.DTOs;

namespace MyApi.Services;

public sealed class DuplicateSubmissionException(string message) : Exception(message);

public interface IBookSubmissionService
{
    Task<BookSubmissionResponse> SubmitAsync(CreateBookSubmissionRequest request, long userId);
    Task<BulkOperationResultResponse<BookSubmissionResponse>> BulkSubmitAsync(BulkCreateBookSubmissionsRequest request, long userId);
    Task<BookSubmissionResponse> SubmitDraftAsync(long submissionId, long userId);
    Task<BookSubmissionResponse> UpdateAsync(long submissionId, UpdateBookSubmissionRequest request, long userId);
    Task DeleteAsync(long submissionId, long userId);
    Task<BookSubmissionResponse> GetByIdAsync(long submissionId, long userId, bool isStaff);
    Task<PaginatedResponse<BookSubmissionResponse>> GetMySubmissionsAsync(
        long userId,
        int page = 1,
        int pageSize = 20,
        string? search = null,
        long? categoryId = null,
        string? status = null,
        DateOnly? fromDate = null,
        DateOnly? toDate = null,
        string? sortBy = null,
        bool descending = true);
    Task<List<BookSubmissionResponse>> GetQueueAsync(string? status);
    Task<BookSubmissionResponse> ReviewAsync(long submissionId, ReviewBookSubmissionRequest request, long reviewerId);
}

public class BookSubmissionService : IBookSubmissionService
{
    private readonly AppDbContext _db;

    public BookSubmissionService(AppDbContext db) => _db = db;

    public async Task<BookSubmissionResponse> SubmitAsync(CreateBookSubmissionRequest request, long userId)
    {
        var title = request.Title.Trim();
        var authorName = request.AuthorName.Trim();
        var summary = request.Summary?.Trim() ?? string.Empty;
        var keyInsights = request.KeyInsights?.Trim() ?? string.Empty;
        var wordCount = CountWords(summary);

        if (request.CategoryId.HasValue && !await _db.Categories.AnyAsync(c => c.Id == request.CategoryId.Value))
            throw new InvalidOperationException("Selected category does not exist.");

        var (seasonId, quota) = await ValidateRuleContextAsync(userId, request.SeasonId, request.IsDraft, wordCount, incomingCount: 1);

        var titleLower = title.ToLowerInvariant();
        var authorLower = authorName.ToLowerInvariant();
        var dup = await _db.BookSubmissions.AnyAsync(s =>
            s.UserId == userId &&
            !s.IsDeleted &&
            s.SubmissionStatus != "rejected" &&
            s.Title.ToLower() == titleLower &&
            s.AuthorName.ToLower() == authorLower);
        if (dup)
            throw new DuplicateSubmissionException($"You have already submitted '{title}' by '{authorName}'.");

        var submission = new BookSubmission
        {
            UserId = userId,
            CategoryId = request.CategoryId,
            SeasonId = seasonId,
            Title = title,
            AuthorName = authorName,
            Publisher = string.IsNullOrWhiteSpace(request.Publisher) ? null : request.Publisher.Trim(),
            PublishedYear = request.PublishedYear,
            PageCount = request.PageCount,
            ReadingCompletedAt = request.ReadingCompletedAt,
            Summary = summary,
            KeyInsights = keyInsights,
            SummaryWordCount = wordCount,
            SubmissionStatus = request.IsDraft ? "draft" : "pending",
            IsDeleted = false,
            SubmittedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        await AttachAssetsAsync(submission, request.FrontCoverAssetId, request.FrontCoverUrl, request.CopyrightPageAssetId, request.CopyrightPageUrl, userId);

        _db.BookSubmissions.Add(submission);
        await _db.SaveChangesAsync();

        return await GetByIdAsync(submission.Id, userId, isStaff: false);
    }

    public async Task<BulkOperationResultResponse<BookSubmissionResponse>> BulkSubmitAsync(BulkCreateBookSubmissionsRequest request, long userId)
    {
        var result = new BulkOperationResultResponse<BookSubmissionResponse>
        {
            RequestedCount = request.Items.Count
        };

        // Batch-load reference data once to avoid N+1 round trips
        var catIds = request.Items.Where(i => i.CategoryId.HasValue).Select(i => i.CategoryId!.Value).Distinct().ToList();
        var validCategories = catIds.Count == 0
            ? new HashSet<long>()
            : (await _db.Categories.AsNoTracking().Where(c => catIds.Contains(c.Id)).Select(c => c.Id).ToListAsync()).ToHashSet();

        var existingKeys = (await _db.BookSubmissions.AsNoTracking()
                .Where(s => s.UserId == userId && !s.IsDeleted && s.SubmissionStatus != "rejected")
                .Select(s => new { s.Title, s.AuthorName })
                .ToListAsync())
            .Select(x => NormalizeKey(x.Title, x.AuthorName))
            .ToHashSet();

        var (activeSeasonId, quota) = await ResolveQuotaContextAsync(userId, request.Items.FirstOrDefault()?.SeasonId);
        var currentActiveCount = existingKeys.Count;
        var seenInBatch = new HashSet<string>();
        var toInsert = new List<(int Index, BookSubmission Entity)>();

        await using var tx = await _db.Database.BeginTransactionAsync();

        for (var i = 0; i < request.Items.Count; i++)
        {
            var item = request.Items[i];
            var title = item.Title?.Trim() ?? string.Empty;
            var author = item.AuthorName?.Trim() ?? string.Empty;
            var summary = item.Summary?.Trim() ?? string.Empty;
            var insights = item.KeyInsights?.Trim() ?? string.Empty;
            var words = CountWords(summary);
            var key = NormalizeKey(title, author);

            string? error = null;
            if (item.CategoryId.HasValue && !validCategories.Contains(item.CategoryId.Value))
                error = $"Category {item.CategoryId.Value} does not exist.";
            else if (existingKeys.Contains(key))
                error = $"Duplicate submission: '{title}' by '{author}' already exists.";
            else if (!seenInBatch.Add(key))
                error = $"Duplicate inside batch: '{title}' by '{author}'.";
            else if (!item.IsDraft && quota is not null)
            {
                if (quota.SeasonClosedReason is not null)
                    error = quota.SeasonClosedReason;
                else if (quota.MinSummaryWordCount > 0 && words < quota.MinSummaryWordCount)
                    error = $"Summary has {words} words; minimum required is {quota.MinSummaryWordCount}.";
                else if (quota.MaxBooksCount.HasValue && currentActiveCount + toInsert.Count >= quota.MaxBooksCount.Value)
                    error = $"Maximum allowed books ({quota.MaxBooksCount.Value}) reached for your category.";
            }

            if (error is not null)
            {
                result.Errors.Add(new BulkItemError { Index = i, Reference = title, Error = error });
                continue;
            }

            var entity = new BookSubmission
            {
                UserId = userId,
                CategoryId = item.CategoryId,
                SeasonId = item.SeasonId ?? activeSeasonId,
                Title = title,
                AuthorName = author,
                Publisher = string.IsNullOrWhiteSpace(item.Publisher) ? null : item.Publisher.Trim(),
                PublishedYear = item.PublishedYear,
                PageCount = item.PageCount,
                ReadingCompletedAt = item.ReadingCompletedAt,
                Summary = summary,
                KeyInsights = insights,
                SummaryWordCount = words,
                SubmissionStatus = item.IsDraft ? "draft" : "pending",
                IsDeleted = false,
                SubmittedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };
            await AttachAssetsAsync(entity, item.FrontCoverAssetId, item.FrontCoverUrl, item.CopyrightPageAssetId, item.CopyrightPageUrl, userId);
            toInsert.Add((i, entity));
        }

        if (request.AllOrNothing && result.Errors.Count > 0)
        {
            await tx.RollbackAsync();
            result.FailedCount = result.Errors.Count;
            return result;
        }

        if (toInsert.Count > 0)
        {
            _db.BookSubmissions.AddRange(toInsert.Select(x => x.Entity));
            await _db.SaveChangesAsync();
            await tx.CommitAsync();

            var catMap = validCategories.Count == 0
                ? new Dictionary<long, (string Name, string? NameAr)>()
                : await _db.Categories.AsNoTracking()
                    .Where(c => validCategories.Contains(c.Id))
                    .ToDictionaryAsync(c => c.Id, c => (c.Name, c.NameAr));

            result.Created = toInsert.Select(x => Map(x.Entity, catMap)).ToList();
        }
        else
        {
            await tx.CommitAsync();
        }

        result.CreatedCount = result.Created.Count;
        result.FailedCount = result.Errors.Count;
        return result;
    }

    public async Task<BookSubmissionResponse> SubmitDraftAsync(long submissionId, long userId)
    {
        var sub = await _db.BookSubmissions
            .Include(s => s.Category)
            .Include(s => s.Assets).ThenInclude(a => a.Asset)
            .FirstOrDefaultAsync(s => s.Id == submissionId && !s.IsDeleted)
            ?? throw new KeyNotFoundException("Book submission not found.");

        if (sub.UserId != userId)
            throw new UnauthorizedAccessException("You can only submit your own book submissions.");

        if (sub.SubmissionStatus != "draft")
            throw new InvalidOperationException($"Only draft submissions can be submitted (current status: '{sub.SubmissionStatus}').");

        if (string.IsNullOrWhiteSpace(sub.Summary))
            throw new InvalidOperationException("Summary is required before submitting.");
        if (string.IsNullOrWhiteSpace(sub.KeyInsights))
            throw new InvalidOperationException("KeyInsights is required before submitting.");

        await ValidateRuleContextAsync(userId, sub.SeasonId, isDraft: false, sub.SummaryWordCount, incomingCount: 0);

        sub.SubmissionStatus = "pending";
        sub.SubmittedAt = DateTime.UtcNow;
        sub.Version++;
        sub.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();

        return Map(sub);
    }

    public async Task<BookSubmissionResponse> UpdateAsync(long submissionId, UpdateBookSubmissionRequest request, long userId)
    {
        var sub = await _db.BookSubmissions
            .Include(s => s.Category)
            .Include(s => s.Assets).ThenInclude(a => a.Asset)
            .FirstOrDefaultAsync(s => s.Id == submissionId && !s.IsDeleted)
            ?? throw new KeyNotFoundException("Book submission not found.");

        if (sub.UserId != userId)
            throw new UnauthorizedAccessException("You can only edit your own book submissions.");

        if (sub.SubmissionStatus is not ("draft" or "rejected"))
            throw new InvalidOperationException($"Submissions with status '{sub.SubmissionStatus}' cannot be edited.");

        if (request.Title is not null) sub.Title = request.Title.Trim();
        if (request.AuthorName is not null) sub.AuthorName = request.AuthorName.Trim();
        if (request.Publisher is not null) sub.Publisher = string.IsNullOrWhiteSpace(request.Publisher) ? null : request.Publisher.Trim();
        if (request.PublishedYear.HasValue) sub.PublishedYear = request.PublishedYear;
        if (request.PageCount.HasValue) sub.PageCount = request.PageCount.Value;
        if (request.ReadingCompletedAt.HasValue) sub.ReadingCompletedAt = request.ReadingCompletedAt;
        if (request.Summary is not null)
        {
            sub.Summary = request.Summary.Trim();
            sub.SummaryWordCount = CountWords(sub.Summary);
        }
        if (request.KeyInsights is not null) sub.KeyInsights = request.KeyInsights.Trim();
        if (request.CategoryId.HasValue)
        {
            if (!await _db.Categories.AnyAsync(c => c.Id == request.CategoryId.Value))
                throw new InvalidOperationException("Selected category does not exist.");
            sub.CategoryId = request.CategoryId;
        }

        // Duplicate check if title/author changed
        var titleLower = sub.Title.ToLowerInvariant();
        var authorLower = sub.AuthorName.ToLowerInvariant();
        var dup = await _db.BookSubmissions.AnyAsync(s =>
            s.Id != sub.Id &&
            s.UserId == userId &&
            !s.IsDeleted &&
            s.SubmissionStatus != "rejected" &&
            s.Title.ToLower() == titleLower &&
            s.AuthorName.ToLower() == authorLower);
        if (dup)
            throw new DuplicateSubmissionException($"You already have another submission titled '{sub.Title}' by '{sub.AuthorName}'.");

        if (request.IsDraft == false)
        {
            if (string.IsNullOrWhiteSpace(sub.Summary))
                throw new InvalidOperationException("Summary is required before submitting.");
            if (string.IsNullOrWhiteSpace(sub.KeyInsights))
                throw new InvalidOperationException("KeyInsights is required before submitting.");
            await ValidateRuleContextAsync(userId, sub.SeasonId, isDraft: false, sub.SummaryWordCount, incomingCount: sub.SubmissionStatus == "rejected" ? 1 : 0);
            sub.SubmissionStatus = "pending";
            sub.RejectionReason = null;
            sub.SubmittedAt = DateTime.UtcNow;
        }

        await AttachAssetsAsync(sub, request.FrontCoverAssetId, request.FrontCoverUrl, request.CopyrightPageAssetId, request.CopyrightPageUrl, userId);

        sub.Version++;
        sub.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();

        return await GetByIdAsync(sub.Id, userId, isStaff: false);
    }

    public async Task DeleteAsync(long submissionId, long userId)
    {
        var sub = await _db.BookSubmissions.FirstOrDefaultAsync(s => s.Id == submissionId && !s.IsDeleted)
            ?? throw new KeyNotFoundException("Book submission not found.");

        if (sub.UserId != userId)
            throw new UnauthorizedAccessException("You can only delete your own book submissions.");

        if (sub.SubmissionStatus == "approved")
            throw new InvalidOperationException("Approved book submissions cannot be deleted.");

        sub.IsDeleted = true;
        sub.Version++;
        sub.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();
    }

    public async Task<BookSubmissionResponse> GetByIdAsync(long submissionId, long userId, bool isStaff)
    {
        var row = await _db.BookSubmissions.AsNoTracking()
            .Include(s => s.Category)
            .Include(s => s.Assets).ThenInclude(a => a.Asset)
            .FirstOrDefaultAsync(s => s.Id == submissionId && !s.IsDeleted)
            ?? throw new KeyNotFoundException("Book submission not found.");

        if (row.UserId != userId && !isStaff)
            throw new KeyNotFoundException("Book submission not found.");

        return Map(row);
    }

    public async Task<PaginatedResponse<BookSubmissionResponse>> GetMySubmissionsAsync(
        long userId,
        int page = 1,
        int pageSize = 20,
        string? search = null,
        long? categoryId = null,
        string? status = null,
        DateOnly? fromDate = null,
        DateOnly? toDate = null,
        string? sortBy = null,
        bool descending = true)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 100);

        var query = _db.BookSubmissions.AsNoTracking()
            .Include(s => s.Category)
            .Include(s => s.Assets).ThenInclude(a => a.Asset)
            .Where(s => s.UserId == userId && !s.IsDeleted);

        if (!string.IsNullOrWhiteSpace(search))
        {
            var pattern = $"%{search.Trim()}%";
            query = query.Where(s =>
                EF.Functions.ILike(s.Title, pattern) ||
                EF.Functions.ILike(s.AuthorName, pattern) ||
                (s.Publisher != null && EF.Functions.ILike(s.Publisher, pattern)));
        }

        if (categoryId.HasValue)
            query = query.Where(s => s.CategoryId == categoryId.Value);

        if (!string.IsNullOrWhiteSpace(status))
            query = query.Where(s => s.SubmissionStatus == status.Trim().ToLowerInvariant());

        if (fromDate.HasValue)
        {
            var fromUtc = fromDate.Value.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
            query = query.Where(s => (s.ReadingCompletedAt != null && s.ReadingCompletedAt >= fromDate.Value) ||
                                     (s.ReadingCompletedAt == null && s.SubmittedAt >= fromUtc));
        }

        if (toDate.HasValue)
        {
            var toUtc = toDate.Value.ToDateTime(TimeOnly.MaxValue, DateTimeKind.Utc);
            query = query.Where(s => (s.ReadingCompletedAt != null && s.ReadingCompletedAt <= toDate.Value) ||
                                     (s.ReadingCompletedAt == null && s.SubmittedAt <= toUtc));
        }

        query = (sortBy?.Trim().ToLowerInvariant()) switch
        {
            "oldest" => query.OrderBy(s => s.SubmittedAt),
            "title" => descending ? query.OrderByDescending(s => s.Title) : query.OrderBy(s => s.Title),
            "pagecount" => descending ? query.OrderByDescending(s => s.PageCount) : query.OrderBy(s => s.PageCount),
            "newest" => query.OrderByDescending(s => s.SubmittedAt),
            _ => descending ? query.OrderByDescending(s => s.SubmittedAt) : query.OrderBy(s => s.SubmittedAt)
        };

        var totalCount = await query.CountAsync();
        var totalPages = (int)Math.Ceiling(totalCount / (double)pageSize);
        var rows = await query.Skip((page - 1) * pageSize).Take(pageSize).ToListAsync();

        return new PaginatedResponse<BookSubmissionResponse>
        {
            Items = rows.Select(s => Map(s)).ToList(),
            Page = page,
            PageSize = pageSize,
            TotalCount = totalCount,
            TotalPages = totalPages,
            HasPreviousPage = page > 1,
            HasNextPage = page < totalPages
        };
    }

    public async Task<List<BookSubmissionResponse>> GetQueueAsync(string? status)
    {
        var query = _db.BookSubmissions.AsNoTracking()
            .Include(s => s.Category)
            .Include(s => s.Assets).ThenInclude(a => a.Asset)
            .Where(s => !s.IsDeleted);

        if (!string.IsNullOrWhiteSpace(status))
            query = query.Where(s => s.SubmissionStatus == status.Trim().ToLowerInvariant());

        var rows = await query.OrderByDescending(s => s.SubmittedAt).Take(200).ToListAsync();
        return rows.Select(s => Map(s)).ToList();
    }

    public async Task<BookSubmissionResponse> ReviewAsync(long submissionId, ReviewBookSubmissionRequest request, long reviewerId)
    {
        await using var tx = await _db.Database.BeginTransactionAsync();

        var sub = await _db.BookSubmissions
            .Include(s => s.Category)
            .Include(s => s.Assets).ThenInclude(a => a.Asset)
            .FirstOrDefaultAsync(s => s.Id == submissionId && !s.IsDeleted)
            ?? throw new KeyNotFoundException("Book submission not found.");

        if (sub.SubmissionStatus != "pending")
            throw new InvalidOperationException($"Submission is already '{sub.SubmissionStatus}'.");

        if (request.Decision == "approved")
        {
            var author = await _db.Authors.FirstOrDefaultAsync(a => EF.Functions.ILike(a.Name, sub.AuthorName));
            if (author is null)
            {
                author = new Author { Name = sub.AuthorName, CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow };
                _db.Authors.Add(author);
            }

            var coverAssetId = sub.Assets.FirstOrDefault(a => a.AssetRole == "front_cover")?.AssetId;
            var book = new Book
            {
                Title = sub.Title,
                Author = author,
                CoverAssetId = coverAssetId,
                Publisher = sub.Publisher,
                PublishedYear = sub.PublishedYear,
                PageCount = sub.PageCount,
                Description = sub.Summary.Length > 2000 ? sub.Summary[..2000] : sub.Summary,
                ApprovalStatus = "approved",
                ApprovedByUserId = reviewerId,
                ApprovedAt = DateTime.UtcNow,
                AddedByUserId = sub.UserId,
                UpdatedByUserId = reviewerId,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };
            if (sub.CategoryId.HasValue)
            {
                book.BookCategories.Add(new BookCategory
                {
                    CategoryId = sub.CategoryId.Value,
                    SortOrder = 0,
                    CreatedAt = DateTime.UtcNow
                });
            }
            _db.Books.Add(book);
            await _db.SaveChangesAsync();

            sub.BookId = book.Id;
            sub.SubmissionStatus = "approved";
            sub.RejectionReason = null;
        }
        else
        {
            sub.SubmissionStatus = "rejected";
            sub.RejectionReason = request.RejectionReason?.Trim();
        }

        sub.ReviewedBy = reviewerId;
        sub.ReviewedAt = DateTime.UtcNow;
        sub.Version++;
        sub.UpdatedAt = DateTime.UtcNow;

        await _db.SaveChangesAsync();
        await tx.CommitAsync();

        return Map(sub);
    }

    // ── Helpers ──

    private sealed record QuotaRuleContext(int MinSummaryWordCount, int? MaxBooksCount, string? SeasonClosedReason);

    private async Task<(long? SeasonId, QuotaRuleContext? Quota)> ResolveQuotaContextAsync(long userId, long? requestedSeasonId)
    {
        var regQuery = _db.CompetitionRegistrations.AsNoTracking().Where(r => r.UserId == userId);
        if (requestedSeasonId.HasValue)
            regQuery = regQuery.Where(r => r.SeasonId == requestedSeasonId.Value);

        var reg = await regQuery.OrderByDescending(r => r.RegisteredAt).FirstOrDefaultAsync();
        if (reg is null) return (requestedSeasonId, null);

        var season = await _db.CompetitionSeasons.AsNoTracking().FirstOrDefaultAsync(s => s.Id == reg.SeasonId);
        var stage = reg.CurrentStageId.HasValue
            ? await _db.CompetitionStages.AsNoTracking().FirstOrDefaultAsync(st => st.Id == reg.CurrentStageId.Value)
            : null;
        var quota = await _db.CompetitionQuotas.AsNoTracking()
            .FirstOrDefaultAsync(q => q.SeasonId == reg.SeasonId && q.CategoryId == reg.CategoryId);

        string? closedReason = null;
        if (season is not null && season.LoggingDeadlineAt < DateTime.UtcNow)
            closedReason = "The book logging deadline for this competition season has passed.";
        else if (stage is not null && stage.IsLocked)
            closedReason = $"Stage '{stage.Name}' is currently locked.";

        if (quota is null && closedReason is null)
            return (reg.SeasonId, null);

        return (reg.SeasonId, new QuotaRuleContext(
            quota?.MinSummaryWordCount ?? 0,
            quota?.MaxBooksCount,
            closedReason));
    }

    private async Task<(long? SeasonId, QuotaRuleContext? Quota)> ValidateRuleContextAsync(
        long userId, long? requestedSeasonId, bool isDraft, int wordCount, int incomingCount)
    {
        var (seasonId, quota) = await ResolveQuotaContextAsync(userId, requestedSeasonId);
        if (isDraft || quota is null) return (seasonId, quota);

        if (quota.SeasonClosedReason is not null)
            throw new InvalidOperationException(quota.SeasonClosedReason);

        if (quota.MinSummaryWordCount > 0 && wordCount < quota.MinSummaryWordCount)
            throw new InvalidOperationException(
                $"Summary has {wordCount} words, but your competition category requires at least {quota.MinSummaryWordCount} words.");

        if (quota.MaxBooksCount.HasValue && incomingCount > 0)
        {
            var existing = await _db.BookSubmissions.CountAsync(s =>
                s.UserId == userId && !s.IsDeleted && s.SubmissionStatus != "rejected");
            if (existing + incomingCount > quota.MaxBooksCount.Value)
                throw new InvalidOperationException(
                    $"Adding this book would exceed the maximum allowed limit ({quota.MaxBooksCount.Value}) for your category.");
        }

        return (seasonId, quota);
    }

    private async Task AttachAssetsAsync(
        BookSubmission submission,
        long? frontCoverAssetId,
        string? frontCoverUrl,
        long? copyrightPageAssetId,
        string? copyrightPageUrl,
        long userId)
    {
        if (frontCoverAssetId.HasValue)
        {
            var asset = await _db.Assets.FirstOrDefaultAsync(a => a.Id == frontCoverAssetId.Value && (a.OwnerUserId == null || a.OwnerUserId == userId))
                ?? throw new InvalidOperationException("Front cover asset not found or not owned by you.");
            if (!submission.Assets.Any(a => a.AssetRole == "front_cover"))
                submission.Assets.Add(new BookSubmissionAsset { AssetId = asset.Id, AssetRole = "front_cover", CreatedAt = DateTime.UtcNow });
        }
        else if (!string.IsNullOrWhiteSpace(frontCoverUrl))
        {
            var cover = new Asset { Url = frontCoverUrl.Trim(), Type = "submission_cover", OwnerUserId = userId, CreatedAt = DateTime.UtcNow };
            submission.Assets.Add(new BookSubmissionAsset { Asset = cover, AssetRole = "front_cover", CreatedAt = DateTime.UtcNow });
        }

        if (copyrightPageAssetId.HasValue)
        {
            var asset = await _db.Assets.FirstOrDefaultAsync(a => a.Id == copyrightPageAssetId.Value && (a.OwnerUserId == null || a.OwnerUserId == userId))
                ?? throw new InvalidOperationException("Copyright page asset not found or not owned by you.");
            if (!submission.Assets.Any(a => a.AssetRole == "copyright_page"))
                submission.Assets.Add(new BookSubmissionAsset { AssetId = asset.Id, AssetRole = "copyright_page", CreatedAt = DateTime.UtcNow });
        }
        else if (!string.IsNullOrWhiteSpace(copyrightPageUrl))
        {
            var copyright = new Asset { Url = copyrightPageUrl.Trim(), Type = "submission_copyright", OwnerUserId = userId, CreatedAt = DateTime.UtcNow };
            submission.Assets.Add(new BookSubmissionAsset { Asset = copyright, AssetRole = "copyright_page", CreatedAt = DateTime.UtcNow });
        }
    }

    private static int CountWords(string text)
        => string.IsNullOrWhiteSpace(text)
            ? 0
            : text.Trim().Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries).Length;

    private static string NormalizeKey(string title, string author)
        => $"{title.Trim().ToLowerInvariant()}||{author.Trim().ToLowerInvariant()}";

    private static BookSubmissionResponse Map(BookSubmission s, Dictionary<long, (string Name, string? NameAr)>? catMap = null)
    {
        string? catName = s.Category?.Name;
        string? catNameAr = s.Category?.NameAr;
        if (s.CategoryId.HasValue && catName is null && catMap is not null && catMap.TryGetValue(s.CategoryId.Value, out var c))
        {
            catName = c.Name;
            catNameAr = c.NameAr;
        }

        return new BookSubmissionResponse
        {
            Id = s.Id,
            UserId = s.UserId,
            BookId = s.BookId,
            CategoryId = s.CategoryId,
            CategoryName = catName,
            CategoryNameAr = catNameAr,
            SeasonId = s.SeasonId,
            Title = s.Title,
            AuthorName = s.AuthorName,
            Publisher = s.Publisher,
            PublishedYear = s.PublishedYear,
            PageCount = s.PageCount,
            ReadingCompletedAt = s.ReadingCompletedAt,
            Summary = s.Summary,
            KeyInsights = s.KeyInsights,
            SummaryWordCount = s.SummaryWordCount,
            SubmissionStatus = s.SubmissionStatus,
            RejectionReason = s.RejectionReason,
            SubmittedAt = s.SubmittedAt,
            ReviewedAt = s.ReviewedAt,
            Assets = s.Assets.Select(a => new SubmissionAssetResponse
            {
                AssetId = a.AssetId,
                Role = a.AssetRole,
                Url = a.Asset?.Url ?? string.Empty
            }).ToList()
        };
    }
}
