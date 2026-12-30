-- ============================================================================
-- National Reading Project (NRP) — Home & Digital Library Hub Hardening
-- File: database/v5/012_home_and_library_hub.sql
-- Safe to re-run (idempotent).
--
-- Additions & Fixes:
--   1. categories: slug (UNIQUE), icon_asset_id, route_target (Knowledge Sections)
--   2. books: is_rising + partial trending/rising & filter indexes + v_books_catalog
--   3. book_clubs: cover_asset_id, is_featured, featured_from, featured_until
--   4. user_bookmarked_clubs (FORCE RLS) + nrp_get_club_sample_avatars (zero-PII)
--   5. competition_prizes (Ranks 1..20; seeds Ranks 1..5 for Season 4 nrp-s4)
--   6. governorate_rank_snapshots (rank trend deltas; seeds baseline snapshot)
--   7. Safe dedup of duplicate seed book id=24 ("The Days") while preserving
--      user comments by repointing them to canonical id=5 ("The Days (Al-Ayyam)")
--   8. Idempotent seed of 1 featured reading club (`نادي تاريخ مصر الحديث`)
-- ============================================================================

-- 1. Categories navigation metadata (Knowledge Sections slugs & route targets)
ALTER TABLE categories
    ADD COLUMN IF NOT EXISTS slug VARCHAR(80),
    ADD COLUMN IF NOT EXISTS icon_asset_id BIGINT
        REFERENCES assets(id) ON DELETE SET NULL ON UPDATE CASCADE,
    ADD COLUMN IF NOT EXISTS route_target VARCHAR(100);

UPDATE categories SET
    slug = COALESCE(slug, CASE id
        WHEN 1  THEN 'literature'
        WHEN 2  THEN 'philosophy'
        WHEN 3  THEN 'history'
        WHEN 4  THEN 'science'
        WHEN 5  THEN 'poetry'
        WHEN 6  THEN 'theatre-and-art'
        WHEN 7  THEN 'biography'
        WHEN 8  THEN 'historical-memoirs'
        WHEN 9  THEN 'civilizational-heritage'
        WHEN 10 THEN 'general-knowledge'
        WHEN 11 THEN 'personal-development'
        WHEN 12 THEN 'religion'
        WHEN 19 THEN 'pure-sciences'
        WHEN 20 THEN 'applied-sciences'
        WHEN 21 THEN 'religion-jurisprudence'
        WHEN 22 THEN 'economics-business'
        WHEN 23 THEN 'law-politics'
        WHEN 24 THEN 'health-medicine'
        WHEN 25 THEN 'environment-nature'
        WHEN 26 THEN 'children'
        ELSE LOWER(REGEXP_REPLACE(TRIM(name), '[^a-zA-Z0-9]+', '-', 'g')) || '-' || id::TEXT
    END),
    route_target = COALESCE(route_target, CASE id
        WHEN 1  THEN '/sections/literature'
        WHEN 2  THEN '/sections/philosophy'
        WHEN 3  THEN '/sections/history'
        WHEN 4  THEN '/sections/science'
        WHEN 5  THEN '/sections/poetry'
        WHEN 6  THEN '/sections/theatre-and-art'
        WHEN 7  THEN '/sections/biography'
        WHEN 12 THEN '/sections/religion'
        WHEN 21 THEN '/sections/religion'
        WHEN 19 THEN '/sections/science'
        WHEN 20 THEN '/sections/science'
        WHEN 24 THEN '/sections/science'
        WHEN 25 THEN '/sections/science'
        WHEN 26 THEN '/sections/children'
        ELSE '/sections/library'
    END)
WHERE slug IS NULL OR route_target IS NULL;

-- Ensure any custom rows without a slug still receive a unique slug
UPDATE categories
SET slug = 'cat-' || id::TEXT
WHERE slug IS NULL OR BTRIM(slug) = '';

ALTER TABLE categories
    ALTER COLUMN slug SET NOT NULL;

