-- ============================================================================
-- National Reading Project (NRP) — Schema v5.0 (Single-Tenant, PostgreSQL 16+)
-- Source blueprint: ERD_NRP_v5_complete_set-14796dca.pdf
-- Tables: 104 (105 from PDF minus schema_migrations; EF Core manages __EFMigrationsHistory)
--
-- Key fixes applied vs. raw PDF blueprint:
--   1. polls adds UNIQUE (id, allow_multiple_choices) so poll_votes composite FK is valid.
--   2. Composite consistency FKs added across AI & Competition child tables to prevent
--      cross-session / cross-rubric / cross-season / cross-user contradictions.
--   3. competition_seasons.created_by_user_id is nullable so Season 4 seeds cleanly without
--      fake admin rows.
--   4. Canonical lowercase CHECK enums for statuses/types (Arabic/English labels live in UI).
--   5. complaints.description enforces CHECK (char_length(description) <= 500) per NRP spec.
--   6. Single-tenant only — no tenant_id, no app_themes, 1:1 user_settings.
-- ============================================================================

CREATE EXTENSION IF NOT EXISTS pgcrypto;
CREATE EXTENSION IF NOT EXISTS pg_trgm;
CREATE EXTENSION IF NOT EXISTS unaccent;

-- ============================================================================
-- DOMAIN 01: Auth, Users & Settings (18 tables)
-- ============================================================================

CREATE TABLE assets (
    id BIGINT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    url TEXT NOT NULL,
    type VARCHAR(30) NOT NULL CHECK (type IN ('cover', 'avatar', 'pdf', 'complaint_attachment', 'submission_cover', 'submission_copyright', 'verification_doc', 'message_attachment', 'achievement_icon', 'other')),
    alt_text TEXT,
    mime_type VARCHAR(100),
    file_size_bytes BIGINT CHECK (file_size_bytes IS NULL OR file_size_bytes >= 0),
    width DOUBLE PRECISION CHECK (width IS NULL OR width > 0),
    height DOUBLE PRECISION CHECK (height IS NULL OR height > 0),
    created_at TIMESTAMPTZ NOT NULL DEFAULT NOW()
);

CREATE TABLE governorates_regions (
    id BIGINT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    code VARCHAR(16) NOT NULL UNIQUE,
    svg_region_id VARCHAR(32) NOT NULL UNIQUE,
    name VARCHAR(80) NOT NULL UNIQUE,
    economic_zone VARCHAR(60),
    description TEXT,
    created_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    updated_at TIMESTAMPTZ NOT NULL DEFAULT NOW()
);

CREATE TABLE governorates_stats (
    governorate_id BIGINT PRIMARY KEY REFERENCES governorates_regions(id) ON DELETE CASCADE ON UPDATE CASCADE,
    active_participants INTEGER NOT NULL DEFAULT 0 CHECK (active_participants >= 0),
    books_read INTEGER NOT NULL DEFAULT 0 CHECK (books_read >= 0),
    completion_rate DOUBLE PRECISION NOT NULL DEFAULT 0 CHECK (completion_rate >= 0 AND completion_rate <= 100),
    rank_position INTEGER NOT NULL DEFAULT 0 CHECK (rank_position >= 0),
    growth_rate DOUBLE PRECISION NOT NULL DEFAULT 0,
    primary_school_participants INTEGER NOT NULL DEFAULT 0 CHECK (primary_school_participants >= 0),
    secondary_university_participants INTEGER NOT NULL DEFAULT 0 CHECK (secondary_university_participants >= 0),
    educators_participants INTEGER NOT NULL DEFAULT 0 CHECK (educators_participants >= 0),
    institution_participants INTEGER NOT NULL DEFAULT 0 CHECK (institution_participants >= 0),
    beginner_count INTEGER NOT NULL DEFAULT 0 CHECK (beginner_count >= 0),
    intermediate_count INTEGER NOT NULL DEFAULT 0 CHECK (intermediate_count >= 0),
    advanced_count INTEGER NOT NULL DEFAULT 0 CHECK (advanced_count >= 0),
    updated_at TIMESTAMPTZ NOT NULL DEFAULT NOW()
);

CREATE TABLE institution_types (
    id BIGINT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    code VARCHAR(40) NOT NULL UNIQUE,
    name_ar VARCHAR(100) NOT NULL UNIQUE,
    name_en VARCHAR(100) NOT NULL UNIQUE,
    education_level VARCHAR(40) NOT NULL
);

CREATE TABLE educational_administrations (
    id BIGINT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    governorate_id BIGINT NOT NULL REFERENCES governorates_regions(id) ON DELETE RESTRICT ON UPDATE CASCADE,
    code VARCHAR(40) NOT NULL UNIQUE,
    name VARCHAR(150) NOT NULL,
    created_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    updated_at TIMESTAMPTZ NOT NULL DEFAULT NOW()
);

CREATE TABLE educational_institutions (
    id BIGINT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    governorate_id BIGINT NOT NULL REFERENCES governorates_regions(id) ON DELETE RESTRICT ON UPDATE CASCADE,
    administration_id BIGINT REFERENCES educational_administrations(id) ON DELETE SET NULL ON UPDATE CASCADE,
    institution_type_id BIGINT NOT NULL REFERENCES institution_types(id) ON DELETE RESTRICT ON UPDATE CASCADE,
    code VARCHAR(60) UNIQUE,
    name VARCHAR(200) NOT NULL,
    faculty_name VARCHAR(150),
    address TEXT,
    is_verified BOOLEAN NOT NULL DEFAULT FALSE,
    created_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    updated_at TIMESTAMPTZ NOT NULL DEFAULT NOW()
);

CREATE TABLE users (
    id BIGINT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    username VARCHAR(60) NOT NULL UNIQUE,
    email VARCHAR(254) NOT NULL UNIQUE,
    hashed_password TEXT NOT NULL,
    full_name VARCHAR(150),
    phone VARCHAR(30),
    bio TEXT,
    profile_picture_id BIGINT REFERENCES assets(id) ON DELETE SET NULL ON UPDATE CASCADE,
    user_type VARCHAR(20) NOT NULL DEFAULT 'participant'
        CHECK (user_type IN ('participant', 'coordinator', 'evaluator', 'auditor', 'admin')),
    primary_governorate_id BIGINT REFERENCES governorates_regions(id) ON DELETE SET NULL ON UPDATE CASCADE,
    primary_institution_id BIGINT REFERENCES educational_institutions(id) ON DELETE SET NULL ON UPDATE CASCADE,
    educational_stage VARCHAR(80),
    academic_grade VARCHAR(60),
    date_of_birth DATE,
    points INTEGER NOT NULL DEFAULT 0 CHECK (points >= 0),
    tier_level VARCHAR(40) NOT NULL DEFAULT 'beginner'
        CHECK (tier_level IN ('beginner', 'bronze', 'silver', 'gold', 'diamond', 'legend')),
    level_number INTEGER NOT NULL DEFAULT 1 CHECK (level_number >= 1),
    national_nrp_code_hash VARCHAR(64) UNIQUE,
    national_nrp_code_encrypted BYTEA,
    account_status VARCHAR(30) NOT NULL DEFAULT 'active'
        CHECK (account_status IN ('pending_verification', 'active', 'suspended', 'deactivated')),
    is_active BOOLEAN NOT NULL DEFAULT TRUE,
    terms_accepted_at TIMESTAMPTZ,
    terms_version VARCHAR(20),
    failed_login_attempts INTEGER NOT NULL DEFAULT 0 CHECK (failed_login_attempts >= 0),
    lockout_end TIMESTAMPTZ,
    last_login_ip INET,
    last_active TIMESTAMPTZ,
    created_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    updated_at TIMESTAMPTZ NOT NULL DEFAULT NOW()
);

CREATE TABLE large_assets (
    id BIGINT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    uploaded_by_user_id BIGINT REFERENCES users(id) ON DELETE SET NULL ON UPDATE CASCADE,
    original_name VARCHAR(255) NOT NULL,
    content_type VARCHAR(100) NOT NULL,
    size_bytes BIGINT NOT NULL CHECK (size_bytes >= 0),
    storage_path TEXT NOT NULL,
    is_processed BOOLEAN NOT NULL DEFAULT FALSE,
    processing_status VARCHAR(20) NOT NULL DEFAULT 'pending'
        CHECK (processing_status IN ('pending', 'processing', 'completed', 'failed')),
    processing_error TEXT,
    created_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    processed_at TIMESTAMPTZ
);

CREATE TABLE coordinator_profiles (
    user_id BIGINT PRIMARY KEY REFERENCES users(id) ON DELETE CASCADE ON UPDATE CASCADE,
    invite_code VARCHAR(60),
    job_title VARCHAR(100) NOT NULL,
    hire_date DATE,
    assigned_governorate_id BIGINT REFERENCES governorates_regions(id) ON DELETE SET NULL ON UPDATE CASCADE,
    created_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    updated_at TIMESTAMPTZ NOT NULL DEFAULT NOW()
);

CREATE TABLE coordinator_verifications (
    id BIGINT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    user_id BIGINT NOT NULL REFERENCES users(id) ON DELETE CASCADE ON UPDATE CASCADE,
    document_asset_id BIGINT REFERENCES assets(id) ON DELETE SET NULL ON UPDATE CASCADE,
    requested_scope_type VARCHAR(20) CHECK (requested_scope_type IS NULL OR requested_scope_type IN ('national', 'governorate', 'administration', 'institution')),
    requested_governorate_id BIGINT REFERENCES governorates_regions(id) ON DELETE SET NULL ON UPDATE CASCADE,
    requested_institution_id BIGINT REFERENCES educational_institutions(id) ON DELETE SET NULL ON UPDATE CASCADE,
    status VARCHAR(20) NOT NULL DEFAULT 'pending' CHECK (status IN ('pending', 'approved', 'rejected')),
    verified_by_user_id BIGINT REFERENCES users(id) ON DELETE SET NULL ON UPDATE CASCADE,
    verified_at TIMESTAMPTZ,
    rejection_reason TEXT,
    created_at TIMESTAMPTZ NOT NULL DEFAULT NOW()
);

CREATE TABLE coordinator_assignments (
    id BIGINT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    user_id BIGINT NOT NULL REFERENCES users(id) ON DELETE CASCADE ON UPDATE CASCADE,
    scope_type VARCHAR(20) NOT NULL CHECK (scope_type IN ('national', 'governorate', 'administration', 'institution')),
    governorate_id BIGINT REFERENCES governorates_regions(id) ON DELETE SET NULL ON UPDATE CASCADE,
    administration_id BIGINT REFERENCES educational_administrations(id) ON DELETE SET NULL ON UPDATE CASCADE,
    institution_id BIGINT REFERENCES educational_institutions(id) ON DELETE SET NULL ON UPDATE CASCADE,
    can_manage_participants BOOLEAN NOT NULL DEFAULT FALSE,
    can_approve_submissions BOOLEAN NOT NULL DEFAULT FALSE,
    can_evaluate BOOLEAN NOT NULL DEFAULT FALSE,
    assigned_by_user_id BIGINT NOT NULL REFERENCES users(id) ON DELETE RESTRICT ON UPDATE CASCADE,
    valid_from TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    valid_to TIMESTAMPTZ,
    is_active BOOLEAN NOT NULL DEFAULT TRUE,
    created_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    CHECK (valid_to IS NULL OR valid_to > valid_from)
);

