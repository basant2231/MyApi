using Microsoft.EntityFrameworkCore;
using MyApi.Data;
using MyApi.Models;
using MyApi.Models.DTOs;

namespace MyApi.Services;

public sealed class FavoritesConflictException(string message) : Exception(message);
public sealed class FavoritesUnprocessableException(string message) : Exception(message);

/// <summary>
/// Maps catalog, favorites, and reading progress endpoints onto normalized NRP v5.0
/// PostgreSQL tables (`books`, `authors`, `categories`, `book_categories`, `assets`,
/// `user_favorite_books`, `user_books`, `reading_sessions`, `reviews`, `book_annotations`).
/// </summary>
public class BookService : IBookService
{
    private readonly AppDbContext _db;
    private readonly ILogger<BookService> _logger;

    public BookService(AppDbContext db, ILogger<BookService> logger)
    {
        _db = db;
        _logger = logger;
    }

    // ────────────── CRUD ──────────────

    public async Task<BookResponse> CreateBookAsync(CreateBookRequest request, long userId, string userType)
    {
        if (!string.IsNullOrWhiteSpace(request.Isbn))
        {
            var isbn = request.Isbn.Trim();
            if (await _db.Books.AnyAsync(b => b.Isbn == isbn))
                throw new InvalidOperationException("A book with this ISBN already exists.");
        }

        var author = await GetOrCreateAuthorAsync(request.Author.Trim());
        var coverAsset = !string.IsNullOrWhiteSpace(request.CoverImageUrl)
            ? new Asset { Url = request.CoverImageUrl.Trim(), Type = "cover", CreatedAt = DateTime.UtcNow }
            : null;
        if (coverAsset is not null) _db.Assets.Add(coverAsset);

        var isStaff = IsStaff(userType);
        var book = new Book
        {
            Title = request.Title.Trim(),
            Author = author,
            Publisher = string.IsNullOrWhiteSpace(request.Publisher) ? null : request.Publisher.Trim(),
            Description = request.Description?.Trim(),
            Isbn = string.IsNullOrWhiteSpace(request.Isbn) ? null : request.Isbn.Trim(),
            CoverAsset = coverAsset,
            FullPdfAssetId = request.FullPdfAssetId,
            PageCount = request.PageCount,
            EstimatedHours = request.EstimatedHours,
            DifficultyLevel = NormalizeDifficulty(request.DifficultyLevel),
            Language = string.IsNullOrWhiteSpace(request.Language) ? "ar" : request.Language.Trim(),
            PublishedYear = request.PublishedDate?.Year,
            ApprovalStatus = isStaff ? "approved" : "pending_review",
            ApprovedByUserId = isStaff ? userId : null,
            ApprovedAt = isStaff ? DateTime.UtcNow : null,
            AddedByUserId = userId,
            UpdatedByUserId = userId,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        if (!string.IsNullOrWhiteSpace(request.Genre))
        {
            var category = await GetOrCreateCategoryAsync(request.Genre.Trim());
            book.BookCategories.Add(new BookCategory
            {
                Category = category,
                SortOrder = 0,
                CreatedAt = DateTime.UtcNow
            });
        }

        _db.Books.Add(book);
        await _db.SaveChangesAsync();

        _logger.LogInformation("Book '{Title}' ({Status}) created by user {UserId}", book.Title, book.ApprovalStatus, userId);

        return await GetBookByIdAsync(book.Id, userId, userType);
    }

    public async Task<BookResponse> GetBookByIdAsync(long bookId, long? userId, string? userType)
    {
        var book = await BaseBookQuery()
            .FirstOrDefaultAsync(b => b.Id == bookId && !b.IsDeleted)
            ?? throw new KeyNotFoundException("Book not found.");

        if (book.ApprovalStatus != "approved" && book.AddedByUserId != userId && !IsStaff(userType))
            throw new KeyNotFoundException("Book not found.");

        var resp = MapToResponse(book, userId);
        var shareCounts = await SocialLookupHelper.LoadShareCountsAsync(_db, "book", [book.Id]);
        resp.ShareCount = shareCounts.GetValueOrDefault(book.Id);
        return resp;
    }

    public async Task<List<BookResponse>> GetSimilarBooksAsync(long bookId, int limit, long? userId)
    {
        var source = await _db.Books.AsNoTracking()
            .Include(b => b.BookCategories)
            .FirstOrDefaultAsync(b => b.Id == bookId && !b.IsDeleted)
            ?? throw new KeyNotFoundException("Book not found.");

        limit = Math.Clamp(limit, 1, 20);
        var catIds = source.BookCategories.Select(bc => bc.CategoryId).ToHashSet();

        var candidates = await BaseBookQuery()
            .Where(b => !b.IsDeleted && b.ApprovalStatus == "approved" && b.Id != bookId)
            .ToListAsync();

        var ranked = candidates
            .Select(b => new
            {
                Book = b,
                CatOverlap = b.BookCategories.Count(bc => catIds.Contains(bc.CategoryId)),
                SameAuthor = source.AuthorId.HasValue && b.AuthorId == source.AuthorId ? 1 : 0
            })
            .OrderByDescending(x => x.CatOverlap > 0 || x.SameAuthor > 0 ? 1 : 0)
            .ThenByDescending(x => x.SameAuthor)
            .ThenByDescending(x => x.CatOverlap)
            .ThenByDescending(x => x.Book.AverageRating ?? -1)
            .ThenByDescending(x => x.Book.Priority)
            .ThenByDescending(x => x.Book.ReadCount)
            .Take(limit)
            .Select(x => MapToResponse(x.Book, userId))
            .ToList();

        return ranked;
    }

    public async Task<BookLibraryPageResponse> QueryBooksAsync(BookQueryFilter filter, long? userId)
    {
        var query = BaseBookQuery()
            .Where(b => !b.IsDeleted && b.ApprovalStatus == "approved");

        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            var term = filter.Search.Trim();
            var pattern = $"%{term}%";
            query = query.Where(b =>
                EF.Functions.ILike(b.Title, pattern) ||
                (b.Author != null && EF.Functions.ILike(b.Author.Name, pattern)) ||
                (b.Isbn != null && EF.Functions.ILike(b.Isbn, pattern)) ||
                b.BookCategories.Any(bc =>
                    EF.Functions.ILike(bc.Category.Name, pattern) ||
                    (bc.Category.NameAr != null && EF.Functions.ILike(bc.Category.NameAr, pattern)) ||
                    (bc.Category.NameEn != null && EF.Functions.ILike(bc.Category.NameEn, pattern))));
        }

        if (!string.IsNullOrWhiteSpace(filter.Genre))
        {
            var g = filter.Genre.Trim();
            query = query.Where(b =>
                b.BookCategories.Any(bc =>
                    EF.Functions.ILike(bc.Category.Name, g) ||
                    EF.Functions.ILike(bc.Category.Slug, g) ||
                    (bc.Category.NameAr != null && EF.Functions.ILike(bc.Category.NameAr, g))));
        }

        if (filter.CategoryId.HasValue)
            query = query.Where(b => b.BookCategories.Any(bc => bc.CategoryId == filter.CategoryId.Value));

        if (filter.MinRating.HasValue)
            query = query.Where(b => b.AverageRating >= filter.MinRating.Value);

        if (filter.MinPages.HasValue)
            query = query.Where(b => b.PageCount >= filter.MinPages.Value);

        if (filter.MaxPages.HasValue)
            query = query.Where(b => b.PageCount <= filter.MaxPages.Value);

        if (filter.YearFrom.HasValue)
            query = query.Where(b => b.PublishedYear >= filter.YearFrom.Value);

        if (filter.YearTo.HasValue)
            query = query.Where(b => b.PublishedYear <= filter.YearTo.Value);

        if (!string.IsNullOrWhiteSpace(filter.Language))
        {
            var lang = filter.Language.Trim().ToLowerInvariant();
            query = query.Where(b => b.Language.ToLower() == lang);
        }

        if (filter.FromDate.HasValue)
        {
            var fromUtc = filter.FromDate.Value.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
            query = query.Where(b => b.CreatedAt >= fromUtc);
        }

        if (filter.ToDate.HasValue)
        {
            var toUtc = filter.ToDate.Value.ToDateTime(TimeOnly.MaxValue, DateTimeKind.Utc);
            query = query.Where(b => b.CreatedAt <= toUtc);
        }

        BookReadStatusFacetsDto? facets = null;
        if (userId.HasValue)
        {
            var facetRows = await _db.UserBooks.AsNoTracking()
                .Where(ub => ub.UserId == userId.Value && !ub.IsDeleted && !ub.Book.IsDeleted && ub.Book.ApprovalStatus == "approved")
                .GroupBy(ub => ub.ReadStatus)
                .Select(g => new { Status = g.Key, Count = g.Count() })
                .ToListAsync();

            facets = new BookReadStatusFacetsDto
            {
                Finished = facetRows.Where(x => x.Status == "finished").Sum(x => x.Count),
                Reading = facetRows.Where(x => x.Status == "reading").Sum(x => x.Count),
                ToRead = facetRows.Where(x => x.Status is "to_read" or "wishlist").Sum(x => x.Count),
                Dropped = facetRows.Where(x => x.Status == "dropped").Sum(x => x.Count)
            };
        }

        if (!string.IsNullOrWhiteSpace(filter.ReadStatus))
        {
            if (!userId.HasValue)
                throw new UnauthorizedAccessException("Authentication is required to filter by readStatus.");

            var rs = NormalizeReadStatusQuery(filter.ReadStatus);
            query = query.Where(b => b.UserBooks.Any(ub =>
                ub.UserId == userId.Value && !ub.IsDeleted && ub.ReadStatus == rs));
        }

        query = (filter.SortBy?.Trim().ToLowerInvariant()) switch
        {
            "title" => filter.Descending ? query.OrderByDescending(b => b.Title) : query.OrderBy(b => b.Title),
            "author" => filter.Descending
                ? query.OrderByDescending(b => b.Author != null ? b.Author.Name : string.Empty)
                : query.OrderBy(b => b.Author != null ? b.Author.Name : string.Empty),
            "rating" => filter.Descending
                ? query.OrderByDescending(b => b.AverageRating ?? -1).ThenByDescending(b => b.Priority)
                : query.OrderBy(b => b.AverageRating ?? 99).ThenBy(b => b.Title),
            "date" => filter.Descending
                ? query.OrderByDescending(b => b.PublishedYear ?? 0)
                : query.OrderBy(b => b.PublishedYear ?? 9999),
            "newest" => query.OrderByDescending(b => b.CreatedAt).ThenByDescending(b => b.Id),
            "oldest" => query.OrderBy(b => b.CreatedAt).ThenBy(b => b.Id),
            "popularity" => filter.Descending
                ? query.OrderByDescending(b => b.ReadCount).ThenByDescending(b => b.FavoritedBy.Count).ThenByDescending(b => b.Priority)
                : query.OrderBy(b => b.ReadCount).ThenBy(b => b.FavoritedBy.Count),
            "priority" => filter.Descending
                ? query.OrderByDescending(b => b.Priority).ThenByDescending(b => b.ReadCount)
                : query.OrderBy(b => b.Priority).ThenBy(b => b.ReadCount),
            "favorites" => filter.Descending
                ? query.OrderByDescending(b => b.FavoritedBy.Count)
                : query.OrderBy(b => b.FavoritedBy.Count),
            _ => query.OrderByDescending(b => b.Priority).ThenByDescending(b => b.CreatedAt)
        };

        var paged = await PaginateAsync(query, filter.Page, filter.PageSize, userId);
        return new BookLibraryPageResponse
        {
            Items = paged.Items,
            Page = paged.Page,
            PageSize = paged.PageSize,
            TotalCount = paged.TotalCount,
            TotalPages = paged.TotalPages,
            HasPreviousPage = paged.HasPreviousPage,
            HasNextPage = paged.HasNextPage,
            ActiveFilterCount = HomeLibraryHelper.ComputeActiveFilterCount(
                filter.Search, filter.Genre, filter.CategoryId, filter.MinRating,
                filter.MinPages, filter.MaxPages, filter.YearFrom, filter.YearTo,
                filter.Language, filter.ReadStatus, filter.FromDate, filter.ToDate),
            Facets = facets
        };
    }

