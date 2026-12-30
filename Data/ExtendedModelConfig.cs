using Microsoft.EntityFrameworkCore;
using MyApi.Models;

namespace MyApi.Data;

public static class ExtendedModelConfig
{
    public static void ApplyExtendedConfiguration(this ModelBuilder modelBuilder)
    {
        // ── Judging & Formal Evaluation (9 tables) ──
        modelBuilder.Entity<EvaluationCommittee>(e =>
        {
            e.ToTable("evaluation_committees");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id").UseIdentityAlwaysColumn();
            e.Property(x => x.SeasonId).HasColumnName("season_id");
            e.Property(x => x.StageId).HasColumnName("stage_id");
            e.Property(x => x.GovernorateId).HasColumnName("governorate_id");
            e.Property(x => x.Name).HasColumnName("name");
            e.Property(x => x.CommitteeLevel).HasColumnName("committee_level");
            e.Property(x => x.CreatedAt).HasColumnName("created_at");
        });

        modelBuilder.Entity<CommitteeMember>(e =>
        {
            e.ToTable("committee_members");
            e.HasKey(x => new { x.CommitteeId, x.UserId });
            e.Property(x => x.CommitteeId).HasColumnName("committee_id");
            e.Property(x => x.UserId).HasColumnName("user_id");
            e.Property(x => x.MemberRole).HasColumnName("member_role");
            e.Property(x => x.AssignedAt).HasColumnName("assigned_at");
            e.Property(x => x.IsActive).HasColumnName("is_active");
        });

        modelBuilder.Entity<EvaluationRubric>(e =>
        {
            e.ToTable("evaluation_rubrics");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id").UseIdentityAlwaysColumn();
            e.Property(x => x.SeasonId).HasColumnName("season_id");
            e.Property(x => x.CategoryId).HasColumnName("category_id");
            e.Property(x => x.StageId).HasColumnName("stage_id");
            e.Property(x => x.Name).HasColumnName("name");
            e.Property(x => x.MaxTotalScore).HasColumnName("max_total_score");
            e.Property(x => x.PassingScore).HasColumnName("passing_score");
            e.Property(x => x.IsActive).HasColumnName("is_active");
            e.Property(x => x.CreatedAt).HasColumnName("created_at");
        });

        modelBuilder.Entity<EvaluationCriterion>(e =>
        {
            e.ToTable("evaluation_criteria");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id").UseIdentityAlwaysColumn();
            e.Property(x => x.RubricId).HasColumnName("rubric_id");
            e.Property(x => x.Code).HasColumnName("code");
            e.Property(x => x.Name).HasColumnName("name");
            e.Property(x => x.Description).HasColumnName("description");
            e.Property(x => x.WeightPercent).HasColumnName("weight_percent");
            e.Property(x => x.MaxScore).HasColumnName("max_score");
            e.Property(x => x.SortOrder).HasColumnName("sort_order");
        });

        modelBuilder.Entity<EvaluationAssignment>(e =>
        {
            e.ToTable("evaluation_assignments");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id").UseIdentityAlwaysColumn();
            e.Property(x => x.PortfolioId).HasColumnName("portfolio_id");
            e.Property(x => x.SeasonId).HasColumnName("season_id");
            e.Property(x => x.StageId).HasColumnName("stage_id");
            e.Property(x => x.CommitteeId).HasColumnName("committee_id");
            e.Property(x => x.EvaluatorUserId).HasColumnName("evaluator_user_id");
            e.Property(x => x.AssignedByUserId).HasColumnName("assigned_by_user_id");
            e.Property(x => x.AssignedAt).HasColumnName("assigned_at");
            e.Property(x => x.DueAt).HasColumnName("due_at");
            e.Property(x => x.Status).HasColumnName("status");
            e.Property(x => x.Version).HasColumnName("version");
        });

        modelBuilder.Entity<Evaluation>(e =>
        {
            e.ToTable("evaluations");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id").UseIdentityAlwaysColumn();
            e.Property(x => x.AssignmentId).HasColumnName("assignment_id");
            e.Property(x => x.PortfolioId).HasColumnName("portfolio_id");
            e.Property(x => x.SeasonId).HasColumnName("season_id");
            e.Property(x => x.StageId).HasColumnName("stage_id");
            e.Property(x => x.RubricId).HasColumnName("rubric_id");
            e.Property(x => x.EvaluatorUserId).HasColumnName("evaluator_user_id");
            e.Property(x => x.TotalScore).HasColumnName("total_score");
            e.Property(x => x.OverallComments).HasColumnName("overall_comments");
            e.Property(x => x.Recommendation).HasColumnName("recommendation");
            e.Property(x => x.EvaluationStatus).HasColumnName("evaluation_status");
            e.Property(x => x.IsAppealReevaluation).HasColumnName("is_appeal_reevaluation");
            e.Property(x => x.ParentEvaluationId).HasColumnName("parent_evaluation_id");
            e.Property(x => x.SubmittedAt).HasColumnName("submitted_at");
            e.Property(x => x.Version).HasColumnName("version");
            e.Property(x => x.CreatedAt).HasColumnName("created_at");
        });

        modelBuilder.Entity<EvaluationScore>(e =>
        {
            e.ToTable("evaluation_scores");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id").UseIdentityAlwaysColumn();
            e.Property(x => x.EvaluationId).HasColumnName("evaluation_id");
            e.Property(x => x.RubricId).HasColumnName("rubric_id");
            e.Property(x => x.CriterionId).HasColumnName("criterion_id");
            e.Property(x => x.Score).HasColumnName("score");
            e.Property(x => x.Comments).HasColumnName("comments");
        });

        modelBuilder.Entity<CompetitionStageHistory>(e =>
        {
            e.ToTable("competition_stage_history");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id").UseIdentityAlwaysColumn();
            e.Property(x => x.RegistrationId).HasColumnName("registration_id");
            e.Property(x => x.SeasonId).HasColumnName("season_id");
            e.Property(x => x.FromStageId).HasColumnName("from_stage_id");
            e.Property(x => x.ToStageId).HasColumnName("to_stage_id");
            e.Property(x => x.Decision).HasColumnName("decision");
            e.Property(x => x.DecidedByUserId).HasColumnName("decided_by_user_id");
            e.Property(x => x.Notes).HasColumnName("notes");
            e.Property(x => x.DecidedAt).HasColumnName("decided_at");
        });

        modelBuilder.Entity<CompetitionResult>(e =>
        {
            e.ToTable("competition_results");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id").UseIdentityAlwaysColumn();
            e.Property(x => x.SeasonId).HasColumnName("season_id");
            e.Property(x => x.RegistrationId).HasColumnName("registration_id");
            e.Property(x => x.UserId).HasColumnName("user_id");
            e.Property(x => x.CategoryId).HasColumnName("category_id");
            e.Property(x => x.GovernorateId).HasColumnName("governorate_id");
            e.Property(x => x.FinalScore).HasColumnName("final_score");
            e.Property(x => x.NationalRank).HasColumnName("national_rank");
            e.Property(x => x.GovernorateRank).HasColumnName("governorate_rank");
            e.Property(x => x.TierAwarded).HasColumnName("tier_awarded");
            e.Property(x => x.IsApproved).HasColumnName("is_approved");
            e.Property(x => x.ApprovedByUserId).HasColumnName("approved_by_user_id");
            e.Property(x => x.ApprovedAt).HasColumnName("approved_at");
            e.Property(x => x.PublishedAt).HasColumnName("published_at");
            e.Property(x => x.Version).HasColumnName("version");
        });

        // ── Social Extras (10 tables) ──
        modelBuilder.Entity<BookClub>(e =>
        {
            e.ToTable("book_clubs");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id").UseIdentityAlwaysColumn();
            e.Property(x => x.CommunityId).HasColumnName("community_id");
            e.Property(x => x.Name).HasColumnName("name");
            e.Property(x => x.Description).HasColumnName("description");
            e.Property(x => x.StartDate).HasColumnName("start_date");
            e.Property(x => x.EndDate).HasColumnName("end_date");
            e.Property(x => x.MeetingFrequency).HasColumnName("meeting_frequency");
            e.Property(x => x.CurrentBookId).HasColumnName("current_book_id");
            e.Property(x => x.CoverAssetId).HasColumnName("cover_asset_id");
            e.Property(x => x.IsFeatured).HasColumnName("is_featured");
            e.Property(x => x.FeaturedFrom).HasColumnName("featured_from");
            e.Property(x => x.FeaturedUntil).HasColumnName("featured_until");
            e.Property(x => x.MemberCount).HasColumnName("member_count");
            e.Property(x => x.CreatedAt).HasColumnName("created_at");
            e.Property(x => x.UpdatedAt).HasColumnName("updated_at");
        });

        modelBuilder.Entity<ClubSession>(e =>
        {
            e.ToTable("club_sessions");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id").UseIdentityAlwaysColumn();
            e.Property(x => x.ClubId).HasColumnName("club_id");
            e.Property(x => x.BookId).HasColumnName("book_id");
            e.Property(x => x.ScheduledDate).HasColumnName("scheduled_date");
            e.Property(x => x.DiscussionTopic).HasColumnName("discussion_topic");
            e.Property(x => x.AttendeeCount).HasColumnName("attendee_count");
            e.Property(x => x.CreatedAt).HasColumnName("created_at");
        });

        modelBuilder.Entity<UserClubMembership>(e =>
        {
            e.ToTable("user_club_memberships");
            e.HasKey(x => new { x.UserId, x.ClubId });
            e.Property(x => x.UserId).HasColumnName("user_id");
            e.Property(x => x.ClubId).HasColumnName("club_id");
            e.Property(x => x.JoinedAt).HasColumnName("joined_at");
            e.Property(x => x.IsActive).HasColumnName("is_active");
        });

        modelBuilder.Entity<Poll>(e =>
        {
            e.ToTable("polls");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id").UseIdentityAlwaysColumn();
            e.Property(x => x.CommunityId).HasColumnName("community_id");
            e.Property(x => x.CreatorUserId).HasColumnName("creator_user_id");
            e.Property(x => x.Question).HasColumnName("question");
            e.Property(x => x.AllowMultipleChoices).HasColumnName("allow_multiple_choices");
            e.Property(x => x.CreatedAt).HasColumnName("created_at");
            e.Property(x => x.ClosesAt).HasColumnName("closes_at");
        });

        modelBuilder.Entity<PollOption>(e =>
        {
            e.ToTable("poll_options");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id").UseIdentityAlwaysColumn();
            e.Property(x => x.PollId).HasColumnName("poll_id");
            e.Property(x => x.BookId).HasColumnName("book_id");
            e.Property(x => x.OptionText).HasColumnName("option_text");
            e.Property(x => x.VoteCount).HasColumnName("vote_count");
        });

        modelBuilder.Entity<PollVote>(e =>
        {
            e.ToTable("poll_votes");
            e.HasKey(x => new { x.PollId, x.OptionId, x.UserId });
            e.Property(x => x.PollId).HasColumnName("poll_id");
            e.Property(x => x.OptionId).HasColumnName("option_id");
            e.Property(x => x.UserId).HasColumnName("user_id");
            e.Property(x => x.AllowMultipleChoices).HasColumnName("allow_multiple_choices");
            e.Property(x => x.VotedAt).HasColumnName("voted_at");
        });

        modelBuilder.Entity<Tag>(e =>
        {
            e.ToTable("tags");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id").UseIdentityAlwaysColumn();
            e.Property(x => x.Name).HasColumnName("name");
        });

        modelBuilder.Entity<PostTag>(e =>
        {
            e.ToTable("post_tags");
            e.HasKey(x => new { x.PostId, x.TagId });
            e.Property(x => x.PostId).HasColumnName("post_id");
            e.Property(x => x.TagId).HasColumnName("tag_id");
        });

        modelBuilder.Entity<SocialShare>(e =>
        {
            e.ToTable("social_shares");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id").UseIdentityAlwaysColumn();
            e.Property(x => x.UserId).HasColumnName("user_id");
            e.Property(x => x.ShareType).HasColumnName("share_type");
            e.Property(x => x.BookId).HasColumnName("book_id");
            e.Property(x => x.PostId).HasColumnName("post_id");
            e.Property(x => x.QuoteId).HasColumnName("quote_id");
            e.Property(x => x.ProgressPercent).HasColumnName("progress_percent");
            e.Property(x => x.Caption).HasColumnName("caption");
            e.Property(x => x.CreatedAt).HasColumnName("created_at");
        });

        modelBuilder.Entity<UserFollow>(e =>
        {
            e.ToTable("user_follows");
            e.HasKey(x => new { x.FollowerId, x.FollowingId });
            e.Property(x => x.FollowerId).HasColumnName("follower_id");
            e.Property(x => x.FollowingId).HasColumnName("following_id");
            e.Property(x => x.CreatedAt).HasColumnName("created_at");
        });

        // ── Catalog, UX & Moderation Extras (5 tables) ──
        modelBuilder.Entity<BookExternalSync>(e =>
        {
            e.ToTable("book_external_sync");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id").UseIdentityAlwaysColumn();
            e.Property(x => x.BookId).HasColumnName("book_id");
            e.Property(x => x.Provider).HasColumnName("provider");
            e.Property(x => x.ExternalId).HasColumnName("external_id");
            e.Property(x => x.SyncStatus).HasColumnName("sync_status");
            e.Property(x => x.LastSyncedAt).HasColumnName("last_synced_at");
        });

        modelBuilder.Entity<BookShelf>(e =>
        {
            e.ToTable("book_shelves");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id").UseIdentityAlwaysColumn();
            e.Property(x => x.UserId).HasColumnName("user_id");
            e.Property(x => x.Name).HasColumnName("name");
            e.Property(x => x.ShelfType).HasColumnName("shelf_type");
            e.Property(x => x.SortOrder).HasColumnName("sort_order");
            e.Property(x => x.IsSystem).HasColumnName("is_system");
            e.Property(x => x.CreatedAt).HasColumnName("created_at");
            e.Property(x => x.UpdatedAt).HasColumnName("updated_at");
        });

        modelBuilder.Entity<ContentReport>(e =>
        {
            e.ToTable("content_reports");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id").UseIdentityAlwaysColumn();
            e.Property(x => x.ReporterUserId).HasColumnName("reporter_user_id");
            e.Property(x => x.TargetType).HasColumnName("target_type");
            e.Property(x => x.TargetId).HasColumnName("target_id");
            e.Property(x => x.Reason).HasColumnName("reason");
            e.Property(x => x.Details).HasColumnName("details");
            e.Property(x => x.Status).HasColumnName("status");
            e.Property(x => x.ReviewedById).HasColumnName("reviewed_by_id");
            e.Property(x => x.CreatedAt).HasColumnName("created_at");
            e.Property(x => x.UpdatedAt).HasColumnName("updated_at");
        });

        modelBuilder.Entity<StreakRecoveryEvent>(e =>
        {
            e.ToTable("streak_recovery_events");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id").UseIdentityAlwaysColumn();
            e.Property(x => x.UserId).HasColumnName("user_id");
            e.Property(x => x.MissedDate).HasColumnName("missed_date");
            e.Property(x => x.RecoveryReason).HasColumnName("recovery_reason");
            e.Property(x => x.PointsSpent).HasColumnName("points_spent");
            e.Property(x => x.ApprovedByUserId).HasColumnName("approved_by_user_id");
            e.Property(x => x.RecoveredAt).HasColumnName("recovered_at");
        });

        modelBuilder.Entity<LargeAsset>(e =>
        {
            e.ToTable("large_assets");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id").UseIdentityAlwaysColumn();
            e.Property(x => x.UploadedByUserId).HasColumnName("uploaded_by_user_id");
            e.Property(x => x.OriginalName).HasColumnName("original_name");
            e.Property(x => x.ContentType).HasColumnName("content_type");
            e.Property(x => x.SizeBytes).HasColumnName("size_bytes");
            e.Property(x => x.StoragePath).HasColumnName("storage_path");
            e.Property(x => x.IsProcessed).HasColumnName("is_processed");
            e.Property(x => x.ProcessingStatus).HasColumnName("processing_status");
            e.Property(x => x.ProcessingError).HasColumnName("processing_error");
            e.Property(x => x.CreatedAt).HasColumnName("created_at");
            e.Property(x => x.ProcessedAt).HasColumnName("processed_at");
        });

        // ── Ops, Telemetry, Offline Sync & Legacy Stats (10 tables) ──
        modelBuilder.Entity<AiRequestLog>(e =>
        {
            e.ToTable("ai_request_logs");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id").UseIdentityAlwaysColumn();
            e.Property(x => x.UserId).HasColumnName("user_id");
            e.Property(x => x.AiSessionId).HasColumnName("ai_session_id");
            e.Property(x => x.OperationType).HasColumnName("operation_type");
            e.Property(x => x.ModelProvider).HasColumnName("model_provider");
            e.Property(x => x.ModelName).HasColumnName("model_name");
            e.Property(x => x.ModelVersion).HasColumnName("model_version");
            e.Property(x => x.PromptTemplateVersion).HasColumnName("prompt_template_version");
            e.Property(x => x.AttemptNo).HasColumnName("attempt_no");
            e.Property(x => x.RequestStatus).HasColumnName("request_status");
            e.Property(x => x.LatencyMs).HasColumnName("latency_ms");
            e.Property(x => x.PromptTokens).HasColumnName("prompt_tokens");
            e.Property(x => x.CompletionTokens).HasColumnName("completion_tokens");
            e.Property(x => x.ErrorCode).HasColumnName("error_code");
            e.Property(x => x.ErrorMessage).HasColumnName("error_message");
            e.Property(x => x.CreatedAt).HasColumnName("created_at");
        });

        modelBuilder.Entity<AnalyticsEvent>(e =>
        {
            e.ToTable("analytics_events");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id").UseIdentityAlwaysColumn();
            e.Property(x => x.EventType).HasColumnName("event_type");
            e.Property(x => x.UserId).HasColumnName("user_id");
            e.Property(x => x.BookId).HasColumnName("book_id");
            e.Property(x => x.CommunityId).HasColumnName("community_id");
            e.Property(x => x.EventPropertiesJson).HasColumnName("event_properties_json").HasColumnType("jsonb");
            e.Property(x => x.EventTimestamp).HasColumnName("event_timestamp");
            e.Property(x => x.Processed).HasColumnName("processed");
        });

        modelBuilder.Entity<ApiKey>(e =>
        {
            e.ToTable("api_keys");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id").UseIdentityAlwaysColumn();
            e.Property(x => x.UserId).HasColumnName("user_id");
            e.Property(x => x.Service).HasColumnName("service");
            e.Property(x => x.KeyPrefix).HasColumnName("key_prefix");
            e.Property(x => x.KeyHash).HasColumnName("key_hash");
            e.Property(x => x.IsActive).HasColumnName("is_active");
            e.Property(x => x.LastUsedAt).HasColumnName("last_used_at");
            e.Property(x => x.CreatedAt).HasColumnName("created_at");
        });

        modelBuilder.Entity<BroadcastDeliveryAttempt>(e =>
        {
            e.ToTable("broadcast_delivery_attempts");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id").UseIdentityAlwaysColumn();
            e.Property(x => x.BroadcastId).HasColumnName("broadcast_id");
            e.Property(x => x.UserId).HasColumnName("user_id");
            e.Property(x => x.AttemptNo).HasColumnName("attempt_no");
            e.Property(x => x.Channel).HasColumnName("channel");
            e.Property(x => x.Status).HasColumnName("status");
            e.Property(x => x.ErrorMessage).HasColumnName("error_message");
            e.Property(x => x.AttemptedAt).HasColumnName("attempted_at");
        });

        modelBuilder.Entity<OfflineChange>(e =>
        {
            e.ToTable("changes");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id").UseIdentityAlwaysColumn();
            e.Property(x => x.TableName).HasColumnName("table_name");
            e.Property(x => x.RecordId).HasColumnName("record_id");
            e.Property(x => x.UserId).HasColumnName("user_id");
            e.Property(x => x.ChangeType).HasColumnName("change_type");
            e.Property(x => x.OldData).HasColumnName("old_data").HasColumnType("jsonb");
            e.Property(x => x.NewData).HasColumnName("new_data").HasColumnType("jsonb");
            e.Property(x => x.CreatedAt).HasColumnName("created_at");
            e.Property(x => x.SyncedAt).HasColumnName("synced_at");
            e.Property(x => x.SyncStatus).HasColumnName("sync_status");
            e.Property(x => x.SyncAttempts).HasColumnName("sync_attempts");
        });

        modelBuilder.Entity<GovernorateStats>(e =>
        {
            e.ToTable("governorates_stats");
            e.HasKey(x => x.GovernorateId);
            e.Property(x => x.GovernorateId).HasColumnName("governorate_id");
            e.Property(x => x.ActiveParticipants).HasColumnName("active_participants");
            e.Property(x => x.BooksRead).HasColumnName("books_read");
            e.Property(x => x.CompletionRate).HasColumnName("completion_rate");
            e.Property(x => x.RankPosition).HasColumnName("rank_position");
            e.Property(x => x.GrowthRate).HasColumnName("growth_rate");
            e.Property(x => x.PrimarySchoolParticipants).HasColumnName("primary_school_participants");
            e.Property(x => x.SecondaryUniversityParticipants).HasColumnName("secondary_university_participants");
            e.Property(x => x.EducatorsParticipants).HasColumnName("educators_participants");
            e.Property(x => x.InstitutionParticipants).HasColumnName("institution_participants");
            e.Property(x => x.BeginnerCount).HasColumnName("beginner_count");
            e.Property(x => x.IntermediateCount).HasColumnName("intermediate_count");
            e.Property(x => x.AdvancedCount).HasColumnName("advanced_count");
            e.Property(x => x.UpdatedAt).HasColumnName("updated_at");
        });

        modelBuilder.Entity<MaintenanceLog>(e =>
        {
            e.ToTable("maintenance_logs");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id").UseIdentityAlwaysColumn();
            e.Property(x => x.ActionType).HasColumnName("action_type");
            e.Property(x => x.TableName).HasColumnName("table_name");
            e.Property(x => x.RecordCount).HasColumnName("record_count");
            e.Property(x => x.ExecutedAt).HasColumnName("executed_at");
            e.Property(x => x.ExecutedBy).HasColumnName("executed_by");
            e.Property(x => x.Status).HasColumnName("status");
        });

        modelBuilder.Entity<NotificationAudit>(e =>
        {
            e.ToTable("notification_audit");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id").UseIdentityAlwaysColumn();
            e.Property(x => x.NotificationId).HasColumnName("notification_id");
            e.Property(x => x.UserId).HasColumnName("user_id");
            e.Property(x => x.Type).HasColumnName("type");
            e.Property(x => x.TitleMasked).HasColumnName("title_masked");
            e.Property(x => x.BodyMasked).HasColumnName("body_masked");
            e.Property(x => x.CreatedAt).HasColumnName("created_at");
        });

        modelBuilder.Entity<RecommendationLog>(e =>
        {
            e.ToTable("recommendation_logs");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id").UseIdentityAlwaysColumn();
            e.Property(x => x.UserId).HasColumnName("user_id");
            e.Property(x => x.BookId).HasColumnName("book_id");
            e.Property(x => x.RecommendationType).HasColumnName("recommendation_type");
            e.Property(x => x.Score).HasColumnName("score");
            e.Property(x => x.ReasonSummary).HasColumnName("reason_summary");
            e.Property(x => x.CreatedAt).HasColumnName("created_at");
        });

        modelBuilder.Entity<SyncConflict>(e =>
        {
            e.ToTable("sync_conflicts");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id").UseIdentityAlwaysColumn();
            e.Property(x => x.TableName).HasColumnName("table_name");
            e.Property(x => x.RecordId).HasColumnName("record_id");
            e.Property(x => x.UserId).HasColumnName("user_id");
            e.Property(x => x.FieldName).HasColumnName("field_name");
            e.Property(x => x.LocalValue).HasColumnName("local_value");
            e.Property(x => x.RemoteValue).HasColumnName("remote_value");
            e.Property(x => x.ResolutionStatus).HasColumnName("resolution_status");
            e.Property(x => x.ResolvedByUserId).HasColumnName("resolved_by_user_id");
            e.Property(x => x.ResolvedAt).HasColumnName("resolved_at");
            e.Property(x => x.CreatedAt).HasColumnName("created_at");
        });

        // ── 10 Read-Only Views & Materialized Views ──
        ConfigureAnnotationView<BookmarkViewRow>(modelBuilder, "bookmarks_view");
        ConfigureAnnotationView<HighlightViewRow>(modelBuilder, "highlights_view");
        ConfigureAnnotationView<NoteViewRow>(modelBuilder, "notes_view");

        modelBuilder.Entity<BookCatalogViewRow>(e =>
        {
            e.ToView("v_books_catalog");
            e.HasNoKey();
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.Title).HasColumnName("title");
            e.Property(x => x.Isbn).HasColumnName("isbn");
            e.Property(x => x.AuthorName).HasColumnName("author_name");
            e.Property(x => x.CoverUrl).HasColumnName("cover_url");
            e.Property(x => x.Publisher).HasColumnName("publisher");
            e.Property(x => x.PublishedYear).HasColumnName("published_year");
            e.Property(x => x.Language).HasColumnName("language");
            e.Property(x => x.IsRtl).HasColumnName("is_rtl");
            e.Property(x => x.AverageRating).HasColumnName("average_rating");
            e.Property(x => x.PageCount).HasColumnName("page_count");
            e.Property(x => x.EstimatedHours).HasColumnName("estimated_hours");
            e.Property(x => x.DifficultyLevel).HasColumnName("difficulty_level");
            e.Property(x => x.Priority).HasColumnName("priority");
            e.Property(x => x.ReadCount).HasColumnName("read_count");
            e.Property(x => x.IsTrending).HasColumnName("is_trending");
            e.Property(x => x.IsRising).HasColumnName("is_rising");
            e.Property(x => x.Categories).HasColumnName("categories");
            e.Property(x => x.CreatedAt).HasColumnName("created_at");
            e.Property(x => x.UpdatedAt).HasColumnName("updated_at");
        });

