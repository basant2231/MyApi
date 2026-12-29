-- ============================================================================
-- National Reading Project (NRP) — Extended View Refresh Helper & Grants
-- File: database/v5/008_matview_refresh_and_security.sql
-- Safe to re-run (idempotent).
--
-- Notes:
--   1. `REFRESH MATERIALIZED VIEW CONCURRENTLY` cannot run inside a function
--      transaction block; for high-scale production use an out-of-band worker
--      running each `CONCURRENTLY` statement directly as the view owner.
--   2. This SECURITY DEFINER helper allows admin-only API endpoints to refresh
--      all 5 materialized views cleanly without granting table ownership to `nrp_app`.
--   3. Ensures `nrp_app` can read all 6 views and 5 materialized views.
-- ============================================================================

CREATE OR REPLACE FUNCTION refresh_nrp_materialized_views()
RETURNS TABLE (
    view_name TEXT,
    refreshed_at TIMESTAMPTZ
)
LANGUAGE plpgsql
SECURITY DEFINER
SET search_path = public
AS $$
BEGIN
    IF NOT nrp_is_admin() THEN
        RAISE EXCEPTION 'Only admin users may refresh materialized views.'
            USING ERRCODE = '42501';
    END IF;

    REFRESH MATERIALIZED VIEW mv_user_reading_activity;
    view_name := 'mv_user_reading_activity'; refreshed_at := NOW(); RETURN NEXT;

    REFRESH MATERIALIZED VIEW mv_season_category_rankings;
    view_name := 'mv_season_category_rankings'; refreshed_at := NOW(); RETURN NEXT;

    REFRESH MATERIALIZED VIEW mv_governorate_competition_performance;
    view_name := 'mv_governorate_competition_performance'; refreshed_at := NOW(); RETURN NEXT;

    REFRESH MATERIALIZED VIEW mv_evaluation_statistics;
    view_name := 'mv_evaluation_statistics'; refreshed_at := NOW(); RETURN NEXT;

    REFRESH MATERIALIZED VIEW mv_historical_season_results;
    view_name := 'mv_historical_season_results'; refreshed_at := NOW(); RETURN NEXT;
END;
$$;

REVOKE ALL ON FUNCTION refresh_nrp_materialized_views() FROM PUBLIC, nrp_readonly;
GRANT EXECUTE ON FUNCTION refresh_nrp_materialized_views() TO nrp_app;

-- Ensure read grants on all 6 views + 5 materialized views
GRANT SELECT ON
    bookmarks_view, highlights_view, notes_view,
    v_books_catalog, v_community_activity, v_user_reading_stats,
    mv_user_reading_activity, mv_season_category_rankings,
    mv_governorate_competition_performance, mv_evaluation_statistics,
    mv_historical_season_results
TO nrp_app, nrp_readonly;

-- Split evaluation_assignments RLS: evaluators may read and update status on their own assigned rows;
-- only staff may create, reassign, or delete assignments.
DROP POLICY IF EXISTS p_eval_assign_scope ON evaluation_assignments;
DROP POLICY IF EXISTS p_eval_assign_select ON evaluation_assignments;
DROP POLICY IF EXISTS p_eval_assign_insert ON evaluation_assignments;
DROP POLICY IF EXISTS p_eval_assign_update ON evaluation_assignments;
DROP POLICY IF EXISTS p_eval_assign_delete ON evaluation_assignments;
CREATE POLICY p_eval_assign_select ON evaluation_assignments FOR SELECT TO nrp_app
    USING (evaluator_user_id = nrp_current_user_id() OR nrp_is_staff());
CREATE POLICY p_eval_assign_insert ON evaluation_assignments FOR INSERT TO nrp_app
    WITH CHECK (nrp_is_staff());
CREATE POLICY p_eval_assign_update ON evaluation_assignments FOR UPDATE TO nrp_app
    USING (evaluator_user_id = nrp_current_user_id() OR nrp_is_staff())
    WITH CHECK (nrp_is_staff() OR (evaluator_user_id = nrp_current_user_id() AND nrp_is_evaluator_or_admin()));
CREATE POLICY p_eval_assign_delete ON evaluation_assignments FOR DELETE TO nrp_app
    USING (nrp_is_staff());

-- Allow anyone to read public published competition results (draft/unapproved stay hidden)
DROP POLICY IF EXISTS p_competition_results_published_read ON competition_results;
CREATE POLICY p_competition_results_published_read ON competition_results FOR SELECT TO nrp_app, nrp_readonly
    USING (is_approved AND published_at IS NOT NULL);

-- Split reviews RLS so non-deleted book reviews are publicly readable while writes stay owner/staff-only
DROP POLICY IF EXISTS p_reviews_owner_or_staff ON reviews;
DROP POLICY IF EXISTS p_reviews_read ON reviews;
DROP POLICY IF EXISTS p_reviews_insert ON reviews;
DROP POLICY IF EXISTS p_reviews_update ON reviews;
DROP POLICY IF EXISTS p_reviews_delete ON reviews;
CREATE POLICY p_reviews_read ON reviews FOR SELECT TO nrp_app, nrp_readonly
    USING (NOT is_deleted OR user_id = nrp_current_user_id() OR nrp_is_staff());
CREATE POLICY p_reviews_insert ON reviews FOR INSERT TO nrp_app
    WITH CHECK (user_id = nrp_current_user_id() OR nrp_is_staff());
CREATE POLICY p_reviews_update ON reviews FOR UPDATE TO nrp_app
    USING (user_id = nrp_current_user_id() OR nrp_is_staff())
    WITH CHECK (user_id = nrp_current_user_id() OR nrp_is_staff());
CREATE POLICY p_reviews_delete ON reviews FOR DELETE TO nrp_app
    USING (user_id = nrp_current_user_id() OR nrp_is_staff());