CREATE TABLE mfa_methods (
    id BIGINT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    user_id BIGINT NOT NULL REFERENCES users(id) ON DELETE CASCADE ON UPDATE CASCADE,
    method_type VARCHAR(20) NOT NULL CHECK (method_type IN ('totp', 'sms', 'email')),
    secret_encrypted BYTEA NOT NULL,
    destination_masked VARCHAR(120),
    is_primary BOOLEAN NOT NULL DEFAULT FALSE,
    is_verified BOOLEAN NOT NULL DEFAULT FALSE,
    created_at TIMESTAMPTZ NOT NULL DEFAULT NOW()
);

CREATE TABLE mfa_challenges (
    id BIGINT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    user_id BIGINT NOT NULL REFERENCES users(id) ON DELETE CASCADE ON UPDATE CASCADE,
    mfa_method_id BIGINT NOT NULL REFERENCES mfa_methods(id) ON DELETE CASCADE ON UPDATE CASCADE,
    otp_hash VARCHAR(128) NOT NULL,
    expires_at TIMESTAMPTZ NOT NULL,
    attempts INTEGER NOT NULL DEFAULT 0 CHECK (attempts >= 0),
    verified_at TIMESTAMPTZ,
    created_at TIMESTAMPTZ NOT NULL DEFAULT NOW()
);

CREATE TABLE refresh_tokens (
    id BIGINT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    user_id BIGINT NOT NULL REFERENCES users(id) ON DELETE CASCADE ON UPDATE CASCADE,
    token_hash VARCHAR(256) NOT NULL UNIQUE,
    expires_at TIMESTAMPTZ NOT NULL,
    created_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    created_by_ip INET,
    user_agent VARCHAR(256),
    revoked_at TIMESTAMPTZ,
    revoked_by_ip INET,
    replaced_by_token_hash VARCHAR(256)
);

CREATE TABLE password_reset_tokens (
    id BIGINT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    user_id BIGINT NOT NULL REFERENCES users(id) ON DELETE CASCADE ON UPDATE CASCADE,
    purpose VARCHAR(30) NOT NULL DEFAULT 'password_reset' CHECK (purpose IN ('password_reset', 'email_verify', 'unlock')),
    otp_hash VARCHAR(128) NOT NULL,
    reset_token_hash VARCHAR(128) UNIQUE,
    expires_at TIMESTAMPTZ NOT NULL,
    attempts INTEGER NOT NULL DEFAULT 0 CHECK (attempts >= 0),
    used_at TIMESTAMPTZ,
    created_at TIMESTAMPTZ NOT NULL DEFAULT NOW()
);

CREATE TABLE user_settings (
    user_id BIGINT PRIMARY KEY REFERENCES users(id) ON DELETE CASCADE ON UPDATE CASCADE,
    language VARCHAR(10) NOT NULL DEFAULT 'ar' CHECK (language IN ('ar', 'en')),
    push_notifications_enabled BOOLEAN NOT NULL DEFAULT TRUE,
    stage_qualification_alerts BOOLEAN NOT NULL DEFAULT TRUE,
    coordinator_message_alerts BOOLEAN NOT NULL DEFAULT TRUE,
    streak_alerts BOOLEAN NOT NULL DEFAULT TRUE,
    library_update_alerts BOOLEAN NOT NULL DEFAULT TRUE,
    community_alerts BOOLEAN NOT NULL DEFAULT TRUE,
    broadcast_alerts BOOLEAN NOT NULL DEFAULT TRUE,
    profile_visibility VARCHAR(20) NOT NULL DEFAULT 'public' CHECK (profile_visibility IN ('public', 'participants', 'private')),
    show_reading_activity BOOLEAN NOT NULL DEFAULT TRUE,
    show_in_leaderboards BOOLEAN NOT NULL DEFAULT TRUE,
    font_scale NUMERIC(3,2) NOT NULL DEFAULT 1.00 CHECK (font_scale >= 0.80 AND font_scale <= 1.50),
    reduce_motion BOOLEAN NOT NULL DEFAULT FALSE,
    high_contrast_text BOOLEAN NOT NULL DEFAULT FALSE,
    screen_reader_hints BOOLEAN NOT NULL DEFAULT FALSE,
    created_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    updated_at TIMESTAMPTZ NOT NULL DEFAULT NOW()
);

CREATE TABLE user_follows (
    follower_id BIGINT NOT NULL REFERENCES users(id) ON DELETE CASCADE ON UPDATE CASCADE,
    following_id BIGINT NOT NULL REFERENCES users(id) ON DELETE CASCADE ON UPDATE CASCADE,
    created_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    PRIMARY KEY (follower_id, following_id),
    CHECK (follower_id <> following_id)
);

CREATE TABLE api_keys (
    id BIGINT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    user_id BIGINT NOT NULL REFERENCES users(id) ON DELETE CASCADE ON UPDATE CASCADE,
    service VARCHAR(60) NOT NULL,
    key_prefix VARCHAR(16) NOT NULL,
    key_hash TEXT NOT NULL,
    is_active BOOLEAN NOT NULL DEFAULT TRUE,
    last_used_at TIMESTAMPTZ,
    created_at TIMESTAMPTZ NOT NULL DEFAULT NOW()
);

-- ============================================================================
-- DOMAIN 02: Catalog, Categories & Favorites (11 tables)
-- ============================================================================

CREATE TABLE authors (
    id BIGINT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    name VARCHAR(150) NOT NULL UNIQUE,
    bio TEXT,
    birth_date DATE,
    nationality VARCHAR(80),
    profile_picture_id BIGINT REFERENCES assets(id) ON DELETE SET NULL ON UPDATE CASCADE,
    created_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    updated_at TIMESTAMPTZ NOT NULL DEFAULT NOW()
);

CREATE TABLE categories (
    id BIGINT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    parent_category_id BIGINT REFERENCES categories(id) ON DELETE RESTRICT ON UPDATE CASCADE,
    name VARCHAR(100) NOT NULL UNIQUE,
    description TEXT,
    is_visible BOOLEAN NOT NULL DEFAULT TRUE,
    priority INTEGER NOT NULL DEFAULT 0 CHECK (priority >= 0),
    sort_order INTEGER NOT NULL DEFAULT 0 CHECK (sort_order >= 0),
    created_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    updated_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    CHECK (parent_category_id IS NULL OR parent_category_id <> id)
);

CREATE TABLE books (
    id BIGINT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    title VARCHAR(200) NOT NULL,
    author_id BIGINT REFERENCES authors(id) ON DELETE SET NULL ON UPDATE CASCADE,
    isbn VARCHAR(17) UNIQUE,
    cover_asset_id BIGINT REFERENCES assets(id) ON DELETE SET NULL ON UPDATE CASCADE,
    full_pdf_asset_id BIGINT REFERENCES large_assets(id) ON DELETE SET NULL ON UPDATE CASCADE,
    publisher VARCHAR(150),
    published_year INTEGER CHECK (published_year IS NULL OR (published_year >= 1000 AND published_year <= 2200)),
    language VARCHAR(30) NOT NULL DEFAULT 'ar',
    is_rtl BOOLEAN NOT NULL DEFAULT TRUE,
    average_rating DOUBLE PRECISION CHECK (average_rating IS NULL OR (average_rating >= 0 AND average_rating <= 5)),
    page_count INTEGER CHECK (page_count IS NULL OR page_count > 0),
    estimated_hours DOUBLE PRECISION CHECK (estimated_hours IS NULL OR estimated_hours >= 0),
    difficulty_level VARCHAR(40) CHECK (difficulty_level IS NULL OR difficulty_level IN ('beginner', 'intermediate', 'advanced')),
    description VARCHAR(2000),
    priority INTEGER NOT NULL DEFAULT 0 CHECK (priority >= 0),
    approval_status VARCHAR(20) NOT NULL DEFAULT 'approved'
        CHECK (approval_status IN ('draft', 'pending_review', 'approved', 'rejected', 'archived')),
    approved_by_user_id BIGINT REFERENCES users(id) ON DELETE SET NULL ON UPDATE CASCADE,
    approved_at TIMESTAMPTZ,
    read_count INTEGER NOT NULL DEFAULT 0 CHECK (read_count >= 0),
    is_trending BOOLEAN NOT NULL DEFAULT FALSE,
    added_by_user_id BIGINT REFERENCES users(id) ON DELETE SET NULL ON UPDATE CASCADE,
    updated_by_user_id BIGINT REFERENCES users(id) ON DELETE SET NULL ON UPDATE CASCADE,
    is_deleted BOOLEAN NOT NULL DEFAULT FALSE,
    created_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    updated_at TIMESTAMPTZ NOT NULL DEFAULT NOW()
);

CREATE TABLE book_external_sync (
    id BIGINT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    book_id BIGINT NOT NULL REFERENCES books(id) ON DELETE CASCADE ON UPDATE CASCADE,
    provider VARCHAR(30) NOT NULL CHECK (provider IN ('google_books', 'open_library', 'isbn_agency', 'other')),
    external_id VARCHAR(120) NOT NULL,
    sync_status VARCHAR(20) NOT NULL DEFAULT 'synced' CHECK (sync_status IN ('pending', 'synced', 'failed')),
    last_synced_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    UNIQUE (provider, external_id)
);

CREATE TABLE book_categories (
    book_id BIGINT NOT NULL REFERENCES books(id) ON DELETE CASCADE ON UPDATE CASCADE,
    category_id BIGINT NOT NULL REFERENCES categories(id) ON DELETE CASCADE ON UPDATE CASCADE,
    sort_order INTEGER NOT NULL DEFAULT 0 CHECK (sort_order >= 0),
    created_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    PRIMARY KEY (book_id, category_id)
);

CREATE TABLE book_shelves (
    id BIGINT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    user_id BIGINT NOT NULL REFERENCES users(id) ON DELETE CASCADE ON UPDATE CASCADE,
    name VARCHAR(120) NOT NULL,
    shelf_type VARCHAR(20) NOT NULL DEFAULT 'custom' CHECK (shelf_type IN ('system', 'custom')),
    sort_order INTEGER NOT NULL DEFAULT 0 CHECK (sort_order >= 0),
    is_system BOOLEAN NOT NULL DEFAULT FALSE,
    created_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    updated_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    UNIQUE (user_id, name)
);