CREATE UNIQUE INDEX IF NOT EXISTS ux_categories_slug
    ON categories (slug);

-- 2. Books rising badge + library filtering indexes
ALTER TABLE books
    ADD COLUMN IF NOT EXISTS is_rising BOOLEAN NOT NULL DEFAULT FALSE;

CREATE INDEX IF NOT EXISTS ix_books_trending_rising
    ON books (priority DESC, read_count DESC)
    WHERE NOT is_deleted AND approval_status = 'approved' AND (is_trending OR is_rising);

CREATE INDEX IF NOT EXISTS ix_books_approval_lang_year
    ON books (approval_status, language, published_year)
    WHERE NOT is_deleted;

CREATE OR REPLACE VIEW v_books_catalog AS
SELECT b.id,
    b.title,
    b.isbn,
    a.name AS author_name,
    cov.url AS cover_url,
    b.publisher,
    b.published_year,
    b.language,
    b.is_rtl,
    b.average_rating,
    b.page_count,
    b.estimated_hours,
    b.difficulty_level,
    b.priority,
    b.read_count,
    b.is_trending,
    COALESCE(cats.category_names, ARRAY[]::text[]::character varying[]) AS categories,
    b.created_at,
    b.updated_at,
    b.is_rising
FROM books b
LEFT JOIN authors a ON a.id = b.author_id
LEFT JOIN assets cov ON cov.id = b.cover_asset_id
LEFT JOIN LATERAL (
    SELECT array_agg(c.name ORDER BY bc.sort_order, c.priority DESC, c.name) AS category_names
    FROM book_categories bc
    JOIN categories c ON c.id = bc.category_id
    WHERE bc.book_id = b.id AND c.is_visible
) cats ON TRUE
WHERE NOT b.is_deleted AND b.approval_status::text = 'approved'::text;

-- 3. Featured book clubs metadata
ALTER TABLE book_clubs
    ADD COLUMN IF NOT EXISTS cover_asset_id BIGINT
        REFERENCES assets(id) ON DELETE SET NULL ON UPDATE CASCADE,
    ADD COLUMN IF NOT EXISTS is_featured BOOLEAN NOT NULL DEFAULT FALSE,
    ADD COLUMN IF NOT EXISTS featured_from TIMESTAMPTZ,
    ADD COLUMN IF NOT EXISTS featured_until TIMESTAMPTZ;

CREATE INDEX IF NOT EXISTS ix_book_clubs_featured
    ON book_clubs (is_featured, member_count DESC)
    WHERE is_featured = TRUE;

-- 4. Bookmarked reading clubs (FORCE RLS)
CREATE TABLE IF NOT EXISTS user_bookmarked_clubs (
    user_id BIGINT NOT NULL REFERENCES users(id) ON DELETE CASCADE ON UPDATE CASCADE,
    club_id BIGINT NOT NULL REFERENCES book_clubs(id) ON DELETE CASCADE ON UPDATE CASCADE,
    created_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    PRIMARY KEY (user_id, club_id)
);

CREATE INDEX IF NOT EXISTS ix_user_bookmarked_clubs_club_id
    ON user_bookmarked_clubs (club_id);

ALTER TABLE user_bookmarked_clubs ENABLE ROW LEVEL SECURITY;
ALTER TABLE user_bookmarked_clubs FORCE ROW LEVEL SECURITY;

DROP POLICY IF EXISTS p_user_bookmarked_clubs_owner_or_staff ON user_bookmarked_clubs;
CREATE POLICY p_user_bookmarked_clubs_owner_or_staff ON user_bookmarked_clubs
    FOR ALL TO nrp_app
    USING (user_id = nrp_current_user_id() OR nrp_is_staff())
    WITH CHECK (user_id = nrp_current_user_id() OR nrp_is_staff());

GRANT SELECT, INSERT, DELETE ON user_bookmarked_clubs TO nrp_app;
GRANT SELECT ON user_bookmarked_clubs TO nrp_readonly;