    public async Task<BookShelvesResponse> GetCuratedShelvesAsync(
        int limitPerShelf, bool deduplicateAcrossShelves, long? userId)
    {
        var limit = Math.Clamp(limitPerShelf, 1, 20);
        var categories = await _db.Categories.AsNoTracking()
            .Where(c => c.IsVisible)
            .OrderByDescending(c => c.Priority)
            .ThenBy(c => c.SortOrder)
            .ThenBy(c => c.Id)
            .ToListAsync();

        var books = await BaseBookQuery()
            .Where(b => !b.IsDeleted && b.ApprovalStatus == "approved")
            .OrderByDescending(b => b.IsTrending)
            .ThenByDescending(b => b.IsRising)
            .ThenByDescending(b => b.ReadCount)
            .ThenByDescending(b => b.Priority)
            .ThenByDescending(b => b.CreatedAt)
            .ToListAsync();

        var usedBookIds = new HashSet<long>();
        var shelves = new List<CuratedBookShelfDto>();

        foreach (var cat in categories)
        {
            var candidates = books
                .Where(b => b.BookCategories.Any(bc => bc.CategoryId == cat.Id))
                .Where(b => !deduplicateAcrossShelves || !usedBookIds.Contains(b.Id))
                .Take(limit)
                .ToList();

            if (candidates.Count == 0) continue;

            if (deduplicateAcrossShelves)
            {
                foreach (var b in candidates) usedBookIds.Add(b.Id);
            }

            shelves.Add(new CuratedBookShelfDto
            {
                CategoryId = cat.Id,
                Slug = cat.Slug,
                TitleEn = cat.NameEn ?? cat.Name,
                TitleAr = cat.NameAr ?? cat.Name,
                RouteTarget = cat.RouteTarget ?? "/sections/library",
                ViewAllQuery = $"?categoryId={cat.Id}",
                Books = candidates.Select(b => MapToResponse(b, userId)).ToList()
            });
        }

        return new BookShelvesResponse
        {
            DeduplicatedAcrossShelves = deduplicateAcrossShelves,
            Shelves = shelves
        };
    }