CREATE TABLE user_books (
    user_id BIGINT NOT NULL REFERENCES users(id) ON DELETE CASCADE ON UPDATE CASCADE,
    book_id BIGINT NOT NULL REFERENCES books(id) ON DELETE CASCADE ON UPDATE CASCADE,
    shelf_id BIGINT REFERENCES book_shelves(id) ON DELETE SET NULL ON UPDATE CASCADE,
    owns_copy BOOLEAN NOT NULL DEFAULT FALSE,
    read_status VARCHAR(20) NOT NULL DEFAULT 'to_read'
        CHECK (read_status IN ('to_read', 'reading', 'finished', 'wishlist', 'dropped')),
    start_date TIMESTAMPTZ,
    end_date TIMESTAMPTZ,
    display_order INTEGER NOT NULL DEFAULT 0 CHECK (display_order >= 0),
    sync_status VARCHAR(20) NOT NULL DEFAULT 'synced' CHECK (sync_status IN ('pending', 'synced', 'conflict')),
    last_sync_attempt TIMESTAMPTZ,
    version INTEGER NOT NULL DEFAULT 1 CHECK (version >= 1),
    conflict_version INTEGER NOT NULL DEFAULT 0 CHECK (conflict_version >= 0),
    is_deleted BOOLEAN NOT NULL DEFAULT FALSE,
    created_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    updated_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    PRIMARY KEY (user_id, book_id)
);

CREATE TABLE user_favorite_books (
    id BIGINT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    user_id BIGINT NOT NULL REFERENCES users(id) ON DELETE CASCADE ON UPDATE CASCADE,
    book_id BIGINT NOT NULL REFERENCES books(id) ON DELETE CASCADE ON UPDATE CASCADE,
    display_order INTEGER NOT NULL DEFAULT 0 CHECK (display_order >= 0),
    created_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    UNIQUE (user_id, book_id)
);

CREATE TABLE user_favorite_categories (
    id BIGINT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    user_id BIGINT NOT NULL REFERENCES users(id) ON DELETE CASCADE ON UPDATE CASCADE,
    category_id BIGINT NOT NULL REFERENCES categories(id) ON DELETE CASCADE ON UPDATE CASCADE,
    created_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    UNIQUE (user_id, category_id)
);

CREATE TABLE book_submissions (
    id BIGINT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    user_id BIGINT NOT NULL REFERENCES users(id) ON DELETE RESTRICT ON UPDATE CASCADE,
    book_id BIGINT REFERENCES books(id) ON DELETE SET NULL ON UPDATE CASCADE,
    title VARCHAR(200) NOT NULL,
    author_name VARCHAR(150) NOT NULL,
    publisher VARCHAR(150),
    published_year INTEGER CHECK (published_year IS NULL OR (published_year >= 1000 AND published_year <= 2200)),
    page_count INTEGER NOT NULL CHECK (page_count > 0),
    summary TEXT NOT NULL,
    key_insights TEXT NOT NULL,
    summary_word_count INTEGER NOT NULL DEFAULT 0 CHECK (summary_word_count >= 0),
    submission_status VARCHAR(20) NOT NULL DEFAULT 'pending'
        CHECK (submission_status IN ('draft', 'pending', 'approved', 'rejected')),
    submitted_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    reviewed_by BIGINT REFERENCES users(id) ON DELETE SET NULL ON UPDATE CASCADE,
    reviewed_at TIMESTAMPTZ,
    rejection_reason TEXT,
    version INTEGER NOT NULL DEFAULT 1 CHECK (version >= 1),
    updated_at TIMESTAMPTZ NOT NULL DEFAULT NOW()
);

CREATE TABLE book_submission_assets (
    id BIGINT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    submission_id BIGINT NOT NULL REFERENCES book_submissions(id) ON DELETE CASCADE ON UPDATE CASCADE,
    asset_id BIGINT NOT NULL REFERENCES assets(id) ON DELETE RESTRICT ON UPDATE CASCADE,
    asset_role VARCHAR(30) NOT NULL CHECK (asset_role IN ('front_cover', 'copyright_page', 'summary_doc', 'other')),
    created_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    UNIQUE (submission_id, asset_id)
);

-- ============================================================================
-- DOMAIN 03: Reading, Comments & AI Practice (15 tables)
-- ============================================================================

CREATE TABLE reading_sessions (
    id BIGINT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    user_id BIGINT NOT NULL,
    book_id BIGINT NOT NULL,
    session_status VARCHAR(20) NOT NULL DEFAULT 'active'
        CHECK (session_status IN ('active', 'paused', 'completed', 'abandoned')),
    start_time TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    end_time TIMESTAMPTZ,
    last_page INTEGER NOT NULL DEFAULT 1 CHECK (last_page >= 1),
    pages_read_in_session INTEGER NOT NULL DEFAULT 0 CHECK (pages_read_in_session >= 0),
    sync_status VARCHAR(20) NOT NULL DEFAULT 'synced' CHECK (sync_status IN ('pending', 'synced', 'conflict')),
    last_synced_at TIMESTAMPTZ,
    last_sync_attempt TIMESTAMPTZ,
    version INTEGER NOT NULL DEFAULT 1 CHECK (version >= 1),
    conflict_version INTEGER NOT NULL DEFAULT 0 CHECK (conflict_version >= 0),
    is_deleted BOOLEAN NOT NULL DEFAULT FALSE,
    updated_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    FOREIGN KEY (user_id, book_id) REFERENCES user_books(user_id, book_id) ON DELETE CASCADE ON UPDATE CASCADE,
    CHECK (end_time IS NULL OR end_time >= start_time)
);

CREATE TABLE book_annotations (
    id BIGINT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    user_id BIGINT NOT NULL,
    book_id BIGINT NOT NULL,
    page_number INTEGER NOT NULL CHECK (page_number >= 1),
    annotation_type VARCHAR(20) NOT NULL CHECK (annotation_type IN ('bookmark', 'highlight', 'note')),
    text TEXT,
    color VARCHAR(32),
    sync_status VARCHAR(20) NOT NULL DEFAULT 'synced' CHECK (sync_status IN ('pending', 'synced', 'conflict')),
    last_sync_attempt TIMESTAMPTZ,
    version INTEGER NOT NULL DEFAULT 1 CHECK (version >= 1),
    conflict_version INTEGER NOT NULL DEFAULT 0 CHECK (conflict_version >= 0),
    is_deleted BOOLEAN NOT NULL DEFAULT FALSE,
    created_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    updated_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    FOREIGN KEY (user_id, book_id) REFERENCES user_books(user_id, book_id) ON DELETE CASCADE ON UPDATE CASCADE
);

CREATE TABLE reviews (
    id BIGINT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    user_id BIGINT NOT NULL REFERENCES users(id) ON DELETE CASCADE ON UPDATE CASCADE,
    book_id BIGINT NOT NULL REFERENCES books(id) ON DELETE CASCADE ON UPDATE CASCADE,
    rating SMALLINT NOT NULL CHECK (rating BETWEEN 1 AND 5),
    mood_tag VARCHAR(50),
    difficulty_level VARCHAR(50),
    would_recommend BOOLEAN NOT NULL DEFAULT TRUE,
    content TEXT NOT NULL,
    is_spoiler BOOLEAN NOT NULL DEFAULT FALSE,
    is_deleted BOOLEAN NOT NULL DEFAULT FALSE,
    created_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    updated_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    UNIQUE (user_id, book_id)
);

CREATE TABLE book_comments (
    id BIGINT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    book_id BIGINT NOT NULL REFERENCES books(id) ON DELETE CASCADE ON UPDATE CASCADE,
    user_id BIGINT NOT NULL REFERENCES users(id) ON DELETE CASCADE ON UPDATE CASCADE,
    parent_comment_id BIGINT REFERENCES book_comments(id) ON DELETE CASCADE ON UPDATE CASCADE,
    content TEXT NOT NULL CHECK (char_length(content) > 0),
    status VARCHAR(20) NOT NULL DEFAULT 'visible' CHECK (status IN ('visible', 'pending', 'hidden', 'deleted')),
    created_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    updated_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    CHECK (parent_comment_id IS NULL OR parent_comment_id <> id)
);

CREATE TABLE quotes (
    id BIGINT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    user_id BIGINT NOT NULL REFERENCES users(id) ON DELETE CASCADE ON UPDATE CASCADE,
    book_id BIGINT REFERENCES books(id) ON DELETE SET NULL ON UPDATE CASCADE,
    author_id BIGINT REFERENCES authors(id) ON DELETE SET NULL ON UPDATE CASCADE,
    text TEXT NOT NULL CHECK (char_length(text) > 0),
    page_number INTEGER CHECK (page_number IS NULL OR page_number >= 1),
    like_count INTEGER NOT NULL DEFAULT 0 CHECK (like_count >= 0),
    is_deleted BOOLEAN NOT NULL DEFAULT FALSE,
    created_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    updated_at TIMESTAMPTZ NOT NULL DEFAULT NOW()
);

CREATE TABLE recommendation_logs (
    id BIGINT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    user_id BIGINT NOT NULL REFERENCES users(id) ON DELETE CASCADE ON UPDATE CASCADE,
    book_id BIGINT NOT NULL REFERENCES books(id) ON DELETE CASCADE ON UPDATE CASCADE,
    recommendation_type VARCHAR(50) NOT NULL,
    score DOUBLE PRECISION NOT NULL,
    reason_summary TEXT,
    created_at TIMESTAMPTZ NOT NULL DEFAULT NOW()
);

CREATE TABLE ai_interview_sessions (
    id BIGINT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    user_id BIGINT NOT NULL REFERENCES users(id) ON DELETE CASCADE ON UPDATE CASCADE,
    book_id BIGINT REFERENCES books(id) ON DELETE SET NULL ON UPDATE CASCADE,
    mode VARCHAR(30) NOT NULL CHECK (mode IN ('trainer', 'full_mock')),
    input_mode VARCHAR(30) NOT NULL DEFAULT 'text' CHECK (input_mode IN ('text', 'voice', 'mixed')),
    attempt_number INTEGER NOT NULL DEFAULT 1 CHECK (attempt_number >= 1),
    duration_seconds INTEGER NOT NULL DEFAULT 0 CHECK (duration_seconds >= 0),
    status VARCHAR(20) NOT NULL DEFAULT 'active' CHECK (status IN ('active', 'completed', 'cancelled', 'failed')),
    model_provider VARCHAR(40) NOT NULL,
    model_name VARCHAR(80) NOT NULL,
    model_version VARCHAR(40) NOT NULL,
    prompt_template_version VARCHAR(40) NOT NULL,
    retry_count INTEGER NOT NULL DEFAULT 0 CHECK (retry_count >= 0),
    last_error_code VARCHAR(60),
    last_error_message TEXT,
    started_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    ended_at TIMESTAMPTZ,
    UNIQUE (id, user_id)
);

CREATE TABLE ai_interview_questions (
    id BIGINT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    ai_session_id BIGINT NOT NULL REFERENCES ai_interview_sessions(id) ON DELETE CASCADE ON UPDATE CASCADE,
    sequence_no INTEGER NOT NULL CHECK (sequence_no >= 1),
    rubric_dimension VARCHAR(40) NOT NULL
        CHECK (rubric_dimension IN ('intellectual_grasp', 'eloquence', 'critical_reasoning', 'textual_evidence')),
    question_text TEXT NOT NULL,
    created_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    UNIQUE (ai_session_id, sequence_no),
    UNIQUE (id, ai_session_id)
);

