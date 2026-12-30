# API Performance Report — Controlled Local Benchmark (Post-Fix)

## Environment & Test Conditions
- **Target:** `http://localhost:5120` (`Development`, .NET 11, PostgreSQL 19.0 local)
- **Concurrency:** `5` concurrent worker threads (`ThreadPoolExecutor`)
- **Samples:** `12` requests per endpoint (`72` total requests, inside a fresh `100/min` rate-limit window)
- **Tool:** `qa/api-complete-audit/run_qa_audit.py`
- **Note:** This is a **small-data local baseline** (`20` books, `27` governorates, `31` institutions), **NOT** a 100k-row staging load test.

## Measured Results (Post-Fix Run)

| Endpoint | Concurrency | Samples | Errors | Wall (s) | RPS | Min (ms) | Avg (ms) | P50 (ms) | P95 (ms) | Max (ms) |
| :--- | :---: | :---: | :---: | :---: | :---: | :---: | :---: | :---: | :---: | :---: |
| `GET /api/governorates` *(OutputCache 60s)* | 5 | 12 | 0 | 0.037 | **324.4** | 2.23 | **5.92** | 4.66 | **10.51** | 15.57 |
| `GET /api/institutions?page=1&pageSize=20` | 5 | 12 | 0 | 0.092 | 131.1 | 4.15 | 32.00 | 18.06 | 67.65 | 68.29 |
| `GET /api/books/catalog?limit=20` *(SQL view)* | 5 | 12 | 0 | 0.129 | 93.1 | 8.60 | 34.34 | 15.63 | 72.40 | 91.34 |
| `GET /api/categories/tree` | 5 | 12 | 0 | 0.111 | 108.3 | 9.01 | 36.26 | 13.04 | 79.34 | 81.91 |
| `GET /api/competitions/seasons/current` *(OutputCache 60s)* | 5 | 12 | 0 | 0.186 | 64.5 | 2.22 | 72.49 | 4.19 | 173.62 | 175.26 |
| `GET /api/books?page=1&pageSize=20` | 5 | 12 | 0 | 0.324 | 37.1 | 31.99 | 107.64 | 50.61 | 241.39 | 256.85 |

*(Exact values sourced directly from `qa/api-complete-audit/_evidence.json`.)*

## Query & Scalability Observations (Code Inspection)
1. **Critical Scale Risk — `BookService.BaseBookQuery()`:** Includes `UserBooks` → `ReadingSessions`, `Reviews`, and `FavoritedBy` **without filtering by `userId`**. Even with `SplitQuery`, at 100k+ users this will load massive unrelated child sets on every catalog request (explaining why `GET /api/books` is the slowest baseline endpoint at `avg=107.64ms`, `p95=241.39ms`). **Fix:** Use filtered includes (`.Where(ub => ub.UserId == userId)`) or project directly into `BookResponse` with scalar subqueries / `v_books_catalog`.
2. **Cold `OutputCache` Spike on `seasons/current`:** Warm `p50=4.19ms` vs first concurrent burst populating cache (`max=175.26ms`, `p95=173.62ms`), compared to already-warm `/api/governorates` (`avg=5.92ms`, `p95=10.51ms`).
3. **`GET /api/books/catalog?limit=20` (`avg=34.34ms`, `p95=72.40ms`):** Warmed up significantly compared to the cold pre-fix run (`127.05ms`), but still has no `OutputCache` for anonymous catalog reads.
4. **Pagination Missing on Large Feeds:** `GET /api/quotes`, `GET /api/communities`, `GET /api/notifications`, `GET /api/admin/audit-logs`, and `GET /api/reports` use `Take(N)` without `page`/`pageSize` or cursor pagination.
5. **PgBouncer Constraint:** `RlsDbConnectionInterceptor` uses session-scoped `set_config(..., false)`. Production pooling **must** stay in `session` mode (not `transaction` mode) unless refactored to transaction-scoped `set_config(..., true)`.
6. **Staging Load Test Outstanding:** Full 100k-row `k6` / `pgbench` staging runs were **NOT EXECUTED** in this local audit.
