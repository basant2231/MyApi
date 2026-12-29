using Microsoft.EntityFrameworkCore;
using MyApi.Models;

namespace MyApi.Data;

/// <summary>
/// Maps Phase A entities directly to the live NRP v5.0 PostgreSQL schema (`nrp_dev`).
/// Schema DDL is managed by `database/v5/*.sql` and future EF Core migrations.
/// </summary>
public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<User> Users => Set<User>();
    public DbSet<UserSettings> UserSettings => Set<UserSettings>();
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();
    public DbSet<Asset> Assets => Set<Asset>();
    public DbSet<Author> Authors => Set<Author>();
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<Book> Books => Set<Book>();
    public DbSet<BookCategory> BookCategories => Set<BookCategory>();
    public DbSet<UserFavorite> UserFavorites => Set<UserFavorite>();
    public DbSet<UserBook> UserBooks => Set<UserBook>();
    public DbSet<ReadingSession> ReadingSessions => Set<ReadingSession>();
    public DbSet<BookReview> Reviews => Set<BookReview>();
    public DbSet<BookAnnotation> BookAnnotations => Set<BookAnnotation>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<User>(e =>
        {
            e.ToTable("users");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id").UseIdentityAlwaysColumn();
            e.Property(x => x.Username).HasColumnName("username").HasMaxLength(60).IsRequired();
            e.Property(x => x.Email).HasColumnName("email").HasMaxLength(254).IsRequired();
            e.Property(x => x.PasswordHash).HasColumnName("hashed_password").IsRequired();
            e.Property(x => x.FullName).HasColumnName("full_name").HasMaxLength(150);
            e.Property(x => x.Phone).HasColumnName("phone").HasMaxLength(30);
            e.Property(x => x.Bio).HasColumnName("bio");
            e.Property(x => x.UserType).HasColumnName("user_type").HasMaxLength(20).IsRequired();
            e.Property(x => x.PrimaryGovernorateId).HasColumnName("primary_governorate_id");
            e.Property(x => x.PrimaryInstitutionId).HasColumnName("primary_institution_id");
            e.Property(x => x.Points).HasColumnName("points");
            e.Property(x => x.TierLevel).HasColumnName("tier_level").HasMaxLength(40).IsRequired();
            e.Property(x => x.LevelNumber).HasColumnName("level_number");
            e.Property(x => x.AccountStatus).HasColumnName("account_status").HasMaxLength(30).IsRequired();
            e.Property(x => x.IsActive).HasColumnName("is_active");
            e.Property(x => x.FailedLoginAttempts).HasColumnName("failed_login_attempts");
            e.Property(x => x.LockoutEnd).HasColumnName("lockout_end");
            e.Property(x => x.LastLoginIp).HasColumnName("last_login_ip");
            e.Property(x => x.LastActive).HasColumnName("last_active");
            e.Property(x => x.CreatedAt).HasColumnName("created_at");
            e.Property(x => x.UpdatedAt).HasColumnName("updated_at");
            e.Ignore(x => x.IsLockedOut);

            e.HasIndex(x => x.Email).IsUnique();
            e.HasIndex(x => x.Username).IsUnique();

            e.HasOne(x => x.Settings)
                .WithOne(x => x.User)
                .HasForeignKey<UserSettings>(x => x.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            e.HasMany(x => x.RefreshTokens)
                .WithOne(x => x.User)
                .HasForeignKey(x => x.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<UserSettings>(e =>
        {
            e.ToTable("user_settings");
            e.HasKey(x => x.UserId);
            e.Property(x => x.UserId).HasColumnName("user_id");
            e.Property(x => x.Language).HasColumnName("language").HasMaxLength(10).IsRequired();
            e.Property(x => x.PushNotificationsEnabled).HasColumnName("push_notifications_enabled");
            e.Property(x => x.ProfileVisibility).HasColumnName("profile_visibility").HasMaxLength(20).IsRequired();
            e.Property(x => x.ShowReadingActivity).HasColumnName("show_reading_activity");
            e.Property(x => x.ShowInLeaderboards).HasColumnName("show_in_leaderboards");
            e.Property(x => x.FontScale).HasColumnName("font_scale").HasPrecision(3, 2);
            e.Property(x => x.CreatedAt).HasColumnName("created_at");
            e.Property(x => x.UpdatedAt).HasColumnName("updated_at");
        });

        modelBuilder.Entity<RefreshToken>(e =>
        {
            e.ToTable("refresh_tokens");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id").UseIdentityAlwaysColumn();
            e.Property(x => x.UserId).HasColumnName("user_id");
            e.Property(x => x.TokenHash).HasColumnName("token_hash").HasMaxLength(256).IsRequired();
            e.Property(x => x.ExpiresAt).HasColumnName("expires_at");
            e.Property(x => x.CreatedAt).HasColumnName("created_at");
            e.Property(x => x.CreatedByIp).HasColumnName("created_by_ip");
            e.Property(x => x.UserAgent).HasColumnName("user_agent").HasMaxLength(256);
            e.Property(x => x.RevokedAt).HasColumnName("revoked_at");
            e.Property(x => x.RevokedByIp).HasColumnName("revoked_by_ip");
            e.Property(x => x.ReplacedByTokenHash).HasColumnName("replaced_by_token_hash").HasMaxLength(256);
            e.Ignore(x => x.PlainTextToken);
            e.Ignore(x => x.IsExpired);
            e.Ignore(x => x.IsRevoked);
            e.Ignore(x => x.IsActive);

            e.HasIndex(x => x.TokenHash).IsUnique();
        });

        modelBuilder.Entity<Asset>(e =>
        {
            e.ToTable("assets");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id").UseIdentityAlwaysColumn();
            e.Property(x => x.Url).HasColumnName("url").IsRequired();
            e.Property(x => x.Type).HasColumnName("type").HasMaxLength(30).IsRequired();
            e.Property(x => x.AltText).HasColumnName("alt_text");
            e.Property(x => x.CreatedAt).HasColumnName("created_at");
        });

        modelBuilder.Entity<Author>(e =>
        {
            e.ToTable("authors");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id").UseIdentityAlwaysColumn();
            e.Property(x => x.Name).HasColumnName("name").HasMaxLength(150).IsRequired();
            e.Property(x => x.CreatedAt).HasColumnName("created_at");
            e.Property(x => x.UpdatedAt).HasColumnName("updated_at");
            e.HasIndex(x => x.Name).IsUnique();
        });

        modelBuilder.Entity<Category>(e =>
        {
            e.ToTable("categories");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id").UseIdentityAlwaysColumn();
            e.Property(x => x.ParentCategoryId).HasColumnName("parent_category_id");
            e.Property(x => x.Name).HasColumnName("name").HasMaxLength(100).IsRequired();
            e.Property(x => x.Description).HasColumnName("description");
            e.Property(x => x.IsVisible).HasColumnName("is_visible");
            e.Property(x => x.Priority).HasColumnName("priority");
            e.Property(x => x.SortOrder).HasColumnName("sort_order");
            e.Property(x => x.CreatedAt).HasColumnName("created_at");
            e.Property(x => x.UpdatedAt).HasColumnName("updated_at");
            e.HasIndex(x => x.Name).IsUnique();

            e.HasOne(x => x.ParentCategory)
                .WithMany()
                .HasForeignKey(x => x.ParentCategoryId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Book>(e =>
        {
            e.ToTable("books");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id").UseIdentityAlwaysColumn();
            e.Property(x => x.Title).HasColumnName("title").HasMaxLength(200).IsRequired();
            e.Property(x => x.AuthorId).HasColumnName("author_id");
            e.Property(x => x.Isbn).HasColumnName("isbn").HasMaxLength(17);
            e.Property(x => x.CoverAssetId).HasColumnName("cover_asset_id");
            e.Property(x => x.Publisher).HasColumnName("publisher").HasMaxLength(150);
            e.Property(x => x.PublishedYear).HasColumnName("published_year");
            e.Property(x => x.Language).HasColumnName("language").HasMaxLength(30).IsRequired();
            e.Property(x => x.IsRtl).HasColumnName("is_rtl");
            e.Property(x => x.AverageRating).HasColumnName("average_rating");
            e.Property(x => x.PageCount).HasColumnName("page_count");
            e.Property(x => x.Description).HasColumnName("description").HasMaxLength(2000);
            e.Property(x => x.Priority).HasColumnName("priority");
            e.Property(x => x.ApprovalStatus).HasColumnName("approval_status").HasMaxLength(20).IsRequired();
            e.Property(x => x.ApprovedByUserId).HasColumnName("approved_by_user_id");
            e.Property(x => x.ApprovedAt).HasColumnName("approved_at");
            e.Property(x => x.ReadCount).HasColumnName("read_count");
            e.Property(x => x.IsTrending).HasColumnName("is_trending");
            e.Property(x => x.AddedByUserId).HasColumnName("added_by_user_id");
            e.Property(x => x.UpdatedByUserId).HasColumnName("updated_by_user_id");
            e.Property(x => x.IsDeleted).HasColumnName("is_deleted");
            e.Property(x => x.CreatedAt).HasColumnName("created_at");
            e.Property(x => x.UpdatedAt).HasColumnName("updated_at");

            e.HasIndex(x => x.Isbn).IsUnique();

            e.HasOne(x => x.Author)
                .WithMany(a => a.Books)
                .HasForeignKey(x => x.AuthorId)
                .OnDelete(DeleteBehavior.SetNull);

            e.HasOne(x => x.CoverAsset)
                .WithMany()
                .HasForeignKey(x => x.CoverAssetId)
                .OnDelete(DeleteBehavior.SetNull);

            e.HasOne(x => x.AddedByUser)
                .WithMany()
                .HasForeignKey(x => x.AddedByUserId)
                .OnDelete(DeleteBehavior.SetNull);
        });

        modelBuilder.Entity<BookCategory>(e =>
        {
            e.ToTable("book_categories");
            e.HasKey(x => new { x.BookId, x.CategoryId });
            e.Property(x => x.BookId).HasColumnName("book_id");
            e.Property(x => x.CategoryId).HasColumnName("category_id");
            e.Property(x => x.SortOrder).HasColumnName("sort_order");
            e.Property(x => x.CreatedAt).HasColumnName("created_at");

            e.HasOne(x => x.Book)
                .WithMany(b => b.BookCategories)
                .HasForeignKey(x => x.BookId)
                .OnDelete(DeleteBehavior.Cascade);

            e.HasOne(x => x.Category)
                .WithMany(c => c.BookCategories)
                .HasForeignKey(x => x.CategoryId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<UserFavorite>(e =>
        {
            e.ToTable("user_favorite_books");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id").UseIdentityAlwaysColumn();
            e.Property(x => x.UserId).HasColumnName("user_id");
            e.Property(x => x.BookId).HasColumnName("book_id");
            e.Property(x => x.DisplayOrder).HasColumnName("display_order");
            e.Property(x => x.CreatedAt).HasColumnName("created_at");

            e.HasIndex(x => new { x.UserId, x.BookId }).IsUnique();

            e.HasOne(x => x.User)
                .WithMany()
                .HasForeignKey(x => x.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            e.HasOne(x => x.Book)
                .WithMany(b => b.FavoritedBy)
                .HasForeignKey(x => x.BookId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<UserBook>(e =>
        {
            e.ToTable("user_books");
            e.HasKey(x => new { x.UserId, x.BookId });
            e.Property(x => x.UserId).HasColumnName("user_id");
            e.Property(x => x.BookId).HasColumnName("book_id");
            e.Property(x => x.OwnsCopy).HasColumnName("owns_copy");
            e.Property(x => x.ReadStatus).HasColumnName("read_status").HasMaxLength(20).IsRequired();
            e.Property(x => x.StartDate).HasColumnName("start_date");
            e.Property(x => x.EndDate).HasColumnName("end_date");
            e.Property(x => x.DisplayOrder).HasColumnName("display_order");
            e.Property(x => x.IsDeleted).HasColumnName("is_deleted");
            e.Property(x => x.CreatedAt).HasColumnName("created_at");
            e.Property(x => x.UpdatedAt).HasColumnName("updated_at");

            e.HasOne(x => x.User)
                .WithMany()
                .HasForeignKey(x => x.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            e.HasOne(x => x.Book)
                .WithMany(b => b.UserBooks)
                .HasForeignKey(x => x.BookId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<ReadingSession>(e =>
        {
            e.ToTable("reading_sessions");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id").UseIdentityAlwaysColumn();
            e.Property(x => x.UserId).HasColumnName("user_id");
            e.Property(x => x.BookId).HasColumnName("book_id");
            e.Property(x => x.SessionStatus).HasColumnName("session_status").HasMaxLength(20).IsRequired();
            e.Property(x => x.StartTime).HasColumnName("start_time");
            e.Property(x => x.EndTime).HasColumnName("end_time");
            e.Property(x => x.LastPage).HasColumnName("last_page");
            e.Property(x => x.PagesReadInSession).HasColumnName("pages_read_in_session");
            e.Property(x => x.IsDeleted).HasColumnName("is_deleted");
            e.Property(x => x.UpdatedAt).HasColumnName("updated_at");

            e.HasOne(x => x.UserBook)
                .WithMany(ub => ub.ReadingSessions)
                .HasForeignKey(x => new { x.UserId, x.BookId })
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<BookReview>(e =>
        {
            e.ToTable("reviews");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id").UseIdentityAlwaysColumn();
            e.Property(x => x.UserId).HasColumnName("user_id");
            e.Property(x => x.BookId).HasColumnName("book_id");
            e.Property(x => x.Rating).HasColumnName("rating");
            e.Property(x => x.Content).HasColumnName("content").IsRequired();
            e.Property(x => x.WouldRecommend).HasColumnName("would_recommend");
            e.Property(x => x.IsSpoiler).HasColumnName("is_spoiler");
            e.Property(x => x.IsDeleted).HasColumnName("is_deleted");
            e.Property(x => x.CreatedAt).HasColumnName("created_at");
            e.Property(x => x.UpdatedAt).HasColumnName("updated_at");

            e.HasIndex(x => new { x.UserId, x.BookId }).IsUnique();

            e.HasOne(x => x.User)
                .WithMany()
                .HasForeignKey(x => x.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            e.HasOne(x => x.Book)
                .WithMany(b => b.Reviews)
                .HasForeignKey(x => x.BookId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<BookAnnotation>(e =>
        {
            e.ToTable("book_annotations");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id").UseIdentityAlwaysColumn();
            e.Property(x => x.UserId).HasColumnName("user_id");
            e.Property(x => x.BookId).HasColumnName("book_id");
            e.Property(x => x.PageNumber).HasColumnName("page_number");
            e.Property(x => x.AnnotationType).HasColumnName("annotation_type").HasMaxLength(20).IsRequired();
            e.Property(x => x.Text).HasColumnName("text");
            e.Property(x => x.IsDeleted).HasColumnName("is_deleted");
            e.Property(x => x.CreatedAt).HasColumnName("created_at");
            e.Property(x => x.UpdatedAt).HasColumnName("updated_at");
        });
    }
}