CREATE TABLE ai_interview_answers (
    id BIGINT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    ai_session_id BIGINT NOT NULL,
    question_id BIGINT NOT NULL UNIQUE,
    answer_text TEXT NOT NULL,
    transcript_confidence DOUBLE PRECISION CHECK (transcript_confidence IS NULL OR (transcript_confidence >= 0 AND transcript_confidence <= 1)),
    response_time_seconds INTEGER CHECK (response_time_seconds IS NULL OR response_time_seconds >= 0),
    created_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    FOREIGN KEY (question_id, ai_session_id) REFERENCES ai_interview_questions(id, ai_session_id) ON DELETE CASCADE ON UPDATE CASCADE
);

CREATE TABLE ai_messages (
    id BIGINT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    user_id BIGINT NOT NULL REFERENCES users(id) ON DELETE CASCADE ON UPDATE CASCADE,
    book_id BIGINT REFERENCES books(id) ON DELETE SET NULL ON UPDATE CASCADE,
    ai_session_id BIGINT,
    role VARCHAR(20) NOT NULL CHECK (role IN ('system', 'user', 'assistant')),
    prompt_action VARCHAR(100),
    content TEXT NOT NULL,
    energy_delta INTEGER NOT NULL DEFAULT 0,
    created_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    FOREIGN KEY (ai_session_id, user_id) REFERENCES ai_interview_sessions(id, user_id) ON DELETE CASCADE ON UPDATE CASCADE
);

CREATE TABLE ai_evaluations (
    id BIGINT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    ai_session_id BIGINT NOT NULL REFERENCES ai_interview_sessions(id) ON DELETE CASCADE ON UPDATE CASCADE,
    evaluation_version INTEGER NOT NULL DEFAULT 1 CHECK (evaluation_version >= 1),
    is_latest BOOLEAN NOT NULL DEFAULT TRUE,
    overall_score DOUBLE PRECISION NOT NULL CHECK (overall_score >= 0 AND overall_score <= 100),
    diagnostic_summary TEXT NOT NULL,
    model_provider VARCHAR(40) NOT NULL,
    model_name VARCHAR(80) NOT NULL,
    model_version VARCHAR(40) NOT NULL,
    prompt_template_version VARCHAR(40) NOT NULL,
    evaluation_status VARCHAR(20) NOT NULL DEFAULT 'completed' CHECK (evaluation_status IN ('pending', 'completed', 'failed')),
    retry_count INTEGER NOT NULL DEFAULT 0 CHECK (retry_count >= 0),
    error_code VARCHAR(60),
    error_message TEXT,
    evaluated_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    UNIQUE (ai_session_id, evaluation_version)
);

CREATE TABLE ai_evaluation_scores (
    id BIGINT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    ai_evaluation_id BIGINT NOT NULL REFERENCES ai_evaluations(id) ON DELETE CASCADE ON UPDATE CASCADE,
    dimension_code VARCHAR(40) NOT NULL
        CHECK (dimension_code IN ('intellectual_grasp', 'eloquence', 'critical_reasoning', 'textual_evidence')),
    score DOUBLE PRECISION NOT NULL CHECK (score >= 0),
    max_score DOUBLE PRECISION NOT NULL CHECK (max_score > 0),
    feedback_notes TEXT,
    UNIQUE (ai_evaluation_id, dimension_code),
    CHECK (score <= max_score)
);

CREATE TABLE ai_improvement_plans (
    id BIGINT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    ai_evaluation_id BIGINT NOT NULL UNIQUE REFERENCES ai_evaluations(id) ON DELETE CASCADE ON UPDATE CASCADE,
    user_id BIGINT NOT NULL REFERENCES users(id) ON DELETE CASCADE ON UPDATE CASCADE,
    summary_notes TEXT NOT NULL,
    model_version VARCHAR(40) NOT NULL,
    prompt_template_version VARCHAR(40) NOT NULL,
    created_at TIMESTAMPTZ NOT NULL DEFAULT NOW()
);

CREATE TABLE ai_recommendations (
    id BIGINT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    plan_id BIGINT NOT NULL REFERENCES ai_improvement_plans(id) ON DELETE CASCADE ON UPDATE CASCADE,
    recommendation_type VARCHAR(30) NOT NULL CHECK (recommendation_type IN ('book', 'exercise', 'presentation_tip', 'prompt')),
    recommended_book_id BIGINT REFERENCES books(id) ON DELETE SET NULL ON UPDATE CASCADE,
    title VARCHAR(200) NOT NULL,
    description TEXT NOT NULL,
    priority_order INTEGER NOT NULL DEFAULT 0 CHECK (priority_order >= 0),
    is_completed BOOLEAN NOT NULL DEFAULT FALSE
);

CREATE TABLE ai_request_logs (
    id BIGINT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    user_id BIGINT REFERENCES users(id) ON DELETE SET NULL ON UPDATE CASCADE,
    ai_session_id BIGINT REFERENCES ai_interview_sessions(id) ON DELETE SET NULL ON UPDATE CASCADE,
    operation_type VARCHAR(40) NOT NULL,
    model_provider VARCHAR(40) NOT NULL,
    model_name VARCHAR(80) NOT NULL,
    model_version VARCHAR(40) NOT NULL,
    prompt_template_version VARCHAR(40) NOT NULL,
    attempt_no INTEGER NOT NULL DEFAULT 1 CHECK (attempt_no >= 1),
    request_status VARCHAR(20) NOT NULL CHECK (request_status IN ('success', 'failed', 'timeout', 'rate_limited')),
    latency_ms INTEGER CHECK (latency_ms IS NULL OR latency_ms >= 0),
    prompt_tokens INTEGER CHECK (prompt_tokens IS NULL OR prompt_tokens >= 0),
    completion_tokens INTEGER CHECK (completion_tokens IS NULL OR completion_tokens >= 0),
    error_code VARCHAR(60),
    error_message TEXT,
    created_at TIMESTAMPTZ NOT NULL DEFAULT NOW()
);

-- ============================================================================
-- DOMAIN 04: Community & Discussions (15 tables)
-- ============================================================================

CREATE TABLE communities (
    id BIGINT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    linked_category_id BIGINT REFERENCES categories(id) ON DELETE SET NULL ON UPDATE CASCADE,
    name VARCHAR(150) NOT NULL UNIQUE,
    description TEXT,
    owner_id BIGINT NOT NULL REFERENCES users(id) ON DELETE RESTRICT ON UPDATE CASCADE,
    join_requirement VARCHAR(20) NOT NULL DEFAULT 'open' CHECK (join_requirement IN ('open', 'moderated', 'invite_only')),
    restricted_to_linked_category BOOLEAN NOT NULL DEFAULT FALSE,
    member_count INTEGER NOT NULL DEFAULT 0 CHECK (member_count >= 0),
    is_active BOOLEAN NOT NULL DEFAULT TRUE,
    created_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    updated_at TIMESTAMPTZ NOT NULL DEFAULT NOW()
);

CREATE TABLE community_members (
    user_id BIGINT NOT NULL REFERENCES users(id) ON DELETE CASCADE ON UPDATE CASCADE,
    community_id BIGINT NOT NULL REFERENCES communities(id) ON DELETE CASCADE ON UPDATE CASCADE,
    joined_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    role VARCHAR(20) NOT NULL DEFAULT 'member' CHECK (role IN ('member', 'moderator', 'admin')),
    status VARCHAR(20) NOT NULL DEFAULT 'active' CHECK (status IN ('pending', 'active', 'muted', 'banned')),
    PRIMARY KEY (user_id, community_id)
);

CREATE TABLE community_posts (
    id BIGINT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    community_id BIGINT NOT NULL REFERENCES communities(id) ON DELETE CASCADE ON UPDATE CASCADE,
    user_id BIGINT NOT NULL REFERENCES users(id) ON DELETE CASCADE ON UPDATE CASCADE,
    book_id BIGINT REFERENCES books(id) ON DELETE SET NULL ON UPDATE CASCADE,
    title VARCHAR(250),
    content TEXT NOT NULL,
    like_count INTEGER NOT NULL DEFAULT 0 CHECK (like_count >= 0),
    comment_count INTEGER NOT NULL DEFAULT 0 CHECK (comment_count >= 0),
    parent_post_id BIGINT REFERENCES community_posts(id) ON DELETE CASCADE ON UPDATE CASCADE,
    moderation_status VARCHAR(20) NOT NULL DEFAULT 'approved' CHECK (moderation_status IN ('pending', 'approved', 'rejected', 'flagged')),
    is_approved BOOLEAN NOT NULL DEFAULT TRUE,
    moderated_by_user_id BIGINT REFERENCES users(id) ON DELETE SET NULL ON UPDATE CASCADE,
    moderated_at TIMESTAMPTZ,
    is_deleted BOOLEAN NOT NULL DEFAULT FALSE,
    updated_by_user_id BIGINT REFERENCES users(id) ON DELETE SET NULL ON UPDATE CASCADE,
    created_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    updated_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    CHECK (parent_post_id IS NULL OR parent_post_id <> id)
);

CREATE TABLE tags (
    id BIGINT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    name VARCHAR(80) NOT NULL UNIQUE
);

CREATE TABLE post_tags (
    post_id BIGINT NOT NULL REFERENCES community_posts(id) ON DELETE CASCADE ON UPDATE CASCADE,
    tag_id BIGINT NOT NULL REFERENCES tags(id) ON DELETE CASCADE ON UPDATE CASCADE,
    PRIMARY KEY (post_id, tag_id)
);

CREATE TABLE post_reactions (
    id BIGINT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    post_id BIGINT NOT NULL REFERENCES community_posts(id) ON DELETE CASCADE ON UPDATE CASCADE,
    user_id BIGINT NOT NULL REFERENCES users(id) ON DELETE CASCADE ON UPDATE CASCADE,
    type VARCHAR(20) NOT NULL DEFAULT 'like' CHECK (type IN ('like', 'love', 'insightful', 'bookmark')),
    created_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    UNIQUE (post_id, user_id, type)
);

CREATE TABLE discussion_threads (
    id BIGINT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    post_id BIGINT NOT NULL REFERENCES community_posts(id) ON DELETE CASCADE ON UPDATE CASCADE,
    user_id BIGINT NOT NULL REFERENCES users(id) ON DELETE CASCADE ON UPDATE CASCADE,
    content TEXT NOT NULL,
    like_count INTEGER NOT NULL DEFAULT 0 CHECK (like_count >= 0),
    parent_thread_id BIGINT REFERENCES discussion_threads(id) ON DELETE CASCADE ON UPDATE CASCADE,
    is_deleted BOOLEAN NOT NULL DEFAULT FALSE,
    created_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    updated_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    CHECK (parent_thread_id IS NULL OR parent_thread_id <> id)
);

