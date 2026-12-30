-- ============================================================================
-- National Reading Project (NRP) — Knowledge Sections, Community Hub & Chat
-- File: database/v5/015_sections_and_community_hub.sql
-- Safe to re-run (idempotent).
--
-- Additions:
--   1. categories: hero_subtitle_ar, hero_image_asset_id, accent_color (9 Sections)
--   2. communities: cover_asset_id, accent_color, current_topic, pinned_book_id
--   3. quote_likes (FORCE RLS) + atomic trg_quote_likes_count trigger
--   4. community_messages + community_message_reactions (FORCE RLS)
--   5. Zero-PII SECURITY DEFINER helpers:
--      - nrp_get_weekly_champions(DATE, INT)
--      - nrp_get_community_sample_avatars(BIGINT, INT)
--      - nrp_get_pinned_book_completion(BIGINT, BIGINT)
--   6. Idempotent starter communities (all 9 Knowledge Sections) & starter quotes
-- ============================================================================

-- 1. Knowledge Section hero metadata on categories
ALTER TABLE categories
    ADD COLUMN IF NOT EXISTS hero_subtitle_ar VARCHAR(200),
    ADD COLUMN IF NOT EXISTS hero_image_asset_id BIGINT
        REFERENCES assets(id) ON DELETE SET NULL ON UPDATE CASCADE,
    ADD COLUMN IF NOT EXISTS accent_color VARCHAR(20) NOT NULL DEFAULT 'teal';

UPDATE categories SET
    hero_subtitle_ar = COALESCE(hero_subtitle_ar, CASE slug
        WHEN 'literature'      THEN 'اكتشف روائع الأدب العربي والعالمي والروايات الخالدة'
        WHEN 'history'         THEN 'استكشف تاريخ الأمم والحضارات وتوقف على أخبار الأقدمين'
        WHEN 'religion'        THEN 'اكتشف كتباً في الدين والسيرة والفقه والفكر الإسلامي'
        WHEN 'philosophy'      THEN 'رحلة في عوالم الفكر والفلسفة وعلم النفس الإنساني'
        WHEN 'poetry'          THEN 'دواوين الشعر العربي الفصيح والأدب الشعري الأصيل'
        WHEN 'science'         THEN 'اكتشف كتب العلوم والمعرفة والطب والفلك والتقنية'
        WHEN 'biography'       THEN 'تعرّف على حياة المفكرين والملهمين والسير الذاتية'
        WHEN 'children'        THEN 'قصص ومجموعات منتقاة لتنشئة الصغار على حب القراءة'
        WHEN 'theatre-and-art' THEN 'مسرحيات وفنون تشكيلية وأدائية تثري الذوق والخيال'
        ELSE description
    END),
    accent_color = CASE slug
        WHEN 'literature'      THEN 'purple'
        WHEN 'history'         THEN 'amber'
        WHEN 'religion'        THEN 'gold'
        WHEN 'philosophy'      THEN 'teal'
        WHEN 'poetry'          THEN 'amber'
        WHEN 'science'         THEN 'cyan'
        WHEN 'biography'       THEN 'amber'
        WHEN 'children'        THEN 'orange'
        WHEN 'theatre-and-art' THEN 'pink'
        ELSE accent_color
    END
WHERE slug IN (
    'literature', 'history', 'religion', 'philosophy', 'poetry',
    'science', 'biography', 'children', 'theatre-and-art'
);

-- 2. Communities hub & pinned Book of the Month metadata
ALTER TABLE communities
    ADD COLUMN IF NOT EXISTS cover_asset_id BIGINT
        REFERENCES assets(id) ON DELETE SET NULL ON UPDATE CASCADE,
    ADD COLUMN IF NOT EXISTS accent_color VARCHAR(20) NOT NULL DEFAULT 'teal',
    ADD COLUMN IF NOT EXISTS current_topic VARCHAR(160),
    ADD COLUMN IF NOT EXISTS pinned_book_id BIGINT
        REFERENCES books(id) ON DELETE SET NULL ON UPDATE CASCADE;

