using MyApi.Models.DTOs;

namespace MyApi.Services;

public sealed record BookQueryFilter(
    int Page = 1,
    int PageSize = 20,
    string? Search = null,
    string? Genre = null,
    long? CategoryId = null,
    double? MinRating = null,
    int? MinPages = null,
    int? MaxPages = null,
    int? YearFrom = null,
    int? YearTo = null,
    string? Language = null,
    string? ReadStatus = null,
    DateOnly? FromDate = null,
    DateOnly? ToDate = null,
    string? SortBy = null,
    bool Descending = true);

public interface IBookService
{
    Task<BookResponse> CreateBookAsync(CreateBookRequest request, long userId, string userType);
    Task<BookResponse> GetBookByIdAsync(long bookId, long? userId, string? userType);
    Task<List<BookResponse>> GetSimilarBooksAsync(long bookId, int limit, long? userId);
    Task<BookLibraryPageResponse> QueryBooksAsync(BookQueryFilter filter, long? userId);
    Task<BookShelvesResponse> GetCuratedShelvesAsync(int limitPerShelf, bool deduplicateAcrossShelves, long? userId);
    Task<BookResponse> UpdateBookAsync(long bookId, UpdateBookRequest request, long userId, string userType);
    Task DeleteBookAsync(long bookId, long userId, string userType);

    Task<BookResponse> ToggleFavoriteAsync(long bookId, long userId, string? userType);
    Task<PaginatedResponse<BookResponse>> GetFavoritesAsync(long userId, int page, int pageSize);
    Task<OrderedFavoritesResponse> GetOrderedFavoritesAsync(long userId);
    Task<OrderedFavoritesResponse> ReorderFavoritesAsync(long userId, ReorderFavoritesRequest request);
    Task<OrderedFavoritesResponse> MoveFavoriteAsync(long userId, MoveFavoriteRequest request);

    Task<ReadingProgressResponse> UpdateReadingProgressAsync(
        long bookId, UpdateReadingProgressRequest request, long userId);
    Task<PaginatedResponse<BookResponse>> GetMyBooksAsync(
        long userId, int? statusFilter, int page, int pageSize);

    Task<List<string>> GetGenresAsync();
}
