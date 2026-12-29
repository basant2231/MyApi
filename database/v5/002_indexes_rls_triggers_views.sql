-- ============================================================================
-- National Reading Project (NRP) — Indexes, Triggers, Views, MatViews & RLS
-- Target: PostgreSQL 16+ (verified on PostgreSQL 19.0)
--
-- Security model:
--   API connects as non-superuser, NOBYPASSRLS role `nrp_app` and executes per-request:
--     SELECT set_config('app.current_user_id', '<user_id>', true);
--     SELECT set_config('app.current_user_type', '<user_type>', true);
--   Unset session vars fail CLOSED (NULL -> zero rows on private RLS tables).
-- ============================================================================

-- ── 1. SESSION CONTEXT HELPERS ──────────────────────────────────────────────

CREATE OR REPLACE FUNCTION nrp_current_user_id()
RETURNS BIGINT
LANGUAGE sql
STABLE
AS $$
    SELECT NULLIF(current_setting('app.current_user_id', true), '')::BIGINT;
$$;

CREATE OR REPLACE FUNCTION nrp_current_user_type()
RETURNS TEXT
LANGUAGE sql
STABLE
AS $$
    SELECT NULLIF(current_setting('app.current_user_type', true), '');
$$;

CREATE OR REPLACE FUNCTION nrp_is_admin()
RETURNS BOOLEAN
LANGUAGE sql
STABLE
AS $$
    SELECT COALESCE(current_setting('app.current_user_type', true), '') = 'admin';
$$;

CREATE OR REPLACE FUNCTION nrp_is_staff()
RETURNS BOOLEAN
LANGUAGE sql
STABLE
AS $$
    SELECT COALESCE(current_setting('app.current_user_type', true), '') IN ('admin', 'coordinator', 'auditor');
$$;

CREATE OR REPLACE FUNCTION nrp_is_evaluator_or_admin()
RETURNS BOOLEAN
LANGUAGE sql
STABLE
AS $$
    SELECT COALESCE(current_setting('app.current_user_type', true), '') IN ('admin', 'evaluator');
$$;

-- ── 2. GENERIC updated_at + INTEGRITY TRIGGERS ──────────────────────────────

CREATE OR REPLACE FUNCTION set_updated_at()
RETURNS TRIGGER
LANGUAGE plpgsql
AS $$
BEGIN
    NEW.updated_at := NOW();
    RETURN NEW;
END;
$$;

DO $$
DECLARE
    tbl RECORD;
BEGIN
    FOR tbl IN
        SELECT c.table_name
        FROM information_schema.columns c
        JOIN information_schema.tables t
          ON t.table_schema = c.table_schema AND t.table_name = c.table_name
        WHERE c.table_schema = 'public'
          AND t.table_type = 'BASE TABLE'
          AND c.column_name = 'updated_at'
    LOOP
        EXECUTE format('DROP TRIGGER IF EXISTS trg_%I_updated_at ON %I', tbl.table_name, tbl.table_name);
        EXECUTE format(
            'CREATE TRIGGER trg_%I_updated_at BEFORE UPDATE ON %I FOR EACH ROW EXECUTE FUNCTION set_updated_at()',
            tbl.table_name, tbl.table_name
        );
    END LOOP;
END
$$;

CREATE OR REPLACE FUNCTION prevent_category_cycle()
RETURNS TRIGGER
LANGUAGE plpgsql
AS $$
DECLARE
    has_cycle BOOLEAN;
BEGIN
    IF NEW.parent_category_id IS NULL THEN
        RETURN NEW;
    END IF;
    IF TG_OP = 'UPDATE' AND NEW.parent_category_id = NEW.id THEN
        RAISE EXCEPTION 'Category % cannot be its own parent', NEW.id;
    END IF;
    IF TG_OP = 'UPDATE' THEN
        WITH RECURSIVE ancestors AS (
            SELECT id, parent_category_id
            FROM categories
            WHERE id = NEW.parent_category_id
            UNION ALL
            SELECT c.id, c.parent_category_id
            FROM categories c
            JOIN ancestors a ON c.id = a.parent_category_id
            WHERE a.parent_category_id IS NOT NULL
        )
        SELECT EXISTS (SELECT 1 FROM ancestors WHERE id = NEW.id) INTO has_cycle;
        IF has_cycle THEN
            RAISE EXCEPTION 'Circular category hierarchy detected for category %', NEW.id;
        END IF;
    END IF;
    RETURN NEW;
END;
$$;