    public async Task<BookResponse> UpdateBookAsync(long bookId, UpdateBookRequest request, long userId, string userType)
    {
        var book = await _db.Books
            .Include(b => b.BookCategories)
            .Include(b => b.CoverAsset)
            .FirstOrDefaultAsync(b => b.Id == bookId && !b.IsDeleted)
            ?? throw new KeyNotFoundException("Book not found.");

        if (book.AddedByUserId != userId && !IsStaff(userType))
            throw new UnauthorizedAccessException("You can only edit books you added.");

        if (!string.IsNullOrWhiteSpace(request.Isbn) && request.Isbn.Trim() != book.Isbn)
        {
            var isbn = request.Isbn.Trim();
            if (await _db.Books.AnyAsync(b => b.Isbn == isbn && b.Id != bookId))
                throw new InvalidOperationException("A book with this ISBN already exists.");
            book.Isbn = isbn;
        }

        if (request.Title is not null) book.Title = request.Title.Trim();
        if (request.Author is not null) book.Author = await GetOrCreateAuthorAsync(request.Author.Trim());
        if (request.Publisher is not null) book.Publisher = string.IsNullOrWhiteSpace(request.Publisher) ? null : request.Publisher.Trim();
        if (request.Description is not null) book.Description = request.Description.Trim();
        if (request.CoverImageUrl is not null)
        {
            if (book.CoverAsset is not null)
                book.CoverAsset.Url = request.CoverImageUrl.Trim();
            else
                book.CoverAsset = new Asset { Url = request.CoverImageUrl.Trim(), Type = "cover", CreatedAt = DateTime.UtcNow };
        }
        if (request.PageCount.HasValue) book.PageCount = request.PageCount;
        if (request.FullPdfAssetId.HasValue) book.FullPdfAssetId = request.FullPdfAssetId;
        if (request.EstimatedHours.HasValue) book.EstimatedHours = request.EstimatedHours;
        if (request.DifficultyLevel is not null) book.DifficultyLevel = NormalizeDifficulty(request.DifficultyLevel);
        if (request.Language is not null) book.Language = request.Language.Trim();
        if (request.PublishedDate.HasValue) book.PublishedYear = request.PublishedDate.Value.Year;

        if (request.Genre is not null && !string.IsNullOrWhiteSpace(request.Genre))
        {
            var category = await GetOrCreateCategoryAsync(request.Genre.Trim());
            if (!book.BookCategories.Any(bc => bc.CategoryId == category.Id))
            {
                book.BookCategories.Clear();
                book.BookCategories.Add(new BookCategory
                {
                    BookId = book.Id,
                    Category = category,
                    SortOrder = 0,
                    CreatedAt = DateTime.UtcNow
                });
            }
        }

        book.UpdatedByUserId = userId;
        book.UpdatedAt = DateTime.UtcNow;

        await _db.SaveChangesAsync();
        _logger.LogInformation("Book {BookId} updated by user {UserId}", bookId, userId);

        return await GetBookByIdAsync(bookId, userId, userType);
    }