-- 3. Quote likes + atomic counter trigger
CREATE TABLE IF NOT EXISTS quote_likes (
    quote_id BIGINT NOT NULL REFERENCES quotes(id) ON DELETE CASCADE ON UPDATE CASCADE,
    user_id BIGINT NOT NULL REFERENCES users(id) ON DELETE CASCADE ON UPDATE CASCADE,
    created_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    PRIMARY KEY (quote_id, user_id)
);

CREATE INDEX IF NOT EXISTS ix_quote_likes_user_id ON quote_likes (user_id);

ALTER TABLE quote_likes ENABLE ROW LEVEL SECURITY;
ALTER TABLE quote_likes FORCE ROW LEVEL SECURITY;

DROP POLICY IF EXISTS p_quote_likes_owner_or_staff ON quote_likes;
CREATE POLICY p_quote_likes_owner_or_staff ON quote_likes
    FOR ALL TO nrp_app
    USING (user_id = nrp_current_user_id() OR nrp_is_staff())
    WITH CHECK (user_id = nrp_current_user_id() OR nrp_is_staff());

DROP POLICY IF EXISTS p_quote_likes_read_own ON quote_likes;
GRANT SELECT, INSERT, DELETE ON quote_likes TO nrp_app;
GRANT SELECT ON quote_likes TO nrp_readonly;

CREATE OR REPLACE FUNCTION sync_quote_like_count()
RETURNS TRIGGER
LANGUAGE plpgsql
SECURITY DEFINER
SET search_path = public
AS $$
DECLARE target_id BIGINT;
BEGIN
    target_id := COALESCE(NEW.quote_id, OLD.quote_id);
    UPDATE quotes
    SET like_count = (SELECT COUNT(*) FROM quote_likes WHERE quote_id = target_id)
    WHERE id = target_id;
    RETURN COALESCE(NEW, OLD);
END;
$$;

DROP TRIGGER IF EXISTS trg_quote_likes_count ON quote_likes;
CREATE TRIGGER trg_quote_likes_count
    AFTER INSERT OR DELETE ON quote_likes
    FOR EACH ROW EXECUTE FUNCTION sync_quote_like_count();

-- 4. Rich community chat stream (`text`, `book_share`, `quote`, `poll`, `progress_share`, `milestone`, `challenge`)
CREATE TABLE IF NOT EXISTS community_messages (
    id BIGINT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    community_id BIGINT NOT NULL REFERENCES communities(id) ON DELETE CASCADE ON UPDATE CASCADE,
    sender_user_id BIGINT NOT NULL REFERENCES users(id) ON DELETE CASCADE ON UPDATE CASCADE,
    message_type VARCHAR(24) NOT NULL DEFAULT 'text'
        CHECK (message_type IN ('text', 'book_share', 'quote', 'poll', 'progress_share', 'milestone', 'challenge')),
    content TEXT,
    book_id BIGINT REFERENCES books(id) ON DELETE SET NULL ON UPDATE CASCADE,
    quote_id BIGINT REFERENCES quotes(id) ON DELETE SET NULL ON UPDATE CASCADE,
    poll_id BIGINT REFERENCES polls(id) ON DELETE SET NULL ON UPDATE CASCADE,
    challenge_id BIGINT REFERENCES reading_challenges(id) ON DELETE SET NULL ON UPDATE CASCADE,
    attachment_asset_id BIGINT REFERENCES assets(id) ON DELETE SET NULL ON UPDATE CASCADE,
    progress_percent DOUBLE PRECISION CHECK (progress_percent IS NULL OR (progress_percent >= 0 AND progress_percent <= 100)),
    pages_read INTEGER CHECK (pages_read IS NULL OR pages_read >= 0),
    is_deleted BOOLEAN NOT NULL DEFAULT FALSE,
    created_at TIMESTAMPTZ NOT NULL DEFAULT NOW()
);

CREATE INDEX IF NOT EXISTS ix_community_messages_stream
    ON community_messages (community_id, created_at DESC)
    WHERE NOT is_deleted;

ALTER TABLE community_messages ENABLE ROW LEVEL SECURITY;
ALTER TABLE community_messages FORCE ROW LEVEL SECURITY;

