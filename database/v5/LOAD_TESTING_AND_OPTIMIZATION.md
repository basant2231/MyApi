# NRP v5.0 — Baseline Load Testing & Performance Report

**Environment:** Local Windows x64, PostgreSQL 19.0 (`nrp_dev`), runtime role `nrp_app` (`NOSUPERUSER`, `NOBYPASSRLS`), starter seed dataset (`27` governorates, `19` approved books, `12` categories, `4` FAQs, `1` active season).

> **Honesty Note:** These are **local starter-data baseline** benchmarks, NOT 100k-user production load results. Re-run [load_test_nrp.sql](file:///c:/Users/basan/Desktop/New%20folder/MyApi/database/v5/scripts/load_test_nrp.sql) and [api_load_test.js](file:///c:/Users/basan/Desktop/New%20folder/MyApi/database/v5/scripts/api_load_test.js) on a production-sized staging database (100k+ users/books, 500k+ `user_books`) before launch.

## 1. Executed `pgbench` Baseline (`PostgreSQL 19.0`)
- Command: `pgbench.exe -h localhost -p 5432 -U nrp_app -d nrp_dev -n -c 10 -j 2 -T 10 -r -f database/v5/scripts/load_test_nrp.sql`
- **Transactions processed:** `9,244` (`0` failures — `0.000%`)
- **Throughput:** **`1,037.57 TPS`** (~**5,188 queries/sec**, 5 queries per transaction)
- **Average transaction latency:** **`9.638 ms`**

| Query | Avg Latency (ms) | Access Path (from `EXPLAIN ANALYZE`) |
|---|---:|---|
| `v_books_catalog` (`ORDER BY priority DESC, read_count DESC, id LIMIT 20`) | `3.969` | Partial Index Scan `idx_books_catalog_order` + PK `authors_pkey` (`0.699 ms` single-client) |
| `mv_governorate_competition_performance` (`WHERE governorate_id = :gov_id`) | `1.616` | Unique Index Scan `ux_mv_governorate_competition_performance` (`0.068 ms` single-client) |
| `book_categories` JOIN `books` (`WHERE category_id = :cat_id`) | `1.555` | Covering index `idx_book_categories_cat_order` |
| `faqs` (`ORDER BY sort_order, id LIMIT 10`) | `0.981` | Small table seq scan |
| `competition_seasons` (`WHERE status = 'open' LIMIT 1`) | `0.696` | Single active season row |

## 2. Local vs. Production PostgreSQL Settings

| Setting | Current Local Default | Recommended Staging/Prod Starting Point (e.g., 16 GB RAM SSD) |
|---|---|---|
| `shared_buffers` | `128 MB` (`16384 × 8kB`) | `4 GB` (25% of RAM) |
| `effective_cache_size` | `4 GB` (`524288 × 8kB`) | `12 GB` (75% of RAM) |
| `work_mem` | `4 MB` | `16 MB` (size cautiously with `max_connections`) |
| `maintenance_work_mem` | `64 MB` | `512 MB – 1 GB` |
| `random_page_cost` | `4` (HDD default) | `1.1` (NVMe/SSD) |
| `max_connections` | `100` | Keep low behind pooler |

## 3. Critical Bugs Avoided from Generic Load-Test Checklist
1. **CRITICAL — PgBouncer `pool_mode = transaction` + RLS leak hazard:** [RlsDbConnectionInterceptor.cs](file:///c:/Users/basan/Desktop/New%20folder/MyApi/Data/RlsDbConnectionInterceptor.cs) currently uses session-scoped `set_config('app.current_user_id', ..., false)`. Under PgBouncer `transaction` pooling, that leaks session context across users. Use **Npgsql's built-in pooling** or PgBouncer **`session` mode** — only switch to `transaction` mode after refactoring every request to wrap DB access in an explicit transaction using `set_config(..., true)`.
2. **Deprecated `auth_type = md5`:** Use **`scram-sha-256`** on PostgreSQL 16–19.
3. **Invalid `PARTITION BY RANGE` on `MATERIALIZED VIEW`:** PostgreSQL does not support partitioned materialized views.
4. **Invalid `SUM(...) OVER ()` inside a row trigger:** Window functions are illegal in trigger expressions; `governorates_stats` vs `mv_governorate_competition_performance` should have **one** source of truth (prefer `mv_governorate_competition_performance`).
5. **Cartesian double-counting bug:** Joining `users → user_books → books` and calling `SUM(b.read_count)` multiplies `read_count` by the number of readers.
6. **Stack mismatch:** Replaced Flask/Celery/Python/Redis/`random(1,13)` snippets with real **ASP.NET Core 11 `OutputCache`** on strictly public non-user endpoints (`/api/governorates`, `/api/governorates/{id}/stats`, `/api/faqs`, `/api/competitions/seasons/current`, `/api/books/genres`), plus real `k6` and `pgbench` scripts targeting **27 Egyptian governorates**.