DROP TRIGGER IF EXISTS trg_categories_prevent_cycle ON categories;
CREATE TRIGGER trg_categories_prevent_cycle
    BEFORE INSERT OR UPDATE OF parent_category_id ON categories
    FOR EACH ROW EXECUTE FUNCTION prevent_category_cycle();

CREATE OR REPLACE FUNCTION enforce_single_choice_poll_vote()
RETURNS TRIGGER
LANGUAGE plpgsql
AS $$
BEGIN
    IF NEW.allow_multiple_choices = FALSE THEN
        IF EXISTS (
            SELECT 1 FROM poll_votes
            WHERE poll_id = NEW.poll_id
              AND user_id = NEW.user_id
              AND option_id <> NEW.option_id
        ) THEN
            RAISE EXCEPTION 'Poll % only allows a single choice per user', NEW.poll_id;
        END IF;
    END IF;
    RETURN NEW;
END;
$$;

DROP TRIGGER IF EXISTS trg_poll_votes_single_choice ON poll_votes;
CREATE TRIGGER trg_poll_votes_single_choice
    BEFORE INSERT OR UPDATE ON poll_votes
    FOR EACH ROW EXECUTE FUNCTION enforce_single_choice_poll_vote();

-- ── 3. QUERY-DRIVEN INDEXES & FK COVERAGE ───────────────────────────────────

-- Catalog search & ordered browsing
CREATE INDEX IF NOT EXISTS idx_books_catalog_order
    ON books (priority DESC, read_count DESC, id)
    WHERE NOT is_deleted AND approval_status = 'approved';
CREATE INDEX IF NOT EXISTS idx_books_title_trgm
    ON books USING gin (title gin_trgm_ops);
CREATE INDEX IF NOT EXISTS idx_authors_name_trgm
    ON authors USING gin (name gin_trgm_ops);
CREATE INDEX IF NOT EXISTS idx_categories_visible_order
    ON categories (parent_category_id, priority DESC, sort_order, id)
    WHERE is_visible;
CREATE INDEX IF NOT EXISTS idx_book_categories_cat_order
    ON book_categories (category_id, sort_order, book_id);

-- Favorites ordering
CREATE INDEX IF NOT EXISTS idx_user_favorite_books_order
    ON user_favorite_books (user_id, display_order, created_at DESC);

-- Operational feeds & queues
CREATE INDEX IF NOT EXISTS idx_notifications_user_unread
    ON notifications (user_id, is_read, created_at DESC);
CREATE INDEX IF NOT EXISTS idx_complaints_queue
    ON complaints (status, priority, sla_due_at);
CREATE INDEX IF NOT EXISTS idx_community_posts_feed
    ON community_posts (community_id, created_at DESC)
    WHERE NOT is_deleted AND is_approved;
CREATE INDEX IF NOT EXISTS idx_community_posts_fts
    ON community_posts USING gin (to_tsvector('simple', COALESCE(title, '') || ' ' || COALESCE(content, '')));
CREATE INDEX IF NOT EXISTS idx_audit_logs_entity
    ON audit_logs (entity_type, entity_id, created_at DESC);
CREATE INDEX IF NOT EXISTS idx_audit_logs_created_desc
    ON audit_logs (created_at DESC);
CREATE INDEX IF NOT EXISTS idx_users_type_status
    ON users (user_type, account_status, primary_governorate_id);
CREATE INDEX IF NOT EXISTS idx_reading_sessions_user_status
    ON reading_sessions (user_id, session_status, start_time DESC)
    WHERE NOT is_deleted;
CREATE INDEX IF NOT EXISTS idx_direct_messages_conv_created
    ON direct_messages (conversation_id, created_at DESC)
    WHERE NOT is_deleted;

-- Automatically add a covering btree index for any FK whose leading columns are not yet indexed
DO $$
DECLARE
    fk RECORD;
    idx_name TEXT;
    col_list TEXT;
BEGIN
    FOR fk IN
        SELECT
            con.conname,
            rel.relname AS table_name,
            con.conrelid,
            con.conkey
        FROM pg_constraint con
        JOIN pg_class rel ON rel.oid = con.conrelid
        JOIN pg_namespace nsp ON nsp.oid = rel.relnamespace
        WHERE con.contype = 'f'
          AND nsp.nspname = 'public'
          AND NOT EXISTS (
              SELECT 1
              FROM pg_index idx
              WHERE idx.indrelid = con.conrelid
                AND idx.indpred IS NULL
                AND idx.indisvalid
                AND (idx.indkey::int2[])[0:array_length(con.conkey, 1) - 1] = con.conkey
          )
    LOOP
        SELECT string_agg(quote_ident(a.attname), ', ' ORDER BY ord)
        INTO col_list
        FROM unnest(fk.conkey) WITH ORDINALITY AS u(attnum, ord)
        JOIN pg_attribute a ON a.attrelid = fk.conrelid AND a.attnum = u.attnum;

        idx_name := left('idx_fk_' || fk.table_name || '_' || replace(fk.conname, fk.table_name || '_', ''), 63);
        EXECUTE format('CREATE INDEX IF NOT EXISTS %I ON %I (%s)', idx_name, fk.table_name, col_list);
    END LOOP;
