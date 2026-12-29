using Microsoft.EntityFrameworkCore;
using MyApi.Data;
using MyApi.Models;
using MyApi.Models.DTOs;

namespace MyApi.Services;

public interface IBookCommentService
{
    Task<List<BookCommentResponse>> GetCommentsAsync(long bookId);
    Task<BookCommentResponse> CreateAsync(long bookId, CreateBookCommentRequest request, long userId);
    Task DeleteAsync(long commentId, long userId, string userType);
}

public class BookCommentService : IBookCommentService
{
    private readonly AppDbContext _db;

    public BookCommentService(AppDbContext db) => _db = db;

    public async Task<List<BookCommentResponse>> GetCommentsAsync(long bookId)
    {
        if (!await _db.Books.AnyAsync(b => b.Id == bookId && !b.IsDeleted))
            throw new KeyNotFoundException("Book not found.");

        var flat = await _db.BookComments.AsNoTracking()
            .Where(c => c.BookId == bookId && c.Status == "visible")
            .OrderBy(c => c.CreatedAt)
            .ToListAsync();

        return BuildTree(flat, null);
    }

    public async Task<BookCommentResponse> CreateAsync(long bookId, CreateBookCommentRequest request, long userId)
    {
        if (!await _db.Books.AnyAsync(b => b.Id == bookId && !b.IsDeleted))
            throw new KeyNotFoundException("Book not found.");

        if (request.ParentCommentId.HasValue)
        {
            var parentOk = await _db.BookComments.AnyAsync(c =>
                c.Id == request.ParentCommentId.Value && c.BookId == bookId && c.Status == "visible");
            if (!parentOk) throw new KeyNotFoundException("Parent comment not found on this book.");
        }

        var comment = new BookComment
        {
            BookId = bookId,
            UserId = userId,
            ParentCommentId = request.ParentCommentId,
            Content = request.Content.Trim(),
            Status = "visible",
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };
        _db.BookComments.Add(comment);
        await _db.SaveChangesAsync();

        return Map(comment, []);
    }

    public async Task DeleteAsync(long commentId, long userId, string userType)
    {
        var comment = await _db.BookComments.FindAsync(commentId)
            ?? throw new KeyNotFoundException("Comment not found.");

        if (comment.UserId != userId && userType is not ("admin" or "coordinator"))
            throw new UnauthorizedAccessException("You can only delete your own comments.");

        comment.Status = "deleted";
        comment.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();
    }

    private static List<BookCommentResponse> BuildTree(List<BookComment> all, long? parentId)
        => all.Where(c => c.ParentCommentId == parentId)
            .Select(c => Map(c, BuildTree(all, c.Id)))
            .ToList();

    private static BookCommentResponse Map(BookComment c, List<BookCommentResponse> replies) => new()
    {
        Id = c.Id,
        BookId = c.BookId,
        UserId = c.UserId,
        ParentCommentId = c.ParentCommentId,
        Content = c.Content,
        Status = c.Status,
        CreatedAt = c.CreatedAt,
        UpdatedAt = c.UpdatedAt,
        Replies = replies
    };
}
