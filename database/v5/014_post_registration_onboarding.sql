-- ============================================================================
-- National Reading Project (NRP) — Post-Registration Onboarding Flow
-- File: database/v5/014_post_registration_onboarding.sql
-- Safe to re-run (idempotent).
--
-- Covers the 2 screens immediately after Registration:
--   1. `اختيار الفئة` (Choose Category — 4 styled cards: طالب، طالب جامعي، مؤسسة، معلم)
--   2. `اختر اهتماماتك` (Choose Interests — curated 3x3 grid of 9 domains, min 3 or Skip)
-- ============================================================================

-- 1. Onboarding state on users
ALTER TABLE users
    ADD COLUMN IF NOT EXISTS selected_category_id BIGINT
        REFERENCES competition_categories(id) ON DELETE SET NULL ON UPDATE CASCADE,
    ADD COLUMN IF NOT EXISTS interests_skipped BOOLEAN NOT NULL DEFAULT FALSE,
    ADD COLUMN IF NOT EXISTS onboarding_completed_at TIMESTAMPTZ;

CREATE INDEX IF NOT EXISTS ix_users_selected_category_id
    ON users (selected_category_id)
    WHERE selected_category_id IS NOT NULL;

-- 2. Display metadata for the 4 category cards (`اختيار الفئة`)
ALTER TABLE competition_categories
    ADD COLUMN IF NOT EXISTS card_title_ar VARCHAR(60),
    ADD COLUMN IF NOT EXISTS card_subtitle_ar VARCHAR(100),
    ADD COLUMN IF NOT EXISTS accent_color VARCHAR(20) NOT NULL DEFAULT 'teal',
    ADD COLUMN IF NOT EXISTS icon_key VARCHAR(40) NOT NULL DEFAULT 'graduation_cap',
    ADD COLUMN IF NOT EXISTS display_order SMALLINT NOT NULL DEFAULT 1;

UPDATE competition_categories SET
    card_title_ar = CASE code
        WHEN 'cultured_student'        THEN 'طالب'
        WHEN 'diamond_reader'          THEN 'طالب جامعي'
        WHEN 'enlightened_institution' THEN 'مؤسسة'
        WHEN 'cultured_teacher'        THEN 'معلم'
        ELSE name_ar
    END,
    card_subtitle_ar = CASE code
        WHEN 'cultured_student'        THEN 'ابتدائي، إعدادي، أو ثانوي'
        WHEN 'diamond_reader'          THEN 'منافسة القراءة الجامعية'
        WHEN 'enlightened_institution' THEN 'المؤسسة التعليمية'
        WHEN 'cultured_teacher'        THEN 'المعلم المثقف'
        ELSE name_en
    END,
    accent_color = CASE code
        WHEN 'cultured_student'        THEN 'orange'
        WHEN 'diamond_reader'          THEN 'yellow'
        WHEN 'enlightened_institution' THEN 'pink'
        WHEN 'cultured_teacher'        THEN 'green'
        ELSE 'teal'
    END,
    icon_key = CASE code
        WHEN 'cultured_student'        THEN 'graduation_cap'
        WHEN 'diamond_reader'          THEN 'university_readers'
        WHEN 'enlightened_institution' THEN 'institution_building'
        WHEN 'cultured_teacher'        THEN 'teacher_book'
        ELSE 'book'
    END,
    display_order = CASE code
        WHEN 'cultured_student'        THEN 1
        WHEN 'diamond_reader'          THEN 2
        WHEN 'enlightened_institution' THEN 3
        WHEN 'cultured_teacher'        THEN 4
        ELSE 99
    END;

-- 3. Curated 3x3 grid of 9 interest domains (`اختر اهتماماتك`)
ALTER TABLE categories
    ADD COLUMN IF NOT EXISTS is_onboarding_interest BOOLEAN NOT NULL DEFAULT FALSE,
    ADD COLUMN IF NOT EXISTS onboarding_order SMALLINT;

UPDATE categories SET is_onboarding_interest = FALSE, onboarding_order = NULL;

UPDATE categories SET
    is_onboarding_interest = TRUE,
    onboarding_order = CASE slug
        WHEN 'literature'      THEN 1
        WHEN 'history'         THEN 2
        WHEN 'religion'        THEN 3
        WHEN 'philosophy'      THEN 4
        WHEN 'poetry'          THEN 5
        WHEN 'science'         THEN 6
        WHEN 'biography'       THEN 7
        WHEN 'children'        THEN 8
        WHEN 'theatre-and-art' THEN 9
    END
WHERE slug IN (
    'literature', 'history', 'religion',
    'philosophy', 'poetry', 'science',
    'biography', 'children', 'theatre-and-art'
);

CREATE INDEX IF NOT EXISTS ix_categories_onboarding_interest
    ON categories (onboarding_order ASC)
    WHERE is_onboarding_interest = TRUE AND is_visible = TRUE;

-- 4. Backfill existing users who already registered for a competition category
UPDATE users u
SET selected_category_id = sub.category_id
FROM (
    SELECT DISTINCT ON (user_id) user_id, category_id
    FROM competition_registrations
    ORDER BY user_id, registered_at DESC
) sub
WHERE u.id = sub.user_id
  AND u.selected_category_id IS NULL;

UPDATE users u
SET onboarding_completed_at = COALESCE(u.onboarding_completed_at, NOW())
WHERE u.selected_category_id IS NOT NULL
  AND (
      u.interests_skipped = TRUE
      OR (SELECT COUNT(*) FROM user_interests ui WHERE ui.user_id = u.id) >= 3
  );

-- 5. Transaction-local auth-flow read policy so Login / MFA / Refresh compute
--    accurate onboarding status (`nextStep`, `hasSelectedInterests`) under FORCE RLS.
DROP POLICY IF EXISTS p_user_interests_auth_flow ON user_interests;
CREATE POLICY p_user_interests_auth_flow ON user_interests
    FOR SELECT TO nrp_app
    USING (current_setting('app.auth_flow', true) = 'true');