END
$$;

-- ── 4. VIEWS (6) ────────────────────────────────────────────────────────────

CREATE OR REPLACE VIEW bookmarks_view AS
SELECT id, user_id, book_id, page_number, text, color, version, updated_at, created_at
FROM book_annotations
WHERE annotation_type = 'bookmark' AND NOT is_deleted;

CREATE OR REPLACE VIEW highlights_view AS
SELECT id, user_id, book_id, page_number, text, color, version, updated_at, created_at
FROM book_annotations
WHERE annotation_type = 'highlight' AND NOT is_deleted;

CREATE OR REPLACE VIEW notes_view AS
SELECT id, user_id, book_id, page_number, text, color, version, updated_at, created_at
FROM book_annotations
WHERE annotation_type = 'note' AND NOT is_deleted;

CREATE OR REPLACE VIEW v_books_catalog AS
SELECT
    b.id,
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
    COALESCE(cats.category_names, ARRAY[]::TEXT[]) AS categories,
    b.created_at,
    b.updated_at
FROM books b
LEFT JOIN authors a ON a.id = b.author_id
LEFT JOIN assets cov ON cov.id = b.cover_asset_id
LEFT JOIN LATERAL (
    SELECT array_agg(c.name ORDER BY bc.sort_order, c.priority DESC, c.name) AS category_names
    FROM book_categories bc
    JOIN categories c ON c.id = bc.category_id
    WHERE bc.book_id = b.id AND c.is_visible
) cats ON TRUE
WHERE NOT b.is_deleted AND b.approval_status = 'approved';

CREATE OR REPLACE VIEW v_community_activity AS
WITH post_stats AS (
    SELECT
        community_id,
        COUNT(*) FILTER (WHERE NOT is_deleted AND is_approved) AS active_posts_count,
        MAX(created_at) FILTER (WHERE NOT is_deleted AND is_approved) AS last_post_at
    FROM community_posts
    GROUP BY community_id
),
club_stats AS (
    SELECT
        community_id,
        COUNT(*) AS book_clubs_count
    FROM book_clubs
    GROUP BY community_id
)
SELECT
    c.id AS community_id,
    c.name,
    c.linked_category_id,
    c.member_count,
    COALESCE(p.active_posts_count, 0) AS active_posts_count,
    COALESCE(cl.book_clubs_count, 0) AS book_clubs_count,
    p.last_post_at,
    c.is_active
FROM communities c
LEFT JOIN post_stats p ON p.community_id = c.id
LEFT JOIN club_stats cl ON cl.community_id = c.id;

CREATE OR REPLACE VIEW v_user_reading_stats AS
SELECT
    u.id AS user_id,
    COUNT(DISTINCT ub.book_id) FILTER (WHERE NOT ub.is_deleted) AS library_books_count,
    COUNT(DISTINCT ub.book_id) FILTER (WHERE NOT ub.is_deleted AND ub.read_status = 'finished') AS finished_books_count,
    COALESCE(rs.completed_sessions, 0) AS completed_sessions,
    COALESCE(rs.total_pages_read, 0) AS total_pages_read,
    COALESCE(rs.total_reading_hours, 0)::DOUBLE PRECISION AS total_reading_hours,
    COALESCE(st.current_streak_days, 0) AS current_streak_days,
    COALESCE(st.longest_streak_days, 0) AS longest_streak_days
FROM users u
LEFT JOIN user_books ub ON ub.user_id = u.id
LEFT JOIN (
    SELECT
        user_id,
        COUNT(*) FILTER (WHERE session_status = 'completed') AS completed_sessions,
        SUM(pages_read_in_session) AS total_pages_read,
        ROUND(SUM(EXTRACT(EPOCH FROM (COALESCE(end_time, start_time) - start_time))) / 3600.0, 2) AS total_reading_hours
    FROM reading_sessions
    WHERE NOT is_deleted
    GROUP BY user_id
) rs ON rs.user_id = u.id
LEFT JOIN user_streaks st ON st.user_id = u.id
GROUP BY u.id, rs.completed_sessions, rs.total_pages_read, rs.total_reading_hours, st.current_streak_days, st.longest_streak_days;

