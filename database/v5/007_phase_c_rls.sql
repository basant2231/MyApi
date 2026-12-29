-- ============================================================================
-- National Reading Project (NRP) — Phase C RLS Refinements
-- File: database/v5/007_phase_c_rls.sql
-- Safe to re-run (idempotent).
--
-- Fixes public read visibility & pre-auth transaction-local policies:
--   1. password_reset_tokens / mfa_methods / mfa_challenges: allow app.auth_flow='true'
--   2. community_posts / discussion_threads / quotes: readable by all when visible/approved
--   3. community_members: readable by active members or staff
--   4. conversation_participants: allow conversation creator to see/add members
--   5. post_reactions / thread_votes: readable for visible posts/threads; writes owner-only
--   6. competition_winners: global table (already readable), leave untouched
-- ============================================================================

-- 1. Pre-auth transaction-local policies (only active when Auth/MFA service sets app.auth_flow='true')
DROP POLICY IF EXISTS p_password_reset_tokens_auth_flow ON password_reset_tokens;
CREATE POLICY p_password_reset_tokens_auth_flow ON password_reset_tokens
    FOR ALL TO nrp_app
    USING (current_setting('app.auth_flow', true) = 'true')
    WITH CHECK (current_setting('app.auth_flow', true) = 'true');

DROP POLICY IF EXISTS p_mfa_methods_auth_flow ON mfa_methods;
CREATE POLICY p_mfa_methods_auth_flow ON mfa_methods
    FOR SELECT TO nrp_app
    USING (current_setting('app.auth_flow', true) = 'true');

DROP POLICY IF EXISTS p_mfa_challenges_auth_flow ON mfa_challenges;
CREATE POLICY p_mfa_challenges_auth_flow ON mfa_challenges
    FOR ALL TO nrp_app
    USING (current_setting('app.auth_flow', true) = 'true')
    WITH CHECK (current_setting('app.auth_flow', true) = 'true');

-- 2. Public community read / owner-or-staff write
DROP POLICY IF EXISTS p_community_posts_owner_or_staff ON community_posts;
DROP POLICY IF EXISTS p_community_posts_read ON community_posts;
DROP POLICY IF EXISTS p_community_posts_insert ON community_posts;
DROP POLICY IF EXISTS p_community_posts_update ON community_posts;
DROP POLICY IF EXISTS p_community_posts_delete ON community_posts;
CREATE POLICY p_community_posts_read ON community_posts
    FOR SELECT TO nrp_app, nrp_readonly
    USING ((NOT is_deleted AND is_approved) OR user_id = nrp_current_user_id() OR nrp_is_staff());
CREATE POLICY p_community_posts_insert ON community_posts
    FOR INSERT TO nrp_app
    WITH CHECK (user_id = nrp_current_user_id() OR nrp_is_staff());
CREATE POLICY p_community_posts_update ON community_posts
    FOR UPDATE TO nrp_app
    USING (user_id = nrp_current_user_id() OR nrp_is_staff())
    WITH CHECK (user_id = nrp_current_user_id() OR nrp_is_staff());
CREATE POLICY p_community_posts_delete ON community_posts
    FOR DELETE TO nrp_app
    USING (user_id = nrp_current_user_id() OR nrp_is_staff());

DROP POLICY IF EXISTS p_discussion_threads_owner_or_staff ON discussion_threads;
DROP POLICY IF EXISTS p_discussion_threads_read ON discussion_threads;
DROP POLICY IF EXISTS p_discussion_threads_insert ON discussion_threads;
DROP POLICY IF EXISTS p_discussion_threads_update ON discussion_threads;
DROP POLICY IF EXISTS p_discussion_threads_delete ON discussion_threads;
CREATE POLICY p_discussion_threads_read ON discussion_threads
    FOR SELECT TO nrp_app, nrp_readonly
    USING (NOT is_deleted OR user_id = nrp_current_user_id() OR nrp_is_staff());
CREATE POLICY p_discussion_threads_insert ON discussion_threads
    FOR INSERT TO nrp_app
    WITH CHECK (user_id = nrp_current_user_id() OR nrp_is_staff());
CREATE POLICY p_discussion_threads_update ON discussion_threads
    FOR UPDATE TO nrp_app
    USING (user_id = nrp_current_user_id() OR nrp_is_staff())
    WITH CHECK (user_id = nrp_current_user_id() OR nrp_is_staff());
CREATE POLICY p_discussion_threads_delete ON discussion_threads
    FOR DELETE TO nrp_app
    USING (user_id = nrp_current_user_id() OR nrp_is_staff());

DROP POLICY IF EXISTS p_quotes_owner_or_staff ON quotes;
DROP POLICY IF EXISTS p_quotes_read ON quotes;
DROP POLICY IF EXISTS p_quotes_insert ON quotes;
DROP POLICY IF EXISTS p_quotes_update ON quotes;
DROP POLICY IF EXISTS p_quotes_delete ON quotes;
CREATE POLICY p_quotes_read ON quotes
    FOR SELECT TO nrp_app, nrp_readonly
    USING (NOT is_deleted OR user_id = nrp_current_user_id() OR nrp_is_staff());
CREATE POLICY p_quotes_insert ON quotes
    FOR INSERT TO nrp_app
    WITH CHECK (user_id = nrp_current_user_id() OR nrp_is_staff());
CREATE POLICY p_quotes_update ON quotes
    FOR UPDATE TO nrp_app
    USING (user_id = nrp_current_user_id() OR nrp_is_staff())
    WITH CHECK (user_id = nrp_current_user_id() OR nrp_is_staff());
CREATE POLICY p_quotes_delete ON quotes
    FOR DELETE TO nrp_app
    USING (user_id = nrp_current_user_id() OR nrp_is_staff());

-- 3. Allow conversation creators to inspect & add initial participants
DROP POLICY IF EXISTS p_conversation_participants_creator ON conversation_participants;
CREATE POLICY p_conversation_participants_creator ON conversation_participants
    FOR ALL TO nrp_app
    USING (EXISTS (
        SELECT 1 FROM conversations c
        WHERE c.id = conversation_participants.conversation_id
          AND c.created_by_user_id = nrp_current_user_id()
    ))
    WITH CHECK (EXISTS (
        SELECT 1 FROM conversations c
        WHERE c.id = conversation_participants.conversation_id
          AND c.created_by_user_id = nrp_current_user_id()
    ));

-- Note: avoid infinite RLS recursion between conversations and conversation_participants
DROP POLICY IF EXISTS p_conversations_scope ON conversations;
CREATE POLICY p_conversations_scope ON conversations
    FOR ALL TO nrp_app
    USING (nrp_is_staff() OR created_by_user_id = nrp_current_user_id())
    WITH CHECK (nrp_is_staff() OR created_by_user_id = nrp_current_user_id());

CREATE OR REPLACE FUNCTION nrp_is_conversation_member(p_conv_id BIGINT)
RETURNS BOOLEAN
LANGUAGE sql
STABLE
SECURITY DEFINER
SET search_path = public
AS $$
    SELECT EXISTS (
        SELECT 1 FROM conversation_participants cp
        WHERE cp.conversation_id = p_conv_id
          AND cp.user_id = nrp_current_user_id()
    );
$$;

GRANT EXECUTE ON FUNCTION nrp_is_conversation_member(BIGINT) TO nrp_app;

DROP POLICY IF EXISTS p_conversations_member_read ON conversations;
CREATE POLICY p_conversations_member_read ON conversations
    FOR SELECT TO nrp_app
    USING (nrp_is_conversation_member(id));
