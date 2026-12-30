using MyApi.Models.DTOs;

namespace MyApi.Services;

public interface IBookService
{
    Task<BookResponse> CreateBookAsync(CreateBookRequest request, long userId, string userType);
    Task<BookResponse> GetBookByIdAsync(long bookId, long? userId, string? userType);
    Task<PaginatedResponse<BookResponse>> GetBooksAsync(
        int page, int pageSize, string? search, string? genre,
        string? sortBy, bool descending, long? userId);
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