-- Zero-PII helper returning public avatar URLs for active members of a book club
CREATE OR REPLACE FUNCTION nrp_get_club_sample_avatars(
    p_club_id BIGINT,
    p_limit INTEGER DEFAULT 5
)
RETURNS TABLE (
    user_id BIGINT,
    avatar_url TEXT
)
LANGUAGE sql
STABLE
SECURITY DEFINER
SET search_path = public
AS $$
    SELECT ucm.user_id, a.url::TEXT
    FROM user_club_memberships ucm
    JOIN users u ON u.id = ucm.user_id AND u.is_active
    LEFT JOIN assets a ON a.id = u.profile_picture_id
    WHERE ucm.club_id = p_club_id
      AND ucm.is_active
      AND a.url IS NOT NULL
      AND BTRIM(a.url) <> ''
    ORDER BY ucm.joined_at DESC, ucm.user_id ASC
    LIMIT LEAST(GREATEST(COALESCE(p_limit, 5), 1), 20);
$$;

REVOKE ALL ON FUNCTION nrp_get_club_sample_avatars(BIGINT, INTEGER) FROM PUBLIC;
GRANT EXECUTE ON FUNCTION nrp_get_club_sample_avatars(BIGINT, INTEGER) TO nrp_app, nrp_readonly;

-- 5. DB-driven competition prizes (Ranks 1..20; supports podium Ranks 1..5)
CREATE TABLE IF NOT EXISTS competition_prizes (
    id BIGINT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    season_id BIGINT NOT NULL REFERENCES competition_seasons(id) ON DELETE CASCADE ON UPDATE CASCADE,
    category_id BIGINT NOT NULL REFERENCES competition_categories(id) ON DELETE CASCADE ON UPDATE CASCADE,
    rank_position SMALLINT NOT NULL CHECK (rank_position BETWEEN 1 AND 20),
    tier_label VARCHAR(40) NOT NULL CHECK (tier_label IN ('diamond', 'gold', 'silver', 'honorable')),
    required_books INTEGER NOT NULL CHECK (required_books >= 1),
    prize_egp INTEGER NOT NULL CHECK (prize_egp >= 0),
    created_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    UNIQUE (season_id, category_id, rank_position)
);

CREATE INDEX IF NOT EXISTS ix_competition_prizes_season_cat
    ON competition_prizes (season_id, category_id, rank_position);

ALTER TABLE competition_prizes ENABLE ROW LEVEL SECURITY;
ALTER TABLE competition_prizes FORCE ROW LEVEL SECURITY;

DROP POLICY IF EXISTS p_competition_prizes_read ON competition_prizes;
CREATE POLICY p_competition_prizes_read ON competition_prizes
    FOR SELECT TO nrp_app, nrp_readonly
    USING (TRUE);

DROP POLICY IF EXISTS p_competition_prizes_write ON competition_prizes;
CREATE POLICY p_competition_prizes_write ON competition_prizes
    FOR ALL TO nrp_app
    USING (nrp_is_staff())
    WITH CHECK (nrp_is_staff());

GRANT SELECT, INSERT, UPDATE, DELETE ON competition_prizes TO nrp_app;
GRANT SELECT ON competition_prizes TO nrp_readonly;

-- Seed Ranks 1..5 for Season 4 (nrp-s4) driven by competition_quotas
INSERT INTO competition_prizes (season_id, category_id, rank_position, tier_label, required_books, prize_egp)
SELECT
    s.id,
    c.id,
    p.rank_position,
    p.tier_label,
    COALESCE(q.required_books_count, CASE WHEN c.code IN ('diamond_reader', 'enlightened_institution') THEN 50 ELSE 30 END),
    p.prize_egp
