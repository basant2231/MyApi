-- ============================================================================
-- National Reading Project (NRP) — Competition Book Management Upgrades
-- File: database/v5/010_competition_books_management.sql
-- Safe to re-run (idempotent).
--
-- Fixes & Additions:
--   1. competition_quotas.max_books_count (optional configurable upper cap >= required_books_count)
--   2. book_submissions: category_id, reading_completed_at, season_id, is_deleted,
--      plus partial unique index preventing active duplicate (user_id, title, author_name)
--   3. categories: Arabic/English localization (name_ar, name_en) + missing Figma tiles
--   4. Atomic SECURITY DEFINER trigger keeping competition_submissions.books_submitted_count
--      and pages_submitted_count exact (fixes EF Core navigation fixup N+1 bug!)
--   5. Extend check_counter_discrepancies() and reconcile_all_counters() to cover
--      competition_submissions.books_submitted_count & pages_submitted_count (10 counters)
-- ============================================================================

-- 1. Optional configurable max_books_count on competition_quotas
ALTER TABLE competition_quotas
    ADD COLUMN IF NOT EXISTS max_books_count INTEGER;

ALTER TABLE competition_quotas
    DROP CONSTRAINT IF EXISTS competition_quotas_max_books_count_check;

ALTER TABLE competition_quotas
    ADD CONSTRAINT competition_quotas_max_books_count_check
    CHECK (max_books_count IS NULL OR max_books_count >= required_books_count);

-- 2. Extend book_submissions for Figma Add/Edit Book workflow + soft-delete + duplicate prevention
ALTER TABLE book_submissions
    ADD COLUMN IF NOT EXISTS category_id BIGINT
        REFERENCES categories(id) ON DELETE SET NULL ON UPDATE CASCADE,
    ADD COLUMN IF NOT EXISTS reading_completed_at DATE,
    ADD COLUMN IF NOT EXISTS season_id BIGINT
        REFERENCES competition_seasons(id) ON DELETE SET NULL ON UPDATE CASCADE,
    ADD COLUMN IF NOT EXISTS is_deleted BOOLEAN NOT NULL DEFAULT FALSE;

CREATE UNIQUE INDEX IF NOT EXISTS ux_book_submissions_user_title_author
    ON book_submissions (user_id, lower(btrim(title)), lower(btrim(author_name)))
    WHERE NOT is_deleted AND submission_status <> 'rejected';

CREATE INDEX IF NOT EXISTS ix_book_submissions_user_created
    ON book_submissions (user_id, is_deleted, submitted_at DESC);

CREATE INDEX IF NOT EXISTS ix_book_submissions_category_id
    ON book_submissions (category_id)
    WHERE category_id IS NOT NULL;

-- 3. Add Arabic/English display columns to categories & populate existing 12 + missing Figma tiles
ALTER TABLE categories
    ADD COLUMN IF NOT EXISTS name_ar VARCHAR(100),
    ADD COLUMN IF NOT EXISTS name_en VARCHAR(100);

UPDATE categories SET name_en = name WHERE name_en IS NULL;

UPDATE categories SET name_ar = CASE name
    WHEN 'Literature'              THEN 'الأدب'
    WHEN 'Philosophy'              THEN 'الفلسفة والنفس'
    WHEN 'History'                 THEN 'التاريخ والجغرافيا'
    WHEN 'Science'                 THEN 'العلوم'
    WHEN 'Poetry'                  THEN 'الشعر'
    WHEN 'Theatre and Art'         THEN 'الفنون والثقافة'
    WHEN 'Biographies'             THEN 'سيرة ذاتية ورحلات'
    WHEN 'Historical Memoirs'      THEN 'المذكرات التاريخية'
    WHEN 'Civilizational Heritage' THEN 'اللغة والتراث'
    WHEN 'General Knowledge'       THEN 'المعرفة العامة'
    WHEN 'Personal Development'    THEN 'الاجتماع والتنمية'
    WHEN 'Islamic Heritage'        THEN 'التراث الإسلامي'
    ELSE name_ar
END
WHERE name_ar IS NULL;

