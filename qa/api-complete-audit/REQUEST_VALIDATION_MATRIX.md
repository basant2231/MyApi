# Request Validation Matrix — Field-by-Field Coverage

Generated from all live OpenAPI request DTO schemas (`POST` / `PUT` / `PATCH`) plus manual audit of `Validators/*.cs` and `Middleware/ValidationActionFilter.cs`.

> **Important systemic finding (`BUG-008`):** `Program.cs` sets `SuppressModelStateInvalidFilter = true`, so DataAnnotations (`[MaxLength]`, `[Url]`, `[Range]`, `[Required]`) are **only** reflected in Swagger metadata and are **NOT** enforced at runtime unless mirrored in FluentValidation. Examples confirmed: `CreateBookRequest.Isbn` (`[MaxLength(13)]` vs validator `10-17` chars) and `CreateBookRequest.CoverImageUrl` (`[Url]` not checked by validator).

| Schema | Field | Type | Required in OpenAPI | Constraints / Validation Notes |
| :--- | :--- | :--- | :---: | :--- |
| `AcceptTermsRequest` | `termsVersion` | `string` | No | nullable |
| `AddCommitteeMemberRequest` | `memberRole` | `string` | No | nullable |
| `AddCommitteeMemberRequest` | `userId` | `integer (int64)` | No | FluentValidation / runtime |
| `AddPortfolioItemRequest` | `bookId` | `integer (int64)` | No | FluentValidation / runtime |
| `AddPortfolioItemRequest` | `bookSubmissionId` | `integer (int64)` | No | nullable |
| `AddPortfolioItemRequest` | `summaryText` | `string` | No | nullable |
| `ApproveResultRequest` | `publish` | `boolean` | No | FluentValidation / runtime |
| `AssignBookShelfRequest` | `shelfId` | `integer (int64)` | No | nullable |
| `AttachPostTagRequest` | `tagId` | `integer (int64)` | No | FluentValidation / runtime |
| `ChangePasswordRequest` | `currentPassword` | `string` | No | nullable |
| `ChangePasswordRequest` | `newPassword` | `string` | No | nullable |
| `CreateAnnotationRequest` | `annotationType` | `string` | No | nullable |
| `CreateAnnotationRequest` | `bookId` | `integer (int64)` | No | FluentValidation / runtime |
| `CreateAnnotationRequest` | `color` | `string` | No | nullable |
| `CreateAnnotationRequest` | `pageNumber` | `integer (int32)` | No | FluentValidation / runtime |
| `CreateAnnotationRequest` | `text` | `string` | No | nullable |
| `CreateApiKeyRequest` | `service` | `string` | No | nullable |
| `CreateBookClubRequest` | `communityId` | `integer (int64)` | No | FluentValidation / runtime |
| `CreateBookClubRequest` | `currentBookId` | `integer (int64)` | No | nullable |
| `CreateBookClubRequest` | `description` | `string` | No | nullable |
| `CreateBookClubRequest` | `endDate` | `string (date)` | No | nullable |
| `CreateBookClubRequest` | `meetingFrequency` | `string` | No | nullable |
| `CreateBookClubRequest` | `name` | `string` | No | nullable |
| `CreateBookClubRequest` | `startDate` | `string (date)` | No | nullable |
| `CreateBookCommentRequest` | `content` | `string` | No | nullable |
| `CreateBookCommentRequest` | `parentCommentId` | `integer (int64)` | No | nullable |
| `CreateBookExternalSyncRequest` | `externalId` | `string` | No | nullable |
| `CreateBookExternalSyncRequest` | `provider` | `string` | No | nullable |
| `CreateBookExternalSyncRequest` | `syncStatus` | `string` | No | nullable |
| `CreateBookRequest` | `author` | `string` | Yes | minLength=1, maxLength=100 |
| `CreateBookRequest` | `coverImageUrl` | `string (uri)` | No | nullable |
| `CreateBookRequest` | `description` | `string` | No | maxLength=2000, nullable |
| `CreateBookRequest` | `difficultyLevel` | `string` | No | nullable |
| `CreateBookRequest` | `estimatedHours` | `number (double)` | No | nullable |
| `CreateBookRequest` | `fullPdfAssetId` | `integer (int64)` | No | nullable |
| `CreateBookRequest` | `genre` | `string` | No | maxLength=50, nullable |
| `CreateBookRequest` | `isbn` | `string` | No | maxLength=17, nullable |
| `CreateBookRequest` | `language` | `string` | No | maxLength=30, nullable |
| `CreateBookRequest` | `pageCount` | `integer (int32)` | No | minimum=1, maximum=50000, nullable |
| `CreateBookRequest` | `publishedDate` | `string (date-time)` | No | nullable |
| `CreateBookRequest` | `title` | `string` | Yes | minLength=1, maxLength=200 |
| `CreateBookSubmissionRequest` | `authorName` | `string` | No | nullable |
| `CreateBookSubmissionRequest` | `copyrightPageUrl` | `string` | No | nullable |
| `CreateBookSubmissionRequest` | `frontCoverUrl` | `string` | No | nullable |
| `CreateBookSubmissionRequest` | `keyInsights` | `string` | No | nullable |
| `CreateBookSubmissionRequest` | `pageCount` | `integer (int32)` | No | FluentValidation / runtime |
| `CreateBookSubmissionRequest` | `publishedYear` | `integer (int32)` | No | nullable |
| `CreateBookSubmissionRequest` | `publisher` | `string` | No | nullable |
| `CreateBookSubmissionRequest` | `summary` | `string` | No | nullable |
| `CreateBookSubmissionRequest` | `title` | `string` | No | nullable |
| `CreateBroadcastRequest` | `message` | `string` | No | nullable |
| `CreateBroadcastRequest` | `priority` | `string` | No | nullable |
| `CreateBroadcastRequest` | `seasonId` | `integer (int64)` | No | nullable |
| `CreateBroadcastRequest` | `targetAdministrationId` | `integer (int64)` | No | nullable |
| `CreateBroadcastRequest` | `targetCategoryId` | `integer (int64)` | No | nullable |
| `CreateBroadcastRequest` | `targetGovernorateId` | `integer (int64)` | No | nullable |
| `CreateBroadcastRequest` | `targetUserType` | `string` | No | nullable |
| `CreateBroadcastRequest` | `title` | `string` | No | nullable |
| `CreateCategoryRequest` | `description` | `string` | No | nullable |
| `CreateCategoryRequest` | `isVisible` | `boolean` | No | FluentValidation / runtime |
| `CreateCategoryRequest` | `name` | `string` | No | nullable |
| `CreateCategoryRequest` | `parentCategoryId` | `integer (int64)` | No | nullable |
| `CreateCategoryRequest` | `priority` | `integer (int32)` | No | FluentValidation / runtime |
| `CreateCategoryRequest` | `sortOrder` | `integer (int32)` | No | FluentValidation / runtime |
| `CreateClubSessionRequest` | `bookId` | `integer (int64)` | No | nullable |
| `CreateClubSessionRequest` | `discussionTopic` | `string` | No | nullable |
| `CreateClubSessionRequest` | `scheduledDate` | `string (date-time)` | No | FluentValidation / runtime |
| `CreateCommitteeRequest` | `committeeLevel` | `string` | No | nullable |
| `CreateCommitteeRequest` | `governorateId` | `integer (int64)` | No | nullable |
| `CreateCommitteeRequest` | `name` | `string` | No | nullable |
| `CreateCommitteeRequest` | `seasonId` | `integer (int64)` | No | FluentValidation / runtime |
| `CreateCommitteeRequest` | `stageId` | `integer (int64)` | No | FluentValidation / runtime |
| `CreateCommunityPostRequest` | `bookId` | `integer (int64)` | No | nullable |
| `CreateCommunityPostRequest` | `content` | `string` | No | nullable |
| `CreateCommunityPostRequest` | `parentPostId` | `integer (int64)` | No | nullable |
| `CreateCommunityPostRequest` | `title` | `string` | No | nullable |
| `CreateCommunityRequest` | `description` | `string` | No | nullable |
| `CreateCommunityRequest` | `joinRequirement` | `string` | No | nullable |
| `CreateCommunityRequest` | `linkedCategoryId` | `integer (int64)` | No | nullable |
| `CreateCommunityRequest` | `name` | `string` | No | nullable |
| `CreateCompetitionResultRequest` | `finalScore` | `number (double)` | No | FluentValidation / runtime |
| `CreateCompetitionResultRequest` | `governorateRank` | `integer (int32)` | No | nullable |
| `CreateCompetitionResultRequest` | `nationalRank` | `integer (int32)` | No | nullable |
| `CreateCompetitionResultRequest` | `registrationId` | `integer (int64)` | No | FluentValidation / runtime |
| `CreateCompetitionResultRequest` | `tierAwarded` | `string` | No | nullable |
| `CreateComplaintRequest` | `attachmentUrl` | `string` | No | nullable |
| `CreateComplaintRequest` | `complaintType` | `string` | No | nullable |
| `CreateComplaintRequest` | `description` | `string` | No | nullable |
| `CreateComplaintRequest` | `parentAppealComplaintId` | `integer (int64)` | No | nullable |
| `CreateComplaintRequest` | `priority` | `string` | No | nullable |
| `CreateComplaintRequest` | `seasonId` | `integer (int64)` | No | nullable |
| `CreateComplaintRequest` | `subject` | `string` | No | nullable |
| `CreateContentReportRequest` | `details` | `string` | No | nullable |
| `CreateContentReportRequest` | `reason` | `string` | No | nullable |
| `CreateContentReportRequest` | `targetId` | `integer (int64)` | No | FluentValidation / runtime |
| `CreateContentReportRequest` | `targetType` | `string` | No | nullable |
| `CreateConversationRequest` | `conversationType` | `string` | No | nullable |
| `CreateConversationRequest` | `participantUserIds` | `array` | No | nullable |
| `CreateConversationRequest` | `subject` | `string` | No | nullable |
| `CreateCoordinatorAssignmentRequest` | `administrationId` | `integer (int64)` | No | nullable |
| `CreateCoordinatorAssignmentRequest` | `canApproveSubmissions` | `boolean` | No | FluentValidation / runtime |
| `CreateCoordinatorAssignmentRequest` | `canEvaluate` | `boolean` | No | FluentValidation / runtime |
| `CreateCoordinatorAssignmentRequest` | `canManageParticipants` | `boolean` | No | FluentValidation / runtime |
| `CreateCoordinatorAssignmentRequest` | `governorateId` | `integer (int64)` | No | nullable |
| `CreateCoordinatorAssignmentRequest` | `institutionId` | `integer (int64)` | No | nullable |
| `CreateCoordinatorAssignmentRequest` | `scopeType` | `string` | No | nullable |
| `CreateCoordinatorAssignmentRequest` | `userId` | `integer (int64)` | No | FluentValidation / runtime |
| `CreateCoordinatorAssignmentRequest` | `validTo` | `string (date-time)` | No | nullable |
| `CreateCoordinatorVerificationRequest` | `documentUrl` | `string` | No | nullable |
| `CreateCoordinatorVerificationRequest` | `requestedGovernorateId` | `integer (int64)` | No | nullable |
| `CreateCoordinatorVerificationRequest` | `requestedInstitutionId` | `integer (int64)` | No | nullable |
| `CreateCoordinatorVerificationRequest` | `requestedScopeType` | `string` | No | nullable |
| `CreateCriterionRequest` | `code` | `string` | No | nullable |
| `CreateCriterionRequest` | `description` | `string` | No | nullable |
| `CreateCriterionRequest` | `maxScore` | `number (double)` | No | FluentValidation / runtime |
| `CreateCriterionRequest` | `name` | `string` | No | nullable |
| `CreateCriterionRequest` | `sortOrder` | `integer (int32)` | No | FluentValidation / runtime |
| `CreateCriterionRequest` | `weightPercent` | `number (double)` | No | FluentValidation / runtime |
| `CreateEvaluationAssignmentRequest` | `committeeId` | `integer (int64)` | No | nullable |
| `CreateEvaluationAssignmentRequest` | `dueAt` | `string (date-time)` | No | nullable |
| `CreateEvaluationAssignmentRequest` | `evaluatorUserId` | `integer (int64)` | No | FluentValidation / runtime |
| `CreateEvaluationAssignmentRequest` | `portfolioId` | `integer (int64)` | No | FluentValidation / runtime |
| `CreateEvaluationAssignmentRequest` | `stageId` | `integer (int64)` | No | FluentValidation / runtime |
| `CreateEvaluationRequest` | `assignmentId` | `integer (int64)` | No | FluentValidation / runtime |
| `CreateEvaluationRequest` | `isAppealReevaluation` | `boolean` | No | FluentValidation / runtime |
| `CreateEvaluationRequest` | `overallComments` | `string` | No | nullable |
| `CreateEvaluationRequest` | `parentEvaluationId` | `integer (int64)` | No | nullable |
| `CreateEvaluationRequest` | `recommendation` | `string` | No | nullable |
| `CreateEvaluationRequest` | `rubricId` | `integer (int64)` | No | FluentValidation / runtime |
| `CreatePollRequest` | `allowMultipleChoices` | `boolean` | No | FluentValidation / runtime |
| `CreatePollRequest` | `closesAt` | `string (date-time)` | No | nullable |
| `CreatePollRequest` | `options` | `array` | No | nullable |
| `CreatePollRequest` | `question` | `string` | No | nullable |
| `CreateQuoteRequest` | `authorId` | `integer (int64)` | No | nullable |
| `CreateQuoteRequest` | `bookId` | `integer (int64)` | No | nullable |
| `CreateQuoteRequest` | `pageNumber` | `integer (int32)` | No | nullable |
| `CreateQuoteRequest` | `text` | `string` | No | nullable |
| `CreateRecommendationLogRequest` | `bookId` | `integer (int64)` | No | FluentValidation / runtime |
| `CreateRecommendationLogRequest` | `reasonSummary` | `string` | No | nullable |
| `CreateRecommendationLogRequest` | `recommendationType` | `string` | No | nullable |
| `CreateRecommendationLogRequest` | `score` | `number (double)` | No | FluentValidation / runtime |
| `CreateRecommendationLogRequest` | `userId` | `integer (int64)` | No | FluentValidation / runtime |
| `CreateReportExportRequest` | `exportFormat` | `string` | No | nullable |
| `CreateReportExportRequest` | `governorateId` | `integer (int64)` | No | nullable |
| `CreateReportExportRequest` | `reportType` | `string` | No | nullable |
| `CreateReportExportRequest` | `seasonId` | `integer (int64)` | No | nullable |
| `CreateReviewRequest` | `content` | `string` | No | nullable |
| `CreateReviewRequest` | `difficultyLevel` | `string` | No | nullable |
| `CreateReviewRequest` | `isSpoiler` | `boolean` | No | FluentValidation / runtime |
| `CreateReviewRequest` | `moodTag` | `string` | No | nullable |
| `CreateReviewRequest` | `rating` | `integer (int32)` | No | FluentValidation / runtime |
| `CreateReviewRequest` | `wouldRecommend` | `boolean` | No | FluentValidation / runtime |
| `CreateRubricRequest` | `categoryId` | `integer (int64)` | No | FluentValidation / runtime |
| `CreateRubricRequest` | `maxTotalScore` | `number (double)` | No | FluentValidation / runtime |
| `CreateRubricRequest` | `name` | `string` | No | nullable |
| `CreateRubricRequest` | `passingScore` | `number (double)` | No | FluentValidation / runtime |
| `CreateRubricRequest` | `seasonId` | `integer (int64)` | No | FluentValidation / runtime |
| `CreateRubricRequest` | `stageId` | `integer (int64)` | No | FluentValidation / runtime |
| `CreateSeasonRequest` | `code` | `string` | No | nullable |
| `CreateSeasonRequest` | `description` | `string` | No | nullable |
| `CreateSeasonRequest` | `endDate` | `string (date)` | No | FluentValidation / runtime |
| `CreateSeasonRequest` | `finalsDeadlineAt` | `string (date-time)` | No | FluentValidation / runtime |
| `CreateSeasonRequest` | `loggingDeadlineAt` | `string (date-time)` | No | FluentValidation / runtime |
| `CreateSeasonRequest` | `name` | `string` | No | nullable |
| `CreateSeasonRequest` | `registrationClosesAt` | `string (date-time)` | No | FluentValidation / runtime |
| `CreateSeasonRequest` | `registrationOpensAt` | `string (date-time)` | No | FluentValidation / runtime |
| `CreateSeasonRequest` | `semiFinalsDeadlineAt` | `string (date-time)` | No | FluentValidation / runtime |
| `CreateSeasonRequest` | `startDate` | `string (date)` | No | FluentValidation / runtime |
| `CreateSeasonRequest` | `status` | `string` | No | nullable |
| `CreateSeasonRequest` | `targetTotalBooks` | `integer (int64)` | No | nullable |
| `CreateSeasonRequest` | `targetTotalParticipants` | `integer (int32)` | No | nullable |
| `CreateSeasonStageRequest` | `endsAt` | `string (date-time)` | No | FluentValidation / runtime |
| `CreateSeasonStageRequest` | `isLocked` | `boolean` | No | FluentValidation / runtime |
| `CreateSeasonStageRequest` | `name` | `string` | No | nullable |
| `CreateSeasonStageRequest` | `stageCode` | `string` | No | nullable |
| `CreateSeasonStageRequest` | `stageOrder` | `integer (int32)` | No | FluentValidation / runtime |
| `CreateSeasonStageRequest` | `startsAt` | `string (date-time)` | No | FluentValidation / runtime |
| `CreateShelfRequest` | `name` | `string` | No | nullable |
| `CreateShelfRequest` | `sortOrder` | `integer (int32)` | No | FluentValidation / runtime |
| `CreateSocialShareRequest` | `bookId` | `integer (int64)` | No | nullable |
| `CreateSocialShareRequest` | `caption` | `string` | No | nullable |
| `CreateSocialShareRequest` | `postId` | `integer (int64)` | No | nullable |
| `CreateSocialShareRequest` | `progressPercent` | `number (double)` | No | nullable |
| `CreateSocialShareRequest` | `quoteId` | `integer (int64)` | No | nullable |
| `CreateSocialShareRequest` | `shareType` | `string` | No | nullable |
| `CreateTagRequest` | `name` | `string` | No | nullable |
| `CreateThreadRequest` | `content` | `string` | No | nullable |
| `CreateThreadRequest` | `parentThreadId` | `integer (int64)` | No | nullable |
| `ForgotPasswordRequest` | `email` | `string` | No | nullable |
| `LogReadingActivityRequest` | `activityDate` | `string (date)` | No | nullable |
| `LogReadingActivityRequest` | `minutesRead` | `integer (int32)` | No | FluentValidation / runtime |
| `LogReadingActivityRequest` | `pagesRead` | `integer (int32)` | No | FluentValidation / runtime |
| `LogReadingActivityRequest` | `sessionsCount` | `integer (int32)` | No | FluentValidation / runtime |
| `LoginRequest` | `email` | `string (email)` | Yes | minLength=1 |
| `LoginRequest` | `mfaCode` | `string` | No | maxLength=6, nullable |
| `LoginRequest` | `password` | `string` | Yes | minLength=1, maxLength=128 |
| `MfaLoginVerifyRequest` | `challengeId` | `integer (int64)` | No | FluentValidation / runtime |
| `MfaLoginVerifyRequest` | `challengeToken` | `string` | No | nullable |
| `MfaLoginVerifyRequest` | `code` | `string` | No | nullable |
| `ReactPostRequest` | `type` | `string` | No | nullable |
| `RecordAnalyticsEventRequest` | `bookId` | `integer (int64)` | No | nullable |
| `RecordAnalyticsEventRequest` | `communityId` | `integer (int64)` | No | nullable |
| `RecordAnalyticsEventRequest` | `eventPropertiesJson` | `string` | No | nullable |
| `RecordAnalyticsEventRequest` | `eventType` | `string` | No | nullable |
| `RecordOfflineChangeRequest` | `changeType` | `string` | No | nullable |
| `RecordOfflineChangeRequest` | `newData` | `string` | No | nullable |
| `RecordOfflineChangeRequest` | `oldData` | `string` | No | nullable |
| `RecordOfflineChangeRequest` | `recordId` | `string` | No | nullable |
| `RecordOfflineChangeRequest` | `tableName` | `string` | No | nullable |
| `RecordStageDecisionRequest` | `decision` | `string` | No | nullable |
| `RecordStageDecisionRequest` | `notes` | `string` | No | nullable |
| `RecordStageDecisionRequest` | `toStageId` | `integer (int64)` | No | FluentValidation / runtime |
| `RecoverStreakRequest` | `missedDate` | `string (date)` | No | FluentValidation / runtime |
| `RecoverStreakRequest` | `recoveryReason` | `string` | No | nullable |
| `RefreshTokenRequest` | `refreshToken` | `string` | Yes | minLength=1 |
| `RegisterCompetitionRequest` | `categoryId` | `integer (int64)` | No | FluentValidation / runtime |
| `RegisterCompetitionRequest` | `governorateId` | `integer (int64)` | No | FluentValidation / runtime |
| `RegisterCompetitionRequest` | `institutionId` | `integer (int64)` | No | nullable |
| `RegisterCompetitionRequest` | `seasonId` | `integer (int64)` | No | FluentValidation / runtime |
| `RegisterLargeAssetRequest` | `contentType` | `string` | No | nullable |
| `RegisterLargeAssetRequest` | `originalName` | `string` | No | nullable |
| `RegisterLargeAssetRequest` | `sizeBytes` | `integer (int64)` | No | FluentValidation / runtime |
| `RegisterLargeAssetRequest` | `storagePath` | `string` | No | nullable |
| `RegisterRequest` | `email` | `string (email)` | Yes | minLength=1, maxLength=254 |
| `RegisterRequest` | `password` | `string` | Yes | minLength=12, maxLength=128 |
| `RegisterRequest` | `username` | `string` | Yes | minLength=3, maxLength=60, pattern=^[a-zA-Z0-9_]+$ |
| `ResetPasswordRequest` | `email` | `string` | No | nullable |
| `ResetPasswordRequest` | `newPassword` | `string` | No | nullable |
| `ResetPasswordRequest` | `otp` | `string` | No | nullable |
| `ResolveSyncConflictRequest` | `resolutionStatus` | `string` | No | nullable |
| `ReviewBookSubmissionRequest` | `decision` | `string` | No | nullable |
| `ReviewBookSubmissionRequest` | `rejectionReason` | `string` | No | nullable |
| `ReviewCoordinatorVerificationRequest` | `decision` | `string` | No | nullable |
| `ReviewCoordinatorVerificationRequest` | `rejectionReason` | `string` | No | nullable |
| `SendAiMessageRequest` | `content` | `string` | No | nullable |
| `SendAiMessageRequest` | `promptAction` | `string` | No | nullable |
| `SendDirectMessageRequest` | `content` | `string` | No | nullable |
| `SetNrpCodeRequest` | `nationalNrpCode` | `string` | No | nullable |
| `StartAiSessionRequest` | `bookId` | `integer (int64)` | No | nullable |
| `StartAiSessionRequest` | `inputMode` | `string` | No | nullable |
| `StartAiSessionRequest` | `mode` | `string` | No | nullable |
| `SubmitAiAnswerRequest` | `answerText` | `string` | No | nullable |
| `SubmitAiAnswerRequest` | `questionId` | `integer (int64)` | No | FluentValidation / runtime |
| `SubmitAiAnswerRequest` | `responseTimeSeconds` | `integer (int32)` | No | nullable |
| `SubmitAiAnswerRequest` | `transcriptConfidence` | `number (double)` | No | nullable |
| `SubmitEvaluationScoresRequest` | `overallComments` | `string` | No | nullable |
| `SubmitEvaluationScoresRequest` | `recommendation` | `string` | No | nullable |
| `SubmitEvaluationScoresRequest` | `scores` | `array` | No | nullable |
| `UpdateAnnotationRequest` | `color` | `string` | No | nullable |
| `UpdateAnnotationRequest` | `pageNumber` | `integer (int32)` | No | nullable |
| `UpdateAnnotationRequest` | `text` | `string` | No | nullable |
| `UpdateBookRequest` | `author` | `string` | No | maxLength=100, nullable |
| `UpdateBookRequest` | `coverImageUrl` | `string (uri)` | No | nullable |
| `UpdateBookRequest` | `description` | `string` | No | maxLength=2000, nullable |
| `UpdateBookRequest` | `difficultyLevel` | `string` | No | nullable |
| `UpdateBookRequest` | `estimatedHours` | `number (double)` | No | nullable |
| `UpdateBookRequest` | `fullPdfAssetId` | `integer (int64)` | No | nullable |
| `UpdateBookRequest` | `genre` | `string` | No | maxLength=50, nullable |
| `UpdateBookRequest` | `isbn` | `string` | No | maxLength=17, nullable |
| `UpdateBookRequest` | `language` | `string` | No | maxLength=30, nullable |
| `UpdateBookRequest` | `pageCount` | `integer (int32)` | No | minimum=1, maximum=50000, nullable |
| `UpdateBookRequest` | `publishedDate` | `string (date-time)` | No | nullable |
| `UpdateBookRequest` | `title` | `string` | No | maxLength=200, nullable |
| `UpdateCategoryRequest` | `description` | `string` | No | nullable |
| `UpdateCategoryRequest` | `isVisible` | `boolean` | No | nullable |
| `UpdateCategoryRequest` | `name` | `string` | No | nullable |
| `UpdateCategoryRequest` | `parentCategoryId` | `integer (int64)` | No | nullable |
| `UpdateCategoryRequest` | `priority` | `integer (int32)` | No | nullable |
| `UpdateCategoryRequest` | `sortOrder` | `integer (int32)` | No | nullable |
| `UpdateCategoryRequest` | `updateParent` | `boolean` | No | FluentValidation / runtime |
| `UpdateChallengeProgressRequest` | `booksDelta` | `integer (int32)` | No | FluentValidation / runtime |
| `UpdateChallengeProgressRequest` | `pagesDelta` | `integer (int32)` | No | FluentValidation / runtime |
| `UpdateComplaintStatusRequest` | `assignedCoordinatorId` | `integer (int64)` | No | nullable |
| `UpdateComplaintStatusRequest` | `message` | `string` | No | nullable |
| `UpdateComplaintStatusRequest` | `officialResolutionDecision` | `string` | No | nullable |
| `UpdateComplaintStatusRequest` | `status` | `string` | No | nullable |
| `UpdateContentReportRequest` | `status` | `string` | No | nullable |
| `UpdateGovernorateLegacyStatsRequest` | `activeParticipants` | `integer (int32)` | No | FluentValidation / runtime |
| `UpdateGovernorateLegacyStatsRequest` | `booksRead` | `integer (int32)` | No | FluentValidation / runtime |
| `UpdateGovernorateLegacyStatsRequest` | `completionRate` | `number (double)` | No | FluentValidation / runtime |
| `UpdateGovernorateLegacyStatsRequest` | `growthRate` | `number (double)` | No | FluentValidation / runtime |
| `UpdateGovernorateLegacyStatsRequest` | `rankPosition` | `integer (int32)` | No | FluentValidation / runtime |
| `UpdateInstitutionalProfileRequest` | `academicGrade` | `string` | No | nullable |
| `UpdateInstitutionalProfileRequest` | `bio` | `string` | No | nullable |
| `UpdateInstitutionalProfileRequest` | `dateOfBirth` | `string (date)` | No | nullable |
| `UpdateInstitutionalProfileRequest` | `educationalStage` | `string` | No | nullable |
| `UpdateInstitutionalProfileRequest` | `fullName` | `string` | No | nullable |
| `UpdateInstitutionalProfileRequest` | `phone` | `string` | No | nullable |
| `UpdateInstitutionalProfileRequest` | `primaryGovernorateId` | `integer (int64)` | No | nullable |
| `UpdateInstitutionalProfileRequest` | `primaryInstitutionId` | `integer (int64)` | No | nullable |
| `UpdateInstitutionalProfileRequest` | `profilePictureId` | `integer (int64)` | No | nullable |
| `UpdateLargeAssetStatusRequest` | `processingError` | `string` | No | nullable |
| `UpdateLargeAssetStatusRequest` | `processingStatus` | `string` | No | nullable |
| `UpdateReadingProgressRequest` | `currentPage` | `integer (int32)` | No | minimum=0, maximum=50000, nullable |
| `UpdateReadingProgressRequest` | `notes` | `string` | No | maxLength=1000, nullable |
| `UpdateReadingProgressRequest` | `status` | `integer (int32)` | No | minimum=0, maximum=3, nullable |
| `UpdateReadingProgressRequest` | `userRating` | `integer (int32)` | No | minimum=1, maximum=5, nullable |
| `UpdateReviewRequest` | `content` | `string` | No | nullable |
| `UpdateReviewRequest` | `difficultyLevel` | `string` | No | nullable |
| `UpdateReviewRequest` | `isSpoiler` | `boolean` | No | nullable |
| `UpdateReviewRequest` | `moodTag` | `string` | No | nullable |
| `UpdateReviewRequest` | `rating` | `integer (int32)` | No | nullable |
| `UpdateReviewRequest` | `wouldRecommend` | `boolean` | No | nullable |
| `UpdateSeasonRequest` | `description` | `string` | No | nullable |
| `UpdateSeasonRequest` | `name` | `string` | No | nullable |
| `UpdateSeasonRequest` | `status` | `string` | No | nullable |
| `UpdateSeasonRequest` | `targetTotalBooks` | `integer (int64)` | No | nullable |
| `UpdateSeasonRequest` | `targetTotalParticipants` | `integer (int32)` | No | nullable |
| `UpdateShelfRequest` | `name` | `string` | No | nullable |
| `UpdateShelfRequest` | `sortOrder` | `integer (int32)` | No | nullable |
| `UpdateUserSettingsRequest` | `broadcastAlerts` | `boolean` | No | nullable |
| `UpdateUserSettingsRequest` | `communityAlerts` | `boolean` | No | nullable |
| `UpdateUserSettingsRequest` | `coordinatorMessageAlerts` | `boolean` | No | nullable |
| `UpdateUserSettingsRequest` | `fontScale` | `number (double)` | No | nullable |
| `UpdateUserSettingsRequest` | `highContrastText` | `boolean` | No | nullable |
| `UpdateUserSettingsRequest` | `language` | `string` | No | nullable |
| `UpdateUserSettingsRequest` | `libraryUpdateAlerts` | `boolean` | No | nullable |
| `UpdateUserSettingsRequest` | `profileVisibility` | `string` | No | nullable |
| `UpdateUserSettingsRequest` | `pushNotificationsEnabled` | `boolean` | No | nullable |
| `UpdateUserSettingsRequest` | `reduceMotion` | `boolean` | No | nullable |
| `UpdateUserSettingsRequest` | `screenReaderHints` | `boolean` | No | nullable |
| `UpdateUserSettingsRequest` | `showInLeaderboards` | `boolean` | No | nullable |
| `UpdateUserSettingsRequest` | `showReadingActivity` | `boolean` | No | nullable |
| `UpdateUserSettingsRequest` | `stageQualificationAlerts` | `boolean` | No | nullable |
| `UpdateUserSettingsRequest` | `streakAlerts` | `boolean` | No | nullable |
| `UpsertAuthorRequest` | `bio` | `string` | No | nullable |
| `UpsertAuthorRequest` | `birthDate` | `string (date)` | No | nullable |
| `UpsertAuthorRequest` | `name` | `string` | No | nullable |
| `UpsertAuthorRequest` | `nationality` | `string` | No | nullable |
| `UpsertAuthorRequest` | `profilePictureId` | `integer (int64)` | No | nullable |
| `UpsertCoordinatorProfileRequest` | `assignedGovernorateId` | `integer (int64)` | No | nullable |
| `UpsertCoordinatorProfileRequest` | `hireDate` | `string (date)` | No | nullable |
| `UpsertCoordinatorProfileRequest` | `inviteCode` | `string` | No | nullable |
| `UpsertCoordinatorProfileRequest` | `jobTitle` | `string` | No | nullable |
| `UpsertSeasonQuotaRequest` | `categoryId` | `integer (int64)` | No | FluentValidation / runtime |
| `UpsertSeasonQuotaRequest` | `minSummaryWordCount` | `integer (int32)` | No | FluentValidation / runtime |
| `UpsertSeasonQuotaRequest` | `prizeDiamondEgp` | `integer (int32)` | No | FluentValidation / runtime |
| `UpsertSeasonQuotaRequest` | `prizeGoldEgp` | `integer (int32)` | No | FluentValidation / runtime |
| `UpsertSeasonQuotaRequest` | `prizeSilverEgp` | `integer (int32)` | No | FluentValidation / runtime |
| `UpsertSeasonQuotaRequest` | `requiredBooksCount` | `integer (int32)` | No | FluentValidation / runtime |
| `UpsertSeasonQuotaRequest` | `requiredPagesCount` | `integer (int32)` | No | nullable |
| `VerifyMfaCodeRequest` | `code` | `string` | No | nullable |
| `VerifyMfaCodeRequest` | `methodId` | `integer (int64)` | No | FluentValidation / runtime |
| `VotePollRequest` | `optionId` | `integer (int64)` | No | FluentValidation / runtime |
| `VoteThreadRequest` | `voteValue` | `integer (int32)` | No | FluentValidation / runtime |