-- ── 5. MATERIALIZED VIEWS (5, all CONCURRENTLY refreshable) ─────────────────

CREATE MATERIALIZED VIEW mv_user_reading_activity AS
SELECT
    rs.user_id,
    COUNT(*) FILTER (WHERE rs.session_status = 'completed') AS completed_sessions,
    COALESCE(SUM(rs.pages_read_in_session), 0) AS total_pages_read,
    ROUND(COALESCE(SUM(EXTRACT(EPOCH FROM (COALESCE(rs.end_time, rs.start_time) - rs.start_time))), 0) / 3600.0, 2)::DOUBLE PRECISION AS total_reading_hours,
    MAX(rs.start_time) AS last_session_at
FROM reading_sessions rs
WHERE NOT rs.is_deleted
GROUP BY rs.user_id;

CREATE UNIQUE INDEX ux_mv_user_reading_activity ON mv_user_reading_activity (user_id);

CREATE MATERIALIZED VIEW mv_season_category_rankings AS
SELECT
    cr.season_id,
    cr.category_id,
    cr.user_id,
    cr.governorate_id,
    cr.final_score,
    RANK() OVER (PARTITION BY cr.season_id, cr.category_id ORDER BY cr.final_score DESC, cr.user_id) AS computed_rank,
    cr.tier_awarded,
    cr.is_approved
FROM competition_results cr;

CREATE UNIQUE INDEX ux_mv_season_category_rankings
    ON mv_season_category_rankings (season_id, category_id, user_id);

CREATE MATERIALIZED VIEW mv_governorate_competition_performance AS
WITH reg_stats AS (
    SELECT
        governorate_id,
        COUNT(*) AS registered_participants,
        COUNT(*) FILTER (WHERE status = 'active') AS active_participants
    FROM competition_registrations
    GROUP BY governorate_id
),
sub_stats AS (
    SELECT
        r.governorate_id,
        COALESCE(SUM(s.books_submitted_count), 0) AS books_submitted_total
    FROM competition_submissions s
    JOIN competition_registrations r ON r.id = s.registration_id
    GROUP BY r.governorate_id
),
win_stats AS (
    SELECT
        governorate_id,
        COUNT(*) AS winners_count,
        COALESCE(SUM(prize_amount_egp), 0) AS total_prizes_egp
    FROM competition_winners
    GROUP BY governorate_id
)
SELECT
    g.id AS governorate_id,
    g.code,
    g.name,
    COALESCE(r.registered_participants, 0) AS registered_participants,
    COALESCE(r.active_participants, 0) AS active_participants,
    COALESCE(s.books_submitted_total, 0) AS books_submitted_total,
    COALESCE(w.winners_count, 0) AS winners_count,
    COALESCE(w.total_prizes_egp, 0) AS total_prizes_egp
FROM governorates_regions g
LEFT JOIN reg_stats r ON r.governorate_id = g.id
LEFT JOIN sub_stats s ON s.governorate_id = g.id
LEFT JOIN win_stats w ON w.governorate_id = g.id;

CREATE UNIQUE INDEX ux_mv_governorate_competition_performance
    ON mv_governorate_competition_performance (governorate_id);

-- Isolated strictly from AI simulator tables (ai_evaluations)
CREATE MATERIALIZED VIEW mv_evaluation_statistics AS
SELECT
    e.season_id,
    e.stage_id,
    e.rubric_id,
    COUNT(*) AS evaluations_count,
    ROUND(AVG(e.total_score)::NUMERIC, 2)::DOUBLE PRECISION AS avg_score,
    MIN(e.total_score) AS min_score,
    MAX(e.total_score) AS max_score
FROM evaluations e
GROUP BY e.season_id, e.stage_id, e.rubric_id;

CREATE UNIQUE INDEX ux_mv_evaluation_statistics
    ON mv_evaluation_statistics (season_id, stage_id, rubric_id);

CREATE MATERIALIZED VIEW mv_historical_season_results AS
SELECT
    w.id AS winner_id,
    w.season_id,
    s.code AS season_code,
    w.category_id,
    c.code AS category_code,
    w.user_id,
    w.governorate_id,
    w.rank_tier,
    w.rank_position,
    w.prize_amount_egp,
    w.awarded_at
FROM competition_winners w
JOIN competition_seasons s ON s.id = w.season_id
JOIN competition_categories c ON c.id = w.category_id;