        modelBuilder.Entity<CommunityActivityViewRow>(e =>
        {
            e.ToView("v_community_activity");
            e.HasNoKey();
            e.Property(x => x.CommunityId).HasColumnName("community_id");
            e.Property(x => x.Name).HasColumnName("name");
            e.Property(x => x.LinkedCategoryId).HasColumnName("linked_category_id");
            e.Property(x => x.MemberCount).HasColumnName("member_count");
            e.Property(x => x.ActivePostsCount).HasColumnName("active_posts_count");
            e.Property(x => x.BookClubsCount).HasColumnName("book_clubs_count");
            e.Property(x => x.LastPostAt).HasColumnName("last_post_at");
            e.Property(x => x.IsActive).HasColumnName("is_active");
        });

        modelBuilder.Entity<UserReadingStatsViewRow>(e =>
        {
            e.ToView("v_user_reading_stats");
            e.HasNoKey();
            e.Property(x => x.UserId).HasColumnName("user_id");
            e.Property(x => x.LibraryBooksCount).HasColumnName("library_books_count");
            e.Property(x => x.FinishedBooksCount).HasColumnName("finished_books_count");
            e.Property(x => x.CompletedSessions).HasColumnName("completed_sessions");
            e.Property(x => x.TotalPagesRead).HasColumnName("total_pages_read");
            e.Property(x => x.TotalReadingHours).HasColumnName("total_reading_hours");
            e.Property(x => x.CurrentStreakDays).HasColumnName("current_streak_days");
            e.Property(x => x.LongestStreakDays).HasColumnName("longest_streak_days");
        });

