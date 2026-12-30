# API Endpoint Inventory — NRP MyApi v1

- **Source:** Live OpenAPI spec `http://localhost:5120/swagger/v1/swagger.json`
- **Totals:** `163` paths · `213` operations · `366` schemas · `171` protected · `42` public · `2` deprecated

| ID | Method | Route | Tag | Auth / Allowed User Types | Params (Path/Query) | Request Body | Responses | DB Tables / Views | Deprecated |
| :--- | :--- | :--- | :--- | :--- | :--- | :--- | :--- | :--- | :---: |
| EP-001 | `GET` | `/api/achievements` | Engagement | Any Authenticated | - | `-` | 200, 401 | `achievements, achievement_requirements, user_achievements` | No |
| EP-002 | `POST` | `/api/activity/log` | Engagement | Any Authenticated | - | `LogReadingActivityRequest` | 200, 400, 401 | `user_daily_activity, user_streaks, point_transactions, user_achievements, users` | No |
| EP-003 | `GET` | `/api/activity/points` | Engagement | Any Authenticated | - | `-` | 200, 401 | `point_transactions, users` | No |
| EP-004 | `GET` | `/api/activity/stats` | Engagement | Any Authenticated | - | `-` | 200, 401 | `v_user_reading_stats, mv_user_reading_activity` | No |
| EP-005 | `GET` | `/api/activity/streak` | Engagement | Any Authenticated | - | `-` | 200, 401 | `user_streaks, user_daily_activity` | No |
| EP-006 | `POST` | `/api/activity/streak/recover` | Engagement | Any Authenticated | - | `RecoverStreakRequest` | 201, 400, 401 | `streak_recovery_events, user_streaks, users, point_transactions` | No |
| EP-007 | `GET` | `/api/activity/streak/recoveries` | Engagement | Any Authenticated | - | `-` | 200, 401 | `streak_recovery_events, user_streaks, users, point_transactions` | No |
| EP-008 | `GET` | `/api/admin/ai-request-logs` | Admin | Admin | limit (query) | `-` | 200, 401, 403 | `ai_request_logs` | No |
| EP-009 | `GET` | `/api/admin/audit-logs` | Admin | Any Authenticated | limit (query), action (query) | `-` | 200, 401, 403 | `audit_logs` | No |
| EP-010 | `GET` | `/api/admin/counters/check` | Admin | Any Authenticated | - | `-` | 200, 401, 403 | `check_counter_discrepancies()` | No |
| EP-011 | `GET` | `/api/admin/maintenance-logs` | Admin | Admin | limit (query) | `-` | 200, 401, 403 | `maintenance_logs` | No |
| EP-012 | `GET` | `/api/admin/notification-audit` | Admin | Admin | limit (query) | `-` | 200, 401, 403 | `notification_audit` | No |
| EP-013 | `POST` | `/api/admin/views/refresh` | Admin | Admin | - | `-` | 200, 400, 401, 403 | `refresh_nrp_materialized_views()` | No |
| EP-014 | `GET` | `/api/administrations` | Institutions | Public (Guest OK) | governorateId (query), search (query) | `-` | 200 | `educational_administrations` | No |
| EP-015 | `GET` | `/api/ai/recommendations/logs` | AI | Any Authenticated | - | `-` | 200, 401 | `recommendation_logs` | No |
| EP-016 | `POST` | `/api/ai/recommendations/logs` | AI | Coordinator, Admin | - | `CreateRecommendationLogRequest` | 201, 400, 401, 403 | `recommendation_logs` | No |
| EP-017 | `POST` | `/api/ai/sessions` | AI | Any Authenticated | - | `StartAiSessionRequest` | 201, 400, 401 | `ai_interview_sessions, ai_interview_questions, ai_interview_answers, ai_messages, ai_evaluations, ai_evaluation_scores, ai_improvement_plans, ai_recommendations, ai_request_logs` | No |
| EP-018 | `GET` | `/api/ai/sessions/my` | AI | Any Authenticated | - | `-` | 200, 401 | `ai_interview_sessions, ai_interview_questions, ai_interview_answers, ai_messages, ai_evaluations, ai_evaluation_scores, ai_improvement_plans, ai_recommendations, ai_request_logs` | No |
| EP-019 | `GET` | `/api/ai/sessions/{id}` | AI | Any Authenticated | id (path*) | `-` | 200, 401 | `ai_interview_sessions, ai_interview_questions, ai_interview_answers, ai_messages, ai_evaluations, ai_evaluation_scores, ai_improvement_plans, ai_recommendations, ai_request_logs` | No |
| EP-020 | `POST` | `/api/ai/sessions/{id}/answers` | AI | Any Authenticated | id (path*) | `SubmitAiAnswerRequest` | 200, 400, 401 | `ai_interview_sessions, ai_interview_questions, ai_interview_answers, ai_messages, ai_evaluations, ai_evaluation_scores, ai_improvement_plans, ai_recommendations, ai_request_logs` | No |
| EP-021 | `POST` | `/api/ai/sessions/{id}/evaluate` | AI | Any Authenticated | id (path*) | `-` | 200, 400, 401 | `ai_interview_sessions, ai_interview_questions, ai_interview_answers, ai_messages, ai_evaluations, ai_evaluation_scores, ai_improvement_plans, ai_recommendations, ai_request_logs` | No |
| EP-022 | `POST` | `/api/ai/sessions/{id}/messages` | AI | Any Authenticated | id (path*) | `SendAiMessageRequest` | 201, 400, 401 | `ai_interview_sessions, ai_interview_questions, ai_interview_answers, ai_messages, ai_evaluations, ai_evaluation_scores, ai_improvement_plans, ai_recommendations, ai_request_logs` | No |
| EP-023 | `POST` | `/api/analytics/events` | Analytics | Any Authenticated | - | `RecordAnalyticsEventRequest` | 201, 400, 401 | `analytics_events` | No |
| EP-024 | `GET` | `/api/analytics/events` | Analytics | Admin | limit (query) | `-` | 200, 401, 403 | `analytics_events` | No |
| EP-025 | `GET` | `/api/annotations` | Annotations | Any Authenticated | bookId (query), type (query) | `-` | 200, 401 | `book_annotations, user_books, books` | No |
| EP-026 | `POST` | `/api/annotations` | Annotations | Any Authenticated | - | `CreateAnnotationRequest` | 201, 400, 401 | `book_annotations, user_books, books` | No |
| EP-027 | `GET` | `/api/annotations/bookmarks` | Annotations | Any Authenticated | bookId (query) | `-` | 200, 401 | `bookmarks_view` | No |
| EP-028 | `GET` | `/api/annotations/highlights` | Annotations | Any Authenticated | bookId (query) | `-` | 200, 401 | `highlights_view` | No |
| EP-029 | `GET` | `/api/annotations/notes` | Annotations | Any Authenticated | bookId (query) | `-` | 200, 401 | `notes_view` | No |
| EP-030 | `PUT` | `/api/annotations/{id}` | Annotations | Any Authenticated | id (path*) | `UpdateAnnotationRequest` | 200, 400, 401, 404 | `book_annotations, user_books, books` | No |
| EP-031 | `DELETE` | `/api/annotations/{id}` | Annotations | Any Authenticated | id (path*) | `-` | 200, 401, 404 | `book_annotations, user_books, books` | No |
| EP-032 | `GET` | `/api/api-keys` | API Keys | Any Authenticated | - | `-` | 200, 401 | `api_keys` | No |
| EP-033 | `POST` | `/api/api-keys` | API Keys | Any Authenticated | - | `CreateApiKeyRequest` | 201, 400, 401 | `api_keys` | No |
| EP-034 | `DELETE` | `/api/api-keys/{id}` | API Keys | Any Authenticated | id (path*) | `-` | 200, 401 | `api_keys` | No |
| EP-035 | `POST` | `/api/auth/change-password` | Auth | Any Authenticated | - | `ChangePasswordRequest` | 200, 400, 401 | `users, refresh_tokens, audit_logs` | No |
| EP-036 | `POST` | `/api/auth/forgot-password` | Auth | Public (Guest OK) | - | `ForgotPasswordRequest` | 200, 400 | `users, password_reset_tokens, audit_logs` | No |
| EP-037 | `POST` | `/api/auth/login` | Auth | Public (Guest OK) | - | `LoginRequest` | 200, 400, 401 | `users, mfa_methods, mfa_challenges, refresh_tokens, audit_logs` | No |
| EP-038 | `POST` | `/api/auth/login/mfa` | Auth | Public (Guest OK) | - | `MfaLoginVerifyRequest` | 200, 400, 401 | `mfa_challenges, mfa_methods, users, refresh_tokens, audit_logs` | No |
| EP-039 | `POST` | `/api/auth/logout` | Auth | Any Authenticated | - | `RefreshTokenRequest` | 200, 400, 401 | `refresh_tokens, audit_logs` | No |
| EP-040 | `POST` | `/api/auth/logout-all` | Auth | Any Authenticated | - | `-` | 200, 400, 401 | `refresh_tokens, audit_logs` | No |
| EP-041 | `POST` | `/api/auth/mfa/enroll` | Auth | Any Authenticated | - | `-` | 201, 400, 401 | `mfa_methods, mfa_challenges, audit_logs` | No |
| EP-042 | `GET` | `/api/auth/mfa/methods` | Auth | Any Authenticated | - | `-` | 200, 401 | `mfa_methods, mfa_challenges, audit_logs` | No |
| EP-043 | `DELETE` | `/api/auth/mfa/methods/{id}` | Auth | Any Authenticated | id (path*) | `-` | 200, 401 | `mfa_methods, mfa_challenges, audit_logs` | No |
| EP-044 | `POST` | `/api/auth/mfa/verify` | Auth | Any Authenticated | - | `VerifyMfaCodeRequest` | 200, 400, 401 | `mfa_methods, mfa_challenges, audit_logs` | No |
| EP-045 | `PUT` | `/api/auth/nrp-code` | Auth | Any Authenticated | - | `SetNrpCodeRequest` | 200, 400, 401 | `users, audit_logs` | No |
| EP-046 | `GET` | `/api/auth/nrp-code` | Auth | Any Authenticated | - | `-` | 200, 401 | `users, audit_logs` | No |
| EP-047 | `GET` | `/api/auth/profile` | Auth | Any Authenticated | - | `-` | 200, 401 | `users` | No |
| EP-048 | `POST` | `/api/auth/refresh-token` | Auth | Public (Guest OK) | - | `RefreshTokenRequest` | 200, 400, 401 | `refresh_tokens, users, audit_logs` | No |
| EP-049 | `POST` | `/api/auth/register` | Auth | Public (Guest OK) | - | `RegisterRequest` | 201, 400 | `users, user_settings, refresh_tokens, audit_logs` | No |
| EP-050 | `POST` | `/api/auth/reset-password` | Auth | Public (Guest OK) | - | `ResetPasswordRequest` | 200, 400 | `users, password_reset_tokens, refresh_tokens, audit_logs` | No |
| EP-051 | `GET` | `/api/auth/sessions` | Auth | Any Authenticated | - | `-` | 200, 401 | `refresh_tokens` | No |
| EP-052 | `PUT` | `/api/auth/terms` | Auth | Any Authenticated | - | `AcceptTermsRequest` | 200, 400, 401 | `users, audit_logs` | No |
| EP-053 | `GET` | `/api/authors` | Authors | Public (Guest OK) | search (query), page (query), pageSize (query) | `-` | 200 | `authors, books, assets` | No |
| EP-054 | `POST` | `/api/authors` | Authors | Coordinator, Admin | - | `UpsertAuthorRequest` | 201, 400, 401, 403 | `authors, books, assets` | No |
| EP-055 | `GET` | `/api/authors/{id}` | Authors | Public (Guest OK) | id (path*) | `-` | 200, 404 | `authors, books, assets` | No |
| EP-056 | `PUT` | `/api/authors/{id}` | Authors | Coordinator, Admin | id (path*) | `UpsertAuthorRequest` | 200, 400, 401, 403, 404 | `authors, books, assets` | No |
| EP-057 | `DELETE` | `/api/authors/{id}` | Authors | Admin | id (path*) | `-` | 200, 401, 403, 404 | `authors, books, assets` | No |
| EP-058 | `POST` | `/api/book-submissions` | Book Submissions | Any Authenticated | - | `CreateBookSubmissionRequest` | 201, 400, 401 | `book_submissions, book_submission_assets, books, authors, assets` | No |
| EP-059 | `GET` | `/api/book-submissions` | Book Submissions | Coordinator, Admin | status (query) | `-` | 200, 401, 403 | `book_submissions, book_submission_assets, books, authors, assets` | No |
| EP-060 | `GET` | `/api/book-submissions/my` | Book Submissions | Any Authenticated | - | `-` | 200, 401 | `book_submissions, book_submission_assets, books, authors, assets` | No |
| EP-061 | `PATCH` | `/api/book-submissions/{id}/review` | Book Submissions | Coordinator, Admin | id (path*) | `ReviewBookSubmissionRequest` | 200, 400, 401, 403 | `book_submissions, book_submission_assets, books, authors, assets` | No |
| EP-062 | `GET` | `/api/books` | Books | Public (Guest OK) | page (query), pageSize (query), search (query), genre (query), sortBy (query), descending (query) | `-` | 200 | `books, authors, categories, book_categories, assets` | No |
| EP-063 | `POST` | `/api/books` | Books | Any Authenticated | - | `CreateBookRequest` | 201, 400, 401 | `books, authors, categories, book_categories, assets` | No |
| EP-064 | `GET` | `/api/books/catalog` | Books | Public (Guest OK) | search (query), limit (query) | `-` | 200 | `v_books_catalog` | No |
| EP-065 | `GET` | `/api/books/genres` | Books | Public (Guest OK) | - | `-` | 200 | `categories` | No |
| EP-066 | `GET` | `/api/books/my/favorites` | Books | Any Authenticated | page (query), pageSize (query) | `-` | 200, 401 | `user_favorite_books, books` | No |
| EP-067 | `GET` | `/api/books/my/library` | Books | Any Authenticated | status (query), page (query), pageSize (query) | `-` | 200, 401 | `user_books, reading_sessions, books` | No |
| EP-068 | `GET` | `/api/books/{bookId}/comments` | Books | Public (Guest OK) | bookId (path*) | `-` | 200 | `book_comments, books` | No |
| EP-069 | `POST` | `/api/books/{bookId}/comments` | Books | Any Authenticated | bookId (path*) | `CreateBookCommentRequest` | 201, 400, 401 | `book_comments, books` | No |
| EP-070 | `GET` | `/api/books/{bookId}/external-sync` | Books | Coordinator, Admin | bookId (path*) | `-` | 200, 401, 403 | `book_external_sync` | No |
| EP-071 | `POST` | `/api/books/{bookId}/external-sync` | Books | Coordinator, Admin | bookId (path*) | `CreateBookExternalSyncRequest` | 201, 400, 401, 403 | `book_external_sync` | No |
| EP-072 | `GET` | `/api/books/{bookId}/reviews` | Reviews | Public (Guest OK) | bookId (path*) | `-` | 200, 404 | `reviews, books, users` | No |
| EP-073 | `POST` | `/api/books/{bookId}/reviews` | Reviews | Any Authenticated | bookId (path*) | `CreateReviewRequest` | 201, 400, 401 | `reviews, books, users` | No |
| EP-074 | `PUT` | `/api/books/{bookId}/shelf` | Shelves | Any Authenticated | bookId (path*) | `AssignBookShelfRequest` | 200, 400, 401, 404 | `user_books, book_shelves` | No |
| EP-075 | `GET` | `/api/books/{id}` | Books | Public (Guest OK) | id (path*) | `-` | 200, 404 | `books, authors, categories, book_categories, assets` | No |
| EP-076 | `PUT` | `/api/books/{id}` | Books | Any Authenticated | id (path*) | `UpdateBookRequest` | 200, 400, 401, 403, 404 | `books, authors, categories, book_categories, assets` | No |
| EP-077 | `DELETE` | `/api/books/{id}` | Books | Any Authenticated | id (path*) | `-` | 200, 401, 403, 404 | `books, authors, categories, book_categories, assets` | No |
| EP-078 | `POST` | `/api/books/{id}/favorite` | Books | Any Authenticated | id (path*) | `-` | 200, 400, 401, 404 | `user_favorite_books, books` | No |
| EP-079 | `PUT` | `/api/books/{id}/progress` | Books | Any Authenticated | id (path*) | `UpdateReadingProgressRequest` | 200, 400, 401, 404 | `user_books, reading_sessions, reviews, book_annotations` | No |
| EP-080 | `GET` | `/api/broadcasts` | Messaging | Any Authenticated | - | `-` | 200, 401 | `broadcast_campaigns, broadcast_recipients, broadcast_delivery_attempts, notifications` | No |
| EP-081 | `POST` | `/api/broadcasts` | Messaging | Coordinator, Admin | - | `CreateBroadcastRequest` | 201, 400, 401, 403 | `broadcast_campaigns, broadcast_recipients, broadcast_delivery_attempts, notifications` | No |
| EP-082 | `GET` | `/api/broadcasts/{id}/delivery-attempts` | Messaging | Coordinator, Admin | id (path*) | `-` | 200, 401, 403 | `broadcast_campaigns, broadcast_recipients, broadcast_delivery_attempts, notifications` | No |
| EP-083 | `GET` | `/api/categories` | Categories | Public (Guest OK) | visibleOnly (query) | `-` | 200 | `categories, book_categories, user_favorite_categories` | No |
| EP-084 | `POST` | `/api/categories` | Categories | Coordinator, Admin | - | `CreateCategoryRequest` | 201, 400, 401, 403 | `categories, book_categories, user_favorite_categories` | No |
| EP-085 | `GET` | `/api/categories/my/favorites` | Categories | Any Authenticated | - | `-` | 200, 401 | `categories, book_categories, user_favorite_categories` | No |
| EP-086 | `GET` | `/api/categories/tree` | Categories | Public (Guest OK) | visibleOnly (query) | `-` | 200 | `categories, book_categories, user_favorite_categories` | No |
| EP-087 | `PUT` | `/api/categories/{id}` | Categories | Coordinator, Admin | id (path*) | `UpdateCategoryRequest` | 200, 400, 401, 403 | `categories, book_categories, user_favorite_categories` | No |
| EP-088 | `DELETE` | `/api/categories/{id}` | Categories | Admin | id (path*) | `-` | 200, 401, 403 | `categories, book_categories, user_favorite_categories` | No |
| EP-089 | `POST` | `/api/categories/{id}/favorite` | Categories | Any Authenticated | id (path*) | `-` | 200, 400, 401 | `categories, book_categories, user_favorite_categories` | No |
| EP-090 | `GET` | `/api/categories/{id}/tree` | Categories | Public (Guest OK) | id (path*) | `-` | 200 | `categories, book_categories, user_favorite_categories` | No |
| EP-091 | `GET` | `/api/challenges` | Engagement | Any Authenticated | - | `-` | 200, 401 | `reading_challenges, user_challenges, point_transactions, users` | No |
| EP-092 | `POST` | `/api/challenges/{id}/progress` | Engagement | Any Authenticated | id (path*) | `UpdateChallengeProgressRequest` | 200, 400, 401 | `user_books, reading_sessions, reviews, book_annotations` | No |
| EP-093 | `DELETE` | `/api/comments/{id}` | Books | Any Authenticated | id (path*) | `-` | 200, 401 | `book_comments, books` | No |
| EP-094 | `GET` | `/api/communities` | Community | Public (Guest OK) | categoryId (query) | `-` | 200 | `communities, community_members, community_posts` | No |
| EP-095 | `POST` | `/api/communities` | Community | Any Authenticated | - | `CreateCommunityRequest` | 201, 400, 401 | `communities, community_members, community_posts` | No |
| EP-096 | `GET` | `/api/communities/activity` | Community | Public (Guest OK) | - | `-` | 200 | `v_community_activity` | No |
| EP-097 | `POST` | `/api/communities/{id}/join` | Community | Any Authenticated | id (path*) | `-` | 200, 400, 401 | `communities, community_members, community_posts` | No |
| EP-098 | `DELETE` | `/api/communities/{id}/leave` | Community | Any Authenticated | id (path*) | `-` | 200, 401 | `communities, community_members, community_posts` | No |
| EP-099 | `GET` | `/api/communities/{id}/posts` | Community | Public (Guest OK) | id (path*), page (query), pageSize (query) | `-` | 200 | `communities, community_members, community_posts` | No |
| EP-100 | `POST` | `/api/communities/{id}/posts` | Community | Any Authenticated | id (path*) | `CreateCommunityPostRequest` | 201, 400, 401 | `communities, community_members, community_posts` | No |
| EP-101 | `GET` | `/api/competitions/categories` | Competitions | Public (Guest OK) | - | `-` | 200 | `categories, book_categories, user_favorite_categories` | No |
| EP-102 | `GET` | `/api/competitions/history` | Competitions | Public (Guest OK) | seasonId (query), categoryId (query) | `-` | 200 | `mv_historical_season_results` | No |
| EP-103 | `GET` | `/api/competitions/my` | Competitions | Any Authenticated | - | `-` | 200, 401 | `competition_registrations` | No |
| EP-104 | `GET` | `/api/competitions/portfolio` | Competitions | Any Authenticated | seasonId (query) | `-` | 200, 401 | `competition_submissions, competition_submission_items, user_books` | No |
| EP-105 | `POST` | `/api/competitions/portfolio/items` | Competitions | Any Authenticated | - | `AddPortfolioItemRequest` | 201, 400, 401 | `competition_submissions, competition_submission_items, user_books` | No |
| EP-106 | `POST` | `/api/competitions/portfolio/submit` | Competitions | Any Authenticated | - | `-` | 200, 400, 401 | `competition_submissions, competition_submission_items, user_books` | No |
| EP-107 | `GET` | `/api/competitions/rankings` | Competitions | Public (Guest OK) | seasonId (query), categoryId (query) | `-` | 200 | `mv_season_category_rankings` | No |
| EP-108 | `POST` | `/api/competitions/register` | Competitions | Any Authenticated | - | `RegisterCompetitionRequest` | 201, 400, 401 | `competition_registrations, competition_submissions, competition_stages` | No |
| EP-109 | `GET` | `/api/competitions/registrations/{registrationId}/stage-history` | Competitions | Any Authenticated | registrationId (path*) | `-` | 200, 401 | `competition_stage_history, competition_registrations` | No |
| EP-110 | `POST` | `/api/competitions/registrations/{registrationId}/stage-history` | Competitions | Coordinator, Admin | registrationId (path*) | `RecordStageDecisionRequest` | 201, 400, 401, 403 | `competition_stage_history, competition_registrations` | No |
| EP-111 | `POST` | `/api/competitions/results` | Competitions | Admin | - | `CreateCompetitionResultRequest` | 201, 400, 401, 403 | `competition_results, competition_registrations` | No |
| EP-112 | `GET` | `/api/competitions/results/my` | Competitions | Any Authenticated | - | `-` | 200, 401 | `competition_results, competition_registrations` | No |
| EP-113 | `PATCH` | `/api/competitions/results/{id}/approve` | Competitions | Admin | id (path*) | `ApproveResultRequest` | 200, 400, 401, 403 | `competition_results, competition_registrations` | No |
| EP-114 | `GET` | `/api/competitions/seasons` | Competitions | Public (Guest OK) | - | `-` | 200 | `competition_seasons, competition_stages, competition_quotas` | No |
| EP-115 | `POST` | `/api/competitions/seasons` | Competitions | Admin | - | `CreateSeasonRequest` | 201, 400, 401, 403 | `competition_seasons, competition_stages, competition_quotas` | No |
| EP-116 | `GET` | `/api/competitions/seasons/current` | Competitions | Public (Guest OK) | - | `-` | 200 | `competition_seasons, competition_stages, competition_quotas, competition_categories` | No |
| EP-117 | `GET` | `/api/competitions/seasons/{id}` | Competitions | Public (Guest OK) | id (path*) | `-` | 200, 404 | `competition_seasons, competition_stages, competition_quotas` | No |
| EP-118 | `PUT` | `/api/competitions/seasons/{id}` | Competitions | Admin | id (path*) | `UpdateSeasonRequest` | 200, 400, 401, 403, 404 | `competition_seasons, competition_stages, competition_quotas` | No |
| EP-119 | `PUT` | `/api/competitions/seasons/{id}/quotas` | Competitions | Admin | id (path*) | `UpsertSeasonQuotaRequest` | 200, 400, 401, 403 | `competition_seasons, competition_stages, competition_quotas` | No |
| EP-120 | `POST` | `/api/competitions/seasons/{id}/stages` | Competitions | Admin | id (path*) | `CreateSeasonStageRequest` | 201, 400, 401, 403 | `competition_seasons, competition_stages, competition_quotas` | No |
| EP-121 | `GET` | `/api/competitions/winners` | Competitions | Public (Guest OK) | seasonId (query), categoryId (query) | `-` | 200 | `competition_winners, competition_winner_books` | No |
| EP-122 | `POST` | `/api/complaints` | Complaints | Any Authenticated | - | `CreateComplaintRequest` | 201, 400, 401 | `complaints, complaint_updates, assets` | No |
| EP-123 | `GET` | `/api/complaints` | Complaints | Coordinator, Admin | status (query), priority (query) | `-` | 200, 401, 403 | `complaints, complaint_updates, assets` | No |
| EP-124 | `GET` | `/api/complaints/my` | Complaints | Any Authenticated | - | `-` | 200, 401 | `complaints, complaint_updates, assets` | No |
| EP-125 | `GET` | `/api/complaints/{id}` | Complaints | Any Authenticated | id (path*) | `-` | 200, 401 | `complaints, complaint_updates, assets` | No |
| EP-126 | `PATCH` | `/api/complaints/{id}/status` | Complaints | Coordinator, Admin | id (path*) | `UpdateComplaintStatusRequest` | 200, 400, 401, 403 | `complaints, complaint_updates, assets` | No |
| EP-127 | `POST` | `/api/conversations` | Messaging | Any Authenticated | - | `CreateConversationRequest` | 201, 400, 401 | `conversations, conversation_participants, direct_messages` | No |
| EP-128 | `GET` | `/api/conversations` | Messaging | Any Authenticated | - | `-` | 200, 401 | `conversations, conversation_participants, direct_messages` | No |
| EP-129 | `GET` | `/api/conversations/{id}/messages` | Messaging | Any Authenticated | id (path*) | `-` | 200, 401 | `conversations, conversation_participants, direct_messages` | No |
| EP-130 | `POST` | `/api/conversations/{id}/messages` | Messaging | Any Authenticated | id (path*) | `SendDirectMessageRequest` | 201, 400, 401 | `conversations, conversation_participants, direct_messages` | No |
| EP-131 | `POST` | `/api/coordinator/assignments` | Coordinator | Admin | - | `CreateCoordinatorAssignmentRequest` | 201, 400, 401, 403 | `coordinator_assignments` | No |
| EP-132 | `GET` | `/api/coordinator/assignments` | Coordinator | Coordinator, Admin | - | `-` | 200, 401, 403 | `coordinator_assignments` | No |
| EP-133 | `GET` | `/api/coordinator/profile` | Coordinator | Coordinator, Admin | - | `-` | 200, 401, 403 | `coordinator_profiles` | No |
| EP-134 | `PUT` | `/api/coordinator/profile` | Coordinator | Coordinator, Admin | - | `UpsertCoordinatorProfileRequest` | 200, 400, 401, 403 | `coordinator_profiles` | No |
| EP-135 | `POST` | `/api/coordinator/reports` | Coordinator | Coordinator, Admin | - | `CreateReportExportRequest` | 201, 400, 401, 403 | `report_exports, mv_governorate_competition_performance` | No |
| EP-136 | `GET` | `/api/coordinator/reports` | Coordinator | Coordinator, Admin | - | `-` | 200, 401, 403 | `report_exports, mv_governorate_competition_performance` | No |
| EP-137 | `GET` | `/api/coordinator/reports/{id}/download` | Coordinator | Coordinator, Admin | id (path*) | `-` | 200, 401, 403 | `report_exports, mv_governorate_competition_performance` | No |
| EP-138 | `POST` | `/api/coordinator/verifications` | Coordinator | Any Authenticated | - | `CreateCoordinatorVerificationRequest` | 201, 400, 401 | `coordinator_verifications, assets` | No |
| EP-139 | `GET` | `/api/coordinator/verifications` | Coordinator | Admin | status (query) | `-` | 200, 401, 403 | `coordinator_verifications, assets` | No |
| EP-140 | `GET` | `/api/coordinator/verifications/my` | Coordinator | Any Authenticated | - | `-` | 200, 401 | `coordinator_verifications, assets` | No |
| EP-141 | `PATCH` | `/api/coordinator/verifications/{id}/review` | Coordinator | Admin | id (path*) | `ReviewCoordinatorVerificationRequest` | 200, 400, 401, 403 | `coordinator_verifications, assets` | No |
| EP-142 | `POST` | `/api/evaluations` | Evaluations | Evaluator, Admin | - | `CreateEvaluationRequest` | 201, 400, 401, 403 | `evaluations, evaluation_scores, evaluation_assignments` | No |
| EP-143 | `POST` | `/api/evaluations/assignments` | Evaluations | Coordinator, Admin | - | `CreateEvaluationAssignmentRequest` | 201, 400, 401, 403 | `evaluation_assignments, competition_submissions` | No |
| EP-144 | `GET` | `/api/evaluations/assignments` | Evaluations | Coordinator, Admin | status (query) | `-` | 200, 401, 403 | `evaluation_assignments, competition_submissions` | No |
| EP-145 | `GET` | `/api/evaluations/assignments/my` | Evaluations | Any Authenticated | - | `-` | 200, 401 | `evaluation_assignments, competition_submissions` | No |
| EP-146 | `GET` | `/api/evaluations/committees` | Evaluations | Coordinator, Admin | seasonId (query) | `-` | 200, 401, 403 | `evaluation_committees, committee_members` | No |
| EP-147 | `POST` | `/api/evaluations/committees` | Evaluations | Admin | - | `CreateCommitteeRequest` | 201, 400, 401, 403 | `evaluation_committees, committee_members` | No |
| EP-148 | `POST` | `/api/evaluations/committees/{id}/members` | Evaluations | Admin | id (path*) | `AddCommitteeMemberRequest` | 201, 400, 401, 403 | `evaluation_committees, committee_members` | No |
| EP-149 | `GET` | `/api/evaluations/rubrics` | Evaluations | Any Authenticated | seasonId (query), categoryId (query) | `-` | 200, 401 | `evaluation_rubrics, evaluation_criteria` | No |
| EP-150 | `POST` | `/api/evaluations/rubrics` | Evaluations | Admin | - | `CreateRubricRequest` | 201, 400, 401, 403 | `evaluation_rubrics, evaluation_criteria` | No |
| EP-151 | `GET` | `/api/evaluations/rubrics/{id}/criteria` | Evaluations | Any Authenticated | id (path*) | `-` | 200, 401 | `evaluation_rubrics, evaluation_criteria` | No |
| EP-152 | `POST` | `/api/evaluations/rubrics/{id}/criteria` | Evaluations | Admin | id (path*) | `CreateCriterionRequest` | 201, 400, 401, 403 | `evaluation_rubrics, evaluation_criteria` | No |
| EP-153 | `GET` | `/api/evaluations/statistics` | Evaluations | Coordinator, Admin | seasonId (query) | `-` | 200, 401, 403 | `mv_evaluation_statistics` | No |
| EP-154 | `GET` | `/api/evaluations/{id}` | Evaluations | Any Authenticated | id (path*) | `-` | 200, 401, 404 | `evaluations, evaluation_scores, evaluation_assignments` | No |
| EP-155 | `PUT` | `/api/evaluations/{id}/scores` | Evaluations | Evaluator, Admin | id (path*) | `SubmitEvaluationScoresRequest` | 200, 400, 401, 403 | `evaluations, evaluation_scores, evaluation_assignments` | No |
| EP-156 | `POST` | `/api/evaluations/{id}/submit` | Evaluations | Evaluator, Admin | id (path*) | `-` | 200, 400, 401, 403 | `evaluations, evaluation_scores, evaluation_assignments` | No |
| EP-157 | `GET` | `/api/faqs` | Reference | Public (Guest OK) | category (query) | `-` | 200 | `faqs` | No |
| EP-158 | `GET` | `/api/files/large` | Files | Any Authenticated | - | `-` | 200, 401 | `large_assets` | No |
| EP-159 | `POST` | `/api/files/large` | Files | Any Authenticated | - | `RegisterLargeAssetRequest` | 201, 400, 401 | `large_assets` | No |
| EP-160 | `PATCH` | `/api/files/large/{id}/status` | Files | Coordinator, Admin | id (path*) | `UpdateLargeAssetStatusRequest` | 200, 400, 401, 403 | `large_assets` | No |
| EP-161 | `POST` | `/api/files/upload` | Files | Any Authenticated | - | `object` | 201, 400, 401 | `assets (+ local disk App_Data/uploads)` | No |
| EP-162 | `GET` | `/api/files/{id}/content` | Files | Public (Guest OK) | id (path*) | `-` | 200 | `assets (+ local disk App_Data/uploads)` | No |
| EP-163 | `GET` | `/api/governorates` | Reference | Public (Guest OK) | - | `-` | 200 | `governorates_regions` | No |
| EP-164 | `GET` | `/api/governorates/{id}/legacy-stats` | Reference | Public (Guest OK) | id (path*) | `-` | 200, 404 | `governorates_stats` | Yes |
| EP-165 | `PUT` | `/api/governorates/{id}/legacy-stats` | Reference | Coordinator, Admin | id (path*) | `UpdateGovernorateLegacyStatsRequest` | 200, 400, 401, 403 | `governorates_stats` | Yes |
| EP-166 | `GET` | `/api/governorates/{id}/stats` | Reference | Public (Guest OK) | id (path*) | `-` | 200 | `mv_governorate_competition_performance` | No |
| EP-167 | `GET` | `/api/institutions` | Institutions | Public (Guest OK) | governorateId (query), administrationId (query), typeId (query), search (query), page (query), pageSize (query) | `-` | 200 | `educational_institutions, institution_types` | No |
| EP-168 | `GET` | `/api/institutions/types` | Institutions | Public (Guest OK) | - | `-` | 200 | `institution_types` | No |
| EP-169 | `GET` | `/api/institutions/{id}` | Institutions | Public (Guest OK) | id (path*) | `-` | 200 | `educational_institutions, institution_types` | No |
| EP-170 | `GET` | `/api/notifications` | Messaging | Any Authenticated | unreadOnly (query) | `-` | 200, 401 | `notifications` | No |
| EP-171 | `POST` | `/api/notifications/read-all` | Messaging | Any Authenticated | - | `-` | 200, 400, 401 | `notifications` | No |
| EP-172 | `PATCH` | `/api/notifications/{id}/read` | Messaging | Any Authenticated | id (path*) | `-` | 200, 400, 401 | `notifications` | No |
| EP-173 | `POST` | `/api/posts/{id}/reactions` | Community | Any Authenticated | id (path*) | `ReactPostRequest` | 200, 400, 401 | `post_reactions, community_posts` | No |
| EP-174 | `GET` | `/api/posts/{id}/threads` | Community | Public (Guest OK) | id (path*) | `-` | 200 | `discussion_threads, community_posts` | No |
| EP-175 | `POST` | `/api/posts/{id}/threads` | Community | Any Authenticated | id (path*) | `CreateThreadRequest` | 201, 400, 401 | `discussion_threads, community_posts` | No |
| EP-176 | `PUT` | `/api/profile/institutional` | Institutions | Any Authenticated | - | `UpdateInstitutionalProfileRequest` | 200, 400, 401 | `users, governorates_regions, educational_institutions` | No |
| EP-177 | `GET` | `/api/quotes` | Community | Public (Guest OK) | bookId (query) | `-` | 200 | `quotes` | No |
| EP-178 | `POST` | `/api/quotes` | Community | Any Authenticated | - | `CreateQuoteRequest` | 201, 400, 401 | `quotes` | No |
| EP-179 | `DELETE` | `/api/quotes/{id}` | Community | Any Authenticated | id (path*) | `-` | 200, 401 | `quotes` | No |
| EP-180 | `POST` | `/api/reports` | Moderation | Any Authenticated | - | `CreateContentReportRequest` | 201, 400, 401 | `content_reports` | No |
| EP-181 | `GET` | `/api/reports` | Moderation | Coordinator, Admin | status (query) | `-` | 200, 401, 403 | `content_reports` | No |
| EP-182 | `GET` | `/api/reports/my` | Moderation | Any Authenticated | - | `-` | 200, 401 | `content_reports` | No |
| EP-183 | `PATCH` | `/api/reports/{id}` | Moderation | Coordinator, Admin | id (path*) | `UpdateContentReportRequest` | 200, 400, 401, 403 | `content_reports` | No |
| EP-184 | `PUT` | `/api/reviews/{id}` | Reviews | Any Authenticated | id (path*) | `UpdateReviewRequest` | 200, 400, 401, 403, 404 | `reviews, books, users` | No |
| EP-185 | `DELETE` | `/api/reviews/{id}` | Reviews | Any Authenticated | id (path*) | `-` | 200, 401, 403, 404 | `reviews, books, users` | No |
| EP-186 | `GET` | `/api/settings` | Settings | Any Authenticated | - | `-` | 200, 401 | `user_settings` | No |
| EP-187 | `PUT` | `/api/settings` | Settings | Any Authenticated | - | `UpdateUserSettingsRequest` | 200, 400, 401 | `user_settings` | No |
| EP-188 | `GET` | `/api/shelves` | Shelves | Any Authenticated | - | `-` | 200, 401 | `book_shelves` | No |
| EP-189 | `POST` | `/api/shelves` | Shelves | Any Authenticated | - | `CreateShelfRequest` | 201, 400, 401 | `book_shelves` | No |
| EP-190 | `PUT` | `/api/shelves/{id}` | Shelves | Any Authenticated | id (path*) | `UpdateShelfRequest` | 200, 400, 401, 404 | `book_shelves` | No |
| EP-191 | `DELETE` | `/api/shelves/{id}` | Shelves | Any Authenticated | id (path*) | `-` | 200, 401, 404 | `book_shelves` | No |
| EP-192 | `GET` | `/api/social/clubs` | Book Clubs | Public (Guest OK) | communityId (query) | `-` | 200 | `book_clubs, user_club_memberships, club_sessions` | No |
| EP-193 | `POST` | `/api/social/clubs` | Book Clubs | Coordinator, Admin | - | `CreateBookClubRequest` | 201, 400, 401, 403 | `book_clubs, user_club_memberships, club_sessions` | No |
| EP-194 | `POST` | `/api/social/clubs/{id}/join` | Book Clubs | Any Authenticated | id (path*) | `-` | 200, 400, 401 | `book_clubs, user_club_memberships, club_sessions` | No |
| EP-195 | `DELETE` | `/api/social/clubs/{id}/leave` | Book Clubs | Any Authenticated | id (path*) | `-` | 200, 401 | `book_clubs, user_club_memberships, club_sessions` | No |
| EP-196 | `GET` | `/api/social/clubs/{id}/sessions` | Book Clubs | Public (Guest OK) | id (path*) | `-` | 200 | `book_clubs, user_club_memberships, club_sessions` | No |
| EP-197 | `POST` | `/api/social/clubs/{id}/sessions` | Book Clubs | Coordinator, Admin | id (path*) | `CreateClubSessionRequest` | 201, 400, 401, 403 | `book_clubs, user_club_memberships, club_sessions` | No |
| EP-198 | `GET` | `/api/social/communities/{communityId}/polls` | Polls | Public (Guest OK) | communityId (path*) | `-` | 200 | `communities, community_members, community_posts` | No |
| EP-199 | `POST` | `/api/social/communities/{communityId}/polls` | Polls | Any Authenticated | communityId (path*) | `CreatePollRequest` | 201, 400, 401 | `communities, community_members, community_posts` | No |
| EP-200 | `GET` | `/api/social/follows/my` | Follows & Shares | Any Authenticated | - | `-` | 200, 401 | `user_follows` | No |
| EP-201 | `POST` | `/api/social/polls/{pollId}/vote` | Polls | Any Authenticated | pollId (path*) | `VotePollRequest` | 200, 400, 401 | `polls, poll_options, poll_votes` | No |
| EP-202 | `POST` | `/api/social/posts/{postId}/tags` | Tags | Any Authenticated | postId (path*) | `AttachPostTagRequest` | 200, 400, 401 | `post_tags, tags, community_posts` | No |
| EP-203 | `POST` | `/api/social/shares` | Follows & Shares | Any Authenticated | - | `CreateSocialShareRequest` | 201, 400, 401 | `social_shares` | No |
| EP-204 | `GET` | `/api/social/shares/my` | Follows & Shares | Any Authenticated | - | `-` | 200, 401 | `social_shares` | No |
| EP-205 | `GET` | `/api/social/tags` | Tags | Public (Guest OK) | - | `-` | 200 | `tags` | No |
| EP-206 | `POST` | `/api/social/tags` | Tags | Any Authenticated | - | `CreateTagRequest` | 201, 400, 401 | `tags` | No |
| EP-207 | `POST` | `/api/social/users/{targetUserId}/follow` | Follows & Shares | Any Authenticated | targetUserId (path*) | `-` | 200, 400, 401 | `user_follows` | No |
| EP-208 | `DELETE` | `/api/social/users/{targetUserId}/follow` | Follows & Shares | Any Authenticated | targetUserId (path*) | `-` | 200, 401 | `user_follows` | No |
| EP-209 | `GET` | `/api/sync/changes` | Sync | Any Authenticated | status (query) | `-` | 200, 401 | `changes` | No |
| EP-210 | `POST` | `/api/sync/changes` | Sync | Any Authenticated | - | `RecordOfflineChangeRequest` | 201, 400, 401 | `changes` | No |
| EP-211 | `GET` | `/api/sync/conflicts` | Sync | Any Authenticated | - | `-` | 200, 401 | `sync_conflicts` | No |
| EP-212 | `POST` | `/api/sync/conflicts/{id}/resolve` | Sync | Any Authenticated | id (path*) | `ResolveSyncConflictRequest` | 200, 400, 401 | `sync_conflicts` | No |
| EP-213 | `POST` | `/api/threads/{id}/vote` | Community | Any Authenticated | id (path*) | `VoteThreadRequest` | 200, 400, 401 | `thread_votes, discussion_threads` | No |
