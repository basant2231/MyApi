using Microsoft.EntityFrameworkCore;
using MyApi.Data;
using MyApi.Models;
using MyApi.Models.DTOs;

namespace MyApi.Services;

public interface ICategoryService
{
    Task<List<CategoryResponse>> GetCategoriesAsync(bool visibleOnly, long? userId);
    Task<List<CategoryTreeResponse>> GetTreeAsync(bool visibleOnly, long? userId);
    Task<CategoryTreeResponse> GetSubtreeAsync(long categoryId, long? userId);
    Task<CategoryResponse> CreateAsync(CreateCategoryRequest request);
    Task<CategoryResponse> UpdateAsync(long categoryId, UpdateCategoryRequest request);
    Task DeleteAsync(long categoryId);
    Task<bool> ToggleFavoriteAsync(long categoryId, long userId);
    Task<List<CategoryResponse>> GetFavoritesAsync(long userId);
}

public class CategoryService : ICategoryService
{
    private readonly AppDbContext _db;

    public CategoryService(AppDbContext db) => _db = db;

    public async Task<List<CategoryResponse>> GetCategoriesAsync(bool visibleOnly, long? userId)
    {
        var all = await LoadCategoriesAsync(visibleOnly, userId);
        return all;
    }

    public async Task<List<CategoryTreeResponse>> GetTreeAsync(bool visibleOnly, long? userId)
    {
        var flat = await LoadCategoriesAsync(visibleOnly, userId);
        return BuildForest(flat, null);
    }

    public async Task<CategoryTreeResponse> GetSubtreeAsync(long categoryId, long? userId)
    {
        var flat = await LoadCategoriesAsync(false, userId);
        var root = flat.FirstOrDefault(c => c.Id == categoryId)
            ?? throw new KeyNotFoundException("Category not found.");

        return new CategoryTreeResponse
        {
            Id = root.Id,
            ParentCategoryId = root.ParentCategoryId,
            Name = root.Name,
            Slug = root.Slug,
            NameAr = root.NameAr,
            NameEn = root.NameEn,
            Description = root.Description,
            IconUrl = root.IconUrl,
            RouteTarget = root.RouteTarget,
            IsVisible = root.IsVisible,
            Priority = root.Priority,
            SortOrder = root.SortOrder,
            BookCount = root.BookCount,
            IsFavorited = root.IsFavorited,
            Children = BuildForest(flat, root.Id)
        };
    }

    public async Task<CategoryResponse> CreateAsync(CreateCategoryRequest request)
    {
        var name = request.Name.Trim();
        if (await _db.Categories.AnyAsync(c => EF.Functions.ILike(c.Name, name)))
            throw new InvalidOperationException("A category with this name already exists.");

        if (request.ParentCategoryId.HasValue &&
            !await _db.Categories.AnyAsync(c => c.Id == request.ParentCategoryId.Value))
            throw new KeyNotFoundException("Parent category not found.");

        var baseSlug = string.Concat(name.ToLowerInvariant().Select(ch => char.IsLetterOrDigit(ch) ? ch : '-')).Trim('-');
        if (string.IsNullOrWhiteSpace(baseSlug)) baseSlug = "category";
        var slug = baseSlug;
        var suffix = 2;
        while (await _db.Categories.AnyAsync(c => c.Slug == slug))
            slug = $"{baseSlug}-{suffix++}";

        var entity = new Category
        {
            ParentCategoryId = request.ParentCategoryId,
            Name = name,
            Slug = slug,
            RouteTarget = "/sections/library",
            Description = request.Description?.Trim(),
            IsVisible = request.IsVisible,
            Priority = request.Priority,
            SortOrder = request.SortOrder,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };
        _db.Categories.Add(entity);
        await _db.SaveChangesAsync();

        return MapFlat(entity, 0, false);
    }

    public async Task<CategoryResponse> UpdateAsync(long categoryId, UpdateCategoryRequest request)
    {
        var entity = await _db.Categories.FindAsync(categoryId)
            ?? throw new KeyNotFoundException("Category not found.");

        if (request.Name is not null)
        {
            var trimmed = request.Name.Trim();
            if (await _db.Categories.AnyAsync(c => c.Id != categoryId && EF.Functions.ILike(c.Name, trimmed)))
                throw new InvalidOperationException("A category with this name already exists.");
            entity.Name = trimmed;
        }
        if (request.Description is not null) entity.Description = request.Description.Trim();
        if (request.IsVisible.HasValue) entity.IsVisible = request.IsVisible.Value;
        if (request.Priority.HasValue) entity.Priority = request.Priority.Value;
        if (request.SortOrder.HasValue) entity.SortOrder = request.SortOrder.Value;
        if (request.UpdateParent)
        {
            if (request.ParentCategoryId == categoryId)
                throw new InvalidOperationException("A category cannot be its own parent.");
            if (request.ParentCategoryId.HasValue &&
                !await _db.Categories.AnyAsync(c => c.Id == request.ParentCategoryId.Value))
                throw new KeyNotFoundException("Parent category not found.");
            entity.ParentCategoryId = request.ParentCategoryId;
        }
        entity.UpdatedAt = DateTime.UtcNow;

        // PostgreSQL trigger `trg_categories_prevent_cycle` also prevents indirect cycles
        await _db.SaveChangesAsync();

        var count = await _db.BookCategories.CountAsync(bc => bc.CategoryId == categoryId && !bc.Book.IsDeleted && bc.Book.ApprovalStatus == "approved");
        return MapFlat(entity, count, false);
    }

