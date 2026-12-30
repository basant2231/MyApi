# QA Test Coverage Summary

Honest breakdown of what **was** executed vs. what was **not** executed in this QA pass.

## Metrics
| Metric | Value | Notes |
| :--- | :---: | :--- |
| Total discovered endpoints (OpenAPI) | **`213`** (`163` paths, `366` schemas) | 100% cataloged in `API_ENDPOINT_INVENTORY.md` |
| Request DTO schemas documented field-by-field | **All `POST`/`PUT`/`PATCH` DTOs** | Listed in `REQUEST_VALIDATION_MATRIX.md` |
| Live QA assertions executed (`run_qa_audit.py`) | **`69`** | **`69` passed · `0` failed** *(post-fix re-run)* |
| Mass-assignment registration probe | **`1`** | **Passed** (`userType=participant`) |
| 5-Role Authorization Matrix cells executed | **`60`** (`12` endpoints × `5` roles) | **`60 / 60` passed** |
| Additional IDOR & AuthZ probes executed | **`19`** | **`19 / 19` safe/passed** |
| File upload security probes executed | **`4`** | Valid PNG, spoofed MZ `.jpg`, `.exe`, empty PNG |
| Controlled concurrency benchmark endpoints | **`6`** (`5` workers × `12` reqs = `72` reqs) | `0` errors |
| Existing .NET unit tests (`dotnet test`) | **`12`** *(+1 QA regression test)* | **`12 / 12` passed** |
| Complete business flows exercised | **`14 / 14`** | All critical bugs resolved & verified |
| Database integrity & cleanup checks | **`6`** | `ali_exists=1`, `qa_users_left=0`, `rls_enabled_tables=74`, `drifted_counters=0`, `0` orphans |

## What Was **NOT** Executed (Explicitly Listed)
1. **Individual exhaustive negative matrix for all 213 endpoints × every field:** Only high-risk/representative endpoints, suspected bug targets, and key flows were hit live to respect the `100 req/min` and `10 req/min` rate limits (full schema matrix is documented statically in `REQUEST_VALIDATION_MATRIX.md`).
2. **Frontend/backend code integration checks:** Frontend repository is not present in this workspace.
3. **External services:** Live SMTP email delivery, live OpenAI/LLM provider + STT voice transcription, cloud object storage (S3/Blob), and push notifications (FCM/APNs) — unconfigured in local dev.
4. **Account lifecycle edge cases in this exact run:** Account lockout after 5 bad logins, suspended-account login rejection, refresh-token reuse cascade, and >5 MB multipart rejection (covered previously in Phase A/hardening smoke tests, not re-run inside `run_qa_audit.py`).
5. **100k-row staging load test (`k6` / `pgbench`):** Local benchmark only reflects starter dataset (`20` books, `27` governorates, `31` institutions).
6. **Rate-limit `429` burst test:** Deliberately avoided triggering `429` mid-suite so latency & functional results remained clean.