FROM competition_seasons s
CROSS JOIN competition_categories c
LEFT JOIN competition_quotas q ON q.season_id = s.id AND q.category_id = c.id
CROSS JOIN (VALUES
    (1::SMALLINT, 'diamond',   1000000),
    (2::SMALLINT, 'gold',       500000),
    (3::SMALLINT, 'silver',     250000),
    (4::SMALLINT, 'honorable',  100000),
    (5::SMALLINT, 'honorable',   50000)
) AS p(rank_position, tier_label, prize_egp)
WHERE s.code = 'nrp-s4'
ON CONFLICT (season_id, category_id, rank_position) DO NOTHING;

-- 6. Governorate rank snapshots (for server-computed trend arrows & delta)
CREATE TABLE IF NOT EXISTS governorate_rank_snapshots (
    snapshot_date DATE NOT NULL,
    season_id BIGINT NOT NULL REFERENCES competition_seasons(id) ON DELETE CASCADE ON UPDATE CASCADE,
    governorate_id BIGINT NOT NULL REFERENCES governorates_regions(id) ON DELETE CASCADE ON UPDATE CASCADE,
    rank_position SMALLINT NOT NULL CHECK (rank_position >= 1),
    total_books_submitted INTEGER NOT NULL DEFAULT 0 CHECK (total_books_submitted >= 0),
    total_participants INTEGER NOT NULL DEFAULT 0 CHECK (total_participants >= 0),
    PRIMARY KEY (snapshot_date, season_id, governorate_id)
);

CREATE INDEX IF NOT EXISTS ix_gov_rank_snapshots_lookup
    ON governorate_rank_snapshots (season_id, governorate_id, snapshot_date DESC);

ALTER TABLE governorate_rank_snapshots ENABLE ROW LEVEL SECURITY;
ALTER TABLE governorate_rank_snapshots FORCE ROW LEVEL SECURITY;

DROP POLICY IF EXISTS p_gov_rank_snapshots_read ON governorate_rank_snapshots;
CREATE POLICY p_gov_rank_snapshots_read ON governorate_rank_snapshots
    FOR SELECT TO nrp_app, nrp_readonly
    USING (TRUE);

DROP POLICY IF EXISTS p_gov_rank_snapshots_write ON governorate_rank_snapshots;
CREATE POLICY p_gov_rank_snapshots_write ON governorate_rank_snapshots
    FOR ALL TO nrp_app
    USING (nrp_is_staff())
    WITH CHECK (nrp_is_staff());

GRANT SELECT, INSERT, UPDATE, DELETE ON governorate_rank_snapshots TO nrp_app;
GRANT SELECT ON governorate_rank_snapshots TO nrp_readonly;

INSERT INTO governorate_rank_snapshots (snapshot_date, season_id, governorate_id, rank_position, total_books_submitted, total_participants)
SELECT
    CURRENT_DATE,
    s.id,
    g.id,
    ROW_NUMBER() OVER (
        ORDER BY COALESCE(p.books_submitted_total, 0) DESC,
                 COALESCE(p.registered_participants, 0) DESC,
                 g.name ASC
    )::SMALLINT,
    COALESCE(p.books_submitted_total, 0)::INTEGER,
    COALESCE(p.registered_participants, 0)::INTEGER
FROM competition_seasons s
CROSS JOIN governorates_regions g
LEFT JOIN mv_governorate_competition_performance p ON p.governorate_id = g.id
WHERE s.code = 'nrp-s4'
ON CONFLICT (snapshot_date, season_id, governorate_id) DO NOTHING;