CREATE UNIQUE INDEX ux_mv_historical_season_results
    ON mv_historical_season_results (winner_id);

-- ── 6. ROW-LEVEL SECURITY (ENABLE + FORCE) ──────────────────────────────────
-- Fixes vs. PDF: recommendation_logs, social_shares, user_follows are now RLS-scoped.

-- Helper macro to install standard owner-or-staff RLS policy on tables with a user_id column
DO $$
DECLARE
    owner_tables TEXT[] := ARRAY[
        'users', 'coordinator_profiles', 'coordinator_verifications', 'coordinator_assignments',
        'mfa_methods', 'mfa_challenges', 'refresh_tokens', 'password_reset_tokens',
        'user_settings', 'api_keys', 'book_shelves', 'user_books', 'user_favorite_books',
        'user_favorite_categories', 'book_submissions', 'reading_sessions', 'book_annotations',
        'reviews', 'book_comments', 'quotes', 'recommendation_logs', 'ai_interview_sessions',
        'ai_messages', 'ai_improvement_plans', 'ai_request_logs', 'community_members',
        'community_posts', 'post_reactions', 'discussion_threads', 'thread_votes',
        'user_club_memberships', 'poll_votes', 'social_shares', 'competition_registrations',
        'competition_submissions', 'competition_submission_items', 'competition_results',
        'user_challenges', 'user_achievements', 'point_transactions', 'user_daily_activity',
        'user_streaks', 'streak_recovery_events', 'notifications', 'notification_audit',
        'conversation_participants', 'complaints', 'broadcast_recipients',
        'broadcast_delivery_attempts', 'analytics_events', 'changes', 'sync_conflicts'
    ];
    t TEXT;
    uid_col TEXT;
BEGIN
    FOREACH t IN ARRAY owner_tables
    LOOP
        uid_col := CASE WHEN t = 'users' THEN 'id' ELSE 'user_id' END;
        EXECUTE format('ALTER TABLE %I ENABLE ROW LEVEL SECURITY', t);
        EXECUTE format('ALTER TABLE %I FORCE ROW LEVEL SECURITY', t);
        EXECUTE format('DROP POLICY IF EXISTS p_%I_owner_or_staff ON %I', t, t);
        EXECUTE format(
            'CREATE POLICY p_%I_owner_or_staff ON %I FOR ALL TO nrp_app USING (%I = nrp_current_user_id() OR nrp_is_staff()) WITH CHECK (%I = nrp_current_user_id() OR nrp_is_staff())',
            t, t, uid_col, uid_col
        );
    END LOOP;
END
$$;

-- Tables keyed by different owner columns or parent FKs
DO $$
DECLARE
    tbl TEXT;
BEGIN
    FOREACH tbl IN ARRAY ARRAY[
        'governorates_stats', 'user_follows', 'book_submission_assets',
        'ai_interview_questions', 'ai_interview_answers', 'ai_evaluations',
        'ai_evaluation_scores', 'ai_recommendations', 'communities', 'book_clubs',
        'competition_stage_history', 'evaluation_assignments', 'evaluations',
        'evaluation_scores', 'content_reports', 'conversations', 'direct_messages',
        'complaint_updates', 'report_exports', 'broadcast_campaigns', 'audit_logs'
    ]
    LOOP
        EXECUTE format('ALTER TABLE %I ENABLE ROW LEVEL SECURITY', tbl);
        EXECUTE format('ALTER TABLE %I FORCE ROW LEVEL SECURITY', tbl);
    END LOOP;
END
$$;

-- governorates_stats: readable by all authenticated app requests, writable only by staff
DROP POLICY IF EXISTS p_gov_stats_read ON governorates_stats;
CREATE POLICY p_gov_stats_read ON governorates_stats FOR SELECT TO nrp_app, nrp_readonly USING (TRUE);
DROP POLICY IF EXISTS p_gov_stats_write ON governorates_stats;
CREATE POLICY p_gov_stats_write ON governorates_stats FOR ALL TO nrp_app USING (nrp_is_staff()) WITH CHECK (nrp_is_staff());

-- user_follows: users manage their own outgoing follows, see follows involving them
DROP POLICY IF EXISTS p_user_follows_read ON user_follows;
CREATE POLICY p_user_follows_read ON user_follows FOR SELECT TO nrp_app
    USING (follower_id = nrp_current_user_id() OR following_id = nrp_current_user_id() OR nrp_is_staff());