INSERT INTO categories (parent_category_id, name, name_en, name_ar, description, is_visible, priority, sort_order) VALUES
    (NULL, 'Pure Sciences',              'Pure Sciences',              'علوم بحتة',          'Mathematics, physics, chemistry, and pure theoretical sciences.', TRUE, 82, 13),
    (NULL, 'Applied Sciences',           'Applied Sciences',           'علوم تطبيقية',       'Engineering, technology, computing, and applied research.',       TRUE, 81, 14),
    (NULL, 'Religion and Jurisprudence', 'Religion and Jurisprudence', 'الدين والفقه',       'Comparative religion, ethics, jurisprudence, and theology.',      TRUE, 79, 15),
    (NULL, 'Economics and Business',     'Economics and Business',     'الاقتصاد والأعمال',  'Economics, finance, management, and entrepreneurship.',           TRUE, 68, 16),
    (NULL, 'Law and Politics',           'Law and Politics',           'القانون والسياسة',   'Constitutional law, governance, diplomacy, and political theory.',TRUE, 66, 17),
    (NULL, 'Health and Medicine',        'Health and Medicine',        'الصحة والطب',        'Public health, medical sciences, nutrition, and well-being.',     TRUE, 64, 18),
    (NULL, 'Environment and Nature',     'Environment and Nature',     'البيئة والطبيعة',    'Ecology, sustainability, climate, and natural history.',          TRUE, 62, 19),
    (NULL, 'Children and Youth',         'Children and Youth',         'الأطفال والناشئة',   'Young-reader literature, stories, and educational books.',        TRUE, 58, 20)
ON CONFLICT (name) DO NOTHING;

-- 4. Atomic trigger maintaining competition_submissions.books_submitted_count & pages_submitted_count
CREATE OR REPLACE FUNCTION sync_portfolio_submission_counts()
RETURNS TRIGGER
LANGUAGE plpgsql
SECURITY DEFINER
SET search_path = public
AS $$
DECLARE
    target_ids BIGINT[];
    tid BIGINT;
BEGIN
    IF TG_OP = 'UPDATE' AND OLD.portfolio_id IS DISTINCT FROM NEW.portfolio_id THEN
        target_ids := ARRAY[OLD.portfolio_id, NEW.portfolio_id];
    ELSE
        target_ids := ARRAY[COALESCE(NEW.portfolio_id, OLD.portfolio_id)];
    END IF;

    FOREACH tid IN ARRAY target_ids
    LOOP
        UPDATE competition_submissions cs
        SET books_submitted_count = stats.cnt,
            pages_submitted_count = stats.pages,
            updated_at = NOW()
        FROM (
            SELECT
                COUNT(i.id)::INTEGER AS cnt,
                COALESCE(SUM(COALESCE(b.page_count, 0)), 0)::INTEGER AS pages
            FROM competition_submission_items i
            JOIN books b ON b.id = i.book_id
            WHERE i.portfolio_id = tid
        ) stats
        WHERE cs.id = tid;
    END LOOP;

    RETURN COALESCE(NEW, OLD);
END;
$$;

DROP TRIGGER IF EXISTS trg_competition_submission_items_counts ON competition_submission_items;
CREATE TRIGGER trg_competition_submission_items_counts
    AFTER INSERT OR UPDATE OF portfolio_id, book_id OR DELETE ON competition_submission_items
    FOR EACH ROW EXECUTE FUNCTION sync_portfolio_submission_counts();

-- 5. Backfill & extend counter discrepancy/reconciliation helpers (now 10 counters)
UPDATE competition_submissions cs
SET books_submitted_count = sub.cnt,
    pages_submitted_count = sub.pages
FROM (
    SELECT
        cs2.id,
        COUNT(i.id)::INTEGER AS cnt,
        COALESCE(SUM(COALESCE(b.page_count, 0)), 0)::INTEGER AS pages
    FROM competition_submissions cs2
    LEFT JOIN competition_submission_items i ON i.portfolio_id = cs2.id
    LEFT JOIN books b ON b.id = i.book_id
    GROUP BY cs2.id
) sub
WHERE cs.id = sub.id
  AND (cs.books_submitted_count <> sub.cnt OR cs.pages_submitted_count <> sub.pages);

