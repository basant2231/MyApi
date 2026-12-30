-- ============================================================================
-- National Reading Project (NRP) — Winners Hub (`الفائزين`) & Reading Divisions
-- File: database/v5/016_winners_hub_and_divisions.sql
-- Safe to re-run (idempotent).
--
-- Additions:
--   1. competition_seasons.name_ar (localized dropdown label e.g. `الموسم الرابع`)
--   2. competition_registrations.division (`regular` / `azhar` / `special_needs`)
--      backing the 3rd Winners dropdown (`عادي`)
--   3. Zero-PII SECURITY DEFINER function nrp_get_winners_leaderboard(...)
--      returning official winners from `competition_winners` when present,
--      or falling back to live standings from `competition_registrations` /
--      `competition_submissions` / `user_books` (respecting `show_in_leaderboards`)
-- ============================================================================

-- 1. Localized Arabic season name for dropdowns (`الموسم الرابع`)
ALTER TABLE competition_seasons
    ADD COLUMN IF NOT EXISTS name_ar VARCHAR(150);

UPDATE competition_seasons
SET name_ar = CASE code
    WHEN 'nrp-s4' THEN 'الموسم الرابع'
    ELSE name
END
WHERE name_ar IS NULL;

-- 2. Reading division / track on competition_registrations (`عادي`, `أزهري`, `ذوي الهمم`)
ALTER TABLE competition_registrations
    ADD COLUMN IF NOT EXISTS division VARCHAR(30) NOT NULL DEFAULT 'regular';

ALTER TABLE competition_registrations
    DROP CONSTRAINT IF EXISTS competition_registrations_division_check;

ALTER TABLE competition_registrations
    ADD CONSTRAINT competition_registrations_division_check
    CHECK (division IN ('regular', 'azhar', 'special_needs'));

CREATE INDEX IF NOT EXISTS ix_competition_registrations_leaderboard
    ON competition_registrations (season_id, category_id, division);

-- 3. Zero-PII Winners & Live Standings leaderboard helper
--    Never exposes email, phone, DOB, password hash, or national NRP code.
CREATE OR REPLACE FUNCTION nrp_get_winners_leaderboard(
    p_season_id BIGINT,
    p_category_id BIGINT,
    p_division VARCHAR DEFAULT 'all',
    p_limit INTEGER DEFAULT 50
)
RETURNS TABLE (
    source VARCHAR,
    rank_position INTEGER,
    user_id BIGINT,
    username VARCHAR,
    full_name VARCHAR,
    avatar_url TEXT,
    governorate_name VARCHAR,
    division VARCHAR,
    rank_tier VARCHAR,
    books_count INTEGER,
    prize_amount_egp INTEGER,
    winning_book_ids BIGINT[]
)
LANGUAGE plpgsql
STABLE
SECURITY DEFINER
SET search_path = public
AS $$
DECLARE
    v_div VARCHAR := LOWER(COALESCE(NULLIF(BTRIM(p_division), ''), 'all'));
    v_lim INTEGER := LEAST(GREATEST(COALESCE(p_limit, 50), 1), 100);
    v_has_official BOOLEAN;