CREATE TABLE thread_votes (
    thread_id BIGINT NOT NULL REFERENCES discussion_threads(id) ON DELETE CASCADE ON UPDATE CASCADE,
    user_id BIGINT NOT NULL REFERENCES users(id) ON DELETE CASCADE ON UPDATE CASCADE,
    vote_value SMALLINT NOT NULL CHECK (vote_value IN (-1, 1)),
    voted_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    PRIMARY KEY (thread_id, user_id)
);

CREATE TABLE book_clubs (
    id BIGINT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    community_id BIGINT NOT NULL REFERENCES communities(id) ON DELETE CASCADE ON UPDATE CASCADE,
    name VARCHAR(150) NOT NULL UNIQUE,
    description TEXT,
    start_date DATE,
    end_date DATE,
    meeting_frequency VARCHAR(50),
    current_book_id BIGINT REFERENCES books(id) ON DELETE SET NULL ON UPDATE CASCADE,
    member_count INTEGER NOT NULL DEFAULT 0 CHECK (member_count >= 0),
    created_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    updated_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    CHECK (end_date IS NULL OR start_date IS NULL OR end_date >= start_date)
);

CREATE TABLE club_sessions (
    id BIGINT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    club_id BIGINT NOT NULL REFERENCES book_clubs(id) ON DELETE CASCADE ON UPDATE CASCADE,
    book_id BIGINT REFERENCES books(id) ON DELETE SET NULL ON UPDATE CASCADE,
    scheduled_date TIMESTAMPTZ NOT NULL,
    discussion_topic TEXT,
    attendee_count INTEGER NOT NULL DEFAULT 0 CHECK (attendee_count >= 0),
    created_at TIMESTAMPTZ NOT NULL DEFAULT NOW()
);

CREATE TABLE user_club_memberships (
    user_id BIGINT NOT NULL REFERENCES users(id) ON DELETE CASCADE ON UPDATE CASCADE,
    club_id BIGINT NOT NULL REFERENCES book_clubs(id) ON DELETE CASCADE ON UPDATE CASCADE,
    joined_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    is_active BOOLEAN NOT NULL DEFAULT TRUE,
    PRIMARY KEY (user_id, club_id)
);

CREATE TABLE polls (
    id BIGINT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    community_id BIGINT NOT NULL REFERENCES communities(id) ON DELETE CASCADE ON UPDATE CASCADE,
    creator_user_id BIGINT NOT NULL REFERENCES users(id) ON DELETE CASCADE ON UPDATE CASCADE,
    question TEXT NOT NULL,
    allow_multiple_choices BOOLEAN NOT NULL DEFAULT FALSE,
    created_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    closes_at TIMESTAMPTZ,
    -- Fix vs. PDF: required composite unique key for poll_votes FK consistency
    UNIQUE (id, allow_multiple_choices)
);

CREATE TABLE poll_options (
    id BIGINT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    poll_id BIGINT NOT NULL REFERENCES polls(id) ON DELETE CASCADE ON UPDATE CASCADE,
    book_id BIGINT REFERENCES books(id) ON DELETE SET NULL ON UPDATE CASCADE,
    option_text VARCHAR(200) NOT NULL,
    vote_count INTEGER NOT NULL DEFAULT 0 CHECK (vote_count >= 0),
    UNIQUE (id, poll_id)
);

CREATE TABLE poll_votes (
    poll_id BIGINT NOT NULL,
    option_id BIGINT NOT NULL,
    user_id BIGINT NOT NULL REFERENCES users(id) ON DELETE CASCADE ON UPDATE CASCADE,
    allow_multiple_choices BOOLEAN NOT NULL,
    voted_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    PRIMARY KEY (poll_id, option_id, user_id),
    FOREIGN KEY (poll_id, allow_multiple_choices) REFERENCES polls(id, allow_multiple_choices) ON DELETE CASCADE ON UPDATE CASCADE,
    FOREIGN KEY (option_id, poll_id) REFERENCES poll_options(id, poll_id) ON DELETE CASCADE ON UPDATE CASCADE
);

CREATE TABLE social_shares (
    id BIGINT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    user_id BIGINT NOT NULL REFERENCES users(id) ON DELETE CASCADE ON UPDATE CASCADE,
    share_type VARCHAR(30) NOT NULL CHECK (share_type IN ('book', 'post', 'quote', 'shelf', 'achievement', 'streak')),
    book_id BIGINT REFERENCES books(id) ON DELETE SET NULL ON UPDATE CASCADE,
    post_id BIGINT REFERENCES community_posts(id) ON DELETE SET NULL ON UPDATE CASCADE,
    quote_id BIGINT REFERENCES quotes(id) ON DELETE SET NULL ON UPDATE CASCADE,
    progress_percent DOUBLE PRECISION CHECK (progress_percent IS NULL OR (progress_percent >= 0 AND progress_percent <= 100)),
    caption TEXT,
    created_at TIMESTAMPTZ NOT NULL DEFAULT NOW()
);

-- ============================================================================
-- DOMAIN 05: Competition Management (18 tables)
-- ============================================================================

CREATE TABLE competition_seasons (
    id BIGINT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    code VARCHAR(40) NOT NULL UNIQUE,
    name VARCHAR(150) NOT NULL UNIQUE,
    description TEXT,
    start_date DATE NOT NULL,
    end_date DATE NOT NULL,
    registration_opens_at TIMESTAMPTZ NOT NULL,
    registration_closes_at TIMESTAMPTZ NOT NULL,
    logging_deadline_at TIMESTAMPTZ NOT NULL,
    semi_finals_deadline_at TIMESTAMPTZ NOT NULL,
    finals_deadline_at TIMESTAMPTZ NOT NULL,
    target_total_participants INTEGER CHECK (target_total_participants IS NULL OR target_total_participants > 0),
    target_total_books BIGINT CHECK (target_total_books IS NULL OR target_total_books > 0),
    status VARCHAR(30) NOT NULL DEFAULT 'draft'
        CHECK (status IN ('draft', 'open', 'logging_closed', 'semi_finals', 'finals', 'completed', 'archived')),
    -- Nullable so initial Season 4 reference seed needs no fake admin user row
    created_by_user_id BIGINT REFERENCES users(id) ON DELETE SET NULL ON UPDATE CASCADE,
    version INTEGER NOT NULL DEFAULT 1 CHECK (version >= 1),
    created_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    updated_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    CHECK (end_date >= start_date),
    CHECK (registration_closes_at >= registration_opens_at)
);

CREATE TABLE competition_categories (
    id BIGINT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    code VARCHAR(40) NOT NULL UNIQUE,
    name_ar VARCHAR(100) NOT NULL UNIQUE,
    name_en VARCHAR(100) NOT NULL UNIQUE,
    description TEXT,
    eligibility_rules TEXT NOT NULL,
    min_age INTEGER CHECK (min_age IS NULL OR min_age >= 0),
    max_age INTEGER CHECK (max_age IS NULL OR max_age >= 0),
    is_active BOOLEAN NOT NULL DEFAULT TRUE,
    created_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    CHECK (max_age IS NULL OR min_age IS NULL OR max_age >= min_age)
);

CREATE TABLE competition_stages (
    id BIGINT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    season_id BIGINT NOT NULL REFERENCES competition_seasons(id) ON DELETE CASCADE ON UPDATE CASCADE,
    stage_order INTEGER NOT NULL CHECK (stage_order >= 1),
    stage_code VARCHAR(30) NOT NULL,
    name VARCHAR(120) NOT NULL,
    starts_at TIMESTAMPTZ NOT NULL,
    ends_at TIMESTAMPTZ NOT NULL,
    is_locked BOOLEAN NOT NULL DEFAULT FALSE,
    UNIQUE (season_id, stage_code),
    UNIQUE (season_id, stage_order),
    UNIQUE (id, season_id),
    CHECK (ends_at >= starts_at)
);

CREATE TABLE competition_quotas (
    id BIGINT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    season_id BIGINT NOT NULL REFERENCES competition_seasons(id) ON DELETE CASCADE ON UPDATE CASCADE,
    category_id BIGINT NOT NULL REFERENCES competition_categories(id) ON DELETE RESTRICT ON UPDATE CASCADE,
    required_books_count INTEGER NOT NULL CHECK (required_books_count > 0),
    required_pages_count INTEGER CHECK (required_pages_count IS NULL OR required_pages_count > 0),
    min_summary_word_count INTEGER NOT NULL DEFAULT 100 CHECK (min_summary_word_count >= 0),
    prize_diamond_egp INTEGER NOT NULL DEFAULT 0 CHECK (prize_diamond_egp >= 0),
    prize_gold_egp INTEGER NOT NULL DEFAULT 0 CHECK (prize_gold_egp >= 0),
    prize_silver_egp INTEGER NOT NULL DEFAULT 0 CHECK (prize_silver_egp >= 0),
    UNIQUE (season_id, category_id)
);

CREATE TABLE competition_registrations (
    id BIGINT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    season_id BIGINT NOT NULL REFERENCES competition_seasons(id) ON DELETE RESTRICT ON UPDATE CASCADE,
    user_id BIGINT NOT NULL REFERENCES users(id) ON DELETE RESTRICT ON UPDATE CASCADE,
    category_id BIGINT NOT NULL REFERENCES competition_categories(id) ON DELETE RESTRICT ON UPDATE CASCADE,
    governorate_id BIGINT NOT NULL REFERENCES governorates_regions(id) ON DELETE RESTRICT ON UPDATE CASCADE,
    institution_id BIGINT REFERENCES educational_institutions(id) ON DELETE SET NULL ON UPDATE CASCADE,
    eligibility_status VARCHAR(20) NOT NULL DEFAULT 'pending'
        CHECK (eligibility_status IN ('pending', 'eligible', 'ineligible', 'waived')),
    eligibility_checked_by_user_id BIGINT REFERENCES users(id) ON DELETE SET NULL ON UPDATE CASCADE,
    eligibility_checked_at TIMESTAMPTZ,
    current_stage_id BIGINT,
    status VARCHAR(20) NOT NULL DEFAULT 'active'
        CHECK (status IN ('pending', 'active', 'disqualified', 'withdrawn', 'completed')),
    version INTEGER NOT NULL DEFAULT 1 CHECK (version >= 1),
    registered_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    UNIQUE (season_id, user_id),
    UNIQUE (id, season_id, user_id, category_id),
    UNIQUE (id, season_id, user_id, category_id, governorate_id),
    FOREIGN KEY (current_stage_id, season_id) REFERENCES competition_stages(id, season_id) ON DELETE SET NULL (current_stage_id) ON UPDATE CASCADE
);