    public async Task DeleteBookAsync(long bookId, long userId, string userType)
    {
        var book = await _db.Books.FirstOrDefaultAsync(b => b.Id == bookId && !b.IsDeleted)
            ?? throw new KeyNotFoundException("Book not found.");

        if (book.AddedByUserId != userId && !IsStaff(userType))
            throw new UnauthorizedAccessException("You can only delete books you added.");

        book.IsDeleted = true;
        book.UpdatedByUserId = userId;
        book.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();

        _logger.LogInformation("Book {BookId} soft-deleted by user {UserId}", bookId, userId);
    }

    // ────────────── FAVORITES ──────────────

    public async Task<BookResponse> ToggleFavoriteAsync(long bookId, long userId, string? userType)
    {
        var exists = await _db.Books.AnyAsync(b => b.Id == bookId && !b.IsDeleted);
        if (!exists) throw new KeyNotFoundException("Book not found.");

        await using var tx = await _db.Database.BeginTransactionAsync();
        await LockUserForFavoritesAsync(userId);

        var existing = await _db.UserFavorites
            .FirstOrDefaultAsync(uf => uf.UserId == userId && uf.BookId == bookId);

        if (existing is not null)
        {
            _db.UserFavorites.Remove(existing);
            await _db.SaveChangesAsync();

            // Compact remaining rows to contiguous 1..N (DEFERRABLE UNIQUE constraint)
            var remaining = await _db.UserFavorites
                .Where(uf => uf.UserId == userId)
                .OrderBy(uf => uf.DisplayOrder)
                .ThenBy(uf => uf.Id)
                .ToListAsync();
            for (var i = 0; i < remaining.Count; i++)
                remaining[i].DisplayOrder = i + 1;

            _logger.LogInformation("User {UserId} unfavorited book {BookId}", userId, bookId);
        }
        else
        {
            var maxOrder = await _db.UserFavorites
                .Where(uf => uf.UserId == userId)
                .Select(uf => (int?)uf.DisplayOrder)
                .MaxAsync() ?? 0;

            _db.UserFavorites.Add(new UserFavorite
            {
                UserId = userId,
                BookId = bookId,
                DisplayOrder = maxOrder + 1,
                CreatedAt = DateTime.UtcNow
            });
            _logger.LogInformation("User {UserId} favorited book {BookId} at rank {Rank}", userId, bookId, maxOrder + 1);
        }

        await BumpFavoritesVersionAsync(userId);
        await _db.SaveChangesAsync();
        await tx.CommitAsync();

        return await GetBookByIdAsync(bookId, userId, userType);
    }

