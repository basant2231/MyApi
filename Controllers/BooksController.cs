using System.Security.Claims;
using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.OutputCaching;
using MyApi.Models;
using MyApi.Models.DTOs;
using MyApi.Services;

namespace MyApi.Controllers;

/// <summary>
/// BOOKS CONTROLLER — Full CRUD with search, favorites, and reading progress.
/// 
/// PUBLIC (no token needed):
///   GET  /api/books              → Browse all books (search, filter, paginate)
///   GET  /api/books/{id}         → Get book details
///   GET  /api/books/genres       → List all genres
/// 
/// PROTECTED (requires token):
///   POST   /api/books            → Add a new book
///   PUT    /api/books/{id}       → Update a book (only your own)
///   DELETE /api/books/{id}       → Delete a book (only your own)
///   POST   /api/books/{id}/favorite     → Toggle favorite on/off
///   GET    /api/books/my/favorites      → Get my favorited books
///   PUT    /api/books/{id}/progress     → Update reading progress
///   GET    /api/books/my/library        → Get my reading library
/// </summary>
[ApiController]
[Route("api/books")]
[Tags("Books")]
[Produces("application/json")]
public class BooksController : ControllerBase
{
    private readonly IBookService _bookService;
    private readonly IValidator<CreateBookRequest> _createValidator;
    private readonly IValidator<UpdateBookRequest> _updateValidator;
    private readonly IValidator<UpdateReadingProgressRequest> _progressValidator;

    public BooksController(
        IBookService bookService,
        IValidator<CreateBookRequest> createValidator,
        IValidator<UpdateBookRequest> updateValidator,
        IValidator<UpdateReadingProgressRequest> progressValidator)
    {
        _bookService = bookService;
        _createValidator = createValidator;
        _updateValidator = updateValidator;
        _progressValidator = progressValidator;
    }

    // ────────────── PUBLIC ENDPOINTS ──────────────

    /// <summary>
    /// Browse all books with search (title/author/ISBN/category), multi-filters, facets, pagination, and sorting.
    /// </summary>
    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<BookLibraryPageResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> GetBooks(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        [FromQuery] string? search = null,
        [FromQuery] string? genre = null,
        [FromQuery] long? categoryId = null,
        [FromQuery] double? minRating = null,
        [FromQuery] int? minPages = null,
        [FromQuery] int? maxPages = null,
        [FromQuery] int? yearFrom = null,
        [FromQuery] int? yearTo = null,
        [FromQuery] string? language = null,
        [FromQuery] string? readStatus = null,
        [FromQuery] DateOnly? fromDate = null,
        [FromQuery] DateOnly? toDate = null,
        [FromQuery] string? sortBy = null,
        [FromQuery] bool descending = true)
    {
        if (search is { Length: > 100 })
            return BadRequest(ApiResponse.Fail("Search query cannot exceed 100 characters."));
        if (minRating.HasValue && (minRating.Value < 0 || minRating.Value > 5))
            return BadRequest(ApiResponse.Fail("minRating must be between 0 and 5."));
        if (minPages.HasValue && maxPages.HasValue && minPages.Value > maxPages.Value)
            return BadRequest(ApiResponse.Fail("minPages cannot exceed maxPages."));
        if (yearFrom.HasValue && yearTo.HasValue && yearFrom.Value > yearTo.Value)
            return BadRequest(ApiResponse.Fail("yearFrom cannot exceed yearTo."));
        if (fromDate.HasValue && toDate.HasValue && fromDate.Value > toDate.Value)
            return BadRequest(ApiResponse.Fail("fromDate cannot be after toDate."));

        var userId = GetUserId();
        if (!string.IsNullOrWhiteSpace(readStatus) && !userId.HasValue)
            return Unauthorized(ApiResponse.Fail("Authentication is required to filter by readStatus.", 401));

        try
        {
            var filter = new BookQueryFilter(
                page, pageSize, search, genre, categoryId, minRating, minPages, maxPages,
                yearFrom, yearTo, language, readStatus, fromDate, toDate, sortBy, descending);
            var result = await _bookService.QueryBooksAsync(filter, userId);
            return Ok(ApiResponse<BookLibraryPageResponse>.Ok(result));
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(ApiResponse.Fail(ex.Message));
        }
    }