CREATE TABLE competition_stage_history (
    id BIGINT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    registration_id BIGINT NOT NULL,
    season_id BIGINT NOT NULL,
    from_stage_id BIGINT,
    to_stage_id BIGINT NOT NULL,
    decision VARCHAR(20) NOT NULL CHECK (decision IN ('promoted', 'held', 'eliminated', 'reinstated')),
    decided_by_user_id BIGINT REFERENCES users(id) ON DELETE SET NULL ON UPDATE CASCADE,
    notes TEXT,
    decided_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    FOREIGN KEY (from_stage_id, season_id) REFERENCES competition_stages(id, season_id) ON DELETE SET NULL (from_stage_id) ON UPDATE CASCADE,
    FOREIGN KEY (to_stage_id, season_id) REFERENCES competition_stages(id, season_id) ON DELETE RESTRICT ON UPDATE CASCADE,
    FOREIGN KEY (registration_id) REFERENCES competition_registrations(id) ON DELETE CASCADE ON UPDATE CASCADE
);

CREATE TABLE competition_submissions (
    id BIGINT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    registration_id BIGINT NOT NULL UNIQUE,
    season_id BIGINT NOT NULL,
    user_id BIGINT NOT NULL,
    category_id BIGINT NOT NULL,
    current_stage_id BIGINT NOT NULL,
    books_submitted_count INTEGER NOT NULL DEFAULT 0 CHECK (books_submitted_count >= 0),
    pages_submitted_count INTEGER NOT NULL DEFAULT 0 CHECK (pages_submitted_count >= 0),
    dossier_status VARCHAR(20) NOT NULL DEFAULT 'draft'
        CHECK (dossier_status IN ('draft', 'submitted', 'under_review', 'approved', 'rejected', 'locked')),
    submitted_at TIMESTAMPTZ,
    locked_at TIMESTAMPTZ,
    version INTEGER NOT NULL DEFAULT 1 CHECK (version >= 1),
    created_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    updated_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    UNIQUE (id, season_id),
    FOREIGN KEY (registration_id, season_id, user_id, category_id)
        REFERENCES competition_registrations(id, season_id, user_id, category_id) ON DELETE RESTRICT ON UPDATE CASCADE,
    FOREIGN KEY (current_stage_id, season_id)
        REFERENCES competition_stages(id, season_id) ON DELETE RESTRICT ON UPDATE CASCADE
);

CREATE TABLE competition_submission_items (
    id BIGINT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    portfolio_id BIGINT NOT NULL REFERENCES competition_submissions(id) ON DELETE CASCADE ON UPDATE CASCADE,
    user_id BIGINT NOT NULL,
    book_id BIGINT NOT NULL,
    book_submission_id BIGINT REFERENCES book_submissions(id) ON DELETE SET NULL ON UPDATE CASCADE,
    summary_text TEXT NOT NULL,
    word_count INTEGER NOT NULL DEFAULT 0 CHECK (word_count >= 0),
    verification_status VARCHAR(20) NOT NULL DEFAULT 'pending'
        CHECK (verification_status IN ('pending', 'verified', 'rejected', 'flagged')),
    version INTEGER NOT NULL DEFAULT 1 CHECK (version >= 1),
    added_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    UNIQUE (portfolio_id, book_id),
    FOREIGN KEY (user_id, book_id) REFERENCES user_books(user_id, book_id) ON DELETE RESTRICT ON UPDATE CASCADE
);

CREATE TABLE evaluation_committees (
    id BIGINT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    season_id BIGINT NOT NULL,
    stage_id BIGINT NOT NULL,
    governorate_id BIGINT REFERENCES governorates_regions(id) ON DELETE SET NULL ON UPDATE CASCADE,
    name VARCHAR(150) NOT NULL,
    committee_level VARCHAR(20) NOT NULL CHECK (committee_level IN ('school', 'administration', 'governorate', 'national')),
    created_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    FOREIGN KEY (stage_id, season_id) REFERENCES competition_stages(id, season_id) ON DELETE CASCADE ON UPDATE CASCADE
);

CREATE TABLE committee_members (
    committee_id BIGINT NOT NULL REFERENCES evaluation_committees(id) ON DELETE CASCADE ON UPDATE CASCADE,
    user_id BIGINT NOT NULL REFERENCES users(id) ON DELETE RESTRICT ON UPDATE CASCADE,
    member_role VARCHAR(20) NOT NULL DEFAULT 'judge' CHECK (member_role IN ('chair', 'judge', 'observer', 'secretary')),
    assigned_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    is_active BOOLEAN NOT NULL DEFAULT TRUE,
    PRIMARY KEY (committee_id, user_id)
);

CREATE TABLE evaluation_rubrics (
    id BIGINT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    season_id BIGINT NOT NULL,
    category_id BIGINT NOT NULL REFERENCES competition_categories(id) ON DELETE RESTRICT ON UPDATE CASCADE,
    stage_id BIGINT NOT NULL,
    name VARCHAR(150) NOT NULL,
    max_total_score DOUBLE PRECISION NOT NULL CHECK (max_total_score > 0),
    passing_score DOUBLE PRECISION NOT NULL CHECK (passing_score >= 0 AND passing_score <= max_total_score),
    is_active BOOLEAN NOT NULL DEFAULT TRUE,
    created_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    FOREIGN KEY (stage_id, season_id) REFERENCES competition_stages(id, season_id) ON DELETE CASCADE ON UPDATE CASCADE
);

CREATE TABLE evaluation_criteria (
    id BIGINT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    rubric_id BIGINT NOT NULL REFERENCES evaluation_rubrics(id) ON DELETE CASCADE ON UPDATE CASCADE,
    code VARCHAR(40) NOT NULL,
    name VARCHAR(120) NOT NULL,
    description TEXT,
    weight_percent DOUBLE PRECISION NOT NULL CHECK (weight_percent > 0 AND weight_percent <= 100),
    max_score DOUBLE PRECISION NOT NULL CHECK (max_score > 0),
    sort_order INTEGER NOT NULL DEFAULT 0 CHECK (sort_order >= 0),
    UNIQUE (rubric_id, code),
    UNIQUE (id, rubric_id)
);

CREATE TABLE evaluation_assignments (
    id BIGINT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    portfolio_id BIGINT NOT NULL,
    season_id BIGINT NOT NULL,
    stage_id BIGINT NOT NULL,
    committee_id BIGINT REFERENCES evaluation_committees(id) ON DELETE SET NULL ON UPDATE CASCADE,
    evaluator_user_id BIGINT NOT NULL REFERENCES users(id) ON DELETE RESTRICT ON UPDATE CASCADE,
    assigned_by_user_id BIGINT NOT NULL REFERENCES users(id) ON DELETE RESTRICT ON UPDATE CASCADE,
    assigned_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    due_at TIMESTAMPTZ,
    status VARCHAR(20) NOT NULL DEFAULT 'assigned' CHECK (status IN ('assigned', 'in_progress', 'submitted', 'cancelled')),
    version INTEGER NOT NULL DEFAULT 1 CHECK (version >= 1),
    UNIQUE (portfolio_id, stage_id, evaluator_user_id),
    UNIQUE (id, portfolio_id, season_id, stage_id, evaluator_user_id),
    FOREIGN KEY (portfolio_id, season_id) REFERENCES competition_submissions(id, season_id) ON DELETE RESTRICT ON UPDATE CASCADE,
    FOREIGN KEY (stage_id, season_id) REFERENCES competition_stages(id, season_id) ON DELETE RESTRICT ON UPDATE CASCADE
);

CREATE TABLE evaluations (
    id BIGINT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    assignment_id BIGINT NOT NULL UNIQUE,
    portfolio_id BIGINT NOT NULL,
    season_id BIGINT NOT NULL,
    stage_id BIGINT NOT NULL,
    rubric_id BIGINT NOT NULL REFERENCES evaluation_rubrics(id) ON DELETE RESTRICT ON UPDATE CASCADE,
    evaluator_user_id BIGINT NOT NULL REFERENCES users(id) ON DELETE RESTRICT ON UPDATE CASCADE,
    total_score DOUBLE PRECISION NOT NULL CHECK (total_score >= 0),
    overall_comments TEXT,
    recommendation VARCHAR(20) NOT NULL CHECK (recommendation IN ('advance', 'hold', 'reject', 'winner')),
    evaluation_status VARCHAR(20) NOT NULL DEFAULT 'draft' CHECK (evaluation_status IN ('draft', 'submitted', 'finalized', 'overturned')),
    is_appeal_reevaluation BOOLEAN NOT NULL DEFAULT FALSE,
    parent_evaluation_id BIGINT REFERENCES evaluations(id) ON DELETE SET NULL ON UPDATE CASCADE,
    submitted_at TIMESTAMPTZ,
    version INTEGER NOT NULL DEFAULT 1 CHECK (version >= 1),
    created_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    UNIQUE (id, rubric_id),
    FOREIGN KEY (assignment_id, portfolio_id, season_id, stage_id, evaluator_user_id)
        REFERENCES evaluation_assignments(id, portfolio_id, season_id, stage_id, evaluator_user_id) ON DELETE RESTRICT ON UPDATE CASCADE
);

CREATE TABLE evaluation_scores (
    id BIGINT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    evaluation_id BIGINT NOT NULL,
    rubric_id BIGINT NOT NULL,
    criterion_id BIGINT NOT NULL,
    score DOUBLE PRECISION NOT NULL CHECK (score >= 0),
    comments TEXT,
    UNIQUE (evaluation_id, criterion_id),
    FOREIGN KEY (evaluation_id, rubric_id) REFERENCES evaluations(id, rubric_id) ON DELETE CASCADE ON UPDATE CASCADE,
    FOREIGN KEY (criterion_id, rubric_id) REFERENCES evaluation_criteria(id, rubric_id) ON DELETE RESTRICT ON UPDATE CASCADE
);

CREATE TABLE competition_results (
    id BIGINT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    season_id BIGINT NOT NULL,
    registration_id BIGINT NOT NULL UNIQUE,
    user_id BIGINT NOT NULL,
    category_id BIGINT NOT NULL,
    governorate_id BIGINT NOT NULL,
    final_score DOUBLE PRECISION NOT NULL CHECK (final_score >= 0),
    national_rank INTEGER CHECK (national_rank IS NULL OR national_rank >= 1),
    governorate_rank INTEGER CHECK (governorate_rank IS NULL OR governorate_rank >= 1),
    tier_awarded VARCHAR(20) NOT NULL DEFAULT 'none' CHECK (tier_awarded IN ('none', 'bronze', 'silver', 'gold', 'diamond', 'champion')),
    is_approved BOOLEAN NOT NULL DEFAULT FALSE,
    approved_by_user_id BIGINT REFERENCES users(id) ON DELETE SET NULL ON UPDATE CASCADE,
    approved_at TIMESTAMPTZ,
    published_at TIMESTAMPTZ,
    version INTEGER NOT NULL DEFAULT 1 CHECK (version >= 1),
    UNIQUE (id, season_id, user_id, category_id, governorate_id),
    FOREIGN KEY (registration_id, season_id, user_id, category_id, governorate_id)
        REFERENCES competition_registrations(id, season_id, user_id, category_id, governorate_id) ON DELETE RESTRICT ON UPDATE CASCADE
);