    public async Task<OrderedFavoritesResponse> GetOrderedFavoritesAsync(long userId)
    {
        var version = await _db.Users.AsNoTracking()
            .Where(u => u.Id == userId)
            .Select(u => u.FavoritesVersion)
            .FirstOrDefaultAsync();
        if (version == 0) version = 1;

        var items = await _db.UserFavorites.AsNoTracking()
            .Where(uf => uf.UserId == userId && !uf.Book.IsDeleted)
            .OrderBy(uf => uf.DisplayOrder)
            .ThenBy(uf => uf.Id)
            .Take(200)
            .Select(uf => new OrderedFavoriteItemDto
            {
                BookId = uf.BookId,
                Rank = uf.DisplayOrder,
                Title = uf.Book.Title,
                Author = uf.Book.Author != null ? uf.Book.Author.Name : string.Empty,
                CoverUrl = uf.Book.CoverAsset != null ? uf.Book.CoverAsset.Url : null,
                HasCover = uf.Book.CoverAsset != null && uf.Book.CoverAsset.Url != "",
                CoverFallbackColorKey = ReaderMetricsHelper.PickCoverFallbackColorKey(uf.BookId)
            })
            .ToListAsync();

        return new OrderedFavoritesResponse { Version = version, Items = items };
    }

    public async Task<OrderedFavoritesResponse> ReorderFavoritesAsync(long userId, ReorderFavoritesRequest request)
    {
        await using var tx = await _db.Database.BeginTransactionAsync();
        var currentVersion = await LockUserForFavoritesAsync(userId);

        if (request.ExpectedVersion.HasValue && request.ExpectedVersion.Value != currentVersion)
            throw new FavoritesConflictException(
                $"Favorites shelf was modified concurrently (expected version {request.ExpectedVersion.Value}, current version {currentVersion}).");

        var favs = await _db.UserFavorites
            .Where(uf => uf.UserId == userId)
            .OrderBy(uf => uf.DisplayOrder).ThenBy(uf => uf.Id)
            .ToListAsync();

        var requestedIds = request.OrderedBookIds;
        var currentIds = favs.Select(f => f.BookId).ToHashSet();

        if (requestedIds.Count != favs.Count || !requestedIds.All(id => currentIds.Contains(id)))
            throw new FavoritesUnprocessableException(
                $"OrderedBookIds must be an exact permutation of your {favs.Count} favorited book(s).");

        var map = favs.ToDictionary(f => f.BookId);
        var changed = false;
        for (var i = 0; i < requestedIds.Count; i++)
        {
            var newRank = i + 1;
            if (map[requestedIds[i]].DisplayOrder != newRank)
            {
                map[requestedIds[i]].DisplayOrder = newRank;
                changed = true;
            }
        }

        if (changed)
        {
            await BumpFavoritesVersionAsync(userId);
            await _db.SaveChangesAsync();
        }
        await tx.CommitAsync();

        return await GetOrderedFavoritesAsync(userId);
    }

    public async Task<OrderedFavoritesResponse> MoveFavoriteAsync(long userId, MoveFavoriteRequest request)
    {
        await using var tx = await _db.Database.BeginTransactionAsync();
        var currentVersion = await LockUserForFavoritesAsync(userId);

        if (request.ExpectedVersion != currentVersion)
            throw new FavoritesConflictException(
                $"Favorites shelf was modified concurrently (expected version {request.ExpectedVersion}, current version {currentVersion}).");

        var favs = await _db.UserFavorites
            .Where(uf => uf.UserId == userId)
            .OrderBy(uf => uf.DisplayOrder).ThenBy(uf => uf.Id)
            .ToListAsync();

        var targetIndex = favs.FindIndex(f => f.BookId == request.BookId);
        if (targetIndex < 0)
            throw new KeyNotFoundException("Book is not in your favorites.");

        var item = favs[targetIndex];
        favs.RemoveAt(targetIndex);
        var clampedIndex = Math.Clamp(request.ToRank - 1, 0, favs.Count);
        favs.Insert(clampedIndex, item);

        for (var i = 0; i < favs.Count; i++)
            favs[i].DisplayOrder = i + 1;

        await BumpFavoritesVersionAsync(userId);
        await _db.SaveChangesAsync();
        await tx.CommitAsync();

        return await GetOrderedFavoritesAsync(userId);
    }

