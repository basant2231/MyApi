# NRP Database v5.0 (PostgreSQL 16+ / Verified on PostgreSQL 19.0)

Clean, executable single-tenant PostgreSQL implementation built from [ERD_NRP_v5_complete_set-14796dca.pdf](file:///c:/Users/basan/Downloads/ERD_NRP_v5_complete_set-14796dca.pdf).

## Files
- `001_schema.sql` — **104 tables** across 8 domains (all 105 PDF tables minus `schema_migrations`, because EF Core manages `__EFMigrationsHistory`), plus extensions (`pgcrypto`, `pg_trgm`, `unaccent`).
- `002_indexes_rls_triggers_views.sql` — query-driven indexes + automated FK-covering indexes, `updated_at` triggers, `categories` cycle-prevention trigger, single-choice `poll_votes` trigger, **6 views**, **5 `CONCURRENTLY`-safe materialized views**, **73 `ENABLE` + `FORCE RLS` tables**, and least-privilege grants (`nrp_app`, `nrp_readonly`).
- `003_seed_reference.sql` — idempotent seed data: **27 Egyptian governorates**, **8 institution types**, **4 competition categories**, **12 root knowledge categories**, **Season 4 (`nrp-s4`)** with 4 stages & category quotas, and 4 starter FAQs.

## Key Fixes Applied vs. Raw PDF Blueprint
1. **`poll_votes.allow_multiple_choices` FK:** Added `UNIQUE (id, allow_multiple_choices)` on `polls` + `UNIQUE (id, poll_id)` on `poll_options` + `enforce_single_choice_poll_vote()` trigger so single-choice polls reject duplicate votes.
2. **User-scoped RLS hardened:** `recommendation_logs`, `social_shares`, and `user_follows` moved from `GLOBAL` to `ENABLE` + `FORCE RLS`.
3. **Composite consistency FKs:** Enforced matching `ai_session_id` / `user_id` / `season_id` / `rubric_id` / `category_id` / `governorate_id` across `ai_interview_answers`, `ai_messages`, `competition_submissions`, `evaluation_assignments`, `evaluations`, `evaluation_scores`, `competition_results`, and `competition_winners`.
4. **PostgreSQL 15+ column-list `ON DELETE SET NULL`:** Applied on composite FKs with `NOT NULL` `season_id` (`competition_registrations.current_stage_id`, `competition_stage_history.from_stage_id`).
5. **No fake bootstrap user:** `competition_seasons.created_by_user_id` is nullable so Season 4 seeds cleanly.
6. **Canonical lowercase `CHECK` constraints:** Enforced on `user_type`, statuses, priorities, and `complaints.description <= 500` chars.
7. **Append-only `audit_logs`:** `UPDATE`, `DELETE`, and `TRUNCATE` revoked from `nrp_app`.

## Runtime Role & Password Setup (Do Not Commit Passwords)
`nrp_app` and `nrp_readonly` are created as `NOLOGIN NOSUPERUSER NOBYPASSRLS`. To connect `MyApi` locally:

```sql
-- Run once in pgAdmin on postgres / nrp_dev:
ALTER ROLE nrp_app WITH LOGIN PASSWORD 'ChooseAStrongDevPassword!';
```

Then store your connection string with `dotnet user-secrets` in `MyApi`:
```powershell
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Host=localhost;Port=5432;Database=nrp_dev;Username=nrp_app;Password=ChooseAStrongDevPassword!"
```

In each DB transaction/request, set session context so RLS fails closed cleanly:
```sql
SELECT set_config('app.current_user_id', '<user_id>', true);
SELECT set_config('app.current_user_type', '<user_type>', true);
```