CREATE TABLE competition_winners (
    id BIGINT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    result_id BIGINT NOT NULL UNIQUE,
    season_id BIGINT NOT NULL,
    user_id BIGINT NOT NULL,
    category_id BIGINT NOT NULL,
    governorate_id BIGINT NOT NULL,
    institution_id BIGINT REFERENCES educational_institutions(id) ON DELETE SET NULL ON UPDATE CASCADE,
    rank_tier VARCHAR(20) NOT NULL CHECK (rank_tier IN ('diamond', 'gold', 'silver', 'honorable')),
    rank_position INTEGER NOT NULL CHECK (rank_position >= 1),
    prize_amount_egp INTEGER NOT NULL DEFAULT 0 CHECK (prize_amount_egp >= 0),
    awarded_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    FOREIGN KEY (result_id, season_id, user_id, category_id, governorate_id)
        REFERENCES competition_results(id, season_id, user_id, category_id, governorate_id) ON DELETE RESTRICT ON UPDATE CASCADE
);

CREATE TABLE competition_winner_books (
    winner_id BIGINT NOT NULL REFERENCES competition_winners(id) ON DELETE CASCADE ON UPDATE CASCADE,
    book_id BIGINT NOT NULL REFERENCES books(id) ON DELETE RESTRICT ON UPDATE CASCADE,
    display_order INTEGER NOT NULL DEFAULT 0 CHECK (display_order >= 0),
    PRIMARY KEY (winner_id, book_id)
);

-- ============================================================================
-- DOMAIN 06: Engagement, Notifications & Complaints (19 tables)
-- ============================================================================

CREATE TABLE reading_challenges (
    id BIGINT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    name VARCHAR(150) NOT NULL UNIQUE,
    description TEXT,
    challenge_cadence VARCHAR(20) NOT NULL DEFAULT 'weekly' CHECK (challenge_cadence IN ('daily', 'weekly', 'monthly', 'seasonal')),
    start_date DATE,
    end_date DATE,
    goal VARCHAR(200) NOT NULL,
    target_books INTEGER CHECK (target_books IS NULL OR target_books > 0),
    target_pages INTEGER CHECK (target_pages IS NULL OR target_pages > 0),
    bonus_xp INTEGER NOT NULL DEFAULT 0 CHECK (bonus_xp >= 0),
    creator_id BIGINT REFERENCES users(id) ON DELETE SET NULL ON UPDATE CASCADE,
    created_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    updated_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    CHECK (end_date IS NULL OR start_date IS NULL OR end_date >= start_date)
);

CREATE TABLE user_challenges (
    user_id BIGINT NOT NULL REFERENCES users(id) ON DELETE CASCADE ON UPDATE CASCADE,
    challenge_id BIGINT NOT NULL REFERENCES reading_challenges(id) ON DELETE CASCADE ON UPDATE CASCADE,
    books_completed INTEGER NOT NULL DEFAULT 0 CHECK (books_completed >= 0),
    pages_read INTEGER NOT NULL DEFAULT 0 CHECK (pages_read >= 0),
    completion_percentage DOUBLE PRECISION NOT NULL DEFAULT 0 CHECK (completion_percentage >= 0 AND completion_percentage <= 100),
    completed_at TIMESTAMPTZ,
    last_updated TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    PRIMARY KEY (user_id, challenge_id)
);

CREATE TABLE achievements (
    id BIGINT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    code VARCHAR(60) NOT NULL UNIQUE,
    name VARCHAR(120) NOT NULL,
    description TEXT,
    category VARCHAR(30) NOT NULL CHECK (category IN ('consistency', 'diversity', 'volume', 'speed', 'community', 'competition')),
    icon_asset_id BIGINT REFERENCES assets(id) ON DELETE SET NULL ON UPDATE CASCADE,
    xp_reward INTEGER NOT NULL DEFAULT 0 CHECK (xp_reward >= 0),
    is_active BOOLEAN NOT NULL DEFAULT TRUE,
    created_at TIMESTAMPTZ NOT NULL DEFAULT NOW()
);

CREATE TABLE achievement_requirements (
    id BIGINT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    achievement_id BIGINT NOT NULL REFERENCES achievements(id) ON DELETE CASCADE ON UPDATE CASCADE,
    metric_type VARCHAR(40) NOT NULL,
    comparison_operator VARCHAR(5) NOT NULL CHECK (comparison_operator IN ('>=', '>', '=', '<=', '<')),
    target_value INTEGER NOT NULL CHECK (target_value >= 0),
    sort_order INTEGER NOT NULL DEFAULT 0 CHECK (sort_order >= 0)
);

CREATE TABLE user_achievements (
    user_id BIGINT NOT NULL REFERENCES users(id) ON DELETE CASCADE ON UPDATE CASCADE,
    achievement_id BIGINT NOT NULL REFERENCES achievements(id) ON DELETE CASCADE ON UPDATE CASCADE,
    progress_value INTEGER NOT NULL DEFAULT 0 CHECK (progress_value >= 0),
    progress_target INTEGER NOT NULL CHECK (progress_target >= 1),
    is_unlocked BOOLEAN NOT NULL DEFAULT FALSE,
    unlocked_at TIMESTAMPTZ,
    PRIMARY KEY (user_id, achievement_id)
);

CREATE TABLE point_transactions (
    id BIGINT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    user_id BIGINT NOT NULL REFERENCES users(id) ON DELETE CASCADE ON UPDATE CASCADE,
    delta_points INTEGER NOT NULL,
    balance_after INTEGER NOT NULL CHECK (balance_after >= 0),
    reason_code VARCHAR(40) NOT NULL,
    reference_type VARCHAR(40),
    reference_id BIGINT,
    awarded_by_user_id BIGINT REFERENCES users(id) ON DELETE SET NULL ON UPDATE CASCADE,
    notes TEXT,
    created_at TIMESTAMPTZ NOT NULL DEFAULT NOW()
);

CREATE TABLE user_daily_activity (
    user_id BIGINT NOT NULL REFERENCES users(id) ON DELETE CASCADE ON UPDATE CASCADE,
    activity_date DATE NOT NULL,
    minutes_read INTEGER NOT NULL DEFAULT 0 CHECK (minutes_read >= 0),
    pages_read INTEGER NOT NULL DEFAULT 0 CHECK (pages_read >= 0),
    sessions_count INTEGER NOT NULL DEFAULT 0 CHECK (sessions_count >= 0),
    goal_met BOOLEAN NOT NULL DEFAULT FALSE,
    updated_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    PRIMARY KEY (user_id, activity_date)
);

CREATE TABLE user_streaks (
    user_id BIGINT PRIMARY KEY REFERENCES users(id) ON DELETE CASCADE ON UPDATE CASCADE,
    current_streak_days INTEGER NOT NULL DEFAULT 0 CHECK (current_streak_days >= 0),
    longest_streak_days INTEGER NOT NULL DEFAULT 0 CHECK (longest_streak_days >= 0),
    last_active_date DATE,
    streak_started_date DATE,
    freezes_available INTEGER NOT NULL DEFAULT 0 CHECK (freezes_available >= 0),
    updated_at TIMESTAMPTZ NOT NULL DEFAULT NOW()
);

CREATE TABLE streak_recovery_events (
    id BIGINT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    user_id BIGINT NOT NULL REFERENCES users(id) ON DELETE CASCADE ON UPDATE CASCADE,
    missed_date DATE NOT NULL,
    recovery_reason VARCHAR(30) NOT NULL CHECK (recovery_reason IN ('freeze_token', 'xp_spend', 'coordinator_grant', 'system_grace')),
    points_spent INTEGER NOT NULL DEFAULT 0 CHECK (points_spent >= 0),
    approved_by_user_id BIGINT REFERENCES users(id) ON DELETE SET NULL ON UPDATE CASCADE,
    recovered_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    UNIQUE (user_id, missed_date)
);

CREATE TABLE notifications (
    id BIGINT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    user_id BIGINT NOT NULL REFERENCES users(id) ON DELETE CASCADE ON UPDATE CASCADE,
    type VARCHAR(50) NOT NULL,
    title VARCHAR(200) NOT NULL,
    body TEXT NOT NULL,
    reference_type VARCHAR(40),
    reference_id BIGINT,
    payload_json JSONB,
    is_read BOOLEAN NOT NULL DEFAULT FALSE,
    created_at TIMESTAMPTZ NOT NULL DEFAULT NOW()
);

CREATE TABLE notification_audit (
    id BIGINT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    notification_id BIGINT NOT NULL REFERENCES notifications(id) ON DELETE CASCADE ON UPDATE CASCADE,
    user_id BIGINT NOT NULL REFERENCES users(id) ON DELETE CASCADE ON UPDATE CASCADE,
    type VARCHAR(50) NOT NULL,
    title_masked TEXT NOT NULL,
    body_masked TEXT NOT NULL,
    created_at TIMESTAMPTZ NOT NULL DEFAULT NOW()
);

CREATE TABLE faqs (
    id BIGINT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    category VARCHAR(20) NOT NULL CHECK (category IN ('general', 'registration', 'reading', 'ai_trainer', 'competition', 'complaints', 'technical')),
    question VARCHAR(300) NOT NULL,
    answer TEXT NOT NULL,
    helpful_yes_count INTEGER NOT NULL DEFAULT 0 CHECK (helpful_yes_count >= 0),
    helpful_no_count INTEGER NOT NULL DEFAULT 0 CHECK (helpful_no_count >= 0),
    sort_order INTEGER NOT NULL DEFAULT 0 CHECK (sort_order >= 0),
    updated_at TIMESTAMPTZ NOT NULL DEFAULT NOW()
);

CREATE TABLE content_reports (
    id BIGINT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    reporter_user_id BIGINT NOT NULL REFERENCES users(id) ON DELETE CASCADE ON UPDATE CASCADE,
    target_type VARCHAR(20) NOT NULL CHECK (target_type IN ('post', 'thread', 'comment', 'review', 'quote', 'user')),
    target_id BIGINT NOT NULL,
    reason VARCHAR(150) NOT NULL,
    details TEXT,
    status VARCHAR(20) NOT NULL DEFAULT 'open' CHECK (status IN ('open', 'reviewing', 'actioned', 'dismissed')),
    reviewed_by_id BIGINT REFERENCES users(id) ON DELETE SET NULL ON UPDATE CASCADE,
    created_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    updated_at TIMESTAMPTZ NOT NULL DEFAULT NOW()
);

CREATE TABLE conversations (
    id BIGINT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    conversation_type VARCHAR(30) NOT NULL DEFAULT 'support' CHECK (conversation_type IN ('support', 'coordinator_direct', 'school_channel')),
    subject VARCHAR(200),
    created_by_user_id BIGINT NOT NULL REFERENCES users(id) ON DELETE RESTRICT ON UPDATE CASCADE,
    is_closed BOOLEAN NOT NULL DEFAULT FALSE,
    created_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    updated_at TIMESTAMPTZ NOT NULL DEFAULT NOW()
);