        modelBuilder.Entity<UserReadingActivityMvRow>(e =>
        {
            e.ToView("mv_user_reading_activity");
            e.HasNoKey();
            e.Property(x => x.UserId).HasColumnName("user_id");
            e.Property(x => x.CompletedSessions).HasColumnName("completed_sessions");
            e.Property(x => x.TotalPagesRead).HasColumnName("total_pages_read");
            e.Property(x => x.TotalReadingHours).HasColumnName("total_reading_hours");
            e.Property(x => x.LastSessionAt).HasColumnName("last_session_at");
        });

        modelBuilder.Entity<SeasonCategoryRankingMvRow>(e =>
        {
            e.ToView("mv_season_category_rankings");
            e.HasNoKey();
            e.Property(x => x.SeasonId).HasColumnName("season_id");
            e.Property(x => x.CategoryId).HasColumnName("category_id");
            e.Property(x => x.UserId).HasColumnName("user_id");
            e.Property(x => x.GovernorateId).HasColumnName("governorate_id");
            e.Property(x => x.FinalScore).HasColumnName("final_score");
            e.Property(x => x.ComputedRank).HasColumnName("computed_rank");
            e.Property(x => x.TierAwarded).HasColumnName("tier_awarded");
            e.Property(x => x.IsApproved).HasColumnName("is_approved");
        });

