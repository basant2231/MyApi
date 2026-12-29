# MyApi — National Reading Project (NRP) Backend API

ASP.NET Core **11** REST API backed by **PostgreSQL 19** (`Npgsql` + `FORCE RLS` + `nrp_app` non-superuser role), designed for the NRP Participant Mobile App and Coordinator Dashboard.

## Tech Stack
- **.NET 11 / ASP.NET Core** (18 controllers, 71 mapped EF Core `DbSet`s)
- **PostgreSQL 16+ / 19** (`database/v5/001`–`007`: 104 tables, 215 FKs, 367 indexes, 73 `FORCE RLS` tables, 6 views, 5 `CONCURRENTLY`-safe materialized views, 8 real-time counter triggers)
- **Security**: JWT (`user_type` + `role` claims, dual-key rotation), BCrypt (cost 12), 12+ char password policy, SHA-256 `refresh_tokens.token_hash`, max 3 concurrent sessions, RFC 6238 TOTP MFA, AES-256-GCM field encryption (`national_nrp_code_encrypted`, MFA secrets) + HMAC-SHA256 blind index, append-only `audit_logs` via `append_audit_log(...)`
- **File Uploads**: Validated multipart uploads (`<= 5 MB`, JPG/PNG/WEBP/PDF + magic-byte checks, randomized filenames)
- **AI Simulator**: `IAiInterviewProvider` (uses configurable OpenAI-compatible HTTP endpoint when `Ai:Endpoint` + `Ai:ApiKey` are set; falls back cleanly to `StructuredLocalAiProvider`, tagged `local_rubric`)
- **Validation & Observability**: FluentValidation, Serilog (console + rotating daily files), ASP.NET Core Rate Limiting, 60s `OutputCache` on public reference routes, `/health`

## Local Setup

### 1. Apply Database Scripts (PostgreSQL 16+)
Run in order against a fresh `nrp_dev` database:
1. `database/v5/001_schema.sql`
2. `database/v5/002_indexes_rls_triggers_views.sql`
3. `database/v5/003_seed_reference.sql`
4. `database/v5/004_counters_and_policies.sql`
5. `database/v5/005_seed_authentic_starter.sql`
6. `database/v5/006_counter_reconciliation.sql`
7. `database/v5/007_phase_c_rls.sql`

### 2. Configure Secrets (`dotnet user-secrets`)
Never commit connection strings or keys to `appsettings.json`:
```powershell
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Host=localhost;Port=5432;Database=nrp_dev;Username=nrp_app;Password=<STRONG_PW>"
dotnet user-secrets set "Jwt:Key" "<BASE64_64_BYTE_SECRET>"
dotnet user-secrets set "Encryption:ActiveKeyId" "v1"
dotnet user-secrets set "Encryption:Keys:v1" "<BASE64_32_BYTE_KEY>"
dotnet user-secrets set "Encryption:BlindIndexKey" "<BASE64_32_BYTE_KEY>"

# Optional: enable live OpenAI-compatible / Gemini LLM evaluation
# dotnet user-secrets set "Ai:Endpoint" "https://generativelanguage.googleapis.com/v1beta/openai"
# dotnet user-secrets set "Ai:ApiKey" "<KEY>"
# dotnet user-secrets set "Ai:Model" "gemini-2.5-flash"
```

### 3. Run & Test
```powershell
dotnet run
# Swagger UI: http://localhost:5120
# Health check: http://localhost:5120/health

dotnet test tests/MyApi.Tests/MyApi.Tests.csproj
```

## Controller Overview (18 Controllers)
- **Auth & Security**: `AuthController`, `AccountSecurityController` (forgot/reset OTP, TOTP MFA), `AdminController` (`/counters/check`, `/audit-logs`)
- **Catalog & Reading**: `BooksController`, `CategoriesController` (tree + favorites), `BookCommentsController`, `BookSubmissionsController`, `FilesController`
- **Competitions & Engagement**: `CompetitionsController` (register, portfolio dossier, Hall of Fame), `EngagementController` (achievements, challenges, streaks, XP)
- **Social & Comms**: `CommunityController` (communities, posts, reactions, threads, votes, quotes), `MessagingController` (notifications, conversations, direct messages, targeted broadcasts), `ComplaintsController`
- **Reference & Ops**: `ReferenceController`, `InstitutionsController`, `SettingsController`, `CoordinatorController` (verifications, assignments, CSV exports), `AiController`

## Production Notes
- Use **Npgsql built-in pooling** or PgBouncer **`session` mode** (do not enable PgBouncer `transaction` mode without switching `RlsDbConnectionInterceptor` to transaction-local `set_config(..., true)`).
- Replace local `App_Data/uploads/` with object storage (S3/Azure Blob), wire SMTP/SMS for OTP delivery, add a PDF/XLSX renderer if needed beyond CSV, and configure KMS/Vault + TLS (`SSL Mode=Require`) + scheduled `REFRESH MATERIALIZED VIEW CONCURRENTLY` & `reconcile_all_counters()`.
