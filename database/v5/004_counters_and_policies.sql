-- ============================================================================
-- National Reading Project (NRP) — Counter Maintenance Triggers & RLS Fix
-- File: database/v5/004_counters_and_policies.sql
-- Safe to re-run (idempotent).
--
-- Fixes & Additions:
--   1. Split book_comments RLS so anyone can SELECT status='visible' comments,
--      while INSERT/UPDATE/DELETE remain strictly owner-or-staff.
--   2. Atomic SECURITY DEFINER triggers for 7 core denormalized counters:
--      - community_posts.like_count     (from post_reactions where type != 'bookmark')
--      - community_posts.comment_count  (from discussion_threads where NOT is_deleted)
--      - discussion_threads.like_count  (from thread_votes sum clamped >= 0)
--      - communities.member_count       (from community_members where status = 'active')
--      - book_clubs.member_count        (from user_club_memberships where is_active)
--      - poll_options.vote_count        (from poll_votes)
--      - books.read_count               (from user_books where read_status = 'finished' and NOT is_deleted)
--   Note: books.average_rating is already maintained by trg_reviews_recalc_book_rating.
-- ============================================================================

-- 1. Fix book_comments SELECT visibility
DROP POLICY IF EXISTS p_book_comments_owner_or_staff ON book_comments;
DROP POLICY IF EXISTS p_book_comments_read_visible ON book_comments;
DROP POLICY IF EXISTS p_book_comments_insert ON book_comments;
DROP POLICY IF EXISTS p_book_comments_update ON book_comments;
DROP POLICY IF EXISTS p_book_comments_delete ON book_comments;

CREATE POLICY p_book_comments_read_visible ON book_comments
    FOR SELECT TO nrp_app, nrp_readonly
    USING (status = 'visible' OR user_id = nrp_current_user_id() OR nrp_is_staff());

CREATE POLICY p_book_comments_insert ON book_comments
    FOR INSERT TO nrp_app
    WITH CHECK (user_id = nrp_current_user_id() OR nrp_is_staff());

CREATE POLICY p_book_comments_update ON book_comments
    FOR UPDATE TO nrp_app
    USING (user_id = nrp_current_user_id() OR nrp_is_staff())
    WITH CHECK (user_id = nrp_current_user_id() OR nrp_is_staff());

CREATE POLICY p_book_comments_delete ON book_comments
    FOR DELETE TO nrp_app
    USING (user_id = nrp_current_user_id() OR nrp_is_staff());

-- 2. Counter maintenance triggers (SECURITY DEFINER + pinned search_path)

CREATE OR REPLACE FUNCTION sync_post_like_count()
RETURNS TRIGGER LANGUAGE plpgsql SECURITY DEFINER SET search_path = public AS $$
DECLARE
    target_id BIGINT;
BEGIN
    target_id := COALESCE(NEW.post_id, OLD.post_id);
    UPDATE community_posts
    SET like_count = (
        SELECT COUNT(*) FROM post_reactions
        WHERE post_id = target_id AND type <> 'bookmark'
    )
    WHERE id = target_id;
    RETURN COALESCE(NEW, OLD);
END;
$$;

DROP TRIGGER IF EXISTS trg_post_reactions_like_count ON post_reactions;
CREATE TRIGGER trg_post_reactions_like_count
    AFTER INSERT OR UPDATE OF type, post_id OR DELETE ON post_reactions
    FOR EACH ROW EXECUTE FUNCTION sync_post_like_count();

CREATE OR REPLACE FUNCTION sync_post_comment_count()
RETURNS TRIGGER LANGUAGE plpgsql SECURITY DEFINER SET search_path = public AS $$
DECLARE
    target_id BIGINT;
BEGIN
    target_id := COALESCE(NEW.post_id, OLD.post_id);
    UPDATE community_posts
    SET comment_count = (
        SELECT COUNT(*) FROM discussion_threads
        WHERE post_id = target_id AND NOT is_deleted
    )
    WHERE id = target_id;
    RETURN COALESCE(NEW, OLD);
END;
$$;

DROP TRIGGER IF EXISTS trg_discussion_threads_comment_count ON discussion_threads;
CREATE TRIGGER trg_discussion_threads_comment_count
    AFTER INSERT OR UPDATE OF is_deleted, post_id OR DELETE ON discussion_threads
    FOR EACH ROW EXECUTE FUNCTION sync_post_comment_count();

