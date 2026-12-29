-- ============================================================================
-- National Reading Project (NRP) — Real pgbench Read-Workload Script
-- Matches actual NRP v5.0 schema on PostgreSQL 19 (`nrp_dev`, 27 governorates).
--
-- Usage (set PGPASSWORD in your shell first; never hardcode passwords):
--   "C:\Program Files\PostgreSQL\19\bin\pgbench.exe" ^
--     -h localhost -p 5432 -U nrp_app -d nrp_dev ^
--     -n -c 10 -j 2 -T 15 -f database/v5/scripts/load_test_nrp.sql
-- ============================================================================

\set gov_id random(1, 27)
\set cat_id random(1, 12)

-- Hot catalog browse (hits partial index idx_books_catalog_order)
SELECT id, title, author_name, priority, categories
FROM v_books_catalog
ORDER BY priority DESC, read_count DESC, id
LIMIT 20;

-- Governorate competition dashboard (hits ux_mv_governorate_competition_performance)
SELECT governorate_id, code, name, registered_participants, active_participants, books_submitted_total, winners_count
FROM mv_governorate_competition_performance
WHERE governorate_id = :gov_id;

-- Category discovery filter (hits idx_book_categories_cat_order)
SELECT b.id, b.title, bc.sort_order
FROM book_categories bc
JOIN books b ON b.id = bc.book_id
WHERE bc.category_id = :cat_id
  AND NOT b.is_deleted
  AND b.approval_status = 'approved'
ORDER BY bc.sort_order, b.priority DESC
LIMIT 20;

-- Public FAQ & active season check
SELECT id, category, question
FROM faqs
ORDER BY sort_order, id
LIMIT 10;

SELECT id, code, status, registration_closes_at, logging_deadline_at
FROM competition_seasons
WHERE status = 'open'
ORDER BY start_date DESC
LIMIT 1;