BEGIN
    SELECT EXISTS (
        SELECT 1
        FROM competition_winners w
        LEFT JOIN competition_registrations r
            ON r.season_id = w.season_id AND r.user_id = w.user_id
        WHERE w.season_id = p_season_id
          AND (p_category_id IS NULL OR w.category_id = p_category_id)
          AND (v_div = 'all' OR COALESCE(r.division, 'regular') = v_div)
    ) INTO v_has_official;

    IF v_has_official THEN
        RETURN QUERY
        SELECT
            'official_winners'::VARCHAR AS source,
            ROW_NUMBER() OVER (ORDER BY w.rank_position ASC, w.prize_amount_egp DESC, w.user_id ASC)::INTEGER AS rank_position,
            u.id AS user_id,
            u.username,
            u.full_name,
            a.url::TEXT AS avatar_url,
            g.name AS governorate_name,
            COALESCE(r.division, 'regular')::VARCHAR AS division,
            w.rank_tier::VARCHAR AS rank_tier,
            GREATEST(
                COALESCE(cs.books_submitted_count, 0),
                COALESCE((SELECT COUNT(*)::INTEGER FROM competition_winner_books wb WHERE wb.winner_id = w.id), 0)
            )::INTEGER AS books_count,
            w.prize_amount_egp,
            COALESCE(
                (SELECT ARRAY_AGG(wb.book_id ORDER BY wb.display_order ASC)
                 FROM competition_winner_books wb WHERE wb.winner_id = w.id),
                ARRAY[]::BIGINT[]
            ) AS winning_book_ids
        FROM competition_winners w
        JOIN users u ON u.id = w.user_id AND u.is_active
        LEFT JOIN assets a ON a.id = u.profile_picture_id
        LEFT JOIN governorates_regions g ON g.id = w.governorate_id
        LEFT JOIN competition_registrations r
            ON r.season_id = w.season_id AND r.user_id = w.user_id
        LEFT JOIN competition_submissions cs
            ON cs.registration_id = r.id
        WHERE w.season_id = p_season_id
          AND (p_category_id IS NULL OR w.category_id = p_category_id)
          AND (v_div = 'all' OR COALESCE(r.division, 'regular') = v_div)
        ORDER BY w.rank_position ASC, w.prize_amount_egp DESC, w.user_id ASC
        LIMIT v_lim;
    ELSE
        RETURN QUERY
        WITH standings AS (
            SELECT
                u.id AS u_id,
                u.username AS u_username,
                u.full_name AS u_full_name,
                a.url::TEXT AS u_avatar,
                g.name AS g_name,
                r.division AS r_division,
                GREATEST(
                    COALESCE(cs.books_submitted_count, 0),
                    COALESCE((
                        SELECT COUNT(*)::INTEGER FROM user_books ub
                        WHERE ub.user_id = u.id AND NOT ub.is_deleted AND ub.read_status = 'finished'
                    ), 0)
                )::INTEGER AS b_count
            FROM competition_registrations r
            JOIN users u ON u.id = r.user_id AND u.is_active
            LEFT JOIN user_settings us ON us.user_id = u.id
            LEFT JOIN assets a ON a.id = u.profile_picture_id
            LEFT JOIN governorates_regions g ON g.id = r.governorate_id
            LEFT JOIN competition_submissions cs ON cs.registration_id = r.id
            WHERE r.season_id = p_season_id
              AND (p_category_id IS NULL OR r.category_id = p_category_id)
              AND (v_div = 'all' OR r.division = v_div)
              AND COALESCE(us.show_in_leaderboards, TRUE) = TRUE
        )
        SELECT
            'live_standings'::VARCHAR AS source,
            ROW_NUMBER() OVER (ORDER BY s.b_count DESC, s.u_id ASC)::INTEGER AS rank_position,
            s.u_id,
            s.u_username,
            s.u_full_name,
            s.u_avatar,
            s.g_name,
            s.r_division::VARCHAR,
            CASE
                WHEN s.b_count >= 100 THEN 'diamond'
                WHEN s.b_count >= 50  THEN 'gold'
                WHEN s.b_count >= 30  THEN 'silver'
                WHEN s.b_count >= 10  THEN 'bronze'
                ELSE 'beginner'
            END::VARCHAR AS rank_tier,
            s.b_count,
            0::INTEGER AS prize_amount_egp,
            ARRAY[]::BIGINT[] AS winning_book_ids
        FROM standings s
        ORDER BY s.b_count DESC, s.u_id ASC
        LIMIT v_lim;
    END IF;
END;
$$;

REVOKE ALL ON FUNCTION nrp_get_winners_leaderboard(BIGINT, BIGINT, VARCHAR, INTEGER) FROM PUBLIC;
GRANT EXECUTE ON FUNCTION nrp_get_winners_leaderboard(BIGINT, BIGINT, VARCHAR, INTEGER) TO nrp_app, nrp_readonly;
