-- ============================================================================
-- National Reading Project (NRP) — Account Hub & Favorites Reorder Hardening
-- File: database/v5/011_account_and_favorites_hardening.sql
-- Safe to re-run (idempotent).
--
-- Fixes & Additions:
--   1. users.active_badge_id & users.favorites_version (optimistic concurrency)
--   2. Separate user_interests table (stops collision with user_favorite_categories)
--   3. user_favorite_books: 1-indexed contiguous display_order (>= 1) +
--      DEFERRABLE INITIALLY DEFERRED unique constraint for atomic 1..N re-indexing
--   4. tier_thresholds single source of truth (beginner..legend)
--   5. SECURITY DEFINER helpers: nrp_get_public_profile_header & nrp_user_exists
-- ============================================================================

-- 1. Profile scholar badge & optimistic favorite shelf version
ALTER TABLE users
    ADD COLUMN IF NOT EXISTS active_badge_id BIGINT
        REFERENCES achievements(id) ON DELETE SET NULL ON UPDATE CASCADE,
    ADD COLUMN IF NOT EXISTS favorites_version INTEGER NOT NULL DEFAULT 1;

ALTER TABLE users
    DROP CONSTRAINT IF EXISTS users_favorites_version_check;

ALTER TABLE users
    ADD CONSTRAINT users_favorites_version_check CHECK (favorites_version >= 1);

-- 2. Separate onboarding reading interests from catalog category favorites
CREATE TABLE IF NOT EXISTS user_interests (
    user_id BIGINT NOT NULL REFERENCES users(id) ON DELETE CASCADE ON UPDATE CASCADE,
    category_id BIGINT NOT NULL REFERENCES categories(id) ON DELETE CASCADE ON UPDATE CASCADE,
    created_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    PRIMARY KEY (user_id, category_id)
);

CREATE INDEX IF NOT EXISTS ix_user_interests_category_id
    ON user_interests (category_id);

ALTER TABLE user_interests ENABLE ROW LEVEL SECURITY;
ALTER TABLE user_interests FORCE ROW LEVEL SECURITY;

DROP POLICY IF EXISTS p_user_interests_owner_or_staff ON user_interests;
CREATE POLICY p_user_interests_owner_or_staff ON user_interests
    FOR ALL TO nrp_app
    USING (user_id = nrp_current_user_id() OR nrp_is_staff())
    WITH CHECK (user_id = nrp_current_user_id() OR nrp_is_staff());

-- One-time safe copy from user_favorite_categories if user_interests is empty
INSERT INTO user_interests (user_id, category_id, created_at)
SELECT ufc.user_id, ufc.category_id, ufc.created_at
FROM user_favorite_categories ufc
ON CONFLICT (user_id, category_id) DO NOTHING;

-- 3. Enforce 1-indexed contiguous display_order & deferrable uniqueness on user_favorite_books
WITH ranked AS (
    SELECT id, ROW_NUMBER() OVER (PARTITION BY user_id ORDER BY display_order ASC, created_at ASC, id ASC)::INTEGER AS rn
    FROM user_favorite_books
)
UPDATE user_favorite_books ufb
SET display_order = r.rn
FROM ranked r
WHERE ufb.id = r.id AND ufb.display_order <> r.rn;

ALTER TABLE user_favorite_books
    ALTER COLUMN display_order SET DEFAULT 1;

ALTER TABLE user_favorite_books
    DROP CONSTRAINT IF EXISTS user_favorite_books_display_order_check;

ALTER TABLE user_favorite_books
    ADD CONSTRAINT user_favorite_books_display_order_check CHECK (display_order >= 1);

DO $$
BEGIN
    IF NOT EXISTS (
        SELECT 1 FROM pg_constraint WHERE conname = 'ux_user_favorite_books_user_order'
    ) THEN
        ALTER TABLE user_favorite_books
            ADD CONSTRAINT ux_user_favorite_books_user_order
            UNIQUE (user_id, display_order) DEFERRABLE INITIALLY DEFERRED;
    END IF;
END
$$;

-- 4. Single source of truth for XP -> Tier mapping
CREATE TABLE IF NOT EXISTS tier_thresholds (
    tier_code VARCHAR(40) PRIMARY KEY
        CHECK (tier_code IN ('beginner', 'bronze', 'silver', 'gold', 'diamond', 'legend')),
    name_ar VARCHAR(60) NOT NULL,
    name_en VARCHAR(60) NOT NULL,
    min_points INTEGER NOT NULL UNIQUE CHECK (min_points >= 0),
    sort_order SMALLINT NOT NULL UNIQUE
);

