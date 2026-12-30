-- ============================================================================
-- National Reading Project (NRP) — Book Detail, New Post Composer & Thread Hub
-- File: database/v5/013_book_detail_and_posts_hub.sql
-- Safe to re-run (idempotent).
--
-- Additions & Security Hardening:
--   1. books.historical_context (populates "السياق التاريخي" card on Book Detail)
--   2. community_posts: visibility, mood_tag, attachment_asset_id, link_url,
--      is_trending + feed index + tightened visibility-aware SELECT RLS policy
--   3. Zero-PII SECURITY DEFINER helpers:
--      - nrp_get_public_author_cards(BIGINT[])
--      - nrp_get_share_counts(VARCHAR, BIGINT[])
-- ============================================================================

-- 1. Historical context for Book Detail (`السياق التاريخي`)
ALTER TABLE books
    ADD COLUMN IF NOT EXISTS historical_context TEXT;

UPDATE books
SET historical_context = 'نُشرت الأجزاء الأولى من كتاب "الأيام" في أواخر العشرينيات من القرن العشرين، وهي فترة شهدت تحولات ثقافية وسياسية كبرى في مصر، مع تصاعد الحركات الوطنية والتوجه نحو التحديث في التعليم والمجتمع والصدام بين الأصالة والمعاصرة.'
WHERE id = 5
  AND title = 'The Days (Al-Ayyam)'
  AND historical_context IS NULL;

-- 2. New Post Composer & Trending Discussion columns on community_posts
ALTER TABLE community_posts
    ADD COLUMN IF NOT EXISTS visibility VARCHAR(20) NOT NULL DEFAULT 'public',
    ADD COLUMN IF NOT EXISTS mood_tag VARCHAR(40),
    ADD COLUMN IF NOT EXISTS attachment_asset_id BIGINT
        REFERENCES assets(id) ON DELETE SET NULL ON UPDATE CASCADE,
    ADD COLUMN IF NOT EXISTS link_url VARCHAR(500),
    ADD COLUMN IF NOT EXISTS is_trending BOOLEAN NOT NULL DEFAULT FALSE;

ALTER TABLE community_posts
    DROP CONSTRAINT IF EXISTS community_posts_visibility_check;
ALTER TABLE community_posts
    ADD CONSTRAINT community_posts_visibility_check
    CHECK (visibility IN ('public', 'community', 'followers', 'private'));

ALTER TABLE community_posts
    DROP CONSTRAINT IF EXISTS community_posts_mood_tag_check;
ALTER TABLE community_posts
    ADD CONSTRAINT community_posts_mood_tag_check
    CHECK (mood_tag IS NULL OR mood_tag IN ('inspiring', 'thought_provoking', 'moving', 'academic', 'entertaining', 'challenging'));

CREATE INDEX IF NOT EXISTS ix_community_posts_feed_visibility
    ON community_posts (community_id, visibility, created_at DESC)
    WHERE NOT is_deleted AND is_approved;

-- Enforce visibility rules directly at PostgreSQL RLS layer
DROP POLICY IF EXISTS p_community_posts_read ON community_posts;
CREATE POLICY p_community_posts_read ON community_posts
    FOR SELECT TO nrp_app
    USING (
        (user_id = nrp_current_user_id())
        OR nrp_is_staff()
        OR (
            NOT is_deleted
            AND is_approved
            AND (
                visibility = 'public'
                OR (
                    visibility = 'community'
                    AND nrp_current_user_id() IS NOT NULL
                    AND EXISTS (
                        SELECT 1 FROM community_members cm
                        WHERE cm.community_id = community_posts.community_id
                          AND cm.user_id = nrp_current_user_id()
                          AND cm.status = 'active'
                    )
                )
                OR (
                    visibility = 'followers'
                    AND nrp_current_user_id() IS NOT NULL
                    AND EXISTS (
                        SELECT 1 FROM user_follows f
                        WHERE f.follower_id = nrp_current_user_id()
                          AND f.following_id = community_posts.user_id
                    )
                )
            )
        )
    );

-- 3. Zero-PII author card helper for reviews, posts, and comment threads
--    Never exposes email, phone, DOB, password hash, or national NRP code.
CREATE OR REPLACE FUNCTION nrp_get_public_author_cards(p_user_ids BIGINT[])
RETURNS TABLE (
    user_id BIGINT,
    username VARCHAR,
    full_name VARCHAR,
    avatar_url TEXT,
    governorate_name VARCHAR,
    educational_stage VARCHAR,
    category_name_ar VARCHAR
)
LANGUAGE sql
STABLE
SECURITY DEFINER
SET search_path = public
AS $$
    SELECT
        u.id AS user_id,
        u.username,
        u.full_name,
        a.url::TEXT AS avatar_url,
        g.name AS governorate_name,
        u.educational_stage,
        reg.category_name_ar
    FROM users u
    LEFT JOIN assets a ON a.id = u.profile_picture_id
    LEFT JOIN governorates_regions g ON g.id = u.primary_governorate_id
    LEFT JOIN LATERAL (
        SELECT cc.name_ar AS category_name_ar
        FROM competition_registrations cr
        JOIN competition_categories cc ON cc.id = cr.category_id
        WHERE cr.user_id = u.id
        ORDER BY cr.registered_at DESC
        LIMIT 1
    ) reg ON TRUE
    WHERE u.id = ANY(p_user_ids);
$$;

REVOKE ALL ON FUNCTION nrp_get_public_author_cards(BIGINT[]) FROM PUBLIC;
GRANT EXECUTE ON FUNCTION nrp_get_public_author_cards(BIGINT[]) TO nrp_app, nrp_readonly;

-- 4. Zero-PII aggregate share counts helper (bypasses owner-only RLS on social_shares)
CREATE OR REPLACE FUNCTION nrp_get_share_counts(
    p_share_type VARCHAR,
    p_target_ids BIGINT[]
)
RETURNS TABLE (
    target_id BIGINT,
    share_count BIGINT
)
LANGUAGE sql
STABLE
SECURITY DEFINER
SET search_path = public
AS $$
    SELECT
        CASE
            WHEN p_share_type = 'post' THEN s.post_id
            WHEN p_share_type = 'book' THEN s.book_id
            WHEN p_share_type = 'quote' THEN s.quote_id
            ELSE NULL
        END AS target_id,
        COUNT(*)::BIGINT AS share_count
    FROM social_shares s
    WHERE s.share_type = p_share_type
      AND (
          (p_share_type = 'post' AND s.post_id = ANY(p_target_ids))
          OR (p_share_type = 'book' AND s.book_id = ANY(p_target_ids))
          OR (p_share_type = 'quote' AND s.quote_id = ANY(p_target_ids))
      )
    GROUP BY 1;
$$;

REVOKE ALL ON FUNCTION nrp_get_share_counts(VARCHAR, BIGINT[]) FROM PUBLIC;
GRANT EXECUTE ON FUNCTION nrp_get_share_counts(VARCHAR, BIGINT[]) TO nrp_app, nrp_readonly;