    public async Task DeleteAsync(long categoryId)
    {
        var entity = await _db.Categories.FindAsync(categoryId)
            ?? throw new KeyNotFoundException("Category not found.");

        if (await _db.Categories.AnyAsync(c => c.ParentCategoryId == categoryId))
            throw new InvalidOperationException("Remove or reassign child categories before deleting this category.");

        _db.Categories.Remove(entity);
        await _db.SaveChangesAsync();
    }

    public async Task<bool> ToggleFavoriteAsync(long categoryId, long userId)
    {
        if (!await _db.Categories.AnyAsync(c => c.Id == categoryId))
            throw new KeyNotFoundException("Category not found.");

        var existing = await _db.UserFavoriteCategories
            .FirstOrDefaultAsync(f => f.UserId == userId && f.CategoryId == categoryId);

        if (existing is not null)
        {
            _db.UserFavoriteCategories.Remove(existing);
            await _db.SaveChangesAsync();
            return false;
        }

        _db.UserFavoriteCategories.Add(new UserFavoriteCategory
        {
            UserId = userId,
            CategoryId = categoryId,
            CreatedAt = DateTime.UtcNow
        });
        await _db.SaveChangesAsync();
        return true;
    }

    public async Task<List<CategoryResponse>> GetFavoritesAsync(long userId)
    {
        var favIds = await _db.UserFavoriteCategories
            .Where(f => f.UserId == userId)
            .Select(f => f.CategoryId)
            .ToListAsync();

        if (favIds.Count == 0) return [];
        var all = await LoadCategoriesAsync(false, userId);
        return all.Where(c => favIds.Contains(c.Id)).ToList();
    }

    private async Task<List<CategoryResponse>> LoadCategoriesAsync(bool visibleOnly, long? userId)
    {
        var query = _db.Categories.AsNoTracking().AsQueryable();
        if (visibleOnly) query = query.Where(c => c.IsVisible);

        var categories = await query
            .Include(c => c.IconAsset)
            .OrderByDescending(c => c.Priority)
            .ThenBy(c => c.SortOrder)
            .ThenBy(c => c.Name)
            .ToListAsync();

        var counts = await _db.BookCategories
            .Where(bc => !bc.Book.IsDeleted && bc.Book.ApprovalStatus == "approved")
            .GroupBy(bc => bc.CategoryId)
            .Select(g => new { g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.Key, x => x.Count);

        var favSet = userId.HasValue
            ? (await _db.UserFavoriteCategories
                .Where(f => f.UserId == userId.Value)
                .Select(f => f.CategoryId)
                .ToListAsync()).ToHashSet()
            : [];

        return categories.Select(c => MapFlat(c, counts.GetValueOrDefault(c.Id), favSet.Contains(c.Id))).ToList();
    }

    private static List<CategoryTreeResponse> BuildForest(List<CategoryResponse> flat, long? parentId)
        => flat.Where(c => c.ParentCategoryId == parentId)
            .Select(c => new CategoryTreeResponse
            {
                Id = c.Id,
                ParentCategoryId = c.ParentCategoryId,
                Name = c.Name,
                Slug = c.Slug,
                NameAr = c.NameAr,
                NameEn = c.NameEn,
                Description = c.Description,
                IconUrl = c.IconUrl,
                RouteTarget = c.RouteTarget,
                IsVisible = c.IsVisible,
                Priority = c.Priority,
                SortOrder = c.SortOrder,
                BookCount = c.BookCount,
                IsFavorited = c.IsFavorited,
                Children = BuildForest(flat, c.Id)
            }).ToList();

    private static CategoryResponse MapFlat(Category c, int bookCount, bool isFav) => new()
    {
        Id = c.Id,
        ParentCategoryId = c.ParentCategoryId,
        Name = c.Name,
        Slug = c.Slug,
        NameAr = c.NameAr,
        NameEn = c.NameEn,
        Description = c.Description,
        IconUrl = c.IconAsset?.Url,
        RouteTarget = c.RouteTarget,
        IsVisible = c.IsVisible,
        Priority = c.Priority,
        SortOrder = c.SortOrder,
        BookCount = bookCount,
        IsFavorited = isFav
    };
}