DROP POLICY IF EXISTS p_user_follows_write ON user_follows;
CREATE POLICY p_user_follows_write ON user_follows FOR INSERT TO nrp_app
    WITH CHECK (follower_id = nrp_current_user_id() OR nrp_is_admin());
DROP POLICY IF EXISTS p_user_follows_del ON user_follows;
CREATE POLICY p_user_follows_del ON user_follows FOR DELETE TO nrp_app
    USING (follower_id = nrp_current_user_id() OR nrp_is_admin());

-- Child AI / submission / evaluation / complaint policies scoped via parent ownership
DROP POLICY IF EXISTS p_bsa_scope ON book_submission_assets;
CREATE POLICY p_bsa_scope ON book_submission_assets FOR ALL TO nrp_app
    USING (nrp_is_staff() OR EXISTS (SELECT 1 FROM book_submissions bs WHERE bs.id = submission_id AND bs.user_id = nrp_current_user_id()))
    WITH CHECK (nrp_is_staff() OR EXISTS (SELECT 1 FROM book_submissions bs WHERE bs.id = submission_id AND bs.user_id = nrp_current_user_id()));

DROP POLICY IF EXISTS p_ai_q_scope ON ai_interview_questions;
CREATE POLICY p_ai_q_scope ON ai_interview_questions FOR ALL TO nrp_app
    USING (nrp_is_staff() OR EXISTS (SELECT 1 FROM ai_interview_sessions s WHERE s.id = ai_session_id AND s.user_id = nrp_current_user_id()))
    WITH CHECK (nrp_is_staff() OR EXISTS (SELECT 1 FROM ai_interview_sessions s WHERE s.id = ai_session_id AND s.user_id = nrp_current_user_id()));

DROP POLICY IF EXISTS p_ai_a_scope ON ai_interview_answers;
CREATE POLICY p_ai_a_scope ON ai_interview_answers FOR ALL TO nrp_app
    USING (nrp_is_staff() OR EXISTS (SELECT 1 FROM ai_interview_sessions s WHERE s.id = ai_session_id AND s.user_id = nrp_current_user_id()))
    WITH CHECK (nrp_is_staff() OR EXISTS (SELECT 1 FROM ai_interview_sessions s WHERE s.id = ai_session_id AND s.user_id = nrp_current_user_id()));

DROP POLICY IF EXISTS p_ai_eval_scope ON ai_evaluations;
CREATE POLICY p_ai_eval_scope ON ai_evaluations FOR ALL TO nrp_app
    USING (nrp_is_staff() OR EXISTS (SELECT 1 FROM ai_interview_sessions s WHERE s.id = ai_session_id AND s.user_id = nrp_current_user_id()))
    WITH CHECK (nrp_is_staff() OR EXISTS (SELECT 1 FROM ai_interview_sessions s WHERE s.id = ai_session_id AND s.user_id = nrp_current_user_id()));

DROP POLICY IF EXISTS p_ai_eval_scores_scope ON ai_evaluation_scores;
CREATE POLICY p_ai_eval_scores_scope ON ai_evaluation_scores FOR ALL TO nrp_app
    USING (nrp_is_staff() OR EXISTS (
        SELECT 1 FROM ai_evaluations e JOIN ai_interview_sessions s ON s.id = e.ai_session_id
        WHERE e.id = ai_evaluation_id AND s.user_id = nrp_current_user_id()))
    WITH CHECK (nrp_is_staff() OR EXISTS (
        SELECT 1 FROM ai_evaluations e JOIN ai_interview_sessions s ON s.id = e.ai_session_id
        WHERE e.id = ai_evaluation_id AND s.user_id = nrp_current_user_id()));

DROP POLICY IF EXISTS p_ai_rec_scope ON ai_recommendations;
CREATE POLICY p_ai_rec_scope ON ai_recommendations FOR ALL TO nrp_app
    USING (nrp_is_staff() OR EXISTS (SELECT 1 FROM ai_improvement_plans p WHERE p.id = plan_id AND p.user_id = nrp_current_user_id()))
    WITH CHECK (nrp_is_staff() OR EXISTS (SELECT 1 FROM ai_improvement_plans p WHERE p.id = plan_id AND p.user_id = nrp_current_user_id()));

DROP POLICY IF EXISTS p_communities_read ON communities;
CREATE POLICY p_communities_read ON communities FOR SELECT TO nrp_app, nrp_readonly USING (is_active OR nrp_is_staff());
DROP POLICY IF EXISTS p_communities_write ON communities;
CREATE POLICY p_communities_write ON communities FOR ALL TO nrp_app
    USING (owner_id = nrp_current_user_id() OR nrp_is_staff())
    WITH CHECK (owner_id = nrp_current_user_id() OR nrp_is_staff());