DROP POLICY IF EXISTS p_community_messages_read ON community_messages;
CREATE POLICY p_community_messages_read ON community_messages
    FOR SELECT TO nrp_app
    USING (
        (sender_user_id = nrp_current_user_id())
        OR nrp_is_staff()
        OR (
            NOT is_deleted
            AND EXISTS (
                SELECT 1 FROM communities c
                WHERE c.id = community_messages.community_id
                  AND c.is_active
                  AND (
                      c.join_requirement = 'open'
                      OR (
                          nrp_current_user_id() IS NOT NULL
                          AND EXISTS (
                              SELECT 1 FROM community_members cm
                              WHERE cm.community_id = c.id
                                AND cm.user_id = nrp_current_user_id()
                                AND cm.status = 'active'
                          )
                      )
                  )
            )
        )
    );

DROP POLICY IF EXISTS p_community_messages_insert ON community_messages;
CREATE POLICY p_community_messages_insert ON community_messages
    FOR INSERT TO nrp_app
    WITH CHECK (sender_user_id = nrp_current_user_id() OR nrp_is_staff());

DROP POLICY IF EXISTS p_community_messages_update ON community_messages;
CREATE POLICY p_community_messages_update ON community_messages
    FOR UPDATE TO nrp_app
    USING (sender_user_id = nrp_current_user_id() OR nrp_is_staff())
    WITH CHECK (sender_user_id = nrp_current_user_id() OR nrp_is_staff());

DROP POLICY IF EXISTS p_community_messages_delete ON community_messages;
CREATE POLICY p_community_messages_delete ON community_messages
    FOR DELETE TO nrp_app
    USING (sender_user_id = nrp_current_user_id() OR nrp_is_staff());

GRANT SELECT, INSERT, UPDATE, DELETE ON community_messages TO nrp_app;
GRANT SELECT ON community_messages TO nrp_readonly;

CREATE TABLE IF NOT EXISTS community_message_reactions (
    message_id BIGINT NOT NULL REFERENCES community_messages(id) ON DELETE CASCADE ON UPDATE CASCADE,
    user_id BIGINT NOT NULL REFERENCES users(id) ON DELETE CASCADE ON UPDATE CASCADE,
    reaction_type VARCHAR(20) NOT NULL CHECK (reaction_type IN ('fire', 'love', 'sparkle', 'like')),
    created_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    PRIMARY KEY (message_id, user_id, reaction_type)
);

CREATE INDEX IF NOT EXISTS ix_comm_msg_reactions_msg_id ON community_message_reactions (message_id);

ALTER TABLE community_message_reactions ENABLE ROW LEVEL SECURITY;
ALTER TABLE community_message_reactions FORCE ROW LEVEL SECURITY;

DROP POLICY IF EXISTS p_comm_msg_reactions_read ON community_message_reactions;
CREATE POLICY p_comm_msg_reactions_read ON community_message_reactions
    FOR SELECT TO nrp_app
    USING (TRUE);

DROP POLICY IF EXISTS p_comm_msg_reactions_write ON community_message_reactions;
CREATE POLICY p_comm_msg_reactions_write ON community_message_reactions
    FOR ALL TO nrp_app
    USING (user_id = nrp_current_user_id() OR nrp_is_staff())
    WITH CHECK (user_id = nrp_current_user_id() OR nrp_is_staff());

GRANT SELECT, INSERT, DELETE ON community_message_reactions TO nrp_app;
GRANT SELECT ON community_message_reactions TO nrp_readonly;