    /// <summary>
    /// Curated category book carousels for Home &amp; Library screens with optional cross-shelf deduplication.
    /// </summary>
    [HttpGet("shelves")]
    [ProducesResponseType(typeof(ApiResponse<BookShelvesResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetCuratedShelves(
        [FromQuery] int limitPerShelf = 10,
        [FromQuery] bool deduplicateAcrossShelves = true)
    {
        var userId = GetUserId();
        var shelves = await _bookService.GetCuratedShelvesAsync(limitPerShelf, deduplicateAcrossShelves, userId);
        return Ok(ApiResponse<BookShelvesResponse>.Ok(shelves));
    }

    /// <summary>
    /// Get a single book by ID.
    /// </summary>
    [HttpGet("{id:long}")]
    [ProducesResponseType(typeof(ApiResponse<BookResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetBook(long id)
    {
        try
        {
            var userId = GetUserId();
            var book = await _bookService.GetBookByIdAsync(id, userId, GetUserType());
            return Ok(ApiResponse<BookResponse>.Ok(book));
        }
        catch (KeyNotFoundException)
        {
            return NotFound(ApiResponse.Fail("Book not found.", 404));
        }
    }

    /// <summary>
    /// Get similar books for the Book Detail `مشابه` tab (matched by author &amp; category overlap).
    /// </summary>
    [HttpGet("{id:long}/similar")]
    [ProducesResponseType(typeof(ApiResponse<List<BookResponse>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetSimilarBooks(long id, [FromQuery] int limit = 10)
    {
        try
        {
            var items = await _bookService.GetSimilarBooksAsync(id, limit, GetUserId());
            return Ok(ApiResponse<List<BookResponse>>.Ok(items));
        }
        catch (KeyNotFoundException)
        {
            return NotFound(ApiResponse.Fail("Book not found.", 404));
        }
    }

    /// <summary>
    /// Get all available genres.
    /// </summary>
    [HttpGet("genres")]
    [OutputCache(PolicyName = "PublicReference60s")]
    [ProducesResponseType(typeof(ApiResponse<List<string>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetGenres()
    {
        var genres = await _bookService.GetGenresAsync();
        return Ok(ApiResponse<List<string>>.Ok(genres));
    }

    // ────────────── PROTECTED ENDPOINTS ──────────────

    /// <summary>
    /// Add a new book.
    /// </summary>
    [Authorize]
    [HttpPost]
    [ProducesResponseType(typeof(ApiResponse<BookResponse>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> CreateBook([FromBody] CreateBookRequest request)
    {
        var validation = await _createValidator.ValidateAsync(request);
        if (!validation.IsValid)
            return BadRequest(ApiResponse.Fail("Validation failed.", 400,
                validation.Errors.Select(e => e.ErrorMessage).ToList()));

        try
        {
            var userId = GetRequiredUserId();
            var book = await _bookService.CreateBookAsync(request, userId, GetUserType() ?? "participant");
            return StatusCode(201, ApiResponse<BookResponse>.Created(book, "Book added successfully."));
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(ApiResponse.Fail(ex.Message));
        }
    }

    /// <summary>
    /// Update a book (only the user who added it can update).
    /// Partial update — only send fields you want to change.
    /// </summary>
    [Authorize]
    [HttpPut("{id:long}")]
    [ProducesResponseType(typeof(ApiResponse<BookResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UpdateBook(long id, [FromBody] UpdateBookRequest request)
    {
        var validation = await _updateValidator.ValidateAsync(request);
        if (!validation.IsValid)
            return BadRequest(ApiResponse.Fail("Validation failed.", 400,
                validation.Errors.Select(e => e.ErrorMessage).ToList()));

        try
        {
            var userId = GetRequiredUserId();
            var book = await _bookService.UpdateBookAsync(id, request, userId, GetUserType() ?? "participant");
            return Ok(ApiResponse<BookResponse>.Ok(book, "Book updated successfully."));
        }
        catch (KeyNotFoundException)
        {
            return NotFound(ApiResponse.Fail("Book not found.", 404));
        }
        catch (UnauthorizedAccessException ex)
        {
            return StatusCode(403, ApiResponse.Fail(ex.Message, 403));
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(ApiResponse.Fail(ex.Message));
        }
    }

    /// <summary>
    /// Delete a book (only the user who added it can delete).
    /// </summary>
    [Authorize]
    [HttpDelete("{id:long}")]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteBook(long id)
    {
        try
        {
            var userId = GetRequiredUserId();
            await _bookService.DeleteBookAsync(id, userId, GetUserType() ?? "participant");
            return Ok(ApiResponse.Ok("Book deleted successfully."));
        }
        catch (KeyNotFoundException)
        {
            return NotFound(ApiResponse.Fail("Book not found.", 404));
        }
        catch (UnauthorizedAccessException ex)
        {
            return StatusCode(403, ApiResponse.Fail(ex.Message, 403));
        }
    }

    // ────────────── FAVORITES ──────────────

    /// <summary>
    /// Toggle favorite on a book (add if not favorited, remove if already favorited).
    /// </summary>
    [Authorize]
    [HttpPost("{id:long}/favorite")]
    [ProducesResponseType(typeof(ApiResponse<BookResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ToggleFavorite(long id)
    {
        try
        {
            var userId = GetRequiredUserId();
            var book = await _bookService.ToggleFavoriteAsync(id, userId, GetUserType());
            var message = book.IsFavorited ? "Book added to favorites." : "Book removed from favorites.";
            return Ok(ApiResponse<BookResponse>.Ok(book, message));
        }
        catch (KeyNotFoundException)
        {
            return NotFound(ApiResponse.Fail("Book not found.", 404));
        }
    }

    /// <summary>
    /// Get my favorited books.
    /// </summary>
    [Authorize]
    [HttpGet("my/favorites")]
    [ProducesResponseType(typeof(ApiResponse<PaginatedResponse<BookResponse>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetMyFavorites(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20)
    {
        var userId = GetRequiredUserId();
        var result = await _bookService.GetFavoritesAsync(userId, page, pageSize);
        return Ok(ApiResponse<PaginatedResponse<BookResponse>>.Ok(result));
    }

    /// <summary>
    /// Get my ordered favorites shelf (contiguous 1..N ranks + optimistic version token).
    /// </summary>
    [Authorize]
    [HttpGet("my/favorites/ordered")]
    [ProducesResponseType(typeof(ApiResponse<OrderedFavoritesResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetOrderedFavorites()
    {
        var userId = GetRequiredUserId();
        return Ok(ApiResponse<OrderedFavoritesResponse>.Ok(await _bookService.GetOrderedFavoritesAsync(userId)));
    }

    /// <summary>
    /// Atomically reorder all favorited books (strict 1..N permutation with optimistic concurrency).
    /// </summary>
    [Authorize]
    [HttpPut("my/favorites/reorder")]
    [ProducesResponseType(typeof(ApiResponse<OrderedFavoritesResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> ReorderFavorites([FromBody] ReorderFavoritesRequest request)
    {
        var userId = GetRequiredUserId();
        try
        {
            var updated = await _bookService.ReorderFavoritesAsync(userId, request);
            return Ok(ApiResponse<OrderedFavoritesResponse>.Ok(updated, "Favorites order updated."));
        }
        catch (FavoritesConflictException ex)
        {
            return Conflict(ApiResponse.Fail(ex.Message, 409));
        }
        catch (FavoritesUnprocessableException ex)
        {
            return UnprocessableEntity(ApiResponse.Fail(ex.Message, 422));
        }
    }

    /// <summary>
    /// Move a single favorited book to target 1-based rank (atomic 1..N re-index + version guard).
    /// </summary>
    [Authorize]
    [HttpPost("my/favorites/move")]
    [ProducesResponseType(typeof(ApiResponse<OrderedFavoritesResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> MoveFavorite([FromBody] MoveFavoriteRequest request)
    {
        var userId = GetRequiredUserId();
        try
        {
            var updated = await _bookService.MoveFavoriteAsync(userId, request);
            return Ok(ApiResponse<OrderedFavoritesResponse>.Ok(updated, "Favorite moved."));
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(ApiResponse.Fail(ex.Message, 404));
        }
        catch (FavoritesConflictException ex)
        {
            return Conflict(ApiResponse.Fail(ex.Message, 409));
        }
    }

    // ────────────── READING PROGRESS ──────────────

    /// <summary>
    /// Update reading progress for a book.
    /// Status: 0=WantToRead, 1=Reading, 2=Finished, 3=Dropped
    /// </summary>
    [Authorize]
    [HttpPut("{id:long}/progress")]
    [ProducesResponseType(typeof(ApiResponse<ReadingProgressResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UpdateProgress(long id, [FromBody] UpdateReadingProgressRequest request)
    {
        var validation = await _progressValidator.ValidateAsync(request);
        if (!validation.IsValid)
            return BadRequest(ApiResponse.Fail("Validation failed.", 400,
                validation.Errors.Select(e => e.ErrorMessage).ToList()));

        try
        {
            var userId = GetRequiredUserId();
            var progress = await _bookService.UpdateReadingProgressAsync(id, request, userId);
            return Ok(ApiResponse<ReadingProgressResponse>.Ok(progress, "Reading progress updated."));
        }
        catch (KeyNotFoundException)
        {
            return NotFound(ApiResponse.Fail("Book not found.", 404));
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(ApiResponse.Fail(ex.Message));
        }
    }

    /// <summary>
    /// Get my reading library (books I've started tracking).
    /// Filter by status: ?status=1 (Reading), ?status=2 (Finished), etc.
    /// </summary>
    [Authorize]
    [HttpGet("my/library")]
    [ProducesResponseType(typeof(ApiResponse<PaginatedResponse<BookResponse>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetMyLibrary(
        [FromQuery] int? status = null,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20)
    {
        var userId = GetRequiredUserId();
        var result = await _bookService.GetMyBooksAsync(userId, status, page, pageSize);
        return Ok(ApiResponse<PaginatedResponse<BookResponse>>.Ok(result));
    }

    // ────────────── HELPERS ──────────────

    private long? GetUserId()
    {
        var claim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        return claim is not null && long.TryParse(claim, out var id) ? id : null;
    }

    private long GetRequiredUserId()
    {
        return GetUserId() ?? throw new UnauthorizedAccessException("User not authenticated.");
    }

    private string? GetUserType()
        => User.FindFirst("user_type")?.Value ?? User.FindFirst(ClaimTypes.Role)?.Value;
}

