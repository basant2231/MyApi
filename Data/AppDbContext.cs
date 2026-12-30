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
    public DbSet<UserFavoriteCategory> UserFavoriteCategories => Set<UserFavoriteCategory>();
    public DbSet<BookComment> BookComments => Set<BookComment>();
    public DbSet<BookSubmission> BookSubmissions => Set<BookSubmission>();
    public DbSet<BookSubmissionAsset> BookSubmissionAssets => Set<BookSubmissionAsset>();
    public DbSet<Complaint> Complaints => Set<Complaint>();
    public DbSet<ComplaintUpdate> ComplaintUpdates => Set<ComplaintUpdate>();
    public DbSet<Governorate> Governorates => Set<Governorate>();
    public DbSet<GovernoratePerformance> GovernoratePerformances => Set<GovernoratePerformance>();
    public DbSet<Faq> Faqs => Set<Faq>();
    public DbSet<CompetitionSeason> CompetitionSeasons => Set<CompetitionSeason>();
    public DbSet<CompetitionCategory> CompetitionCategories => Set<CompetitionCategory>();
    public DbSet<CompetitionStage> CompetitionStages => Set<CompetitionStage>();
    public DbSet<CompetitionQuota> CompetitionQuotas => Set<CompetitionQuota>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();
    public DbSet<InstitutionType> InstitutionTypes => Set<InstitutionType>();
    public DbSet<EducationalAdministration> EducationalAdministrations => Set<EducationalAdministration>();
    public DbSet<EducationalInstitution> EducationalInstitutions => Set<EducationalInstitution>();
    public DbSet<PasswordResetToken> PasswordResetTokens => Set<PasswordResetToken>();
    public DbSet<MfaMethod> MfaMethods => Set<MfaMethod>();
    public DbSet<MfaChallenge> MfaChallenges => Set<MfaChallenge>();
    public DbSet<CompetitionRegistration> CompetitionRegistrations => Set<CompetitionRegistration>();
    public DbSet<CompetitionSubmission> CompetitionSubmissions => Set<CompetitionSubmission>();
    public DbSet<CompetitionSubmissionItem> CompetitionSubmissionItems => Set<CompetitionSubmissionItem>();
    public DbSet<CompetitionWinner> CompetitionWinners => Set<CompetitionWinner>();
    public DbSet<CompetitionWinnerBook> CompetitionWinnerBooks => Set<CompetitionWinnerBook>();
    public DbSet<Achievement> Achievements => Set<Achievement>();
    public DbSet<AchievementRequirement> AchievementRequirements => Set<AchievementRequirement>();
    public DbSet<UserAchievement> UserAchievements => Set<UserAchievement>();
    public DbSet<ReadingChallenge> ReadingChallenges => Set<ReadingChallenge>();
    public DbSet<UserChallenge> UserChallenges => Set<UserChallenge>();
    public DbSet<UserDailyActivity> UserDailyActivities => Set<UserDailyActivity>();
    public DbSet<UserStreak> UserStreaks => Set<UserStreak>();
    public DbSet<PointTransaction> PointTransactions => Set<PointTransaction>();
    public DbSet<Notification> Notifications => Set<Notification>();
    public DbSet<Conversation> Conversations => Set<Conversation>();
    public DbSet<ConversationParticipant> ConversationParticipants => Set<ConversationParticipant>();
    public DbSet<DirectMessage> DirectMessages => Set<DirectMessage>();
    public DbSet<BroadcastCampaign> BroadcastCampaigns => Set<BroadcastCampaign>();
    public DbSet<BroadcastRecipient> BroadcastRecipients => Set<BroadcastRecipient>();
    public DbSet<Community> Communities => Set<Community>();
    public DbSet<CommunityMember> CommunityMembers => Set<CommunityMember>();
    public DbSet<CommunityPost> CommunityPosts => Set<CommunityPost>();
    public DbSet<PostReaction> PostReactions => Set<PostReaction>();
    public DbSet<DiscussionThread> DiscussionThreads => Set<DiscussionThread>();
    public DbSet<ThreadVote> ThreadVotes => Set<ThreadVote>();
    public DbSet<Quote> Quotes => Set<Quote>();
    public DbSet<AiInterviewSession> AiInterviewSessions => Set<AiInterviewSession>();
    public DbSet<AiInterviewQuestion> AiInterviewQuestions => Set<AiInterviewQuestion>();
    public DbSet<AiInterviewAnswer> AiInterviewAnswers => Set<AiInterviewAnswer>();
    public DbSet<AiMessage> AiMessages => Set<AiMessage>();
    public DbSet<AiEvaluation> AiEvaluations => Set<AiEvaluation>();
    public DbSet<AiEvaluationScore> AiEvaluationScores => Set<AiEvaluationScore>();
    public DbSet<AiImprovementPlan> AiImprovementPlans => Set<AiImprovementPlan>();
    public DbSet<AiRecommendation> AiRecommendations => Set<AiRecommendation>();
    public DbSet<CoordinatorProfile> CoordinatorProfiles => Set<CoordinatorProfile>();
    public DbSet<CoordinatorVerification> CoordinatorVerifications => Set<CoordinatorVerification>();
    public DbSet<CoordinatorAssignment> CoordinatorAssignments => Set<CoordinatorAssignment>();
    public DbSet<ReportExport> ReportExports => Set<ReportExport>();

    // Extended tables (34 — bringing coverage to 104/104 SQL tables)
    public DbSet<EvaluationCommittee> EvaluationCommittees => Set<EvaluationCommittee>();
    public DbSet<CommitteeMember> CommitteeMembers => Set<CommitteeMember>();
    public DbSet<EvaluationRubric> EvaluationRubrics => Set<EvaluationRubric>();
    public DbSet<EvaluationCriterion> EvaluationCriteria => Set<EvaluationCriterion>();
    public DbSet<EvaluationAssignment> EvaluationAssignments => Set<EvaluationAssignment>();
    public DbSet<Evaluation> Evaluations => Set<Evaluation>();
    public DbSet<EvaluationScore> EvaluationScores => Set<EvaluationScore>();
    public DbSet<CompetitionStageHistory> CompetitionStageHistories => Set<CompetitionStageHistory>();
    public DbSet<CompetitionResult> CompetitionResults => Set<CompetitionResult>();
    public DbSet<BookClub> BookClubs => Set<BookClub>();
    public DbSet<ClubSession> ClubSessions => Set<ClubSession>();
    public DbSet<UserClubMembership> UserClubMemberships => Set<UserClubMembership>();
    public DbSet<Poll> Polls => Set<Poll>();
    public DbSet<PollOption> PollOptions => Set<PollOption>();
    public DbSet<PollVote> PollVotes => Set<PollVote>();
    public DbSet<Tag> Tags => Set<Tag>();
    public DbSet<PostTag> PostTags => Set<PostTag>();
    public DbSet<SocialShare> SocialShares => Set<SocialShare>();
    public DbSet<UserFollow> UserFollows => Set<UserFollow>();
    public DbSet<BookExternalSync> BookExternalSyncs => Set<BookExternalSync>();
    public DbSet<BookShelf> BookShelves => Set<BookShelf>();
    public DbSet<ContentReport> ContentReports => Set<ContentReport>();
    public DbSet<StreakRecoveryEvent> StreakRecoveryEvents => Set<StreakRecoveryEvent>();
    public DbSet<LargeAsset> LargeAssets => Set<LargeAsset>();
    public DbSet<AiRequestLog> AiRequestLogs => Set<AiRequestLog>();
    public DbSet<AnalyticsEvent> AnalyticsEvents => Set<AnalyticsEvent>();
    public DbSet<ApiKey> ApiKeys => Set<ApiKey>();
    public DbSet<BroadcastDeliveryAttempt> BroadcastDeliveryAttempts => Set<BroadcastDeliveryAttempt>();
    public DbSet<OfflineChange> OfflineChanges => Set<OfflineChange>();
    public DbSet<GovernorateStats> GovernorateStats => Set<GovernorateStats>();
    public DbSet<MaintenanceLog> MaintenanceLogs => Set<MaintenanceLog>();
    public DbSet<NotificationAudit> NotificationAudits => Set<NotificationAudit>();
    public DbSet<RecommendationLog> RecommendationLogs => Set<RecommendationLog>();
    public DbSet<UserInterest> UserInterests => Set<UserInterest>();
    public DbSet<TierThreshold> TierThresholds => Set<TierThreshold>();
    public DbSet<UserBookmarkedClub> UserBookmarkedClubs => Set<UserBookmarkedClub>();
    public DbSet<CompetitionPrize> CompetitionPrizes => Set<CompetitionPrize>();
    public DbSet<GovernorateRankSnapshot> GovernorateRankSnapshots => Set<GovernorateRankSnapshot>();
    public DbSet<QuoteLike> QuoteLikes => Set<QuoteLike>();
    public DbSet<CommunityMessage> CommunityMessages => Set<CommunityMessage>();
    public DbSet<CommunityMessageReaction> CommunityMessageReactions => Set<CommunityMessageReaction>();
    public DbSet<SyncConflict> SyncConflicts => Set<SyncConflict>();

    // Extended read-only views & materialized views (10 — bringing coverage to 11/11)
    public DbSet<BookmarkViewRow> BookmarksView => Set<BookmarkViewRow>();
    public DbSet<HighlightViewRow> HighlightsView => Set<HighlightViewRow>();
    public DbSet<NoteViewRow> NotesView => Set<NoteViewRow>();
    public DbSet<BookCatalogViewRow> BooksCatalogView => Set<BookCatalogViewRow>();
    public DbSet<CommunityActivityViewRow> CommunityActivityView => Set<CommunityActivityViewRow>();
    public DbSet<UserReadingStatsViewRow> UserReadingStatsView => Set<UserReadingStatsViewRow>();
    public DbSet<UserReadingActivityMvRow> UserReadingActivityMv => Set<UserReadingActivityMvRow>();
    public DbSet<SeasonCategoryRankingMvRow> SeasonCategoryRankingsMv => Set<SeasonCategoryRankingMvRow>();
    public DbSet<EvaluationStatisticMvRow> EvaluationStatisticsMv => Set<EvaluationStatisticMvRow>();
    public DbSet<HistoricalSeasonResultMvRow> HistoricalSeasonResultsMv => Set<HistoricalSeasonResultMvRow>();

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
            e.Property(x => x.ProfilePictureId).HasColumnName("profile_picture_id");
            e.Property(x => x.UserType).HasColumnName("user_type").HasMaxLength(20).IsRequired();
            e.Property(x => x.PrimaryGovernorateId).HasColumnName("primary_governorate_id");
            e.Property(x => x.PrimaryInstitutionId).HasColumnName("primary_institution_id");
            e.Property(x => x.EducationalStage).HasColumnName("educational_stage").HasMaxLength(80);
            e.Property(x => x.AcademicGrade).HasColumnName("academic_grade").HasMaxLength(60);
            e.Property(x => x.DateOfBirth).HasColumnName("date_of_birth");
            e.Property(x => x.TermsAcceptedAt).HasColumnName("terms_accepted_at");
            e.Property(x => x.TermsVersion).HasColumnName("terms_version").HasMaxLength(20);
            e.Property(x => x.Points).HasColumnName("points");
            e.Property(x => x.TierLevel).HasColumnName("tier_level").HasMaxLength(40).IsRequired();
            e.Property(x => x.LevelNumber).HasColumnName("level_number");
            e.Property(x => x.ActiveBadgeId).HasColumnName("active_badge_id");
            e.Property(x => x.FavoritesVersion).HasColumnName("favorites_version");
            e.Property(x => x.SelectedCategoryId).HasColumnName("selected_category_id");
            e.Property(x => x.InterestsSkipped).HasColumnName("interests_skipped");
            e.Property(x => x.OnboardingCompletedAt).HasColumnName("onboarding_completed_at");
            e.Property(x => x.NationalNrpCodeHash).HasColumnName("national_nrp_code_hash").HasMaxLength(64);
            e.Property(x => x.NationalNrpCodeEncrypted).HasColumnName("national_nrp_code_encrypted");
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
            e.Property(x => x.StageQualificationAlerts).HasColumnName("stage_qualification_alerts");
            e.Property(x => x.CoordinatorMessageAlerts).HasColumnName("coordinator_message_alerts");
            e.Property(x => x.StreakAlerts).HasColumnName("streak_alerts");
            e.Property(x => x.LibraryUpdateAlerts).HasColumnName("library_update_alerts");
            e.Property(x => x.CommunityAlerts).HasColumnName("community_alerts");
            e.Property(x => x.BroadcastAlerts).HasColumnName("broadcast_alerts");
            e.Property(x => x.ProfileVisibility).HasColumnName("profile_visibility").HasMaxLength(20).IsRequired();
            e.Property(x => x.ShowReadingActivity).HasColumnName("show_reading_activity");
            e.Property(x => x.ShowInLeaderboards).HasColumnName("show_in_leaderboards");
            e.Property(x => x.FontScale).HasColumnName("font_scale").HasPrecision(3, 2);
            e.Property(x => x.ReduceMotion).HasColumnName("reduce_motion");
            e.Property(x => x.HighContrastText).HasColumnName("high_contrast_text");
            e.Property(x => x.ScreenReaderHints).HasColumnName("screen_reader_hints");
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
            e.Property(x => x.MimeType).HasColumnName("mime_type").HasMaxLength(100);
            e.Property(x => x.FileSizeBytes).HasColumnName("file_size_bytes");
            e.Property(x => x.Width).HasColumnName("width");
            e.Property(x => x.Height).HasColumnName("height");
            e.Property(x => x.OwnerUserId).HasColumnName("owner_user_id");
            e.Property(x => x.CreatedAt).HasColumnName("created_at");
        });

        modelBuilder.Entity<Author>(e =>
        {
            e.ToTable("authors");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id").UseIdentityAlwaysColumn();
            e.Property(x => x.Name).HasColumnName("name").HasMaxLength(150).IsRequired();
            e.Property(x => x.Bio).HasColumnName("bio");
            e.Property(x => x.BirthDate).HasColumnName("birth_date");
            e.Property(x => x.Nationality).HasColumnName("nationality").HasMaxLength(80);
            e.Property(x => x.ProfilePictureId).HasColumnName("profile_picture_id");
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
            e.Property(x => x.Slug).HasColumnName("slug").HasMaxLength(80).IsRequired();
            e.Property(x => x.NameAr).HasColumnName("name_ar").HasMaxLength(100);
            e.Property(x => x.NameEn).HasColumnName("name_en").HasMaxLength(100);
            e.Property(x => x.Description).HasColumnName("description");
            e.Property(x => x.IconAssetId).HasColumnName("icon_asset_id");
            e.Property(x => x.RouteTarget).HasColumnName("route_target").HasMaxLength(100);
            e.Property(x => x.HeroSubtitleAr).HasColumnName("hero_subtitle_ar").HasMaxLength(200);
            e.Property(x => x.HeroImageAssetId).HasColumnName("hero_image_asset_id");
            e.Property(x => x.AccentColor).HasColumnName("accent_color").HasMaxLength(20).IsRequired();
            e.Property(x => x.IsVisible).HasColumnName("is_visible");
            e.Property(x => x.IsOnboardingInterest).HasColumnName("is_onboarding_interest");
            e.Property(x => x.OnboardingOrder).HasColumnName("onboarding_order");
            e.Property(x => x.Priority).HasColumnName("priority");
            e.Property(x => x.SortOrder).HasColumnName("sort_order");
            e.Property(x => x.CreatedAt).HasColumnName("created_at");
            e.Property(x => x.UpdatedAt).HasColumnName("updated_at");
            e.HasIndex(x => x.Name).IsUnique();
            e.HasIndex(x => x.Slug).IsUnique();

            e.HasOne(x => x.IconAsset)
                .WithMany()
                .HasForeignKey(x => x.IconAssetId)
                .OnDelete(DeleteBehavior.SetNull);

            e.HasOne(x => x.HeroImageAsset)
                .WithMany()
                .HasForeignKey(x => x.HeroImageAssetId)
                .OnDelete(DeleteBehavior.SetNull);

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
            e.Property(x => x.FullPdfAssetId).HasColumnName("full_pdf_asset_id");
            e.Property(x => x.Publisher).HasColumnName("publisher").HasMaxLength(150);
            e.Property(x => x.PublishedYear).HasColumnName("published_year");
            e.Property(x => x.Language).HasColumnName("language").HasMaxLength(30).IsRequired();
            e.Property(x => x.IsRtl).HasColumnName("is_rtl");
            e.Property(x => x.AverageRating).HasColumnName("average_rating");
            e.Property(x => x.PageCount).HasColumnName("page_count");
            e.Property(x => x.EstimatedHours).HasColumnName("estimated_hours");
            e.Property(x => x.DifficultyLevel).HasColumnName("difficulty_level").HasMaxLength(40);
            e.Property(x => x.Description).HasColumnName("description").HasMaxLength(2000);
            e.Property(x => x.HistoricalContext).HasColumnName("historical_context");
            e.Property(x => x.Priority).HasColumnName("priority");
            e.Property(x => x.ApprovalStatus).HasColumnName("approval_status").HasMaxLength(20).IsRequired();
            e.Property(x => x.ApprovedByUserId).HasColumnName("approved_by_user_id");
            e.Property(x => x.ApprovedAt).HasColumnName("approved_at");
            e.Property(x => x.ReadCount).HasColumnName("read_count");
            e.Property(x => x.IsTrending).HasColumnName("is_trending");
            e.Property(x => x.IsRising).HasColumnName("is_rising");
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
            e.Property(x => x.ShelfId).HasColumnName("shelf_id");
            e.Property(x => x.OwnsCopy).HasColumnName("owns_copy");
            e.Property(x => x.ReadStatus).HasColumnName("read_status").HasMaxLength(20).IsRequired();
            e.Property(x => x.StartDate).HasColumnName("start_date");
            e.Property(x => x.EndDate).HasColumnName("end_date");
            e.Property(x => x.DisplayOrder).HasColumnName("display_order");
            e.Property(x => x.SyncStatus).HasColumnName("sync_status").HasMaxLength(20).IsRequired();
            e.Property(x => x.LastSyncAttempt).HasColumnName("last_sync_attempt");
            e.Property(x => x.Version).HasColumnName("version");
            e.Property(x => x.ConflictVersion).HasColumnName("conflict_version");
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
            e.Property(x => x.SyncStatus).HasColumnName("sync_status").HasMaxLength(20).IsRequired();
            e.Property(x => x.LastSyncedAt).HasColumnName("last_synced_at");
            e.Property(x => x.LastSyncAttempt).HasColumnName("last_sync_attempt");
            e.Property(x => x.Version).HasColumnName("version");
            e.Property(x => x.ConflictVersion).HasColumnName("conflict_version");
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
            e.Property(x => x.MoodTag).HasColumnName("mood_tag").HasMaxLength(50);
            e.Property(x => x.DifficultyLevel).HasColumnName("difficulty_level").HasMaxLength(50);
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
            e.Property(x => x.Color).HasColumnName("color").HasMaxLength(32);
            e.Property(x => x.SyncStatus).HasColumnName("sync_status").HasMaxLength(20).IsRequired();
            e.Property(x => x.LastSyncAttempt).HasColumnName("last_sync_attempt");
            e.Property(x => x.Version).HasColumnName("version");
            e.Property(x => x.ConflictVersion).HasColumnName("conflict_version");
            e.Property(x => x.IsDeleted).HasColumnName("is_deleted");
            e.Property(x => x.CreatedAt).HasColumnName("created_at");
            e.Property(x => x.UpdatedAt).HasColumnName("updated_at");
        });

        modelBuilder.Entity<UserFavoriteCategory>(e =>
        {
            e.ToTable("user_favorite_categories");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id").UseIdentityAlwaysColumn();
            e.Property(x => x.UserId).HasColumnName("user_id");
            e.Property(x => x.CategoryId).HasColumnName("category_id");
            e.Property(x => x.CreatedAt).HasColumnName("created_at");
            e.HasIndex(x => new { x.UserId, x.CategoryId }).IsUnique();
            e.HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.Category).WithMany().HasForeignKey(x => x.CategoryId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<BookComment>(e =>
        {
            e.ToTable("book_comments");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id").UseIdentityAlwaysColumn();
            e.Property(x => x.BookId).HasColumnName("book_id");
            e.Property(x => x.UserId).HasColumnName("user_id");
            e.Property(x => x.ParentCommentId).HasColumnName("parent_comment_id");
            e.Property(x => x.Content).HasColumnName("content").IsRequired();
            e.Property(x => x.Status).HasColumnName("status").HasMaxLength(20).IsRequired();
            e.Property(x => x.CreatedAt).HasColumnName("created_at");
            e.Property(x => x.UpdatedAt).HasColumnName("updated_at");
            e.HasOne(x => x.Book).WithMany().HasForeignKey(x => x.BookId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.ParentComment).WithMany().HasForeignKey(x => x.ParentCommentId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<BookSubmission>(e =>
        {
            e.ToTable("book_submissions");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id").UseIdentityAlwaysColumn();
            e.Property(x => x.UserId).HasColumnName("user_id");
            e.Property(x => x.BookId).HasColumnName("book_id");
            e.Property(x => x.CategoryId).HasColumnName("category_id");
            e.Property(x => x.SeasonId).HasColumnName("season_id");
            e.Property(x => x.Title).HasColumnName("title").HasMaxLength(200).IsRequired();
            e.Property(x => x.AuthorName).HasColumnName("author_name").HasMaxLength(150).IsRequired();
            e.Property(x => x.Publisher).HasColumnName("publisher").HasMaxLength(150);
            e.Property(x => x.PublishedYear).HasColumnName("published_year");
            e.Property(x => x.PageCount).HasColumnName("page_count");
            e.Property(x => x.ReadingCompletedAt).HasColumnName("reading_completed_at");
            e.Property(x => x.Summary).HasColumnName("summary").IsRequired();
            e.Property(x => x.KeyInsights).HasColumnName("key_insights").IsRequired();
            e.Property(x => x.SummaryWordCount).HasColumnName("summary_word_count");
            e.Property(x => x.SubmissionStatus).HasColumnName("submission_status").HasMaxLength(20).IsRequired();
            e.Property(x => x.IsDeleted).HasColumnName("is_deleted");
            e.Property(x => x.SubmittedAt).HasColumnName("submitted_at");
            e.Property(x => x.ReviewedBy).HasColumnName("reviewed_by");
            e.Property(x => x.ReviewedAt).HasColumnName("reviewed_at");
            e.Property(x => x.RejectionReason).HasColumnName("rejection_reason");
            e.Property(x => x.Version).HasColumnName("version");
            e.Property(x => x.UpdatedAt).HasColumnName("updated_at");
            e.HasOne(x => x.Category).WithMany().HasForeignKey(x => x.CategoryId).OnDelete(DeleteBehavior.SetNull);
            e.HasMany(x => x.Assets).WithOne(a => a.Submission).HasForeignKey(a => a.SubmissionId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<BookSubmissionAsset>(e =>
        {
            e.ToTable("book_submission_assets");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id").UseIdentityAlwaysColumn();
            e.Property(x => x.SubmissionId).HasColumnName("submission_id");
            e.Property(x => x.AssetId).HasColumnName("asset_id");
            e.Property(x => x.AssetRole).HasColumnName("asset_role").HasMaxLength(30).IsRequired();
            e.Property(x => x.CreatedAt).HasColumnName("created_at");
            e.HasOne(x => x.Asset).WithMany().HasForeignKey(x => x.AssetId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Complaint>(e =>
        {
            e.ToTable("complaints");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id").UseIdentityAlwaysColumn();
            e.Property(x => x.TicketNumber).HasColumnName("ticket_number").HasMaxLength(40).IsRequired();
            e.Property(x => x.UserId).HasColumnName("user_id");
            e.Property(x => x.SeasonId).HasColumnName("season_id");
            e.Property(x => x.ParentAppealComplaintId).HasColumnName("parent_appeal_complaint_id");
            e.Property(x => x.ComplaintType).HasColumnName("complaint_type").HasMaxLength(80).IsRequired();
            e.Property(x => x.Priority).HasColumnName("priority").HasMaxLength(20).IsRequired();
            e.Property(x => x.Subject).HasColumnName("subject").HasMaxLength(250).IsRequired();
            e.Property(x => x.Description).HasColumnName("description").IsRequired();
            e.Property(x => x.AttachmentAssetId).HasColumnName("attachment_asset_id");
            e.Property(x => x.ResolutionAttachmentAssetId).HasColumnName("resolution_attachment_asset_id");
            e.Property(x => x.OfficialResolutionDecision).HasColumnName("official_resolution_decision");
            e.Property(x => x.Status).HasColumnName("status").HasMaxLength(30).IsRequired();
            e.Property(x => x.AssignedCoordinatorId).HasColumnName("assigned_coordinator_id");
            e.Property(x => x.SlaDueAt).HasColumnName("sla_due_at");
            e.Property(x => x.ResolvedAt).HasColumnName("resolved_at");
            e.Property(x => x.Version).HasColumnName("version");
            e.Property(x => x.CreatedAt).HasColumnName("created_at");
            e.Property(x => x.UpdatedAt).HasColumnName("updated_at");
            e.HasIndex(x => x.TicketNumber).IsUnique();
            e.HasOne(x => x.AttachmentAsset).WithMany().HasForeignKey(x => x.AttachmentAssetId).OnDelete(DeleteBehavior.SetNull);
            e.HasMany(x => x.Updates).WithOne(u => u.Complaint).HasForeignKey(u => u.ComplaintId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<ComplaintUpdate>(e =>
        {
            e.ToTable("complaint_updates");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id").UseIdentityAlwaysColumn();
            e.Property(x => x.ComplaintId).HasColumnName("complaint_id");
            e.Property(x => x.AuthorUserId).HasColumnName("author_user_id");
            e.Property(x => x.PreviousStatus).HasColumnName("previous_status").HasMaxLength(30);
            e.Property(x => x.StatusSnapshot).HasColumnName("status_snapshot").HasMaxLength(30).IsRequired();
            e.Property(x => x.PreviousAssignedCoordinatorId).HasColumnName("previous_assigned_coordinator_id");
            e.Property(x => x.NewAssignedCoordinatorId).HasColumnName("new_assigned_coordinator_id");
            e.Property(x => x.AttachmentAssetId).HasColumnName("attachment_asset_id");
            e.Property(x => x.Message).HasColumnName("message").IsRequired();
            e.Property(x => x.CreatedAt).HasColumnName("created_at");
        });

        modelBuilder.Entity<Governorate>(e =>
        {
            e.ToTable("governorates_regions");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id").UseIdentityAlwaysColumn();
            e.Property(x => x.Code).HasColumnName("code").HasMaxLength(16).IsRequired();
            e.Property(x => x.SvgRegionId).HasColumnName("svg_region_id").HasMaxLength(32).IsRequired();
            e.Property(x => x.Name).HasColumnName("name").HasMaxLength(80).IsRequired();
            e.Property(x => x.NameAr).HasColumnName("name_ar").HasMaxLength(80);
            e.Property(x => x.EconomicZone).HasColumnName("economic_zone").HasMaxLength(60);
            e.Property(x => x.Description).HasColumnName("description");
            e.Property(x => x.CreatedAt).HasColumnName("created_at");
            e.Property(x => x.UpdatedAt).HasColumnName("updated_at");
        });

        modelBuilder.Entity<GovernoratePerformance>(e =>
        {
            e.ToView("mv_governorate_competition_performance");
            e.HasNoKey();
            e.Property(x => x.GovernorateId).HasColumnName("governorate_id");
            e.Property(x => x.Code).HasColumnName("code");
            e.Property(x => x.Name).HasColumnName("name");
            e.Property(x => x.RegisteredParticipants).HasColumnName("registered_participants");
            e.Property(x => x.ActiveParticipants).HasColumnName("active_participants");
            e.Property(x => x.BooksSubmittedTotal).HasColumnName("books_submitted_total");
            e.Property(x => x.WinnersCount).HasColumnName("winners_count");
            e.Property(x => x.TotalPrizesEgp).HasColumnName("total_prizes_egp");
        });

        modelBuilder.Entity<Faq>(e =>
        {
            e.ToTable("faqs");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id").UseIdentityAlwaysColumn();
            e.Property(x => x.Category).HasColumnName("category").HasMaxLength(20).IsRequired();
            e.Property(x => x.Question).HasColumnName("question").HasMaxLength(300).IsRequired();
            e.Property(x => x.Answer).HasColumnName("answer").IsRequired();
            e.Property(x => x.HelpfulYesCount).HasColumnName("helpful_yes_count");
            e.Property(x => x.HelpfulNoCount).HasColumnName("helpful_no_count");
            e.Property(x => x.SortOrder).HasColumnName("sort_order");
            e.Property(x => x.UpdatedAt).HasColumnName("updated_at");
        });

        modelBuilder.Entity<CompetitionSeason>(e =>
        {
            e.ToTable("competition_seasons");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id").UseIdentityAlwaysColumn();
            e.Property(x => x.Code).HasColumnName("code").HasMaxLength(40).IsRequired();
            e.Property(x => x.Name).HasColumnName("name").HasMaxLength(150).IsRequired();
            e.Property(x => x.NameAr).HasColumnName("name_ar").HasMaxLength(150);
            e.Property(x => x.Description).HasColumnName("description");
            e.Property(x => x.StartDate).HasColumnName("start_date");
            e.Property(x => x.EndDate).HasColumnName("end_date");
            e.Property(x => x.RegistrationOpensAt).HasColumnName("registration_opens_at");
            e.Property(x => x.RegistrationClosesAt).HasColumnName("registration_closes_at");
            e.Property(x => x.LoggingDeadlineAt).HasColumnName("logging_deadline_at");
            e.Property(x => x.SemiFinalsDeadlineAt).HasColumnName("semi_finals_deadline_at");
            e.Property(x => x.FinalsDeadlineAt).HasColumnName("finals_deadline_at");
            e.Property(x => x.TargetTotalParticipants).HasColumnName("target_total_participants");
            e.Property(x => x.TargetTotalBooks).HasColumnName("target_total_books");
            e.Property(x => x.Status).HasColumnName("status").HasMaxLength(30).IsRequired();
            e.Property(x => x.CreatedByUserId).HasColumnName("created_by_user_id");
            e.Property(x => x.Version).HasColumnName("version");
            e.Property(x => x.CreatedAt).HasColumnName("created_at");
            e.Property(x => x.UpdatedAt).HasColumnName("updated_at");
            e.HasMany(x => x.Stages).WithOne().HasForeignKey(s => s.SeasonId);
            e.HasMany(x => x.Quotas).WithOne().HasForeignKey(q => q.SeasonId);
        });

        modelBuilder.Entity<CompetitionCategory>(e =>
        {
            e.ToTable("competition_categories");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id").UseIdentityAlwaysColumn();
            e.Property(x => x.Code).HasColumnName("code").HasMaxLength(40).IsRequired();
            e.Property(x => x.NameAr).HasColumnName("name_ar").HasMaxLength(100).IsRequired();
            e.Property(x => x.NameEn).HasColumnName("name_en").HasMaxLength(100).IsRequired();
            e.Property(x => x.CardTitleAr).HasColumnName("card_title_ar").HasMaxLength(60);
            e.Property(x => x.CardSubtitleAr).HasColumnName("card_subtitle_ar").HasMaxLength(100);
            e.Property(x => x.AccentColor).HasColumnName("accent_color").HasMaxLength(20).IsRequired();
            e.Property(x => x.IconKey).HasColumnName("icon_key").HasMaxLength(40).IsRequired();
            e.Property(x => x.DisplayOrder).HasColumnName("display_order");
            e.Property(x => x.Description).HasColumnName("description");
            e.Property(x => x.EligibilityRules).HasColumnName("eligibility_rules").IsRequired();
            e.Property(x => x.MinAge).HasColumnName("min_age");
            e.Property(x => x.MaxAge).HasColumnName("max_age");
            e.Property(x => x.IsActive).HasColumnName("is_active");
            e.Property(x => x.CreatedAt).HasColumnName("created_at");
        });

        modelBuilder.Entity<CompetitionStage>(e =>
        {
            e.ToTable("competition_stages");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id").UseIdentityAlwaysColumn();
            e.Property(x => x.SeasonId).HasColumnName("season_id");
            e.Property(x => x.StageOrder).HasColumnName("stage_order");
            e.Property(x => x.StageCode).HasColumnName("stage_code").HasMaxLength(30).IsRequired();
            e.Property(x => x.Name).HasColumnName("name").HasMaxLength(120).IsRequired();
            e.Property(x => x.StartsAt).HasColumnName("starts_at");
            e.Property(x => x.EndsAt).HasColumnName("ends_at");
            e.Property(x => x.IsLocked).HasColumnName("is_locked");
        });

        modelBuilder.Entity<CompetitionQuota>(e =>
        {
            e.ToTable("competition_quotas");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id").UseIdentityAlwaysColumn();
            e.Property(x => x.SeasonId).HasColumnName("season_id");
            e.Property(x => x.CategoryId).HasColumnName("category_id");
            e.Property(x => x.RequiredBooksCount).HasColumnName("required_books_count");
            e.Property(x => x.MaxBooksCount).HasColumnName("max_books_count");
            e.Property(x => x.RequiredPagesCount).HasColumnName("required_pages_count");
            e.Property(x => x.MinSummaryWordCount).HasColumnName("min_summary_word_count");
            e.Property(x => x.PrizeDiamondEgp).HasColumnName("prize_diamond_egp");
            e.Property(x => x.PrizeGoldEgp).HasColumnName("prize_gold_egp");
            e.Property(x => x.PrizeSilverEgp).HasColumnName("prize_silver_egp");
            e.HasOne(x => x.Category).WithMany().HasForeignKey(x => x.CategoryId);
        });

        modelBuilder.Entity<AuditLog>(e =>
        {
            e.ToTable("audit_logs");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id").UseIdentityAlwaysColumn();
            e.Property(x => x.ActorUserId).HasColumnName("actor_user_id");
            e.Property(x => x.Action).HasColumnName("action").HasMaxLength(80).IsRequired();
            e.Property(x => x.EntityType).HasColumnName("entity_type").HasMaxLength(60).IsRequired();
            e.Property(x => x.EntityId).HasColumnName("entity_id").HasMaxLength(64).IsRequired();
            e.Property(x => x.OldValues).HasColumnName("old_values").HasColumnType("jsonb");
            e.Property(x => x.NewValues).HasColumnName("new_values").HasColumnType("jsonb");
            e.Property(x => x.IpAddress).HasColumnName("ip_address");
            e.Property(x => x.RequestId).HasColumnName("request_id").HasMaxLength(64);
            e.Property(x => x.UserAgent).HasColumnName("user_agent").HasMaxLength(256);
            e.Property(x => x.CreatedAt).HasColumnName("created_at");
        });

        modelBuilder.Entity<UserInterest>(e =>
        {
            e.ToTable("user_interests");
            e.HasKey(x => new { x.UserId, x.CategoryId });
            e.Property(x => x.UserId).HasColumnName("user_id");
            e.Property(x => x.CategoryId).HasColumnName("category_id");
            e.Property(x => x.CreatedAt).HasColumnName("created_at");
            e.HasOne(x => x.Category).WithMany().HasForeignKey(x => x.CategoryId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<TierThreshold>(e =>
        {
            e.ToTable("tier_thresholds");
            e.HasKey(x => x.TierCode);
            e.Property(x => x.TierCode).HasColumnName("tier_code").HasMaxLength(40);
            e.Property(x => x.NameAr).HasColumnName("name_ar").HasMaxLength(60).IsRequired();
            e.Property(x => x.NameEn).HasColumnName("name_en").HasMaxLength(60).IsRequired();
            e.Property(x => x.MinPoints).HasColumnName("min_points");
            e.Property(x => x.SortOrder).HasColumnName("sort_order");
        });

        modelBuilder.Entity<UserBookmarkedClub>(e =>
        {
            e.ToTable("user_bookmarked_clubs");
            e.HasKey(x => new { x.UserId, x.ClubId });
            e.Property(x => x.UserId).HasColumnName("user_id");
            e.Property(x => x.ClubId).HasColumnName("club_id");
            e.Property(x => x.CreatedAt).HasColumnName("created_at");
        });

        modelBuilder.Entity<CompetitionPrize>(e =>
        {
            e.ToTable("competition_prizes");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id").UseIdentityAlwaysColumn();
            e.Property(x => x.SeasonId).HasColumnName("season_id");
            e.Property(x => x.CategoryId).HasColumnName("category_id");
            e.Property(x => x.RankPosition).HasColumnName("rank_position");
            e.Property(x => x.TierLabel).HasColumnName("tier_label").HasMaxLength(40).IsRequired();
            e.Property(x => x.RequiredBooks).HasColumnName("required_books");
            e.Property(x => x.PrizeEgp).HasColumnName("prize_egp");
            e.Property(x => x.CreatedAt).HasColumnName("created_at");
        });

        modelBuilder.Entity<GovernorateRankSnapshot>(e =>
        {
            e.ToTable("governorate_rank_snapshots");
            e.HasKey(x => new { x.SnapshotDate, x.SeasonId, x.GovernorateId });
            e.Property(x => x.SnapshotDate).HasColumnName("snapshot_date");
            e.Property(x => x.SeasonId).HasColumnName("season_id");
            e.Property(x => x.GovernorateId).HasColumnName("governorate_id");
            e.Property(x => x.RankPosition).HasColumnName("rank_position");
            e.Property(x => x.TotalBooksSubmitted).HasColumnName("total_books_submitted");
            e.Property(x => x.TotalParticipants).HasColumnName("total_participants");
        });

        modelBuilder.Entity<QuoteLike>(e =>
        {
            e.ToTable("quote_likes");
            e.HasKey(x => new { x.QuoteId, x.UserId });
            e.Property(x => x.QuoteId).HasColumnName("quote_id");
            e.Property(x => x.UserId).HasColumnName("user_id");
            e.Property(x => x.CreatedAt).HasColumnName("created_at");
        });

        modelBuilder.Entity<CommunityMessage>(e =>
        {
            e.ToTable("community_messages");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id").UseIdentityAlwaysColumn();
            e.Property(x => x.CommunityId).HasColumnName("community_id");
            e.Property(x => x.SenderUserId).HasColumnName("sender_user_id");
            e.Property(x => x.MessageType).HasColumnName("message_type").HasMaxLength(24).IsRequired();
            e.Property(x => x.Content).HasColumnName("content");
            e.Property(x => x.BookId).HasColumnName("book_id");
            e.Property(x => x.QuoteId).HasColumnName("quote_id");
            e.Property(x => x.PollId).HasColumnName("poll_id");
            e.Property(x => x.ChallengeId).HasColumnName("challenge_id");
            e.Property(x => x.AttachmentAssetId).HasColumnName("attachment_asset_id");
            e.Property(x => x.ProgressPercent).HasColumnName("progress_percent");
            e.Property(x => x.PagesRead).HasColumnName("pages_read");
            e.Property(x => x.IsDeleted).HasColumnName("is_deleted");
            e.Property(x => x.CreatedAt).HasColumnName("created_at");
        });

        modelBuilder.Entity<CommunityMessageReaction>(e =>
        {
            e.ToTable("community_message_reactions");
            e.HasKey(x => new { x.MessageId, x.UserId, x.ReactionType });
            e.Property(x => x.MessageId).HasColumnName("message_id");
            e.Property(x => x.UserId).HasColumnName("user_id");
            e.Property(x => x.ReactionType).HasColumnName("reaction_type").HasMaxLength(20).IsRequired();
            e.Property(x => x.CreatedAt).HasColumnName("created_at");
        });

        modelBuilder.ApplyPhaseCConfiguration();
        modelBuilder.ApplyExtendedConfiguration();
    }
}