DROP POLICY IF EXISTS p_book_clubs_read ON book_clubs;
CREATE POLICY p_book_clubs_read ON book_clubs FOR SELECT TO nrp_app, nrp_readonly USING (TRUE);
DROP POLICY IF EXISTS p_book_clubs_write ON book_clubs;
CREATE POLICY p_book_clubs_write ON book_clubs FOR ALL TO nrp_app USING (nrp_is_staff()) WITH CHECK (nrp_is_staff());

DROP POLICY IF EXISTS p_stage_hist_scope ON competition_stage_history;
CREATE POLICY p_stage_hist_scope ON competition_stage_history FOR SELECT TO nrp_app
    USING (nrp_is_staff() OR EXISTS (SELECT 1 FROM competition_registrations r WHERE r.id = registration_id AND r.user_id = nrp_current_user_id()));
DROP POLICY IF EXISTS p_stage_hist_write ON competition_stage_history;
CREATE POLICY p_stage_hist_write ON competition_stage_history FOR INSERT TO nrp_app WITH CHECK (nrp_is_staff());

-- Official judging isolated strictly to assigned evaluators and admins
DROP POLICY IF EXISTS p_eval_assign_scope ON evaluation_assignments;
CREATE POLICY p_eval_assign_scope ON evaluation_assignments FOR ALL TO nrp_app
    USING (evaluator_user_id = nrp_current_user_id() OR nrp_is_staff())
    WITH CHECK (nrp_is_staff());

DROP POLICY IF EXISTS p_evaluations_scope ON evaluations;
CREATE POLICY p_evaluations_scope ON evaluations FOR ALL TO nrp_app
    USING (evaluator_user_id = nrp_current_user_id() OR nrp_is_staff())
    WITH CHECK (evaluator_user_id = nrp_current_user_id() AND nrp_is_evaluator_or_admin());

DROP POLICY IF EXISTS p_eval_scores_scope ON evaluation_scores;
CREATE POLICY p_eval_scores_scope ON evaluation_scores FOR ALL TO nrp_app
    USING (nrp_is_staff() OR EXISTS (SELECT 1 FROM evaluations e WHERE e.id = evaluation_id AND e.evaluator_user_id = nrp_current_user_id()))
    WITH CHECK (EXISTS (SELECT 1 FROM evaluations e WHERE e.id = evaluation_id AND e.evaluator_user_id = nrp_current_user_id() AND nrp_is_evaluator_or_admin()));

DROP POLICY IF EXISTS p_content_reports_scope ON content_reports;
CREATE POLICY p_content_reports_scope ON content_reports FOR ALL TO nrp_app
    USING (reporter_user_id = nrp_current_user_id() OR nrp_is_staff())
    WITH CHECK (reporter_user_id = nrp_current_user_id() OR nrp_is_staff());

DROP POLICY IF EXISTS p_conversations_scope ON conversations;
CREATE POLICY p_conversations_scope ON conversations FOR ALL TO nrp_app
    USING (nrp_is_staff() OR created_by_user_id = nrp_current_user_id() OR EXISTS (
        SELECT 1 FROM conversation_participants cp WHERE cp.conversation_id = id AND cp.user_id = nrp_current_user_id()))
    WITH CHECK (nrp_is_staff() OR created_by_user_id = nrp_current_user_id());

DROP POLICY IF EXISTS p_direct_messages_scope ON direct_messages;
CREATE POLICY p_direct_messages_scope ON direct_messages FOR ALL TO nrp_app
    USING (nrp_is_staff() OR sender_user_id = nrp_current_user_id() OR EXISTS (
        SELECT 1 FROM conversation_participants cp WHERE cp.conversation_id = direct_messages.conversation_id AND cp.user_id = nrp_current_user_id()))
    WITH CHECK (nrp_is_staff() OR (sender_user_id = nrp_current_user_id() AND EXISTS (
        SELECT 1 FROM conversation_participants cp WHERE cp.conversation_id = direct_messages.conversation_id AND cp.user_id = nrp_current_user_id())));

DROP POLICY IF EXISTS p_complaint_updates_scope ON complaint_updates;
CREATE POLICY p_complaint_updates_scope ON complaint_updates FOR ALL TO nrp_app
    USING (nrp_is_staff() OR EXISTS (SELECT 1 FROM complaints c WHERE c.id = complaint_id AND c.user_id = nrp_current_user_id()))
    WITH CHECK (nrp_is_staff() OR (author_user_id = nrp_current_user_id() AND EXISTS (
        SELECT 1 FROM complaints c WHERE c.id = complaint_id AND c.user_id = nrp_current_user_id())));

