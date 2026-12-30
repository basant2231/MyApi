# Missing & Incomplete API Functionality

Distinguished by category per audit rules (only items backed by the codebase or NRP specification):

## A. Completely Missing Endpoints
- **Edit Book Comment:** No `PUT /api/comments/{id}` handler in `BookCommentsController.cs`.
- **Edit / Delete Community Post & Thread:** `CommunityController.cs` only supports `GET`/`POST` on posts and threads (no `PUT`/`DELETE` for authors or moderators).
- **Delete Notification:** `MessagingController.cs` supports list and mark-read, no `DELETE /api/notifications/{id}`.
- **File Deletion:** `FilesController.cs` has upload and download, no `DELETE /api/files/{id}`.
- **Coordinator Participant Search / Management:** No dedicated `GET /api/coordinator/participants` search/filter endpoint scoped to a coordinator's `coordinator_assignments` (governorate/administration/institution).
- **Admin User Management:** No `GET /api/admin/users`, `PATCH /api/admin/users/{id}/status` (suspend/deactivate), or `PATCH /api/admin/users/{id}/role` endpoint for managing account lifecycle.
- **External Book Registry Lookup:** `book_external_sync` only records sync metadata; no live Google Books / Open Library / ISBN agency client call.
- **AI Audio / Speech-to-Text (STT):** `ai_interview_sessions` accepts `inputMode="voice"` and `transcriptConfidence`, but no audio upload/transcription endpoint exists.
- **Push Notification Token Registration (FCM/APNs):** No device token table/endpoint for real mobile push notifications.

## B. Existing Endpoints with Incomplete Functionality
- **`GET /api/files/{id}/content`:** Missing owner/staff check on private asset types (`BUG-001`) and returns `406` on unauthenticated calls (`BUG-002`).
- **`GET /api/coordinator/reports/{id}/download`:** PDF renderer is ASCII-safe Helvetica only — Arabic text renders as `?` without a Unicode/RTL shaping library (e.g., QuestPDF).
- **`POST /api/auth/forgot-password`:** Uses `LoggingOtpDeliveryService` unless `Smtp:Host` + `Smtp:From` are configured.
- **`POST /api/ai/sessions/{id}/evaluate`:** Uses deterministic `local_rubric` fallback unless `Ai:Endpoint` + `Ai:ApiKey` are configured.
- **`POST /api/admin/views/refresh`:** Runs non-concurrent refresh inside PostgreSQL function (`MatviewRefreshHostedService` handles `CONCURRENTLY` when enabled with `MaintenanceConnection`).
- **Standardized Pagination:** Core catalog uses `PaginatedResponse<T>`, while `communities`, `quotes`, `notifications`, `complaints`, `reports`, and `audit-logs` return bare lists capped with `Take(N)`.

## C. Incorrect Business Logic / Validation / Authorization
- `PUT /api/coordinator/profile` missing role guard (`BUG-003`).
- `PUT /api/evaluations/{id}/scores` ignores `criterion.MaxScore`, `criterion.RubricId`, and `submitted` status (`BUG-005`).
- `POST /api/communities/{id}/posts` skips membership checks on moderated/closed communities (`BUG-006`).
- `POST /api/social/posts/{id}/tags` skips post ownership/staff check (`BUG-007`).
- `GET /api/broadcasts` leaks targeted/staff campaigns (`BUG-009`).
- `GET /api/files/large` leaks all users' `large_assets` records (`BUG-004`).
- `PUT /api/books/{id}/progress` allows `currentPage > book.PageCount` (`BUG-011`).
- Unhandled `DbUpdateException` → HTTP `500` on invalid FK / cycle / CHECK violations (`BUG-010`).

## D. Optional Future Enhancements
- Real-time SignalR hub for DMs, notifications, and live leaderboard updates.
- Distributed rate limiting (Redis) for multi-instance deployments.
- Cloud object storage adapter (S3 / Azure Blob) implementing `IFileStorageService`.
- Cursor-based pagination for high-volume feeds (`community_posts`, `direct_messages`, `audit_logs`).