CREATE OR REPLACE FUNCTION sync_thread_like_count()
RETURNS TRIGGER LANGUAGE plpgsql SECURITY DEFINER SET search_path = public AS $$
DECLARE
    target_id BIGINT;
BEGIN
    target_id := COALESCE(NEW.thread_id, OLD.thread_id);
    UPDATE discussion_threads
    SET like_count = GREATEST(0, COALESCE((
        SELECT SUM(vote_value) FROM thread_votes WHERE thread_id = target_id
    ), 0))
    WHERE id = target_id;
    RETURN COALESCE(NEW, OLD);
END;
$$;

DROP TRIGGER IF EXISTS trg_thread_votes_like_count ON thread_votes;
CREATE TRIGGER trg_thread_votes_like_count
    AFTER INSERT OR UPDATE OF vote_value, thread_id OR DELETE ON thread_votes
    FOR EACH ROW EXECUTE FUNCTION sync_thread_like_count();

CREATE OR REPLACE FUNCTION sync_community_member_count()
RETURNS TRIGGER LANGUAGE plpgsql SECURITY DEFINER SET search_path = public AS $$
DECLARE
    target_id BIGINT;
BEGIN
    target_id := COALESCE(NEW.community_id, OLD.community_id);
    UPDATE communities
    SET member_count = (
        SELECT COUNT(*) FROM community_members
        WHERE community_id = target_id AND status = 'active'
    )
    WHERE id = target_id;
    RETURN COALESCE(NEW, OLD);
END;
$$;

DROP TRIGGER IF EXISTS trg_community_members_count ON community_members;
CREATE TRIGGER trg_community_members_count
    AFTER INSERT OR UPDATE OF status, community_id OR DELETE ON community_members
    FOR EACH ROW EXECUTE FUNCTION sync_community_member_count();

CREATE OR REPLACE FUNCTION sync_club_member_count()
RETURNS TRIGGER LANGUAGE plpgsql SECURITY DEFINER SET search_path = public AS $$
DECLARE
    target_id BIGINT;
BEGIN
    target_id := COALESCE(NEW.club_id, OLD.club_id);
    UPDATE book_clubs
    SET member_count = (
        SELECT COUNT(*) FROM user_club_memberships
        WHERE club_id = target_id AND is_active
    )
    WHERE id = target_id;
    RETURN COALESCE(NEW, OLD);
END;
$$;

DROP TRIGGER IF EXISTS trg_club_memberships_count ON user_club_memberships;
CREATE TRIGGER trg_club_memberships_count
    AFTER INSERT OR UPDATE OF is_active, club_id OR DELETE ON user_club_memberships
    FOR EACH ROW EXECUTE FUNCTION sync_club_member_count();

CREATE OR REPLACE FUNCTION sync_poll_option_vote_count()
RETURNS TRIGGER LANGUAGE plpgsql SECURITY DEFINER SET search_path = public AS $$
DECLARE
    target_id BIGINT;
BEGIN
    target_id := COALESCE(NEW.option_id, OLD.option_id);
    UPDATE poll_options
    SET vote_count = (
        SELECT COUNT(*) FROM poll_votes WHERE option_id = target_id
    )
    WHERE id = target_id;
    RETURN COALESCE(NEW, OLD);
END;
$$;

DROP TRIGGER IF EXISTS trg_poll_votes_option_count ON poll_votes;
CREATE TRIGGER trg_poll_votes_option_count
    AFTER INSERT OR UPDATE OF option_id OR DELETE ON poll_votes
    FOR EACH ROW EXECUTE FUNCTION sync_poll_option_vote_count();

CREATE OR REPLACE FUNCTION sync_book_read_count()
RETURNS TRIGGER LANGUAGE plpgsql SECURITY DEFINER SET search_path = public AS $$
DECLARE
    target_id BIGINT;
BEGIN
    target_id := COALESCE(NEW.book_id, OLD.book_id);
    UPDATE books
    SET read_count = (
        SELECT COUNT(*) FROM user_books
        WHERE book_id = target_id AND read_status = 'finished' AND NOT is_deleted
    )
    WHERE id = target_id;
    RETURN COALESCE(NEW, OLD);
END;
$$;

DROP TRIGGER IF EXISTS trg_user_books_read_count ON user_books;
CREATE TRIGGER trg_user_books_read_count
    AFTER INSERT OR UPDATE OF read_status, is_deleted, book_id OR DELETE ON user_books
    FOR EACH ROW EXECUTE FUNCTION sync_book_read_count();
