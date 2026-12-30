-- ============================================================================
-- National Reading Project (NRP) — QA Audit Security & Integrity Fixes
-- File: database/v5/009_qa_security_fixes.sql
-- Safe to re-run (idempotent).
--
-- Fixes:
--   1. BUG-001: Add `assets.owner_user_id` + index so private uploaded files
--      (complaint_attachment, verification_doc, message_attachment) enforce
--      strict owner-or-staff authorization.
--   2. BUG-004: Enable + FORCE RLS on `large_assets` so users only see their
--      own uploaded large assets (staff see all).
--   3. BUG-012: Minimal SECURITY DEFINER helper `nrp_get_public_usernames(...)`
--      exposing ONLY `(user_id, username)` for public attribution (reviews)
--      without relaxing `users` table RLS or exposing any PII.
-- ============================================================================

-- 1. BUG-001: Track asset ownership
ALTER TABLE assets
    ADD COLUMN IF NOT EXISTS owner_user_id BIGINT REFERENCES users(id) ON DELETE SET NULL ON UPDATE CASCADE;

CREATE INDEX IF NOT EXISTS ix_assets_owner_user_id
    ON assets (owner_user_id)
    WHERE owner_user_id IS NOT NULL;

-- 2. BUG-004: FORCE RLS on large_assets
ALTER TABLE large_assets ENABLE ROW LEVEL SECURITY;
ALTER TABLE large_assets FORCE ROW LEVEL SECURITY;

DROP POLICY IF EXISTS p_large_assets_owner_or_staff ON large_assets;
CREATE POLICY p_large_assets_owner_or_staff ON large_assets
    FOR ALL TO nrp_app
    USING (uploaded_by_user_id = nrp_current_user_id() OR nrp_is_staff())
    WITH CHECK (uploaded_by_user_id = nrp_current_user_id() OR nrp_is_staff());

-- 3. BUG-012: Minimal public username lookup (zero PII)
CREATE OR REPLACE FUNCTION nrp_get_public_usernames(p_user_ids BIGINT[])
RETURNS TABLE (
    user_id BIGINT,
    username VARCHAR(60)
)
LANGUAGE sql
STABLE
SECURITY DEFINER
SET search_path = public
AS $$
    SELECT u.id AS user_id, u.username
    FROM users u
    WHERE u.id = ANY(p_user_ids);
$$;

REVOKE ALL ON FUNCTION nrp_get_public_usernames(BIGINT[]) FROM PUBLIC;
GRANT EXECUTE ON FUNCTION nrp_get_public_usernames(BIGINT[]) TO nrp_app, nrp_readonly;