    private async Task<int> LockUserForFavoritesAsync(long userId)
    {
        var conn = _db.Database.GetDbConnection();
        await using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT favorites_version FROM users WHERE id = @uid FOR UPDATE;";
        var p = cmd.CreateParameter(); p.ParameterName = "@uid"; p.Value = userId; cmd.Parameters.Add(p);
        var scalar = await cmd.ExecuteScalarAsync();
        if (scalar is null || scalar is DBNull)
            throw new KeyNotFoundException("User not found.");
        return Convert.ToInt32(scalar);
    }

    private Task BumpFavoritesVersionAsync(long userId)
        => _db.Database.ExecuteSqlRawAsync(
            "UPDATE users SET favorites_version = favorites_version + 1, updated_at = NOW() WHERE id = {0};", userId);

    public async Task<PaginatedResponse<BookResponse>> GetFavoritesAsync(long userId, int page, int pageSize)
    {
        var query = BaseBookQuery()
            .Where(b => !b.IsDeleted && b.FavoritedBy.Any(uf => uf.UserId == userId))
            .OrderBy(b => b.FavoritedBy
                .Where(uf => uf.UserId == userId)
                .Select(uf => uf.DisplayOrder)
                .FirstOrDefault())
            .ThenByDescending(b => b.FavoritedBy
                .Where(uf => uf.UserId == userId)
                .Select(uf => uf.CreatedAt)
                .FirstOrDefault());

        return await PaginateAsync(query, page, pageSize, userId);
    }

    // ────────────── READING PROGRESS ──────────────

    public async Task<ReadingProgressResponse> UpdateReadingProgressAsync(
        long bookId, UpdateReadingProgressRequest request, long userId)
    {
        var book = await _db.Books.FirstOrDefaultAsync(b => b.Id == bookId && !b.IsDeleted)
            ?? throw new KeyNotFoundException("Book not found.");

        var userBook = await _db.UserBooks
            .Include(ub => ub.ReadingSessions)
            .FirstOrDefaultAsync(ub => ub.UserId == userId && ub.BookId == bookId);

        if (userBook is null)
        {
            userBook = new UserBook
            {
                UserId = userId,
                BookId = bookId,
                ReadStatus = "to_read",
                StartDate = DateTime.UtcNow,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };
            _db.UserBooks.Add(userBook);
        }

        if (request.Status.HasValue)
        {
            userBook.ReadStatus = ToDbStatus(request.Status.Value);
            if (userBook.ReadStatus == "finished")
                userBook.EndDate = DateTime.UtcNow;
        }
        userBook.UpdatedAt = DateTime.UtcNow;

        ReadingSession? session = userBook.ReadingSessions
            .Where(rs => !rs.IsDeleted)
            .OrderByDescending(rs => rs.StartTime)
            .FirstOrDefault();

        if (request.CurrentPage.HasValue && request.CurrentPage.Value >= 1)
        {
            if (book.PageCount.HasValue && request.CurrentPage.Value > book.PageCount.Value)
                throw new InvalidOperationException(
                    $"Current page ({request.CurrentPage.Value}) cannot exceed the book's total pages ({book.PageCount.Value}).");

            if (session is null)
            {
                session = new ReadingSession
                {
                    UserId = userId,
                    BookId = bookId,
                    UserBook = userBook,
                    SessionStatus = userBook.ReadStatus == "finished" ? "completed" : "active",
                    StartTime = DateTime.UtcNow,
                    LastPage = request.CurrentPage.Value,
                    PagesReadInSession = request.CurrentPage.Value,
                    UpdatedAt = DateTime.UtcNow
                };
                _db.ReadingSessions.Add(session);
            }
            else
            {
                if (request.CurrentPage.Value > session.LastPage)
                    session.PagesReadInSession += request.CurrentPage.Value - session.LastPage;
                session.LastPage = request.CurrentPage.Value;
                session.SessionStatus = userBook.ReadStatus == "finished" ? "completed" : "active";
                if (userBook.ReadStatus == "finished") session.EndTime = DateTime.UtcNow;
                session.UpdatedAt = DateTime.UtcNow;
            }
        }

        BookReview? review = await _db.Reviews
            .FirstOrDefaultAsync(r => r.UserId == userId && r.BookId == bookId);

        if (request.UserRating.HasValue)
        {
            if (review is null)
            {
                review = new BookReview
                {
                    UserId = userId,
                    BookId = bookId,
                    Rating = (short)request.UserRating.Value,
                    Content = request.Notes ?? string.Empty,
                    CreatedAt = DateTime.UtcNow,
                    UpdatedAt = DateTime.UtcNow
                };
                _db.Reviews.Add(review);
            }
            else
            {
                review.Rating = (short)request.UserRating.Value;
                if (request.Notes is not null) review.Content = request.Notes;
                review.IsDeleted = false;
                review.UpdatedAt = DateTime.UtcNow;
            }
        }
        else if (request.Notes is not null)
        {
            if (review is not null)
            {
                review.Content = request.Notes;
                review.UpdatedAt = DateTime.UtcNow;
            }
            else
            {
                _db.BookAnnotations.Add(new BookAnnotation
                {
                    UserId = userId,
                    BookId = bookId,
                    PageNumber = Math.Max(1, request.CurrentPage ?? session?.LastPage ?? 1),
                    AnnotationType = "note",
                    Text = request.Notes,
                    CreatedAt = DateTime.UtcNow,
                    UpdatedAt = DateTime.UtcNow
                });
            }
        }

        // PostgreSQL trigger `trg_reviews_recalc_book_rating` keeps `books.average_rating` accurate
        await _db.SaveChangesAsync();

        var latestNote = review?.Content;
        return MapProgressToResponse(userBook, session, review, latestNote, book.PageCount);
    }