DROP POLICY IF EXISTS p_report_exports_scope ON report_exports;
CREATE POLICY p_report_exports_scope ON report_exports FOR ALL TO nrp_app
    USING (coordinator_user_id = nrp_current_user_id() OR nrp_is_staff())
    WITH CHECK (coordinator_user_id = nrp_current_user_id() OR nrp_is_staff());

DROP POLICY IF EXISTS p_broadcast_campaigns_read ON broadcast_campaigns;
CREATE POLICY p_broadcast_campaigns_read ON broadcast_campaigns FOR SELECT TO nrp_app, nrp_readonly USING (TRUE);
DROP POLICY IF EXISTS p_broadcast_campaigns_write ON broadcast_campaigns;
CREATE POLICY p_broadcast_campaigns_write ON broadcast_campaigns FOR ALL TO nrp_app USING (nrp_is_staff()) WITH CHECK (nrp_is_staff());

-- audit_logs: append-only for app, readable only by staff/admin (never UPDATE/DELETE)
DROP POLICY IF EXISTS p_audit_logs_insert ON audit_logs;
CREATE POLICY p_audit_logs_insert ON audit_logs FOR INSERT TO nrp_app WITH CHECK (TRUE);
DROP POLICY IF EXISTS p_audit_logs_read ON audit_logs;
CREATE POLICY p_audit_logs_read ON audit_logs FOR SELECT TO nrp_app USING (nrp_is_staff());

-- Pre-auth transaction-local policies (only active when AuthService sets app.auth_flow='true' via set_config(..., true))
DROP POLICY IF EXISTS p_users_auth_flow ON users;
CREATE POLICY p_users_auth_flow ON users FOR ALL TO nrp_app
    USING (current_setting('app.auth_flow', true) = 'true')
    WITH CHECK (current_setting('app.auth_flow', true) = 'true');

DROP POLICY IF EXISTS p_user_settings_auth_flow ON user_settings;
CREATE POLICY p_user_settings_auth_flow ON user_settings FOR INSERT TO nrp_app
    WITH CHECK (current_setting('app.auth_flow', true) = 'true');

DROP POLICY IF EXISTS p_refresh_tokens_auth_flow ON refresh_tokens;
CREATE POLICY p_refresh_tokens_auth_flow ON refresh_tokens FOR ALL TO nrp_app
    USING (current_setting('app.auth_flow', true) = 'true')
    WITH CHECK (current_setting('app.auth_flow', true) = 'true');

-- Atomic SECURITY DEFINER trigger to recalculate books.average_rating across all non-deleted reviews
CREATE OR REPLACE FUNCTION recalculate_book_rating()
RETURNS TRIGGER
LANGUAGE plpgsql
SECURITY DEFINER
SET search_path = public
AS $$
DECLARE
    target_book_id BIGINT;
BEGIN
    target_book_id := COALESCE(NEW.book_id, OLD.book_id);
    UPDATE books
    SET average_rating = (
        SELECT ROUND(AVG(r.rating)::NUMERIC, 1)::DOUBLE PRECISION
        FROM reviews r
        WHERE r.book_id = target_book_id AND NOT r.is_deleted
    )
    WHERE id = target_book_id;
    RETURN COALESCE(NEW, OLD);
END;
$$;

DROP TRIGGER IF EXISTS trg_reviews_recalc_book_rating ON reviews;
CREATE TRIGGER trg_reviews_recalc_book_rating
    AFTER INSERT OR UPDATE OF rating, is_deleted OR DELETE ON reviews
    FOR EACH ROW EXECUTE FUNCTION recalculate_book_rating();

-- ── 7. LEAST-PRIVILEGE GRANTS ───────────────────────────────────────────────

GRANT USAGE ON SCHEMA public TO nrp_app, nrp_readonly;
GRANT SELECT, INSERT, UPDATE, DELETE ON ALL TABLES IN SCHEMA public TO nrp_app;
GRANT USAGE, SELECT ON ALL SEQUENCES IN SCHEMA public TO nrp_app;
REVOKE UPDATE, DELETE, TRUNCATE ON audit_logs FROM nrp_app;
GRANT EXECUTE ON ALL FUNCTIONS IN SCHEMA public TO nrp_app;

-- nrp_readonly gets SELECT only on global/reporting objects (RLS blocks private tables automatically)
GRANT SELECT ON ALL TABLES IN SCHEMA public TO nrp_readonly;