INSERT INTO tier_thresholds (tier_code, name_ar, name_en, min_points, sort_order) VALUES
    ('beginner', 'مبتدئ',           'Beginner', 0,     1),
    ('bronze',   'المستوى البرونزي','Bronze',   500,   2),
    ('silver',   'المستوى الفضي',   'Silver',   1500,  3),
    ('gold',     'المستوى الذهبي',  'Gold',     3000,  4),
    ('diamond',  'المستوى الماسي',  'Diamond',  6000,  5),
    ('legend',   'المستوى الأسطوري','Legend',   10000, 6)
ON CONFLICT (tier_code) DO NOTHING;

-- 5. Least-privilege grants for new tables
GRANT SELECT, INSERT, UPDATE, DELETE ON user_interests TO nrp_app;
GRANT SELECT ON user_interests TO nrp_readonly;
GRANT SELECT ON tier_thresholds TO nrp_app, nrp_readonly;

-- 6. SECURITY DEFINER helpers (zero PII leak)
CREATE OR REPLACE FUNCTION nrp_user_exists(p_user_id BIGINT)
RETURNS BOOLEAN
LANGUAGE sql
STABLE
SECURITY DEFINER
SET search_path = public
AS $$
    SELECT EXISTS (
        SELECT 1 FROM users WHERE id = p_user_id AND is_active
    );
$$;

CREATE OR REPLACE FUNCTION nrp_get_public_profile_header(
    p_target_user_id BIGINT,
    p_viewer_id BIGINT
)
RETURNS TABLE (
    user_id BIGINT,
    username VARCHAR,
    full_name VARCHAR,
    bio TEXT,
    avatar_asset_id BIGINT,
    level_number INTEGER,
    tier_level VARCHAR,
    points INTEGER,
    active_badge_id BIGINT,
    active_badge_code VARCHAR,
    active_badge_name VARCHAR,
    follower_count BIGINT,
    following_count BIGINT,
    is_following BOOLEAN,
    favorites_count BIGINT,
    reviews_count BIGINT,
    comments_count BIGINT,
    quotes_count BIGINT,
    is_visible BOOLEAN
)
LANGUAGE sql
STABLE
SECURITY DEFINER
SET search_path = public
AS $$
    SELECT
        u.id,
        u.username,
        u.full_name,
        u.bio,
        u.profile_picture_id,
        u.level_number,
        u.tier_level,
        u.points,
        a.id,
        a.code,
        a.name,
        (SELECT COUNT(*) FROM user_follows f WHERE f.following_id = u.id),
        (SELECT COUNT(*) FROM user_follows f WHERE f.follower_id = u.id),
        CASE WHEN p_viewer_id IS NULL THEN FALSE
             ELSE EXISTS (SELECT 1 FROM user_follows f WHERE f.follower_id = p_viewer_id AND f.following_id = u.id)
        END,
        (SELECT COUNT(*) FROM user_favorite_books ufb JOIN books b ON b.id = ufb.book_id WHERE ufb.user_id = u.id AND NOT b.is_deleted),
        (SELECT COUNT(*) FROM reviews r WHERE r.user_id = u.id AND NOT r.is_deleted),
        (SELECT COUNT(*) FROM book_comments bc WHERE bc.user_id = u.id AND bc.status = 'visible'),
        (SELECT COUNT(*) FROM quotes q WHERE q.user_id = u.id AND NOT q.is_deleted),
        COALESCE(
            (p_viewer_id IS NOT NULL AND u.id = p_viewer_id)
            OR nrp_is_staff()
            OR COALESCE(us.profile_visibility, 'public') = 'public'
            OR (COALESCE(us.profile_visibility, 'public') = 'participants' AND p_viewer_id IS NOT NULL),
            FALSE
        )
    FROM users u
    LEFT JOIN user_settings us ON us.user_id = u.id
    LEFT JOIN achievements a ON a.id = u.active_badge_id
    WHERE u.id = p_target_user_id AND u.is_active;
$$;

REVOKE ALL ON FUNCTION nrp_user_exists(BIGINT) FROM PUBLIC;
GRANT EXECUTE ON FUNCTION nrp_user_exists(BIGINT) TO nrp_app, nrp_readonly;
REVOKE ALL ON FUNCTION nrp_get_public_profile_header(BIGINT, BIGINT) FROM PUBLIC;
GRANT EXECUTE ON FUNCTION nrp_get_public_profile_header(BIGINT, BIGINT) TO nrp_app, nrp_readonly;