CREATE OR REPLACE FUNCTION check_counter_discrepancies()
RETURNS TABLE (
    counter_name TEXT,
    drifted_rows BIGINT
)
LANGUAGE sql
SECURITY DEFINER
SET search_path = public
AS $$
    SELECT 'books.read_count', COUNT(*)
    FROM books b
    WHERE b.read_count <> (
        SELECT COUNT(*) FROM user_books ub
        WHERE ub.book_id = b.id AND ub.read_status = 'finished' AND NOT ub.is_deleted
    )
    UNION ALL
    SELECT 'books.average_rating', COUNT(*)
    FROM books b
    WHERE b.average_rating IS DISTINCT FROM (
        SELECT ROUND(AVG(r.rating)::NUMERIC, 1)::DOUBLE PRECISION
        FROM reviews r
        WHERE r.book_id = b.id AND NOT r.is_deleted
    )
    UNION ALL
    SELECT 'communities.member_count', COUNT(*)
    FROM communities c
    WHERE c.member_count <> (
        SELECT COUNT(*) FROM community_members cm
        WHERE cm.community_id = c.id AND cm.status = 'active'
    )
    UNION ALL
    SELECT 'community_posts.like_count', COUNT(*)
    FROM community_posts p
    WHERE p.like_count <> (
        SELECT COUNT(*) FROM post_reactions pr
        WHERE pr.post_id = p.id AND pr.type <> 'bookmark'
    )
    UNION ALL
    SELECT 'community_posts.comment_count', COUNT(*)
    FROM community_posts p
    WHERE p.comment_count <> (
        SELECT COUNT(*) FROM discussion_threads dt
        WHERE dt.post_id = p.id AND NOT dt.is_deleted
    )
    UNION ALL
    SELECT 'discussion_threads.like_count', COUNT(*)
    FROM discussion_threads dt
    WHERE dt.like_count <> GREATEST(0, COALESCE((
        SELECT SUM(tv.vote_value) FROM thread_votes tv WHERE tv.thread_id = dt.id
    ), 0))
    UNION ALL
    SELECT 'book_clubs.member_count', COUNT(*)
    FROM book_clubs bc
    WHERE bc.member_count <> (
        SELECT COUNT(*) FROM user_club_memberships ucm
        WHERE ucm.club_id = bc.id AND ucm.is_active
    )
    UNION ALL
    SELECT 'poll_options.vote_count', COUNT(*)
    FROM poll_options po
    WHERE po.vote_count <> (
        SELECT COUNT(*) FROM poll_votes pv WHERE pv.option_id = po.id
    )
    UNION ALL
    SELECT 'competition_submissions.books_submitted_count', COUNT(*)
    FROM competition_submissions cs
    WHERE cs.books_submitted_count <> (
        SELECT COUNT(*) FROM competition_submission_items i WHERE i.portfolio_id = cs.id
    )
    UNION ALL
    SELECT 'competition_submissions.pages_submitted_count', COUNT(*)
    FROM competition_submissions cs
    WHERE cs.pages_submitted_count <> (
        SELECT COALESCE(SUM(COALESCE(b.page_count, 0)), 0)
        FROM competition_submission_items i
        JOIN books b ON b.id = i.book_id
        WHERE i.portfolio_id = cs.id
    );
$$;

CREATE OR REPLACE FUNCTION reconcile_all_counters()
RETURNS TABLE (
    counter_name TEXT,
    rows_fixed BIGINT
)
LANGUAGE plpgsql
SECURITY DEFINER
SET search_path = public
AS $$
DECLARE
    v_cnt BIGINT;
