# Bug Report — Resolved & Verified (`BUG-001` through `BUG-013`)

Every bug discovered in the initial QA audit has been **fixed, added to `009_qa_security_fixes.sql` / C# source / validators, and re-verified live (`69/69` passed, `0` failed, `12/12` unit tests passed)**.

| ID | Severity | Status | Summary & Fix Applied | Verified |
| :--- | :---: | :---: | :--- | :---: |
| `BUG-001` | **Critical** | **FIXED** | Added `assets.owner_user_id` (`009_qa_security_fixes.sql`), populated on upload / complaint / verification docs, enforced owner-or-staff check in `FilesController.Download`. | `403` live |
| `BUG-002` | Medium | **FIXED** | Removed `[Produces("application/octet-stream")]` from `FilesController.Download`. | `401` live |
| `BUG-003` | **High** | **FIXED** | Added `[Authorize(Policy = "RequireCoordinatorOrAdmin")]` on `GET`/`PUT /api/coordinator/profile`. | `403` live |
| `BUG-004` | **High** | **FIXED** | Enabled `ENABLE`+`FORCE RLS` on `large_assets` + owner/staff filter in `ExtrasController.ListLargeAssets`. | `0` leaked |
| `BUG-005` | **High** | **FIXED** | Validated `criterion.RubricId`, `0 <= score <= criterion.MaxScore`, recommendation enum, and locked edits when `evaluation_status != "draft"`. | `400` live |
| `BUG-006` | Medium | **FIXED** | Enforced active membership in `CommunityController.CreatePost` for `moderated`/`invite_only` communities. | `403` live |
| `BUG-007` | Medium | **FIXED** | Enforced post ownership or staff role in `SocialExtrasController.AttachPostTag`. | `403` live |
| `BUG-008` | Medium | **FIXED** | Updated `Isbn` `[MaxLength(17)]` and mirrored `CoverImageUrl`, `EstimatedHours`, `DifficultyLevel` in FluentValidation. | Unit + live |
| `BUG-009` | Medium | **FIXED** | Filtered `GET /api/broadcasts` via `broadcast_recipients` for non-staff callers. | `0` leaked |
| `BUG-010` | Medium | **FIXED** | Mapped `DbUpdateException`/`PostgresException` (`23505`→`409`, `23503`/`23514`/`P0001`→`400`, `42501`→`403`) in `ExceptionHandlingMiddleware`, added `CreateCommunityRequestValidator`, and pre-checked FKs on `committees`/`rubrics`. | `400`/`404` live |
| `BUG-011` | Medium | **FIXED** | Rejected `currentPage > book.PageCount` in `BookService.UpdateReadingProgressAsync` + `catch (InvalidOperationException)` in `BooksController.UpdateProgress`. | `400` live |
| `BUG-012` | Medium | **FIXED** | Added `nrp_get_public_usernames(BIGINT[])` (`SECURITY DEFINER`, zero PII) + removed `INNER JOIN users` from `ReviewsController.Update`. | `qa_part1` + `403` live |
| `BUG-013` | Low | **FIXED** | Set `options.AddServerHeader = false` inside `ConfigureKestrel`. | Absent live |
