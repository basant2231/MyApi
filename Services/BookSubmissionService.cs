using Microsoft.EntityFrameworkCore;
using MyApi.Data;
using MyApi.Models;
using MyApi.Models.DTOs;

namespace MyApi.Services;

public interface IBookSubmissionService
{
    Task<BookSubmissionResponse> SubmitAsync(CreateBookSubmissionRequest request, long userId);
    Task<List<BookSubmissionResponse>> GetMySubmissionsAsync(long userId);
    Task<List<BookSubmissionResponse>> GetQueueAsync(string? status);
    Task<BookSubmissionResponse> ReviewAsync(long submissionId, ReviewBookSubmissionRequest request, long reviewerId);
}

public class BookSubmissionService : IBookSubmissionService
{
    private readonly AppDbContext _db;

    public BookSubmissionService(AppDbContext db) => _db = db;

    public async Task<BookSubmissionResponse> SubmitAsync(CreateBookSubmissionRequest request, long userId)
    {
        var summary = request.Summary.Trim();
        var wordCount = summary.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries).Length;

        var submission = new BookSubmission
        {
            UserId = userId,
            Title = request.Title.Trim(),
            AuthorName = request.AuthorName.Trim(),
            Publisher = request.Publisher?.Trim(),
            PublishedYear = request.PublishedYear,
            PageCount = request.PageCount,
            Summary = summary,
            KeyInsights = request.KeyInsights.Trim(),
            SummaryWordCount = wordCount,
            SubmissionStatus = "pending",
            SubmittedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        if (!string.IsNullOrWhiteSpace(request.FrontCoverUrl))
        {
            var cover = new Asset { Url = request.FrontCoverUrl.Trim(), Type = "submission_cover", CreatedAt = DateTime.UtcNow };
            submission.Assets.Add(new BookSubmissionAsset { Asset = cover, AssetRole = "front_cover", CreatedAt = DateTime.UtcNow });
        }
        if (!string.IsNullOrWhiteSpace(request.CopyrightPageUrl))
        {
            var copyright = new Asset { Url = request.CopyrightPageUrl.Trim(), Type = "submission_copyright", CreatedAt = DateTime.UtcNow };
            submission.Assets.Add(new BookSubmissionAsset { Asset = copyright, AssetRole = "copyright_page", CreatedAt = DateTime.UtcNow });
        }

        _db.BookSubmissions.Add(submission);
        await _db.SaveChangesAsync();

        return Map(submission);
    }

    public async Task<List<BookSubmissionResponse>> GetMySubmissionsAsync(long userId)
    {
        var rows = await _db.BookSubmissions.AsNoTracking()
            .Include(s => s.Assets).ThenInclude(a => a.Asset)
            .Where(s => s.UserId == userId)
            .OrderByDescending(s => s.SubmittedAt)
            .ToListAsync();
        return rows.Select(Map).ToList();
    }

    public async Task<List<BookSubmissionResponse>> GetQueueAsync(string? status)
    {
        var query = _db.BookSubmissions.AsNoTracking()
            .Include(s => s.Assets).ThenInclude(a => a.Asset)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(status))
            query = query.Where(s => s.SubmissionStatus == status.Trim().ToLowerInvariant());

        var rows = await query.OrderByDescending(s => s.SubmittedAt).ToListAsync();
        return rows.Select(Map).ToList();
    }

    public async Task<BookSubmissionResponse> ReviewAsync(long submissionId, ReviewBookSubmissionRequest request, long reviewerId)
    {
        await using var tx = await _db.Database.BeginTransactionAsync();

        var sub = await _db.BookSubmissions
            .Include(s => s.Assets).ThenInclude(a => a.Asset)
            .FirstOrDefaultAsync(s => s.Id == submissionId)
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

    private static BookSubmissionResponse Map(BookSubmission s) => new()
    {
        Id = s.Id,
        UserId = s.UserId,
        BookId = s.BookId,
        Title = s.Title,
        AuthorName = s.AuthorName,
        Publisher = s.Publisher,
        PublishedYear = s.PublishedYear,
        PageCount = s.PageCount,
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
            Url = a.Asset.Url
        }).ToList()
    };
}