    public async Task<PaginatedResponse<BookResponse>> GetMyBooksAsync(
        long userId, int? statusFilter, int page, int pageSize)
    {
        var query = BaseBookQuery()
            .Where(b => !b.IsDeleted && b.UserBooks.Any(ub => ub.UserId == userId && !ub.IsDeleted));

        if (statusFilter.HasValue)
        {
            var dbStatus = ToDbStatus(statusFilter.Value);
            query = query.Where(b => b.UserBooks.Any(ub =>
                ub.UserId == userId && !ub.IsDeleted && ub.ReadStatus == dbStatus));
        }

        query = query.OrderByDescending(b => b.UserBooks
            .Where(ub => ub.UserId == userId && !ub.IsDeleted)
            .Select(ub => ub.UpdatedAt)
            .FirstOrDefault());

        return await PaginateAsync(query, page, pageSize, userId);
    }

    // ────────────── CATEGORIES / GENRES ──────────────

    public async Task<List<string>> GetGenresAsync()
    {
        return await _db.Categories
            .Where(c => c.IsVisible)
            .OrderByDescending(c => c.Priority)
            .ThenBy(c => c.SortOrder)
            .ThenBy(c => c.Name)
            .Select(c => c.Name)
            .ToListAsync();
    }

    // ────────────── HELPERS ──────────────

    private IQueryable<Book> BaseBookQuery()
        => _db.Books
            .Include(b => b.Author)
            .Include(b => b.CoverAsset)
            .Include(b => b.AddedByUser)
            .Include(b => b.BookCategories).ThenInclude(bc => bc.Category)
            .Include(b => b.FavoritedBy)
            .Include(b => b.UserBooks).ThenInclude(ub => ub.ReadingSessions)
            .Include(b => b.Reviews);

    private async Task<Author> GetOrCreateAuthorAsync(string name)
    {
        var existing = await _db.Authors.FirstOrDefaultAsync(a => EF.Functions.ILike(a.Name, name));
        if (existing is not null) return existing;

        var author = new Author { Name = name, CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow };
        _db.Authors.Add(author);
        return author;
    }

    private async Task<Category> GetOrCreateCategoryAsync(string name)
    {
        var existing = await _db.Categories.FirstOrDefaultAsync(c => EF.Functions.ILike(c.Name, name));
        if (existing is not null) return existing;

        var category = new Category
        {
            Name = name,
            IsVisible = true,
            Priority = 0,
            SortOrder = 0,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };
        _db.Categories.Add(category);
        return category;
    }

