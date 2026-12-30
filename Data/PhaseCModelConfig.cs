using Microsoft.EntityFrameworkCore;
using MyApi.Models;

namespace MyApi.Data;

public static class PhaseCModelConfig
{
    public static void ApplyPhaseCConfiguration(this ModelBuilder modelBuilder)
    {
        // 1. Institutions & Administrations
        modelBuilder.Entity<InstitutionType>(e =>
        {
            e.ToTable("institution_types");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id").UseIdentityAlwaysColumn();
            e.Property(x => x.Code).HasColumnName("code");
            e.Property(x => x.NameAr).HasColumnName("name_ar");
            e.Property(x => x.NameEn).HasColumnName("name_en");
            e.Property(x => x.EducationLevel).HasColumnName("education_level");
        });

        modelBuilder.Entity<EducationalAdministration>(e =>
        {
            e.ToTable("educational_administrations");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id").UseIdentityAlwaysColumn();
            e.Property(x => x.GovernorateId).HasColumnName("governorate_id");
            e.Property(x => x.Code).HasColumnName("code");
            e.Property(x => x.Name).HasColumnName("name");
            e.Property(x => x.CreatedAt).HasColumnName("created_at");
            e.Property(x => x.UpdatedAt).HasColumnName("updated_at");
        });

        modelBuilder.Entity<EducationalInstitution>(e =>
        {
            e.ToTable("educational_institutions");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id").UseIdentityAlwaysColumn();
            e.Property(x => x.GovernorateId).HasColumnName("governorate_id");
            e.Property(x => x.AdministrationId).HasColumnName("administration_id");
            e.Property(x => x.InstitutionTypeId).HasColumnName("institution_type_id");
            e.Property(x => x.Code).HasColumnName("code");
            e.Property(x => x.Name).HasColumnName("name");
            e.Property(x => x.FacultyName).HasColumnName("faculty_name");
            e.Property(x => x.Address).HasColumnName("address");
            e.Property(x => x.IsVerified).HasColumnName("is_verified");
            e.Property(x => x.CreatedAt).HasColumnName("created_at");
            e.Property(x => x.UpdatedAt).HasColumnName("updated_at");
            e.HasOne(x => x.InstitutionType).WithMany().HasForeignKey(x => x.InstitutionTypeId);
        });

        // 2. Password Reset & MFA
        modelBuilder.Entity<PasswordResetToken>(e =>
        {
            e.ToTable("password_reset_tokens");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id").UseIdentityAlwaysColumn();
            e.Property(x => x.UserId).HasColumnName("user_id");
            e.Property(x => x.Purpose).HasColumnName("purpose");
            e.Property(x => x.OtpHash).HasColumnName("otp_hash");
            e.Property(x => x.ResetTokenHash).HasColumnName("reset_token_hash");
            e.Property(x => x.ExpiresAt).HasColumnName("expires_at");
            e.Property(x => x.Attempts).HasColumnName("attempts");
            e.Property(x => x.UsedAt).HasColumnName("used_at");
            e.Property(x => x.CreatedAt).HasColumnName("created_at");
        });

        modelBuilder.Entity<MfaMethod>(e =>
        {
            e.ToTable("mfa_methods");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id").UseIdentityAlwaysColumn();
            e.Property(x => x.UserId).HasColumnName("user_id");
            e.Property(x => x.MethodType).HasColumnName("method_type");
            e.Property(x => x.SecretEncrypted).HasColumnName("secret_encrypted");
            e.Property(x => x.DestinationMasked).HasColumnName("destination_masked");
            e.Property(x => x.IsPrimary).HasColumnName("is_primary");
            e.Property(x => x.IsVerified).HasColumnName("is_verified");
            e.Property(x => x.CreatedAt).HasColumnName("created_at");
        });

        modelBuilder.Entity<MfaChallenge>(e =>
        {
            e.ToTable("mfa_challenges");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id").UseIdentityAlwaysColumn();
            e.Property(x => x.UserId).HasColumnName("user_id");
            e.Property(x => x.MfaMethodId).HasColumnName("mfa_method_id");
            e.Property(x => x.OtpHash).HasColumnName("otp_hash");
            e.Property(x => x.ExpiresAt).HasColumnName("expires_at");
            e.Property(x => x.Attempts).HasColumnName("attempts");
            e.Property(x => x.VerifiedAt).HasColumnName("verified_at");
            e.Property(x => x.CreatedAt).HasColumnName("created_at");
        });

        // 3. Competition Core
        modelBuilder.Entity<CompetitionRegistration>(e =>
        {
            e.ToTable("competition_registrations");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id").UseIdentityAlwaysColumn();
            e.Property(x => x.SeasonId).HasColumnName("season_id");
            e.Property(x => x.UserId).HasColumnName("user_id");
            e.Property(x => x.CategoryId).HasColumnName("category_id");
            e.Property(x => x.GovernorateId).HasColumnName("governorate_id");
            e.Property(x => x.InstitutionId).HasColumnName("institution_id");
            e.Property(x => x.Division).HasColumnName("division");
            e.Property(x => x.EligibilityStatus).HasColumnName("eligibility_status");
            e.Property(x => x.EligibilityCheckedByUserId).HasColumnName("eligibility_checked_by_user_id");
            e.Property(x => x.EligibilityCheckedAt).HasColumnName("eligibility_checked_at");
            e.Property(x => x.CurrentStageId).HasColumnName("current_stage_id");
            e.Property(x => x.Status).HasColumnName("status");
            e.Property(x => x.Version).HasColumnName("version");
            e.Property(x => x.RegisteredAt).HasColumnName("registered_at");
        });

        modelBuilder.Entity<CompetitionSubmission>(e =>
        {
            e.ToTable("competition_submissions");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id").UseIdentityAlwaysColumn();
            e.Property(x => x.RegistrationId).HasColumnName("registration_id");
            e.Property(x => x.SeasonId).HasColumnName("season_id");
            e.Property(x => x.UserId).HasColumnName("user_id");
            e.Property(x => x.CategoryId).HasColumnName("category_id");
            e.Property(x => x.CurrentStageId).HasColumnName("current_stage_id");
            e.Property(x => x.BooksSubmittedCount).HasColumnName("books_submitted_count");
            e.Property(x => x.PagesSubmittedCount).HasColumnName("pages_submitted_count");
            e.Property(x => x.DossierStatus).HasColumnName("dossier_status");
            e.Property(x => x.SubmittedAt).HasColumnName("submitted_at");
            e.Property(x => x.LockedAt).HasColumnName("locked_at");
            e.Property(x => x.Version).HasColumnName("version");
            e.Property(x => x.CreatedAt).HasColumnName("created_at");
            e.Property(x => x.UpdatedAt).HasColumnName("updated_at");
            e.HasMany(x => x.Items).WithOne(i => i.Portfolio).HasForeignKey(i => i.PortfolioId);
        });

        modelBuilder.Entity<CompetitionSubmissionItem>(e =>
        {
            e.ToTable("competition_submission_items");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id").UseIdentityAlwaysColumn();
            e.Property(x => x.PortfolioId).HasColumnName("portfolio_id");
            e.Property(x => x.UserId).HasColumnName("user_id");
            e.Property(x => x.BookId).HasColumnName("book_id");
            e.Property(x => x.BookSubmissionId).HasColumnName("book_submission_id");
            e.Property(x => x.SummaryText).HasColumnName("summary_text");
            e.Property(x => x.WordCount).HasColumnName("word_count");
            e.Property(x => x.VerificationStatus).HasColumnName("verification_status");
            e.Property(x => x.Version).HasColumnName("version");
            e.Property(x => x.AddedAt).HasColumnName("added_at");
        });

        modelBuilder.Entity<CompetitionWinner>(e =>
        {
            e.ToTable("competition_winners");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id").UseIdentityAlwaysColumn();
            e.Property(x => x.ResultId).HasColumnName("result_id");
            e.Property(x => x.SeasonId).HasColumnName("season_id");
            e.Property(x => x.UserId).HasColumnName("user_id");
            e.Property(x => x.CategoryId).HasColumnName("category_id");
            e.Property(x => x.GovernorateId).HasColumnName("governorate_id");
            e.Property(x => x.InstitutionId).HasColumnName("institution_id");
            e.Property(x => x.RankTier).HasColumnName("rank_tier");
            e.Property(x => x.RankPosition).HasColumnName("rank_position");
            e.Property(x => x.PrizeAmountEgp).HasColumnName("prize_amount_egp");
            e.Property(x => x.AwardedAt).HasColumnName("awarded_at");
            e.HasMany(x => x.WinningBooks).WithOne().HasForeignKey(b => b.WinnerId);
        });

        modelBuilder.Entity<CompetitionWinnerBook>(e =>
        {
            e.ToTable("competition_winner_books");
            e.HasKey(x => new { x.WinnerId, x.BookId });
            e.Property(x => x.WinnerId).HasColumnName("winner_id");
            e.Property(x => x.BookId).HasColumnName("book_id");
            e.Property(x => x.DisplayOrder).HasColumnName("display_order");
        });

        // 4. Engagement & Gamification
        modelBuilder.Entity<Achievement>(e =>
        {
            e.ToTable("achievements");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id").UseIdentityAlwaysColumn();
            e.Property(x => x.Code).HasColumnName("code");
            e.Property(x => x.Name).HasColumnName("name");
            e.Property(x => x.Description).HasColumnName("description");
            e.Property(x => x.Category).HasColumnName("category");
            e.Property(x => x.IconAssetId).HasColumnName("icon_asset_id");
            e.Property(x => x.XpReward).HasColumnName("xp_reward");
            e.Property(x => x.IsActive).HasColumnName("is_active");
            e.Property(x => x.CreatedAt).HasColumnName("created_at");
            e.HasMany(x => x.Requirements).WithOne().HasForeignKey(r => r.AchievementId);
        });

        modelBuilder.Entity<AchievementRequirement>(e =>
        {
            e.ToTable("achievement_requirements");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id").UseIdentityAlwaysColumn();
            e.Property(x => x.AchievementId).HasColumnName("achievement_id");
            e.Property(x => x.MetricType).HasColumnName("metric_type");
            e.Property(x => x.ComparisonOperator).HasColumnName("comparison_operator");
            e.Property(x => x.TargetValue).HasColumnName("target_value");
            e.Property(x => x.SortOrder).HasColumnName("sort_order");
        });

        modelBuilder.Entity<UserAchievement>(e =>
        {
            e.ToTable("user_achievements");
            e.HasKey(x => new { x.UserId, x.AchievementId });
            e.Property(x => x.UserId).HasColumnName("user_id");
            e.Property(x => x.AchievementId).HasColumnName("achievement_id");
            e.Property(x => x.ProgressValue).HasColumnName("progress_value");
            e.Property(x => x.ProgressTarget).HasColumnName("progress_target");
            e.Property(x => x.IsUnlocked).HasColumnName("is_unlocked");
            e.Property(x => x.UnlockedAt).HasColumnName("unlocked_at");
        });

        modelBuilder.Entity<ReadingChallenge>(e =>
        {
            e.ToTable("reading_challenges");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id").UseIdentityAlwaysColumn();
            e.Property(x => x.Name).HasColumnName("name");
            e.Property(x => x.Description).HasColumnName("description");
            e.Property(x => x.ChallengeCadence).HasColumnName("challenge_cadence");
            e.Property(x => x.StartDate).HasColumnName("start_date");
            e.Property(x => x.EndDate).HasColumnName("end_date");
            e.Property(x => x.Goal).HasColumnName("goal");
            e.Property(x => x.TargetBooks).HasColumnName("target_books");
            e.Property(x => x.TargetPages).HasColumnName("target_pages");
            e.Property(x => x.BonusXp).HasColumnName("bonus_xp");
            e.Property(x => x.CreatorId).HasColumnName("creator_id");
            e.Property(x => x.CreatedAt).HasColumnName("created_at");
            e.Property(x => x.UpdatedAt).HasColumnName("updated_at");
        });

        modelBuilder.Entity<UserChallenge>(e =>
        {
            e.ToTable("user_challenges");
            e.HasKey(x => new { x.UserId, x.ChallengeId });
            e.Property(x => x.UserId).HasColumnName("user_id");
            e.Property(x => x.ChallengeId).HasColumnName("challenge_id");
            e.Property(x => x.BooksCompleted).HasColumnName("books_completed");
            e.Property(x => x.PagesRead).HasColumnName("pages_read");
            e.Property(x => x.CompletionPercentage).HasColumnName("completion_percentage");
            e.Property(x => x.CompletedAt).HasColumnName("completed_at");
            e.Property(x => x.LastUpdated).HasColumnName("last_updated");
        });

        modelBuilder.Entity<UserDailyActivity>(e =>
        {
            e.ToTable("user_daily_activity");
            e.HasKey(x => new { x.UserId, x.ActivityDate });
            e.Property(x => x.UserId).HasColumnName("user_id");
            e.Property(x => x.ActivityDate).HasColumnName("activity_date");
            e.Property(x => x.MinutesRead).HasColumnName("minutes_read");
            e.Property(x => x.PagesRead).HasColumnName("pages_read");
            e.Property(x => x.SessionsCount).HasColumnName("sessions_count");
            e.Property(x => x.GoalMet).HasColumnName("goal_met");
            e.Property(x => x.UpdatedAt).HasColumnName("updated_at");
        });

        modelBuilder.Entity<UserStreak>(e =>
        {
            e.ToTable("user_streaks");
            e.HasKey(x => x.UserId);
            e.Property(x => x.UserId).HasColumnName("user_id");
            e.Property(x => x.CurrentStreakDays).HasColumnName("current_streak_days");
            e.Property(x => x.LongestStreakDays).HasColumnName("longest_streak_days");
            e.Property(x => x.LastActiveDate).HasColumnName("last_active_date");
            e.Property(x => x.StreakStartedDate).HasColumnName("streak_started_date");
            e.Property(x => x.FreezesAvailable).HasColumnName("freezes_available");
            e.Property(x => x.UpdatedAt).HasColumnName("updated_at");
        });

        modelBuilder.Entity<PointTransaction>(e =>
        {
            e.ToTable("point_transactions");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id").UseIdentityAlwaysColumn();
            e.Property(x => x.UserId).HasColumnName("user_id");
            e.Property(x => x.DeltaPoints).HasColumnName("delta_points");
            e.Property(x => x.BalanceAfter).HasColumnName("balance_after");
            e.Property(x => x.ReasonCode).HasColumnName("reason_code");
            e.Property(x => x.ReferenceType).HasColumnName("reference_type");
            e.Property(x => x.ReferenceId).HasColumnName("reference_id");
            e.Property(x => x.AwardedByUserId).HasColumnName("awarded_by_user_id");
            e.Property(x => x.Notes).HasColumnName("notes");
            e.Property(x => x.CreatedAt).HasColumnName("created_at");
        });

        // 5. Notifications, Messaging & Broadcasts
        modelBuilder.Entity<Notification>(e =>
        {
            e.ToTable("notifications");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id").UseIdentityAlwaysColumn();
            e.Property(x => x.UserId).HasColumnName("user_id");
            e.Property(x => x.Type).HasColumnName("type");
            e.Property(x => x.Title).HasColumnName("title");
            e.Property(x => x.Body).HasColumnName("body");
            e.Property(x => x.ReferenceType).HasColumnName("reference_type");
            e.Property(x => x.ReferenceId).HasColumnName("reference_id");
            e.Property(x => x.PayloadJson).HasColumnName("payload_json").HasColumnType("jsonb");
            e.Property(x => x.IsRead).HasColumnName("is_read");
            e.Property(x => x.CreatedAt).HasColumnName("created_at");
        });

        modelBuilder.Entity<Conversation>(e =>
        {
            e.ToTable("conversations");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id").UseIdentityAlwaysColumn();
            e.Property(x => x.ConversationType).HasColumnName("conversation_type");
            e.Property(x => x.Subject).HasColumnName("subject");
            e.Property(x => x.CreatedByUserId).HasColumnName("created_by_user_id");
            e.Property(x => x.IsClosed).HasColumnName("is_closed");
            e.Property(x => x.CreatedAt).HasColumnName("created_at");
            e.Property(x => x.UpdatedAt).HasColumnName("updated_at");
        });

        modelBuilder.Entity<ConversationParticipant>(e =>
        {
            e.ToTable("conversation_participants");
            e.HasKey(x => new { x.ConversationId, x.UserId });
            e.Property(x => x.ConversationId).HasColumnName("conversation_id");
            e.Property(x => x.UserId).HasColumnName("user_id");
            e.Property(x => x.ParticipantRole).HasColumnName("participant_role");
            e.Property(x => x.LastReadAt).HasColumnName("last_read_at");
            e.Property(x => x.IsMuted).HasColumnName("is_muted");
            e.Property(x => x.JoinedAt).HasColumnName("joined_at");
        });

        modelBuilder.Entity<DirectMessage>(e =>
        {
            e.ToTable("direct_messages");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id").UseIdentityAlwaysColumn();
            e.Property(x => x.ConversationId).HasColumnName("conversation_id");
            e.Property(x => x.SenderUserId).HasColumnName("sender_user_id");
            e.Property(x => x.Content).HasColumnName("content");
            e.Property(x => x.AttachmentAssetId).HasColumnName("attachment_asset_id");
            e.Property(x => x.DeliveredAt).HasColumnName("delivered_at");
            e.Property(x => x.IsPinned).HasColumnName("is_pinned");
            e.Property(x => x.IsDeleted).HasColumnName("is_deleted");
            e.Property(x => x.CreatedAt).HasColumnName("created_at");
        });

        modelBuilder.Entity<BroadcastCampaign>(e =>
        {
            e.ToTable("broadcast_campaigns");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id").UseIdentityAlwaysColumn();
            e.Property(x => x.CreatedByUserId).HasColumnName("created_by_user_id");
            e.Property(x => x.SeasonId).HasColumnName("season_id");
            e.Property(x => x.Title).HasColumnName("title");
            e.Property(x => x.Message).HasColumnName("message");
            e.Property(x => x.Priority).HasColumnName("priority");
            e.Property(x => x.TargetGovernorateId).HasColumnName("target_governorate_id");
            e.Property(x => x.TargetAdministrationId).HasColumnName("target_administration_id");
            e.Property(x => x.TargetCategoryId).HasColumnName("target_category_id");
            e.Property(x => x.TargetUserType).HasColumnName("target_user_type");
            e.Property(x => x.ScheduledAt).HasColumnName("scheduled_at");
            e.Property(x => x.SentAt).HasColumnName("sent_at");
            e.Property(x => x.ExpiresAt).HasColumnName("expires_at");
            e.Property(x => x.CreatedAt).HasColumnName("created_at");
        });

        modelBuilder.Entity<BroadcastRecipient>(e =>
        {
            e.ToTable("broadcast_recipients");
            e.HasKey(x => new { x.BroadcastId, x.UserId });
            e.Property(x => x.BroadcastId).HasColumnName("broadcast_id");
            e.Property(x => x.UserId).HasColumnName("user_id");
            e.Property(x => x.DeliveryStatus).HasColumnName("delivery_status");
            e.Property(x => x.ReadAt).HasColumnName("read_at");
            e.Property(x => x.CreatedAt).HasColumnName("created_at");
        });

        // 6. Community & Quotes
        modelBuilder.Entity<Community>(e =>
        {
            e.ToTable("communities");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id").UseIdentityAlwaysColumn();
            e.Property(x => x.LinkedCategoryId).HasColumnName("linked_category_id");
            e.Property(x => x.Name).HasColumnName("name");
            e.Property(x => x.Description).HasColumnName("description");
            e.Property(x => x.OwnerId).HasColumnName("owner_id");
            e.Property(x => x.JoinRequirement).HasColumnName("join_requirement");
            e.Property(x => x.RestrictedToLinkedCategory).HasColumnName("restricted_to_linked_category");
            e.Property(x => x.CoverAssetId).HasColumnName("cover_asset_id");
            e.Property(x => x.AccentColor).HasColumnName("accent_color");
            e.Property(x => x.CurrentTopic).HasColumnName("current_topic");
            e.Property(x => x.PinnedBookId).HasColumnName("pinned_book_id");
            e.Property(x => x.MemberCount).HasColumnName("member_count");
            e.Property(x => x.IsActive).HasColumnName("is_active");
            e.Property(x => x.CreatedAt).HasColumnName("created_at");
            e.Property(x => x.UpdatedAt).HasColumnName("updated_at");
        });

        modelBuilder.Entity<CommunityMember>(e =>
        {
            e.ToTable("community_members");
            e.HasKey(x => new { x.UserId, x.CommunityId });
            e.Property(x => x.UserId).HasColumnName("user_id");
            e.Property(x => x.CommunityId).HasColumnName("community_id");
            e.Property(x => x.JoinedAt).HasColumnName("joined_at");
            e.Property(x => x.Role).HasColumnName("role");
            e.Property(x => x.Status).HasColumnName("status");
        });

        modelBuilder.Entity<CommunityPost>(e =>
        {
            e.ToTable("community_posts");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id").UseIdentityAlwaysColumn();
            e.Property(x => x.CommunityId).HasColumnName("community_id");
            e.Property(x => x.UserId).HasColumnName("user_id");
            e.Property(x => x.BookId).HasColumnName("book_id");
            e.Property(x => x.Title).HasColumnName("title");
            e.Property(x => x.Content).HasColumnName("content");
            e.Property(x => x.Visibility).HasColumnName("visibility");
            e.Property(x => x.MoodTag).HasColumnName("mood_tag");
            e.Property(x => x.AttachmentAssetId).HasColumnName("attachment_asset_id");
            e.Property(x => x.LinkUrl).HasColumnName("link_url");
            e.Property(x => x.IsTrending).HasColumnName("is_trending");
            e.Property(x => x.LikeCount).HasColumnName("like_count");
            e.Property(x => x.CommentCount).HasColumnName("comment_count");
            e.Property(x => x.ParentPostId).HasColumnName("parent_post_id");
            e.Property(x => x.ModerationStatus).HasColumnName("moderation_status");
            e.Property(x => x.IsApproved).HasColumnName("is_approved");
            e.Property(x => x.ModeratedByUserId).HasColumnName("moderated_by_user_id");
            e.Property(x => x.ModeratedAt).HasColumnName("moderated_at");
            e.Property(x => x.IsDeleted).HasColumnName("is_deleted");
            e.Property(x => x.UpdatedByUserId).HasColumnName("updated_by_user_id");
            e.Property(x => x.CreatedAt).HasColumnName("created_at");
            e.Property(x => x.UpdatedAt).HasColumnName("updated_at");
        });

        modelBuilder.Entity<PostReaction>(e =>
        {
            e.ToTable("post_reactions");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id").UseIdentityAlwaysColumn();
            e.Property(x => x.PostId).HasColumnName("post_id");
            e.Property(x => x.UserId).HasColumnName("user_id");
            e.Property(x => x.Type).HasColumnName("type");
            e.Property(x => x.CreatedAt).HasColumnName("created_at");
        });

        modelBuilder.Entity<DiscussionThread>(e =>
        {
            e.ToTable("discussion_threads");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id").UseIdentityAlwaysColumn();
            e.Property(x => x.PostId).HasColumnName("post_id");
            e.Property(x => x.UserId).HasColumnName("user_id");
            e.Property(x => x.Content).HasColumnName("content");
            e.Property(x => x.LikeCount).HasColumnName("like_count");
            e.Property(x => x.ParentThreadId).HasColumnName("parent_thread_id");
            e.Property(x => x.IsDeleted).HasColumnName("is_deleted");
            e.Property(x => x.CreatedAt).HasColumnName("created_at");
            e.Property(x => x.UpdatedAt).HasColumnName("updated_at");
        });

        modelBuilder.Entity<ThreadVote>(e =>
        {
            e.ToTable("thread_votes");
            e.HasKey(x => new { x.ThreadId, x.UserId });
            e.Property(x => x.ThreadId).HasColumnName("thread_id");
            e.Property(x => x.UserId).HasColumnName("user_id");
            e.Property(x => x.VoteValue).HasColumnName("vote_value");
            e.Property(x => x.VotedAt).HasColumnName("voted_at");
        });

        modelBuilder.Entity<Quote>(e =>
        {
            e.ToTable("quotes");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id").UseIdentityAlwaysColumn();
            e.Property(x => x.UserId).HasColumnName("user_id");
            e.Property(x => x.BookId).HasColumnName("book_id");
            e.Property(x => x.AuthorId).HasColumnName("author_id");
            e.Property(x => x.Text).HasColumnName("text");
            e.Property(x => x.PageNumber).HasColumnName("page_number");
            e.Property(x => x.LikeCount).HasColumnName("like_count");
            e.Property(x => x.IsDeleted).HasColumnName("is_deleted");
            e.Property(x => x.CreatedAt).HasColumnName("created_at");
            e.Property(x => x.UpdatedAt).HasColumnName("updated_at");
        });

        // 7. AI Interview Simulator
        modelBuilder.Entity<AiInterviewSession>(e =>
        {
            e.ToTable("ai_interview_sessions");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id").UseIdentityAlwaysColumn();
            e.Property(x => x.UserId).HasColumnName("user_id");
            e.Property(x => x.BookId).HasColumnName("book_id");
            e.Property(x => x.Mode).HasColumnName("mode");
            e.Property(x => x.InputMode).HasColumnName("input_mode");
            e.Property(x => x.AttemptNumber).HasColumnName("attempt_number");
            e.Property(x => x.DurationSeconds).HasColumnName("duration_seconds");
            e.Property(x => x.Status).HasColumnName("status");
            e.Property(x => x.ModelProvider).HasColumnName("model_provider");
            e.Property(x => x.ModelName).HasColumnName("model_name");
            e.Property(x => x.ModelVersion).HasColumnName("model_version");
            e.Property(x => x.PromptTemplateVersion).HasColumnName("prompt_template_version");
            e.Property(x => x.RetryCount).HasColumnName("retry_count");
            e.Property(x => x.LastErrorCode).HasColumnName("last_error_code");
            e.Property(x => x.LastErrorMessage).HasColumnName("last_error_message");
            e.Property(x => x.StartedAt).HasColumnName("started_at");
            e.Property(x => x.EndedAt).HasColumnName("ended_at");
        });

        modelBuilder.Entity<AiInterviewQuestion>(e =>
        {
            e.ToTable("ai_interview_questions");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id").UseIdentityAlwaysColumn();
            e.Property(x => x.AiSessionId).HasColumnName("ai_session_id");
            e.Property(x => x.SequenceNo).HasColumnName("sequence_no");
            e.Property(x => x.RubricDimension).HasColumnName("rubric_dimension");
            e.Property(x => x.QuestionText).HasColumnName("question_text");
            e.Property(x => x.CreatedAt).HasColumnName("created_at");
        });

        modelBuilder.Entity<AiInterviewAnswer>(e =>
        {
            e.ToTable("ai_interview_answers");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id").UseIdentityAlwaysColumn();
            e.Property(x => x.AiSessionId).HasColumnName("ai_session_id");
            e.Property(x => x.QuestionId).HasColumnName("question_id");
            e.Property(x => x.AnswerText).HasColumnName("answer_text");
            e.Property(x => x.TranscriptConfidence).HasColumnName("transcript_confidence");
            e.Property(x => x.ResponseTimeSeconds).HasColumnName("response_time_seconds");
            e.Property(x => x.CreatedAt).HasColumnName("created_at");
        });

        modelBuilder.Entity<AiMessage>(e =>
        {
            e.ToTable("ai_messages");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id").UseIdentityAlwaysColumn();
            e.Property(x => x.UserId).HasColumnName("user_id");
            e.Property(x => x.BookId).HasColumnName("book_id");
            e.Property(x => x.AiSessionId).HasColumnName("ai_session_id");
            e.Property(x => x.Role).HasColumnName("role");
            e.Property(x => x.PromptAction).HasColumnName("prompt_action");
            e.Property(x => x.Content).HasColumnName("content");
            e.Property(x => x.EnergyDelta).HasColumnName("energy_delta");
            e.Property(x => x.CreatedAt).HasColumnName("created_at");
        });

        modelBuilder.Entity<AiEvaluation>(e =>
        {
            e.ToTable("ai_evaluations");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id").UseIdentityAlwaysColumn();
            e.Property(x => x.AiSessionId).HasColumnName("ai_session_id");
            e.Property(x => x.EvaluationVersion).HasColumnName("evaluation_version");
            e.Property(x => x.IsLatest).HasColumnName("is_latest");
            e.Property(x => x.OverallScore).HasColumnName("overall_score");
            e.Property(x => x.DiagnosticSummary).HasColumnName("diagnostic_summary");
            e.Property(x => x.ModelProvider).HasColumnName("model_provider");
            e.Property(x => x.ModelName).HasColumnName("model_name");
            e.Property(x => x.ModelVersion).HasColumnName("model_version");
            e.Property(x => x.PromptTemplateVersion).HasColumnName("prompt_template_version");
            e.Property(x => x.EvaluationStatus).HasColumnName("evaluation_status");
            e.Property(x => x.RetryCount).HasColumnName("retry_count");
            e.Property(x => x.ErrorCode).HasColumnName("error_code");
            e.Property(x => x.ErrorMessage).HasColumnName("error_message");
            e.Property(x => x.EvaluatedAt).HasColumnName("evaluated_at");
        });

        modelBuilder.Entity<AiEvaluationScore>(e =>
        {
            e.ToTable("ai_evaluation_scores");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id").UseIdentityAlwaysColumn();
            e.Property(x => x.AiEvaluationId).HasColumnName("ai_evaluation_id");
            e.Property(x => x.DimensionCode).HasColumnName("dimension_code");
            e.Property(x => x.Score).HasColumnName("score");
            e.Property(x => x.MaxScore).HasColumnName("max_score");
            e.Property(x => x.FeedbackNotes).HasColumnName("feedback_notes");
        });

        modelBuilder.Entity<AiImprovementPlan>(e =>
        {
            e.ToTable("ai_improvement_plans");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id").UseIdentityAlwaysColumn();
            e.Property(x => x.AiEvaluationId).HasColumnName("ai_evaluation_id");
            e.Property(x => x.UserId).HasColumnName("user_id");
            e.Property(x => x.SummaryNotes).HasColumnName("summary_notes");
            e.Property(x => x.ModelVersion).HasColumnName("model_version");
            e.Property(x => x.PromptTemplateVersion).HasColumnName("prompt_template_version");
            e.Property(x => x.CreatedAt).HasColumnName("created_at");
        });

        modelBuilder.Entity<AiRecommendation>(e =>
        {
            e.ToTable("ai_recommendations");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id").UseIdentityAlwaysColumn();
            e.Property(x => x.PlanId).HasColumnName("plan_id");
            e.Property(x => x.RecommendationType).HasColumnName("recommendation_type");
            e.Property(x => x.RecommendedBookId).HasColumnName("recommended_book_id");
            e.Property(x => x.Title).HasColumnName("title");
            e.Property(x => x.Description).HasColumnName("description");
            e.Property(x => x.PriorityOrder).HasColumnName("priority_order");
            e.Property(x => x.IsCompleted).HasColumnName("is_completed");
        });

        // 8. Coordinator Ops
        modelBuilder.Entity<CoordinatorProfile>(e =>
        {
            e.ToTable("coordinator_profiles");
            e.HasKey(x => x.UserId);
            e.Property(x => x.UserId).HasColumnName("user_id");
            e.Property(x => x.InviteCode).HasColumnName("invite_code");
            e.Property(x => x.JobTitle).HasColumnName("job_title");
            e.Property(x => x.HireDate).HasColumnName("hire_date");
            e.Property(x => x.AssignedGovernorateId).HasColumnName("assigned_governorate_id");
            e.Property(x => x.CreatedAt).HasColumnName("created_at");
            e.Property(x => x.UpdatedAt).HasColumnName("updated_at");
        });

        modelBuilder.Entity<CoordinatorVerification>(e =>
        {
            e.ToTable("coordinator_verifications");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id").UseIdentityAlwaysColumn();
            e.Property(x => x.UserId).HasColumnName("user_id");
            e.Property(x => x.DocumentAssetId).HasColumnName("document_asset_id");
            e.Property(x => x.RequestedScopeType).HasColumnName("requested_scope_type");
            e.Property(x => x.RequestedGovernorateId).HasColumnName("requested_governorate_id");
            e.Property(x => x.RequestedInstitutionId).HasColumnName("requested_institution_id");
            e.Property(x => x.Status).HasColumnName("status");
            e.Property(x => x.VerifiedByUserId).HasColumnName("verified_by_user_id");
            e.Property(x => x.VerifiedAt).HasColumnName("verified_at");
            e.Property(x => x.RejectionReason).HasColumnName("rejection_reason");
            e.Property(x => x.CreatedAt).HasColumnName("created_at");
        });

        modelBuilder.Entity<CoordinatorAssignment>(e =>
        {
            e.ToTable("coordinator_assignments");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id").UseIdentityAlwaysColumn();
            e.Property(x => x.UserId).HasColumnName("user_id");
            e.Property(x => x.ScopeType).HasColumnName("scope_type");
            e.Property(x => x.GovernorateId).HasColumnName("governorate_id");
            e.Property(x => x.AdministrationId).HasColumnName("administration_id");
            e.Property(x => x.InstitutionId).HasColumnName("institution_id");
            e.Property(x => x.CanManageParticipants).HasColumnName("can_manage_participants");
            e.Property(x => x.CanApproveSubmissions).HasColumnName("can_approve_submissions");
            e.Property(x => x.CanEvaluate).HasColumnName("can_evaluate");
            e.Property(x => x.AssignedByUserId).HasColumnName("assigned_by_user_id");
            e.Property(x => x.ValidFrom).HasColumnName("valid_from");
            e.Property(x => x.ValidTo).HasColumnName("valid_to");
            e.Property(x => x.IsActive).HasColumnName("is_active");
            e.Property(x => x.CreatedAt).HasColumnName("created_at");
        });

        modelBuilder.Entity<ReportExport>(e =>
        {
            e.ToTable("report_exports");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id").UseIdentityAlwaysColumn();
            e.Property(x => x.CoordinatorUserId).HasColumnName("coordinator_user_id");
            e.Property(x => x.SeasonId).HasColumnName("season_id");
            e.Property(x => x.GovernorateId).HasColumnName("governorate_id");
            e.Property(x => x.ReportType).HasColumnName("report_type");
            e.Property(x => x.ExportFormat).HasColumnName("export_format");
            e.Property(x => x.FilterCriteriaJson).HasColumnName("filter_criteria_json").HasColumnType("jsonb");
            e.Property(x => x.IncludedSectionsJson).HasColumnName("included_sections_json").HasColumnType("jsonb");
            e.Property(x => x.DateFrom).HasColumnName("date_from");
            e.Property(x => x.DateTo).HasColumnName("date_to");
            e.Property(x => x.Status).HasColumnName("status");
            e.Property(x => x.FileUrl).HasColumnName("file_url");
            e.Property(x => x.CompletedAt).HasColumnName("completed_at");
            e.Property(x => x.CreatedAt).HasColumnName("created_at");
        });
    }
}