CREATE TABLE conversation_participants (
    conversation_id BIGINT NOT NULL REFERENCES conversations(id) ON DELETE CASCADE ON UPDATE CASCADE,
    user_id BIGINT NOT NULL REFERENCES users(id) ON DELETE CASCADE ON UPDATE CASCADE,
    participant_role VARCHAR(20) NOT NULL DEFAULT 'member' CHECK (participant_role IN ('member', 'coordinator', 'admin')),
    last_read_at TIMESTAMPTZ,
    is_muted BOOLEAN NOT NULL DEFAULT FALSE,
    joined_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    PRIMARY KEY (conversation_id, user_id)
);

CREATE TABLE direct_messages (
    id BIGINT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    conversation_id BIGINT NOT NULL REFERENCES conversations(id) ON DELETE CASCADE ON UPDATE CASCADE,
    sender_user_id BIGINT NOT NULL REFERENCES users(id) ON DELETE RESTRICT ON UPDATE CASCADE,
    content TEXT NOT NULL,
    attachment_asset_id BIGINT REFERENCES assets(id) ON DELETE SET NULL ON UPDATE CASCADE,
    delivered_at TIMESTAMPTZ,
    is_pinned BOOLEAN NOT NULL DEFAULT FALSE,
    is_deleted BOOLEAN NOT NULL DEFAULT FALSE,
    created_at TIMESTAMPTZ NOT NULL DEFAULT NOW()
);

CREATE TABLE complaints (
    id BIGINT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    ticket_number VARCHAR(40) NOT NULL UNIQUE,
    user_id BIGINT NOT NULL REFERENCES users(id) ON DELETE RESTRICT ON UPDATE CASCADE,
    season_id BIGINT REFERENCES competition_seasons(id) ON DELETE SET NULL ON UPDATE CASCADE,
    parent_appeal_complaint_id BIGINT REFERENCES complaints(id) ON DELETE SET NULL ON UPDATE CASCADE,
    complaint_type VARCHAR(80) NOT NULL,
    priority VARCHAR(20) NOT NULL DEFAULT 'normal' CHECK (priority IN ('normal', 'important', 'urgent')),
    subject VARCHAR(250) NOT NULL,
    description TEXT NOT NULL CHECK (char_length(description) <= 500),
    attachment_asset_id BIGINT REFERENCES assets(id) ON DELETE SET NULL ON UPDATE CASCADE,
    resolution_attachment_asset_id BIGINT REFERENCES assets(id) ON DELETE SET NULL ON UPDATE CASCADE,
    official_resolution_decision TEXT,
    status VARCHAR(30) NOT NULL DEFAULT 'open' CHECK (status IN ('open', 'under_review', 'in_progress', 'resolved', 'closed')),
    assigned_coordinator_id BIGINT REFERENCES users(id) ON DELETE SET NULL ON UPDATE CASCADE,
    sla_due_at TIMESTAMPTZ NOT NULL,
    resolved_at TIMESTAMPTZ,
    version INTEGER NOT NULL DEFAULT 1 CHECK (version >= 1),
    created_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    updated_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    CHECK (parent_appeal_complaint_id IS NULL OR parent_appeal_complaint_id <> id)
);

CREATE TABLE complaint_updates (
    id BIGINT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    complaint_id BIGINT NOT NULL REFERENCES complaints(id) ON DELETE CASCADE ON UPDATE CASCADE,
    author_user_id BIGINT REFERENCES users(id) ON DELETE SET NULL ON UPDATE CASCADE,
    previous_status VARCHAR(30),
    status_snapshot VARCHAR(30) NOT NULL CHECK (status_snapshot IN ('open', 'under_review', 'in_progress', 'resolved', 'closed')),
    previous_assigned_coordinator_id BIGINT REFERENCES users(id) ON DELETE SET NULL ON UPDATE CASCADE,
    new_assigned_coordinator_id BIGINT REFERENCES users(id) ON DELETE SET NULL ON UPDATE CASCADE,
    attachment_asset_id BIGINT REFERENCES assets(id) ON DELETE SET NULL ON UPDATE CASCADE,
    message TEXT NOT NULL,
    created_at TIMESTAMPTZ NOT NULL DEFAULT NOW()
);

CREATE TABLE report_exports (
    id BIGINT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    coordinator_user_id BIGINT NOT NULL REFERENCES users(id) ON DELETE RESTRICT ON UPDATE CASCADE,
    season_id BIGINT REFERENCES competition_seasons(id) ON DELETE SET NULL ON UPDATE CASCADE,
    governorate_id BIGINT REFERENCES governorates_regions(id) ON DELETE SET NULL ON UPDATE CASCADE,
    report_type VARCHAR(100) NOT NULL,
    export_format VARCHAR(10) NOT NULL CHECK (export_format IN ('pdf', 'xlsx', 'csv')),
    filter_criteria_json JSONB,
    included_sections_json JSONB,
    date_from DATE,
    date_to DATE,
    status VARCHAR(20) NOT NULL DEFAULT 'pending' CHECK (status IN ('pending', 'processing', 'completed', 'failed')),
    file_url TEXT,
    completed_at TIMESTAMPTZ,
    created_at TIMESTAMPTZ NOT NULL DEFAULT NOW()
);

-- ============================================================================
-- DOMAIN 07: Broadcasts (3 tables)
-- ============================================================================

CREATE TABLE broadcast_campaigns (
    id BIGINT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    created_by_user_id BIGINT NOT NULL REFERENCES users(id) ON DELETE RESTRICT ON UPDATE CASCADE,
    season_id BIGINT REFERENCES competition_seasons(id) ON DELETE SET NULL ON UPDATE CASCADE,
    title VARCHAR(200) NOT NULL,
    message TEXT NOT NULL,
    priority VARCHAR(20) NOT NULL DEFAULT 'normal' CHECK (priority IN ('normal', 'important', 'urgent')),
    target_governorate_id BIGINT REFERENCES governorates_regions(id) ON DELETE SET NULL ON UPDATE CASCADE,
    target_administration_id BIGINT REFERENCES educational_administrations(id) ON DELETE SET NULL ON UPDATE CASCADE,
    target_category_id BIGINT REFERENCES competition_categories(id) ON DELETE SET NULL ON UPDATE CASCADE,
    target_user_type VARCHAR(20) NOT NULL DEFAULT 'all'
        CHECK (target_user_type IN ('all', 'participant', 'coordinator', 'evaluator', 'auditor', 'admin')),
    scheduled_at TIMESTAMPTZ,
    sent_at TIMESTAMPTZ,
    expires_at TIMESTAMPTZ,
    created_at TIMESTAMPTZ NOT NULL DEFAULT NOW()
);

CREATE TABLE broadcast_recipients (
    broadcast_id BIGINT NOT NULL REFERENCES broadcast_campaigns(id) ON DELETE CASCADE ON UPDATE CASCADE,
    user_id BIGINT NOT NULL REFERENCES users(id) ON DELETE CASCADE ON UPDATE CASCADE,
    delivery_status VARCHAR(20) NOT NULL DEFAULT 'pending' CHECK (delivery_status IN ('pending', 'sent', 'delivered', 'read', 'failed')),
    read_at TIMESTAMPTZ,
    created_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    PRIMARY KEY (broadcast_id, user_id)
);

CREATE TABLE broadcast_delivery_attempts (
    id BIGINT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    broadcast_id BIGINT NOT NULL,
    user_id BIGINT NOT NULL,
    attempt_no INTEGER NOT NULL CHECK (attempt_no >= 1),
    channel VARCHAR(20) NOT NULL CHECK (channel IN ('push', 'in_app', 'email', 'sms')),
    status VARCHAR(20) NOT NULL CHECK (status IN ('queued', 'sent', 'failed')),
    error_message TEXT,
    attempted_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    FOREIGN KEY (broadcast_id, user_id) REFERENCES broadcast_recipients(broadcast_id, user_id) ON DELETE CASCADE ON UPDATE CASCADE
);

-- ============================================================================
-- DOMAIN 08: Platform Operations & Audit (5 tables; schema_migrations excluded for EF Core)
-- ============================================================================

CREATE TABLE audit_logs (
    id BIGINT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    actor_user_id BIGINT REFERENCES users(id) ON DELETE SET NULL ON UPDATE CASCADE,
    action VARCHAR(80) NOT NULL,
    entity_type VARCHAR(60) NOT NULL,
    entity_id VARCHAR(64) NOT NULL,
    old_values JSONB,
    new_values JSONB,
    ip_address INET,
    request_id VARCHAR(64),
    user_agent VARCHAR(256),
    created_at TIMESTAMPTZ NOT NULL DEFAULT NOW()
);

CREATE TABLE analytics_events (
    id BIGINT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    event_type VARCHAR(100) NOT NULL,
    user_id BIGINT REFERENCES users(id) ON DELETE SET NULL ON UPDATE CASCADE,
    book_id BIGINT REFERENCES books(id) ON DELETE SET NULL ON UPDATE CASCADE,
    community_id BIGINT REFERENCES communities(id) ON DELETE SET NULL ON UPDATE CASCADE,
    event_properties_json JSONB,
    event_timestamp TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    processed BOOLEAN NOT NULL DEFAULT FALSE
);

CREATE TABLE changes (
    id BIGINT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    table_name VARCHAR(50) NOT NULL,
    record_id VARCHAR(64) NOT NULL,
    user_id BIGINT NOT NULL REFERENCES users(id) ON DELETE CASCADE ON UPDATE CASCADE,
    change_type VARCHAR(10) NOT NULL CHECK (change_type IN ('insert', 'update', 'delete')),
    old_data JSONB,
    new_data JSONB,
    created_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    synced_at TIMESTAMPTZ,
    sync_status VARCHAR(20) NOT NULL DEFAULT 'pending' CHECK (sync_status IN ('pending', 'synced', 'failed')),
    sync_attempts INTEGER NOT NULL DEFAULT 0 CHECK (sync_attempts >= 0)
);

CREATE TABLE sync_conflicts (
    id BIGINT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    table_name VARCHAR(50) NOT NULL,
    record_id VARCHAR(64) NOT NULL,
    user_id BIGINT NOT NULL REFERENCES users(id) ON DELETE CASCADE ON UPDATE CASCADE,
    field_name VARCHAR(50) NOT NULL,
    local_value TEXT,
    remote_value TEXT,
    resolution_status VARCHAR(20) NOT NULL DEFAULT 'open' CHECK (resolution_status IN ('open', 'local_won', 'remote_won', 'merged')),
    resolved_by_user_id BIGINT REFERENCES users(id) ON DELETE SET NULL ON UPDATE CASCADE,
    resolved_at TIMESTAMPTZ,
    created_at TIMESTAMPTZ NOT NULL DEFAULT NOW()
);

CREATE TABLE maintenance_logs (
    id BIGINT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    action_type VARCHAR(50) NOT NULL,
    table_name VARCHAR(50) NOT NULL,
    record_count INTEGER NOT NULL DEFAULT 0 CHECK (record_count >= 0),
    executed_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    executed_by BIGINT REFERENCES users(id) ON DELETE SET NULL ON UPDATE CASCADE,
    status VARCHAR(20) NOT NULL CHECK (status IN ('running', 'completed', 'failed'))
);