BEGIN
    UPDATE books b
    SET read_count = sub.actual_cnt
    FROM (
        SELECT b2.id, COUNT(ub.book_id)::INTEGER AS actual_cnt
        FROM books b2
        LEFT JOIN user_books ub
          ON ub.book_id = b2.id AND ub.read_status = 'finished' AND NOT ub.is_deleted
        GROUP BY b2.id
    ) sub
    WHERE b.id = sub.id AND b.read_count <> sub.actual_cnt;
    GET DIAGNOSTICS v_cnt = ROW_COUNT;
    counter_name := 'books.read_count'; rows_fixed := v_cnt; RETURN NEXT;

    UPDATE books b
    SET average_rating = sub.actual_avg
    FROM (
        SELECT b2.id, ROUND(AVG(r.rating)::NUMERIC, 1)::DOUBLE PRECISION AS actual_avg
        FROM books b2
        LEFT JOIN reviews r ON r.book_id = b2.id AND NOT r.is_deleted
        GROUP BY b2.id
    ) sub
    WHERE b.id = sub.id AND b.average_rating IS DISTINCT FROM sub.actual_avg;
    GET DIAGNOSTICS v_cnt = ROW_COUNT;
    counter_name := 'books.average_rating'; rows_fixed := v_cnt; RETURN NEXT;

    UPDATE communities c
    SET member_count = sub.actual_cnt
    FROM (
        SELECT c2.id, COUNT(cm.user_id)::INTEGER AS actual_cnt
        FROM communities c2
        LEFT JOIN community_members cm ON cm.community_id = c2.id AND cm.status = 'active'
        GROUP BY c2.id
    ) sub
    WHERE c.id = sub.id AND c.member_count <> sub.actual_cnt;
    GET DIAGNOSTICS v_cnt = ROW_COUNT;
    counter_name := 'communities.member_count'; rows_fixed := v_cnt; RETURN NEXT;

    UPDATE community_posts p
    SET like_count = sub.actual_cnt
    FROM (
        SELECT p2.id, COUNT(pr.id)::INTEGER AS actual_cnt
        FROM community_posts p2
        LEFT JOIN post_reactions pr ON pr.post_id = p2.id AND pr.type <> 'bookmark'
        GROUP BY p2.id
    ) sub
    WHERE p.id = sub.id AND p.like_count <> sub.actual_cnt;
    GET DIAGNOSTICS v_cnt = ROW_COUNT;
    counter_name := 'community_posts.like_count'; rows_fixed := v_cnt; RETURN NEXT;

    UPDATE community_posts p
    SET comment_count = sub.actual_cnt
    FROM (
        SELECT p2.id, COUNT(dt.id)::INTEGER AS actual_cnt
        FROM community_posts p2
        LEFT JOIN discussion_threads dt ON dt.post_id = p2.id AND NOT dt.is_deleted
        GROUP BY p2.id
    ) sub
    WHERE p.id = sub.id AND p.comment_count <> sub.actual_cnt;
    GET DIAGNOSTICS v_cnt = ROW_COUNT;
    counter_name := 'community_posts.comment_count'; rows_fixed := v_cnt; RETURN NEXT;

    UPDATE discussion_threads dt
    SET like_count = sub.actual_sum
    FROM (
        SELECT dt2.id, GREATEST(0, COALESCE(SUM(tv.vote_value), 0))::INTEGER AS actual_sum
        FROM discussion_threads dt2
        LEFT JOIN thread_votes tv ON tv.thread_id = dt2.id
        GROUP BY dt2.id
    ) sub
    WHERE dt.id = sub.id AND dt.like_count <> sub.actual_sum;
    GET DIAGNOSTICS v_cnt = ROW_COUNT;
    counter_name := 'discussion_threads.like_count'; rows_fixed := v_cnt; RETURN NEXT;

    UPDATE book_clubs bc
    SET member_count = sub.actual_cnt
    FROM (
        SELECT bc2.id, COUNT(ucm.user_id)::INTEGER AS actual_cnt
        FROM book_clubs bc2
        LEFT JOIN user_club_memberships ucm ON ucm.club_id = bc2.id AND ucm.is_active
        GROUP BY bc2.id
    ) sub
    WHERE bc.id = sub.id AND bc.member_count <> sub.actual_cnt;
    GET DIAGNOSTICS v_cnt = ROW_COUNT;
    counter_name := 'book_clubs.member_count'; rows_fixed := v_cnt; RETURN NEXT;

    UPDATE poll_options po
    SET vote_count = sub.actual_cnt
    FROM (
        SELECT po2.id, COUNT(pv.option_id)::INTEGER AS actual_cnt
        FROM poll_options po2
        LEFT JOIN poll_votes pv ON pv.option_id = po2.id
        GROUP BY po2.id
    ) sub
    WHERE po.id = sub.id AND po.vote_count <> sub.actual_cnt;
    GET DIAGNOSTICS v_cnt = ROW_COUNT;
    counter_name := 'poll_options.vote_count'; rows_fixed := v_cnt; RETURN NEXT;

    UPDATE competition_submissions cs
    SET books_submitted_count = sub.cnt,
        pages_submitted_count = sub.pages
    FROM (
        SELECT
            cs2.id,
            COUNT(i.id)::INTEGER AS cnt,
            COALESCE(SUM(COALESCE(b.page_count, 0)), 0)::INTEGER AS pages
        FROM competition_submissions cs2
        LEFT JOIN competition_submission_items i ON i.portfolio_id = cs2.id
        LEFT JOIN books b ON b.id = i.book_id
        GROUP BY cs2.id
    ) sub
    WHERE cs.id = sub.id AND cs.books_submitted_count <> sub.cnt;
    GET DIAGNOSTICS v_cnt = ROW_COUNT;
    counter_name := 'competition_submissions.books_submitted_count'; rows_fixed := v_cnt; RETURN NEXT;

    UPDATE competition_submissions cs
    SET books_submitted_count = sub.cnt,
        pages_submitted_count = sub.pages
    FROM (
        SELECT
            cs2.id,
            COUNT(i.id)::INTEGER AS cnt,
            COALESCE(SUM(COALESCE(b.page_count, 0)), 0)::INTEGER AS pages
        FROM competition_submissions cs2
        LEFT JOIN competition_submission_items i ON i.portfolio_id = cs2.id
        LEFT JOIN books b ON b.id = i.book_id
        GROUP BY cs2.id
    ) sub
    WHERE cs.id = sub.id AND cs.pages_submitted_count <> sub.pages;
    GET DIAGNOSTICS v_cnt = ROW_COUNT;
    counter_name := 'competition_submissions.pages_submitted_count'; rows_fixed := v_cnt; RETURN NEXT;
END;
$$;

REVOKE ALL ON FUNCTION sync_portfolio_submission_counts() FROM PUBLIC, nrp_app, nrp_readonly;
REVOKE ALL ON FUNCTION reconcile_all_counters() FROM PUBLIC, nrp_readonly;
REVOKE ALL ON FUNCTION check_counter_discrepancies() FROM PUBLIC;
GRANT EXECUTE ON FUNCTION check_counter_discrepancies() TO nrp_app, nrp_readonly;
