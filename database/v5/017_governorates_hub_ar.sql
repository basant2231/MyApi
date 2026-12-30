-- ============================================================================
-- National Reading Project (NRP) — Governorates Competition Hub (`المحافظات`)
-- File: database/v5/017_governorates_hub_ar.sql
-- Safe to re-run (idempotent).
--
-- Additions:
--   1. governorates_regions.name_ar populated for all 27 Egyptian governorates
--   2. Zero-PII SECURITY DEFINER function nrp_get_governorate_live_totals()
--      so `GET /api/governorates/hub` reflects real-time counts without stale
--      materialized view lag or bypassing FORCE RLS.
-- ============================================================================

-- 1. Arabic names for all 27 Egyptian governorates
ALTER TABLE governorates_regions
    ADD COLUMN IF NOT EXISTS name_ar VARCHAR(80);

UPDATE governorates_regions
SET name_ar = CASE code
    WHEN 'CAI' THEN 'القاهرة'
    WHEN 'GIZ' THEN 'الجيزة'
    WHEN 'QAL' THEN 'القليوبية'
    WHEN 'ALX' THEN 'الإسكندرية'
    WHEN 'BEH' THEN 'البحيرة'
    WHEN 'MAT' THEN 'مطروح'
    WHEN 'DKH' THEN 'الدقهلية'
    WHEN 'SHR' THEN 'الشرقية'
    WHEN 'GHB' THEN 'الغربية'
    WHEN 'MNF' THEN 'المنوفية'
    WHEN 'KFS' THEN 'كفر الشيخ'
    WHEN 'DMT' THEN 'دمياط'
    WHEN 'PTS' THEN 'بورسعيد'
    WHEN 'ISM' THEN 'الإسماعيلية'
    WHEN 'SUZ' THEN 'السويس'
    WHEN 'NSI' THEN 'شمال سيناء'
    WHEN 'SSI' THEN 'جنوب سيناء'
    WHEN 'FYM' THEN 'الفيوم'
    WHEN 'BNS' THEN 'بني سويف'
    WHEN 'MNY' THEN 'المنيا'
    WHEN 'AST' THEN 'أسيوط'
    WHEN 'WAD' THEN 'الوادي الجديد'
    WHEN 'SOH' THEN 'سوهاج'
    WHEN 'QNA' THEN 'قنا'
    WHEN 'LXR' THEN 'الأقصر'
    WHEN 'ASW' THEN 'أسوان'
    WHEN 'RDS' THEN 'البحر الأحمر'
    ELSE name
END
WHERE name_ar IS NULL;

-- 2. Real-time zero-PII per-governorate aggregates
CREATE OR REPLACE FUNCTION nrp_get_governorate_live_totals()
RETURNS TABLE (
    governorate_id BIGINT,
    registered_participants BIGINT,
    active_participants BIGINT,
    books_total BIGINT,
    winners_count BIGINT,
    total_prizes_egp BIGINT
)
LANGUAGE sql
STABLE
SECURITY DEFINER
SET search_path = public
AS $$
    SELECT
        g.id AS governorate_id,
        COALESCE(u_stats.total_users, 0)::BIGINT AS registered_participants,
        COALESCE(u_stats.active_users, 0)::BIGINT AS active_participants,
        COALESCE(b_stats.total_books, 0)::BIGINT AS books_total,
        COALESCE(w_stats.winners_cnt, 0)::BIGINT AS winners_count,
        COALESCE(w_stats.prizes_sum, 0)::BIGINT AS total_prizes_egp
    FROM governorates_regions g
    LEFT JOIN LATERAL (
        SELECT
            COUNT(*) AS total_users,
            COUNT(*) FILTER (
                WHERE EXISTS (
                    SELECT 1 FROM user_books ub
                    WHERE ub.user_id = u.id AND NOT ub.is_deleted
                )
                OR EXISTS (
                    SELECT 1 FROM competition_submissions cs
                    WHERE cs.user_id = u.id AND cs.books_submitted_count > 0
                )
            ) AS active_users
        FROM users u
        WHERE u.is_active AND u.primary_governorate_id = g.id
    ) u_stats ON TRUE
    LEFT JOIN LATERAL (
        SELECT SUM(
            GREATEST(
                COALESCE((
                    SELECT MAX(cs.books_submitted_count)
                    FROM competition_submissions cs WHERE cs.user_id = u.id
                ), 0),
                COALESCE((
                    SELECT COUNT(*)::INTEGER
                    FROM user_books ub
                    WHERE ub.user_id = u.id AND NOT ub.is_deleted AND ub.read_status = 'finished'
                ), 0)
            )
        ) AS total_books
        FROM users u
        WHERE u.is_active AND u.primary_governorate_id = g.id
    ) b_stats ON TRUE
    LEFT JOIN LATERAL (
        SELECT COUNT(*) AS winners_cnt, COALESCE(SUM(cw.prize_amount_egp), 0) AS prizes_sum
        FROM competition_winners cw
        WHERE cw.governorate_id = g.id
    ) w_stats ON TRUE
    ORDER BY g.id ASC;
$$;

REVOKE ALL ON FUNCTION nrp_get_governorate_live_totals() FROM PUBLIC;
GRANT EXECUTE ON FUNCTION nrp_get_governorate_live_totals() TO nrp_app, nrp_readonly;