-- 5. Zero-PII SECURITY DEFINER helpers
CREATE OR REPLACE FUNCTION nrp_get_weekly_champions(
    p_since_date DATE,
    p_limit INTEGER DEFAULT 10
)
RETURNS TABLE (
    user_id BIGINT,
    username VARCHAR,
    full_name VARCHAR,
    avatar_url TEXT,
    books_finished_count BIGINT,
    pages_read BIGINT,
    minutes_read BIGINT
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
        COALESCE(ub.finished_cnt, 0)::BIGINT AS books_finished_count,
        COALESCE(act.pages_sum, 0)::BIGINT AS pages_read,
        COALESCE(act.mins_sum, 0)::BIGINT AS minutes_read
    FROM users u
    LEFT JOIN user_settings us ON us.user_id = u.id
    LEFT JOIN assets a ON a.id = u.profile_picture_id
    LEFT JOIN LATERAL (
        SELECT COUNT(*) AS finished_cnt
        FROM user_books b
        WHERE b.user_id = u.id
          AND NOT b.is_deleted
          AND b.read_status = 'finished'
          AND (b.end_date IS NULL OR b.end_date >= p_since_date::TIMESTAMPTZ)
    ) ub ON TRUE
    LEFT JOIN LATERAL (
        SELECT SUM(d.pages_read) AS pages_sum, SUM(d.minutes_read) AS mins_sum
        FROM user_daily_activity d
        WHERE d.user_id = u.id
          AND d.activity_date >= p_since_date
    ) act ON TRUE
    WHERE u.is_active
      AND COALESCE(us.show_in_leaderboards, TRUE) = TRUE
      AND (COALESCE(ub.finished_cnt, 0) > 0 OR COALESCE(act.pages_sum, 0) > 0 OR COALESCE(act.mins_sum, 0) > 0)
    ORDER BY COALESCE(ub.finished_cnt, 0) DESC, COALESCE(act.pages_sum, 0) DESC, COALESCE(act.mins_sum, 0) DESC, u.id ASC
    LIMIT LEAST(GREATEST(COALESCE(p_limit, 10), 1), 50);
$$;

CREATE OR REPLACE FUNCTION nrp_get_community_sample_avatars(
    p_community_id BIGINT,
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
    SELECT cm.user_id, a.url::TEXT
    FROM community_members cm
    JOIN users u ON u.id = cm.user_id AND u.is_active
    LEFT JOIN assets a ON a.id = u.profile_picture_id
    WHERE cm.community_id = p_community_id
      AND cm.status = 'active'
      AND a.url IS NOT NULL
      AND BTRIM(a.url) <> ''
    ORDER BY cm.joined_at DESC, cm.user_id ASC
    LIMIT LEAST(GREATEST(COALESCE(p_limit, 5), 1), 20);
$$;

CREATE OR REPLACE FUNCTION nrp_get_pinned_book_completion(
    p_community_id BIGINT,
    p_book_id BIGINT
)
RETURNS TABLE (
    total_members BIGINT,
    finished_count BIGINT,
    percent_completed DOUBLE PRECISION
)
LANGUAGE sql
STABLE
SECURITY DEFINER
SET search_path = public
AS $$
    WITH members AS (
        SELECT cm.user_id
        FROM community_members cm
        WHERE cm.community_id = p_community_id AND cm.status = 'active'
    )
    SELECT
        COUNT(*)::BIGINT AS total_members,
        COUNT(*) FILTER (
            WHERE EXISTS (
                SELECT 1 FROM user_books ub
                WHERE ub.user_id = members.user_id
                  AND ub.book_id = p_book_id
                  AND NOT ub.is_deleted
                  AND ub.read_status = 'finished'
            )
        )::BIGINT AS finished_count,
        CASE WHEN COUNT(*) = 0 THEN 0.0
             ELSE ROUND((COUNT(*) FILTER (
                WHERE EXISTS (
                    SELECT 1 FROM user_books ub
                    WHERE ub.user_id = members.user_id
                      AND ub.book_id = p_book_id
                      AND NOT ub.is_deleted
                      AND ub.read_status = 'finished'
                )
             )::NUMERIC / COUNT(*)::NUMERIC) * 100.0, 1)::DOUBLE PRECISION
        END AS percent_completed
    FROM members;
$$;

REVOKE ALL ON FUNCTION nrp_get_weekly_champions(DATE, INTEGER) FROM PUBLIC;
GRANT EXECUTE ON FUNCTION nrp_get_weekly_champions(DATE, INTEGER) TO nrp_app, nrp_readonly;
REVOKE ALL ON FUNCTION nrp_get_community_sample_avatars(BIGINT, INTEGER) FROM PUBLIC;
GRANT EXECUTE ON FUNCTION nrp_get_community_sample_avatars(BIGINT, INTEGER) TO nrp_app, nrp_readonly;
REVOKE ALL ON FUNCTION nrp_get_pinned_book_completion(BIGINT, BIGINT) FROM PUBLIC;
GRANT EXECUTE ON FUNCTION nrp_get_pinned_book_completion(BIGINT, BIGINT) TO nrp_app, nrp_readonly;

-- 6. Seed 1 active open community per Knowledge Section (idempotent) + starter quotes
DO $$
DECLARE
    v_owner_id BIGINT;
    v_rec RECORD;
    v_cat_id BIGINT;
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

    -- Enrich existing History community if present
    UPDATE communities SET
        accent_color = 'amber',
        current_topic = COALESCE(current_topic, 'نقرأ عبقرية عمر'),
        pinned_book_id = COALESCE(pinned_book_id, (SELECT id FROM books WHERE id = 10 AND NOT is_deleted LIMIT 1))
    WHERE linked_category_id = (SELECT id FROM categories WHERE slug = 'history' LIMIT 1);

    FOR v_rec IN
        SELECT * FROM (VALUES
            ('literature',      'الأدب والروايات',         'نقرأ الأيام لطه حسين',              'purple', 5),
            ('religion',        'الدين والدراسات الإسلامية','نقرأ في التراث الإسلامي والفكر',     'gold',   15),
            ('philosophy',      'الفلسفة وعلم النفس',      'نقرأ فصل المقال لابن رشد',           'teal',   12),
            ('poetry',          'الشعر والأدب الشعري',     'نقرأ مختارات المتنبي والشوقيات',      'amber',  16),
            ('science',         'العلوم والرياضيات',       'نقرأ موجز تاريخ الزمن',              'cyan',   23),
            ('biography',       'السير والمذكرات',         'نقرأ رحلة ابن بطوطة وعصر العلم',      'amber',  14),
            ('children',        'الأطفال والناشئة',        'قصص ملهمة للناشئة والصغار',          'orange', 5),
            ('theatre-and-art', 'المسرح والفنون الأدائية', 'نقرأ أهل الكهف لتوفيق الحكيم',       'pink',   9)
        ) AS t(slug, name_ar, topic, color, pin_book_id)
    LOOP
        SELECT id INTO v_cat_id FROM categories WHERE slug = v_rec.slug LIMIT 1;
        IF v_cat_id IS NOT NULL AND NOT EXISTS (
            SELECT 1 FROM communities WHERE linked_category_id = v_cat_id
        ) THEN
            SELECT id INTO v_book_id FROM books WHERE id = v_rec.pin_book_id AND NOT is_deleted LIMIT 1;
            INSERT INTO communities (
                linked_category_id, name, description, owner_id, join_requirement,
                restricted_to_linked_category, accent_color, current_topic, pinned_book_id,
                is_active, created_at, updated_at
            )
            VALUES (
                v_cat_id,
                v_rec.name_ar,
                v_rec.topic,
                v_owner_id,
                'open',
                FALSE,
                v_rec.color,
                v_rec.topic,
                v_book_id,
                TRUE,
                NOW(),
                NOW()
            );
        END IF;
    END LOOP;

    -- Seed starter quotes when quotes table is empty
    IF NOT EXISTS (SELECT 1 FROM quotes WHERE NOT is_deleted) THEN
        INSERT INTO quotes (user_id, book_id, author_id, text, page_number, like_count, is_deleted, created_at, updated_at)
        SELECT v_owner_id, b.id, b.author_id, q.quote_text, q.page_no, 0, FALSE, NOW(), NOW()
        FROM (VALUES
            (5,  'الكتب هي الثروة الوحيدة التي تزداد كلما أنفقت منها.', 42),
            (11, 'التاريخ في ظاهره لا يزيد على أخبار الأيام والدول، وفي باطنه نظر وتحقيق.', 18),
            (12, 'الحق لا يضاد الحق بل يوافقه ويشهد له.', 27),
            (16, 'على قدر أهل العزم تأتي العزائم، وتأتي على قدر الكرام المكارم.', 94),
            (23, 'المعرفة ليس فقط أعظم مما نتخيل، بل أعظم مما يمكننا أن نتخيل.', 12),
            (14, 'إن العلم لا وطن له، فهو ملك للإنسانية جمعاء.', 65)
        ) AS q(book_id, quote_text, page_no)
        JOIN books b ON b.id = q.book_id AND NOT b.is_deleted;
    END IF;
END
$$;
