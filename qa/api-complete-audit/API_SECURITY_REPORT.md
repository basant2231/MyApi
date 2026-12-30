# API Security Report — NRP MyApi v1 (Post-Fix)

## Strengths Verified Live
- **PostgreSQL `FORCE ROW LEVEL SECURITY`:** **`74 / 104`** tables have `ENABLE` + `FORCE ROW LEVEL SECURITY` active (including `large_assets` added in `009_qa_security_fixes.sql`), connected as non-superuser `NOBYPASSRLS` role `nrp_app`.
- **Fail-Closed AuthN & JWT Hardening:** Missing/invalid/expired tokens return `401` on all tested endpoints (including unauthenticated `GET /api/files/{id}/content`, `BUG-002` fixed). Expired JWTs emit an explicit expiration message via `OnChallenge`. Dual-key rotation supported, SHA-256 refresh-token hashing, reuse cascade revocation, 3-session cap, 5-attempt lockout, 12+ char password policy + blocklist, AES-256-GCM + HMAC-SHA256 blind index for NRP codes.
- **Role Authorization Matrix:** **`60 / 60`** matrix cells passed across `Guest`, `Participant`, `Coordinator`, `Evaluator`, and `Admin`.
- **Mass Assignment Blocked:** `POST /api/auth/register` ignored injected `userType: "admin"` and `points: 99999`.
- **SQL Injection Safe:** Parameterized EF Core queries safely handled `' OR '1'='1`, `DROP TABLE`, and `UNION SELECT` payloads.
- **Upload Format Enforcement:** Spoofed `.jpg` with `MZ` header, `.exe`, and empty files all rejected (`400`).
- **IDOR & Ownership Isolation Passed (`19 / 19`):** Cross-user isolation confirmed on `files` private attachments (`403`), `files/large` (`0` leaked), `favorites`, `comments` delete, `reviews` delete/edit (`403`), `annotations`, `complaints`, `conversations`, `broadcasts` (`0` leaked), `social/posts/{postId}/tags` (`403`), `moderated` community posts (`403`), `ai/sessions`, and `stage-history`.
- **Security Headers & Hardening:** `X-Content-Type-Options: nosniff`, `X-Frame-Options: DENY`, `X-XSS-Protection: 1; mode=block`, `Referrer-Policy: strict-origin-when-cross-origin`, `Permissions-Policy` set, `X-Powered-By: ""`, and `Server: Kestrel` suppressed (`options.AddServerHeader = false`).
- **Safe Error Mapping:** `DbUpdateException` / `PostgresException` mapped in `ExceptionHandlingMiddleware` (`23505`→`409`, `23503`/`23514`/`P0001`→`400`, `42501`→`403`) with no raw PostgreSQL details leaked.

## Previously Found Vulnerabilities — All Resolved & Verified

| ID | Severity | Area | Status | Fix & Verified Evidence |
| :--- | :---: | :--- | :---: | :--- |
| `BUG-001` | **Critical** | IDOR / Broken Access Control | **FIXED** | Added `assets.owner_user_id` (`009_qa_security_fixes.sql`), populated on upload / complaint / verification docs, enforced owner-or-staff check in `FilesController.Download` (`403` live). |
| `BUG-002` | Medium | Auth Error Handling | **FIXED** | Removed `[Produces("application/octet-stream")]` from `FilesController.Download` (`401` live). |
| `BUG-003` | **High** | Broken Function-Level AuthZ | **FIXED** | Added `[Authorize(Policy = "RequireCoordinatorOrAdmin")]` on `GET`/`PUT /api/coordinator/profile` (`403` live). |
| `BUG-004` | **High** | IDOR / Missing RLS | **FIXED** | Enabled `ENABLE`+`FORCE RLS` (`p_large_assets_owner_or_staff`) on `large_assets` + owner/staff filter in `ExtrasController.ListLargeAssets` (`0` leaked live). |
| `BUG-005` | **High** | Integrity / Tampering | **FIXED** | Validated `criterion.RubricId`, `0 <= score <= criterion.MaxScore`, recommendation enum, and `draft`-only edit lock in `EvaluationsController.SaveScores` (`400` live). |
| `BUG-006` | Medium | Access Control | **FIXED** | Enforced active membership in `CommunityController.CreatePost` for `moderated`/`invite_only` communities (`403` live). |
| `BUG-007` | Medium | Access Control | **FIXED** | Enforced post ownership or staff role in `SocialExtrasController.AttachPostTag` (`403` live). |
| `BUG-009` | Medium | Information Disclosure | **FIXED** | Filtered `GET /api/broadcasts` via `broadcast_recipients` for non-staff callers (`0` leaked live). |
| `BUG-013` | Low | Fingerprinting | **FIXED** | Set `options.AddServerHeader = false` inside `ConfigureKestrel` (`Server` header absent live). |

## Open Watch Item
| ID | Severity | Area | Finding |
| :--- | :---: | :--- | :--- |
| `DEP-001` | Low/Medium | Dependency | Transitive warning `NU1903` on `Microsoft.Bcl.Cryptography 10.0.2` (pulled by `Microsoft.IdentityModel.Tokens`; do not force downgrade to `7.0.0`, watch for upstream patch). |

## Non-RLS Tables Review (`30 / 104`)
- **Expected public/reference tables (`20`):** `achievements`, `achievement_requirements`, `authors`, `book_categories`, `books`, `categories`, `competition_categories`, `competition_quotas`, `competition_seasons`, `competition_stages`, `competition_winner_books`, `competition_winners`, `educational_administrations`, `educational_institutions`, `faqs`, `governorates_regions`, `institution_types`, `reading_challenges`, `tags`, `post_tags`.
- **Controller-scoped / internal tables without DB RLS (`10`):** `assets` (private types enforced via `owner_user_id` check in `FilesController.Download`), `maintenance_logs`, `evaluation_committees`, `committee_members`, `evaluation_rubrics`, `evaluation_criteria`, `book_external_sync`, `club_sessions`, `polls`, `poll_options`. Public username attribution across `users` RLS uses minimal `SECURITY DEFINER` function `nrp_get_public_usernames(BIGINT[])` (returns only `user_id`, `username`; zero PII).
