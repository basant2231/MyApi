-- ============================================================================
-- National Reading Project (NRP) — Counter Discrepancy Checks & Reconciliation
-- File: database/v5/006_counter_reconciliation.sql
-- Safe to re-run (idempotent). Uses actual NRP v5.0 table/column names.
-- ============================================================================

-- Read-only discrepancy report across all 8 maintained counters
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
    );
$$;

-- Reconcile all 8 counters (for scheduled monthly/weekly job or incident recovery)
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
END;
$$;

REVOKE ALL ON FUNCTION reconcile_all_counters() FROM PUBLIC, nrp_readonly;
REVOKE ALL ON FUNCTION check_counter_discrepancies() FROM PUBLIC;
GRANT EXECUTE ON FUNCTION check_counter_discrepancies() TO nrp_app, nrp_readonly;

-- Append-only audit writer (avoids INSERT ... RETURNING failing SELECT RLS for non-staff)
CREATE OR REPLACE FUNCTION append_audit_log(
    p_actor_user_id BIGINT,
    p_action VARCHAR(80),
    p_entity_type VARCHAR(60),
    p_entity_id VARCHAR(64),
    p_new_values JSONB,
    p_ip_address INET,
    p_user_agent VARCHAR(256)
)
RETURNS VOID
LANGUAGE sql
SECURITY DEFINER
SET search_path = public
AS $$
    INSERT INTO audit_logs (
        actor_user_id, action, entity_type, entity_id, new_values, ip_address, user_agent, created_at
    ) VALUES (
        p_actor_user_id, p_action, p_entity_type, p_entity_id, p_new_values, p_ip_address, p_user_agent, NOW()
    );
$$;

REVOKE ALL ON FUNCTION append_audit_log(BIGINT, VARCHAR, VARCHAR, VARCHAR, JSONB, INET, VARCHAR) FROM PUBLIC, nrp_readonly;
GRANT EXECUTE ON FUNCTION append_audit_log(BIGINT, VARCHAR, VARCHAR, VARCHAR, JSONB, INET, VARCHAR) TO nrp_app;