    private static BookResponse MapToResponse(Book book, long? userId)
    {
        var firstCategory = book.BookCategories
            .OrderBy(bc => bc.SortOrder)
            .Select(bc => bc.Category)
            .FirstOrDefault();

        var response = new BookResponse
        {
            Id = book.Id,
            Title = book.Title,
            Author = book.Author?.Name ?? string.Empty,
            Publisher = book.Publisher,
            Description = book.Description,
            HistoricalContext = book.HistoricalContext,
            Isbn = book.Isbn,
            CoverImageUrl = book.CoverAsset?.Url,
            FullPdfAssetId = book.FullPdfAssetId,
            PageCount = book.PageCount,
            EstimatedHours = book.EstimatedHours,
            DifficultyLevel = book.DifficultyLevel,
            DifficultyLabelAr = SocialLookupHelper.GetDifficultyLabelAr(book.DifficultyLevel),
            CategoryId = firstCategory?.Id,
            Genre = firstCategory?.Name,
            CategoryNameAr = firstCategory?.NameAr,
            CategorySlug = firstCategory?.Slug,
            Language = book.Language,
            PublishedDate = book.PublishedYear.HasValue
                ? new DateTime(book.PublishedYear.Value, 1, 1, 0, 0, 0, DateTimeKind.Utc)
                : null,
            Rating = book.AverageRating,
            ReviewCount = book.Reviews.Count(r => !r.IsDeleted),
            Priority = book.Priority,
            ApprovalStatus = book.ApprovalStatus,
            CreatedAt = book.CreatedAt,
            AddedByUsername = book.AddedByUser?.Username ?? "NRP Catalog",
            FavoriteCount = book.FavoritedBy.Count,
            ReadCount = book.ReadCount,
            ReadCountLabel = HomeLibraryHelper.FormatCompactCount(book.ReadCount),
            IsTrending = book.IsTrending,
            IsRising = book.IsRising,
            HasCover = !string.IsNullOrWhiteSpace(book.CoverAsset?.Url),
            CoverFallbackColorKey = ReaderMetricsHelper.PickCoverFallbackColorKey(book.Id)
        };

        if (userId.HasValue)
        {
            var myFav = book.FavoritedBy.FirstOrDefault(uf => uf.UserId == userId.Value);
            response.IsFavorited = myFav is not null;
            response.FavoriteRank = myFav?.DisplayOrder;

            var userBook = book.UserBooks.FirstOrDefault(ub => ub.UserId == userId.Value && !ub.IsDeleted);
            if (userBook is not null)
            {
                var session = userBook.ReadingSessions
                    .Where(rs => !rs.IsDeleted)
                    .OrderByDescending(rs => rs.StartTime)
                    .FirstOrDefault();
                var review = book.Reviews.FirstOrDefault(r => r.UserId == userId.Value && !r.IsDeleted);
                response.MyReadingProgress = MapProgressToResponse(userBook, session, review, review?.Content, book.PageCount);
            }
        }

        return response;
    }

    private static ReadingProgressResponse MapProgressToResponse(
        UserBook userBook, ReadingSession? session, BookReview? review, string? notes, int? totalPages)
    {
        var currentPage = session?.LastPage ?? 0;
        return new ReadingProgressResponse
        {
            CurrentPage = currentPage,
            Status = FromDbStatus(userBook.ReadStatus),
            UserRating = review?.Rating,
            Notes = notes,
            PercentComplete = totalPages > 0
                ? Math.Round(Math.Min(100.0, (double)currentPage / totalPages.Value * 100), 1)
                : 0,
            StartedAt = userBook.StartDate,
            FinishedAt = userBook.EndDate
        };
    }

    private static bool IsStaff(string? userType)
        => userType is "admin" or "coordinator";

    private static string? NormalizeDifficulty(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return null;
        var v = value.Trim().ToLowerInvariant();
        if (v is not ("beginner" or "intermediate" or "advanced"))
            throw new InvalidOperationException("DifficultyLevel must be 'beginner', 'intermediate', or 'advanced'.");
        return v;
    }

    private static string NormalizeReadStatusQuery(string raw)
    {
        var v = raw.Trim().ToLowerInvariant().Replace('-', '_');
        return v switch
        {
            "finished" or "completed" or "2" => "finished",
            "reading" or "in_progress" or "1" => "reading",
            "to_read" or "want_to_read" or "wanttoread" or "0" => "to_read",
            "dropped" or "3" => "dropped",
            _ => throw new InvalidOperationException("readStatus must be 'finished', 'reading', 'to_read', or 'dropped'.")
        };
    }

    private static string ToDbStatus(int status) => status switch
    {
        0 => "to_read",
        1 => "reading",
        2 => "finished",
        3 => "dropped",
        _ => "to_read"
    };

    private static string FromDbStatus(string dbStatus) => dbStatus switch
    {
        "to_read" => "WantToRead",
        "reading" => "Reading",
        "finished" => "Finished",
        "dropped" => "Dropped",
        "wishlist" => "Wishlist",
        _ => dbStatus
    };

    private static async Task<PaginatedResponse<BookResponse>> PaginateAsync(
        IQueryable<Book> query, int page, int pageSize, long? userId)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 100);

        var totalCount = await query.CountAsync();
        var totalPages = (int)Math.Ceiling(totalCount / (double)pageSize);

        var items = await query
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return new PaginatedResponse<BookResponse>
        {
            Items = items.Select(b => MapToResponse(b, userId)).ToList(),
            Page = page,
            PageSize = pageSize,
            TotalCount = totalCount,
            TotalPages = totalPages,
            HasPreviousPage = page > 1,
            HasNextPage = page < totalPages
        };
    }
}