        modelBuilder.Entity<EvaluationStatisticMvRow>(e =>
        {
            e.ToView("mv_evaluation_statistics");
            e.HasNoKey();
            e.Property(x => x.SeasonId).HasColumnName("season_id");
            e.Property(x => x.StageId).HasColumnName("stage_id");
            e.Property(x => x.RubricId).HasColumnName("rubric_id");
            e.Property(x => x.EvaluationsCount).HasColumnName("evaluations_count");
            e.Property(x => x.AvgScore).HasColumnName("avg_score");
            e.Property(x => x.MinScore).HasColumnName("min_score");
            e.Property(x => x.MaxScore).HasColumnName("max_score");
        });

        modelBuilder.Entity<HistoricalSeasonResultMvRow>(e =>
        {
            e.ToView("mv_historical_season_results");
            e.HasNoKey();
            e.Property(x => x.WinnerId).HasColumnName("winner_id");
            e.Property(x => x.SeasonId).HasColumnName("season_id");
            e.Property(x => x.SeasonCode).HasColumnName("season_code");
            e.Property(x => x.CategoryId).HasColumnName("category_id");
            e.Property(x => x.CategoryCode).HasColumnName("category_code");
            e.Property(x => x.UserId).HasColumnName("user_id");
            e.Property(x => x.GovernorateId).HasColumnName("governorate_id");
            e.Property(x => x.RankTier).HasColumnName("rank_tier");
            e.Property(x => x.RankPosition).HasColumnName("rank_position");
            e.Property(x => x.PrizeAmountEgp).HasColumnName("prize_amount_egp");
            e.Property(x => x.AwardedAt).HasColumnName("awarded_at");
        });
    }

    private static void ConfigureAnnotationView<T>(ModelBuilder modelBuilder, string viewName)
        where T : AnnotationViewBase
    {
        modelBuilder.Entity<T>(e =>
        {
            e.ToView(viewName);
            e.HasNoKey();
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.UserId).HasColumnName("user_id");
            e.Property(x => x.BookId).HasColumnName("book_id");
            e.Property(x => x.PageNumber).HasColumnName("page_number");
            e.Property(x => x.Text).HasColumnName("text");
            e.Property(x => x.Color).HasColumnName("color");
            e.Property(x => x.Version).HasColumnName("version");
            e.Property(x => x.UpdatedAt).HasColumnName("updated_at");
            e.Property(x => x.CreatedAt).HasColumnName("created_at");
        });
    }
}