-- 7. Safely deduplicate seed book id=24 ("The Days") -> canonical id=5 ("The Days (Al-Ayyam)")
DO $$
BEGIN
    IF EXISTS (SELECT 1 FROM books WHERE id = 24 AND title = 'The Days')
       AND EXISTS (SELECT 1 FROM books WHERE id = 5 AND title = 'The Days (Al-Ayyam)') THEN
        -- Preserve any user comments by repointing to canonical book id=5
        UPDATE book_comments SET book_id = 5 WHERE book_id = 24;

        IF (
            (SELECT COUNT(*) FROM ai_interview_sessions WHERE book_id = 24) +
            (SELECT COUNT(*) FROM ai_messages WHERE book_id = 24) +
            (SELECT COUNT(*) FROM ai_recommendations WHERE recommended_book_id = 24) +
            (SELECT COUNT(*) FROM analytics_events WHERE book_id = 24) +
            (SELECT COUNT(*) FROM book_clubs WHERE current_book_id = 24) +
            (SELECT COUNT(*) FROM book_comments WHERE book_id = 24) +
            (SELECT COUNT(*) FROM book_external_sync WHERE book_id = 24) +
            (SELECT COUNT(*) FROM book_submissions WHERE book_id = 24) +
            (SELECT COUNT(*) FROM club_sessions WHERE book_id = 24) +
            (SELECT COUNT(*) FROM community_posts WHERE book_id = 24) +
            (SELECT COUNT(*) FROM competition_winner_books WHERE book_id = 24) +
            (SELECT COUNT(*) FROM poll_options WHERE book_id = 24) +
            (SELECT COUNT(*) FROM quotes WHERE book_id = 24) +
            (SELECT COUNT(*) FROM recommendation_logs WHERE book_id = 24) +
            (SELECT COUNT(*) FROM reviews WHERE book_id = 24) +
            (SELECT COUNT(*) FROM social_shares WHERE book_id = 24) +
            (SELECT COUNT(*) FROM user_books WHERE book_id = 24) +
            (SELECT COUNT(*) FROM user_favorite_books WHERE book_id = 24)
        ) = 0 THEN
            DELETE FROM book_categories WHERE book_id = 24;
            DELETE FROM books WHERE id = 24 AND title = 'The Days';
        END IF;
    END IF;
END
$$;

-- 8. Seed 1 featured reading club (نادي تاريخ مصر الحديث) when a user exists
DO $$
DECLARE
    v_owner_id BIGINT;
    v_comm_id BIGINT;
    v_book_id BIGINT;
BEGIN
    SELECT id INTO v_owner_id
    FROM users
    WHERE is_active
    ORDER BY CASE WHEN user_type = 'admin' THEN 0 ELSE 1 END, id ASC
    LIMIT 1;

    IF v_owner_id IS NULL THEN
        RETURN;
    END IF;

    SELECT id INTO v_comm_id
    FROM communities
    WHERE name = 'مجتمع التاريخ المصري الحديث'
    LIMIT 1;

    IF v_comm_id IS NULL THEN
        INSERT INTO communities (linked_category_id, name, description, owner_id, join_requirement, restricted_to_linked_category, is_active, created_at, updated_at)
        VALUES (
            (SELECT id FROM categories WHERE slug = 'history' LIMIT 1),
            'مجتمع التاريخ المصري الحديث',
            'مساحة نقاشية لعشاق التاريخ والتراث المصري الحديث',
            v_owner_id,
            'open',
            FALSE,
            TRUE,
            NOW(),
            NOW()
        )
        RETURNING id INTO v_comm_id;
    END IF;

    SELECT id INTO v_book_id
    FROM books
    WHERE NOT is_deleted AND approval_status = 'approved' AND id = 11
    LIMIT 1;

    IF NOT EXISTS (SELECT 1 FROM book_clubs WHERE name = 'نادي تاريخ مصر الحديث') THEN
        INSERT INTO book_clubs (
            community_id, name, description, start_date, end_date,
            meeting_frequency, current_book_id, is_featured, featured_from, featured_until,
            created_at, updated_at
        )
        VALUES (
            v_comm_id,
            'نادي تاريخ مصر الحديث',
            'رحلة شيقة في عبق الماضي واستكشاف أهم محطات التاريخ المصري الحديث',
            CURRENT_DATE,
            CURRENT_DATE + 90,
            'weekly',
            v_book_id,
            TRUE,
            NOW() - INTERVAL '1 day',
            NOW() + INTERVAL '30 days',
            NOW(),
            NOW()
        );
    END IF;
END
$$;
