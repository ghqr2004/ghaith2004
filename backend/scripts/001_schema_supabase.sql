-- ============================================================================
-- CyberPortal PostgreSQL Schema (Supabase Ready - 26 Normalized Tables)
-- Generated as a mirror of EF Core 8 AppDbContext configurations (Phase 1).
-- Safe to run on a fresh Supabase Postgres database (uses pgcrypto for UUID).
-- ============================================================================

CREATE EXTENSION IF NOT EXISTS pgcrypto;

-- 1. IDENTITY & RBAC (7 tables)
CREATE TABLE IF NOT EXISTS users (
    id                    UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    full_name             VARCHAR(150) NOT NULL,
    username              VARCHAR(60)  NOT NULL,
    email                 VARCHAR(255) NOT NULL,
    password_hash         VARCHAR(255) NOT NULL,
    major                 VARCHAR(150),
    preferred_lang        VARCHAR(5)   NOT NULL DEFAULT 'en',
    is_email_verified     BOOLEAN      NOT NULL DEFAULT FALSE,
    is_active             BOOLEAN      NOT NULL DEFAULT TRUE,
    failed_login_attempts INT          NOT NULL DEFAULT 0,
    lockout_until         TIMESTAMPTZ,
    last_login_at         TIMESTAMPTZ,
    created_at            TIMESTAMPTZ  NOT NULL DEFAULT NOW(),
    updated_at            TIMESTAMPTZ  NOT NULL DEFAULT NOW(),
    CONSTRAINT ux_users_username UNIQUE (username),
    CONSTRAINT ux_users_email    UNIQUE (email)
);
CREATE INDEX IF NOT EXISTS ix_users_created_at ON users (created_at);

CREATE TABLE IF NOT EXISTS roles (
    id              UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    name            VARCHAR(50)  NOT NULL,
    display_name_en VARCHAR(100) NOT NULL,
    display_name_ar VARCHAR(100) NOT NULL,
    description     VARCHAR(300),
    created_at      TIMESTAMPTZ  NOT NULL DEFAULT NOW(),
    updated_at      TIMESTAMPTZ  NOT NULL DEFAULT NOW(),
    CONSTRAINT ux_roles_name UNIQUE (name)
);

CREATE TABLE IF NOT EXISTS permissions (
    id          UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    code        VARCHAR(100) NOT NULL,
    module      VARCHAR(50)  NOT NULL,
    description VARCHAR(300),
    created_at  TIMESTAMPTZ  NOT NULL DEFAULT NOW(),
    updated_at  TIMESTAMPTZ  NOT NULL DEFAULT NOW(),
    CONSTRAINT ux_permissions_code UNIQUE (code)
);

CREATE TABLE IF NOT EXISTS user_roles (
    user_id        UUID        NOT NULL REFERENCES users(id) ON DELETE CASCADE,
    role_id        UUID        NOT NULL REFERENCES roles(id) ON DELETE CASCADE,
    assigned_by_id UUID        REFERENCES users(id) ON DELETE SET NULL,
    assigned_at    TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    PRIMARY KEY (user_id, role_id)
);

CREATE TABLE IF NOT EXISTS role_permissions (
    role_id       UUID NOT NULL REFERENCES roles(id) ON DELETE CASCADE,
    permission_id UUID NOT NULL REFERENCES permissions(id) ON DELETE CASCADE,
    PRIMARY KEY (role_id, permission_id)
);

CREATE TABLE IF NOT EXISTS refresh_tokens (
    id                   UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    user_id              UUID         NOT NULL REFERENCES users(id) ON DELETE CASCADE,
    token_hash           VARCHAR(128) NOT NULL,
    expires_at           TIMESTAMPTZ  NOT NULL,
    created_by_ip        VARCHAR(64),
    user_agent           VARCHAR(512),
    revoked_at           TIMESTAMPTZ,
    replaced_by_token_id UUID,
    created_at           TIMESTAMPTZ  NOT NULL DEFAULT NOW(),
    updated_at           TIMESTAMPTZ  NOT NULL DEFAULT NOW(),
    CONSTRAINT ux_refresh_tokens_hash UNIQUE (token_hash)
);
CREATE INDEX IF NOT EXISTS ix_refresh_tokens_user_expires ON refresh_tokens (user_id, expires_at);

CREATE TABLE IF NOT EXISTS otp_codes (
    id          UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    user_id     UUID         NOT NULL REFERENCES users(id) ON DELETE CASCADE,
    purpose     VARCHAR(30)  NOT NULL,
    code_hash   VARCHAR(128) NOT NULL,
    expires_at  TIMESTAMPTZ  NOT NULL,
    attempts    INT          NOT NULL DEFAULT 0,
    consumed_at TIMESTAMPTZ,
    created_at  TIMESTAMPTZ  NOT NULL DEFAULT NOW(),
    updated_at  TIMESTAMPTZ  NOT NULL DEFAULT NOW()
);
CREATE INDEX IF NOT EXISTS ix_otp_codes_lookup ON otp_codes (user_id, purpose, expires_at);

-- 2. CHECKLISTS (3 tables)
CREATE TABLE IF NOT EXISTS checklist_categories (
    id           UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    slug         VARCHAR(60)  NOT NULL,
    title_en     VARCHAR(200) NOT NULL,
    title_ar     VARCHAR(200) NOT NULL,
    tab_label_en VARCHAR(120) NOT NULL,
    tab_label_ar VARCHAR(120) NOT NULL,
    page_number  INT          NOT NULL,
    sort_order   INT          NOT NULL DEFAULT 0,
    created_at   TIMESTAMPTZ  NOT NULL DEFAULT NOW(),
    updated_at   TIMESTAMPTZ  NOT NULL DEFAULT NOW(),
    CONSTRAINT ux_checklist_categories_slug UNIQUE (slug)
);

CREATE TABLE IF NOT EXISTS checklist_items (
    id              UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    category_id     UUID         NOT NULL REFERENCES checklist_categories(id) ON DELETE CASCADE,
    code            VARCHAR(50)  NOT NULL,
    title_en        VARCHAR(250) NOT NULL,
    title_ar        VARCHAR(250) NOT NULL,
    desc_en         VARCHAR(600) NOT NULL,
    desc_ar         VARCHAR(600) NOT NULL,
    severity_weight INT          NOT NULL DEFAULT 1,
    sort_order      INT          NOT NULL DEFAULT 0,
    is_active       BOOLEAN      NOT NULL DEFAULT TRUE,
    created_at      TIMESTAMPTZ  NOT NULL DEFAULT NOW(),
    updated_at      TIMESTAMPTZ  NOT NULL DEFAULT NOW(),
    CONSTRAINT ux_checklist_items_code UNIQUE (code),
    CONSTRAINT ck_checklist_items_weight CHECK (severity_weight BETWEEN 1 AND 3)
);
CREATE INDEX IF NOT EXISTS ix_checklist_items_category_sort ON checklist_items (category_id, sort_order);

CREATE TABLE IF NOT EXISTS user_checklist_progress (
    user_id      UUID        NOT NULL REFERENCES users(id) ON DELETE CASCADE,
    item_id      UUID        NOT NULL REFERENCES checklist_items(id) ON DELETE CASCADE,
    is_completed BOOLEAN     NOT NULL DEFAULT FALSE,
    completed_at TIMESTAMPTZ,
    updated_at   TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    PRIMARY KEY (user_id, item_id)
);

-- 3. SCAMS & FAQ CMS (2 tables)
CREATE TABLE IF NOT EXISTS scam_categories (
    id         UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    slug       VARCHAR(60)  NOT NULL,
    name_en    VARCHAR(120) NOT NULL,
    name_ar    VARCHAR(120) NOT NULL,
    sort_order INT          NOT NULL DEFAULT 0,
    created_at TIMESTAMPTZ  NOT NULL DEFAULT NOW(),
    updated_at TIMESTAMPTZ  NOT NULL DEFAULT NOW(),
    CONSTRAINT ux_scam_categories_slug UNIQUE (slug)
);

CREATE TABLE IF NOT EXISTS scam_articles (
    id            UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    category_id   UUID          NOT NULL REFERENCES scam_categories(id) ON DELETE RESTRICT,
    tag_en        VARCHAR(80)   NOT NULL,
    tag_ar        VARCHAR(80)   NOT NULL,
    title_en      VARCHAR(250)  NOT NULL,
    title_ar      VARCHAR(250)  NOT NULL,
    desc_en       VARCHAR(1200) NOT NULL,
    desc_ar       VARCHAR(1200) NOT NULL,
    tip_en        VARCHAR(1000) NOT NULL,
    tip_ar        VARCHAR(1000) NOT NULL,
    severity      VARCHAR(20)   NOT NULL,
    is_published  BOOLEAN       NOT NULL DEFAULT TRUE,
    created_by_id UUID          REFERENCES users(id) ON DELETE SET NULL,
    created_at    TIMESTAMPTZ   NOT NULL DEFAULT NOW(),
    updated_at    TIMESTAMPTZ   NOT NULL DEFAULT NOW()
);
CREATE INDEX IF NOT EXISTS ix_scam_articles_cat_pub ON scam_articles (category_id, is_published);

-- 4. QUIZZES (5 tables)
CREATE TABLE IF NOT EXISTS quizzes (
    id                    UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    slug                  VARCHAR(80)  NOT NULL,
    title_en              VARCHAR(200) NOT NULL,
    title_ar              VARCHAR(200) NOT NULL,
    desc_en               VARCHAR(600) NOT NULL,
    desc_ar               VARCHAR(600) NOT NULL,
    is_active             BOOLEAN      NOT NULL DEFAULT TRUE,
    passing_score_percent INT          NOT NULL DEFAULT 60,
    created_at            TIMESTAMPTZ  NOT NULL DEFAULT NOW(),
    updated_at            TIMESTAMPTZ  NOT NULL DEFAULT NOW(),
    CONSTRAINT ux_quizzes_slug UNIQUE (slug),
    CONSTRAINT ck_quizzes_passing_pct CHECK (passing_score_percent BETWEEN 0 AND 100)
);

CREATE TABLE IF NOT EXISTS quiz_questions (
    id             UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    quiz_id        UUID         NOT NULL REFERENCES quizzes(id) ON DELETE CASCADE,
    question_en    VARCHAR(600) NOT NULL,
    question_ar    VARCHAR(600) NOT NULL,
    explanation_en VARCHAR(600) NOT NULL,
    explanation_ar VARCHAR(600) NOT NULL,
    sort_order     INT          NOT NULL DEFAULT 0,
    created_at     TIMESTAMPTZ  NOT NULL DEFAULT NOW(),
    updated_at     TIMESTAMPTZ  NOT NULL DEFAULT NOW()
);
CREATE INDEX IF NOT EXISTS ix_quiz_questions_quiz_sort ON quiz_questions (quiz_id, sort_order);

CREATE TABLE IF NOT EXISTS quiz_options (
    id          UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    question_id UUID         NOT NULL REFERENCES quiz_questions(id) ON DELETE CASCADE,
    option_en   VARCHAR(400) NOT NULL,
    option_ar   VARCHAR(400) NOT NULL,
    is_correct  BOOLEAN      NOT NULL DEFAULT FALSE,
    sort_order  INT          NOT NULL DEFAULT 0,
    created_at  TIMESTAMPTZ  NOT NULL DEFAULT NOW(),
    updated_at  TIMESTAMPTZ  NOT NULL DEFAULT NOW()
);
CREATE INDEX IF NOT EXISTS ix_quiz_options_question_sort ON quiz_options (question_id, sort_order);

CREATE TABLE IF NOT EXISTS quiz_attempts (
    id              UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    user_id         UUID         NOT NULL REFERENCES users(id) ON DELETE CASCADE,
    quiz_id         UUID         NOT NULL REFERENCES quizzes(id) ON DELETE CASCADE,
    score           INT          NOT NULL,
    total_questions INT          NOT NULL,
    percentage      NUMERIC(5,2) NOT NULL,
    lang_used       VARCHAR(5)   NOT NULL DEFAULT 'en',
    submitted_at    TIMESTAMPTZ  NOT NULL DEFAULT NOW(),
    created_at      TIMESTAMPTZ  NOT NULL DEFAULT NOW(),
    updated_at      TIMESTAMPTZ  NOT NULL DEFAULT NOW()
);
CREATE INDEX IF NOT EXISTS ix_quiz_attempts_user_date ON quiz_attempts (user_id, submitted_at);

CREATE TABLE IF NOT EXISTS quiz_attempt_answers (
    id                 UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    attempt_id         UUID        NOT NULL REFERENCES quiz_attempts(id) ON DELETE CASCADE,
    question_id        UUID        NOT NULL REFERENCES quiz_questions(id) ON DELETE RESTRICT,
    selected_option_id UUID        NOT NULL REFERENCES quiz_options(id) ON DELETE RESTRICT,
    is_correct         BOOLEAN     NOT NULL,
    created_at         TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    updated_at         TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    CONSTRAINT ux_attempt_answers_attempt_question UNIQUE (attempt_id, question_id)
);

-- 5. DIRECT CHAT (3 tables)
CREATE TABLE IF NOT EXISTS conversations (
    id              UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    pair_key        VARCHAR(100) NOT NULL,
    last_message_at TIMESTAMPTZ,
    created_at      TIMESTAMPTZ  NOT NULL DEFAULT NOW(),
    updated_at      TIMESTAMPTZ  NOT NULL DEFAULT NOW(),
    CONSTRAINT ux_conversations_pair_key UNIQUE (pair_key)
);
CREATE INDEX IF NOT EXISTS ix_conversations_last_msg ON conversations (last_message_at);

CREATE TABLE IF NOT EXISTS conversation_participants (
    conversation_id UUID        NOT NULL REFERENCES conversations(id) ON DELETE CASCADE,
    user_id         UUID        NOT NULL REFERENCES users(id) ON DELETE CASCADE,
    joined_at       TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    last_read_at    TIMESTAMPTZ,
    PRIMARY KEY (conversation_id, user_id)
);

CREATE TABLE IF NOT EXISTS messages (
    id              UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    conversation_id UUID          NOT NULL REFERENCES conversations(id) ON DELETE CASCADE,
    sender_id       UUID          NOT NULL REFERENCES users(id) ON DELETE RESTRICT,
    message_type    VARCHAR(30)   NOT NULL,
    body            VARCHAR(4000) NOT NULL,
    is_deleted      BOOLEAN       NOT NULL DEFAULT FALSE,
    created_at      TIMESTAMPTZ   NOT NULL DEFAULT NOW(),
    updated_at      TIMESTAMPTZ   NOT NULL DEFAULT NOW()
);
CREATE INDEX IF NOT EXISTS ix_messages_conv_created ON messages (conversation_id, created_at);

-- 6. PASSWORD AUDIT STATS — Zero-Knowledge ONLY (1 table)
CREATE TABLE IF NOT EXISTS password_audit_stats (
    id             UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    user_id        UUID        REFERENCES users(id) ON DELETE SET NULL,
    length         INT         NOT NULL,
    entropy_bits   INT         NOT NULL,
    strength_level VARCHAR(20) NOT NULL,
    has_upper      BOOLEAN     NOT NULL,
    has_lower      BOOLEAN     NOT NULL,
    has_digit      BOOLEAN     NOT NULL,
    has_symbol     BOOLEAN     NOT NULL,
    checked_at     TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    created_at     TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    updated_at     TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    CONSTRAINT ck_pwd_stats_length  CHECK (length >= 0 AND length <= 1024),
    CONSTRAINT ck_pwd_stats_entropy CHECK (entropy_bits >= 0)
);
CREATE INDEX IF NOT EXISTS ix_pwd_stats_user_date ON password_audit_stats (user_id, checked_at);

-- 7. CYBER AI ASSISTANT (3 tables)
CREATE TABLE IF NOT EXISTS ai_knowledge_entries (
    id           UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    intent_key   VARCHAR(80)   NOT NULL,
    keywords_en  VARCHAR(600)  NOT NULL,
    keywords_ar  VARCHAR(600)  NOT NULL,
    answer_en    VARCHAR(2000) NOT NULL,
    answer_ar    VARCHAR(2000) NOT NULL,
    related_page VARCHAR(60),
    priority     INT           NOT NULL DEFAULT 10,
    is_active    BOOLEAN       NOT NULL DEFAULT TRUE,
    created_at   TIMESTAMPTZ   NOT NULL DEFAULT NOW(),
    updated_at   TIMESTAMPTZ   NOT NULL DEFAULT NOW(),
    CONSTRAINT ux_ai_knowledge_intent UNIQUE (intent_key)
);

CREATE TABLE IF NOT EXISTS ai_sessions (
    id         UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    user_id    UUID         REFERENCES users(id) ON DELETE CASCADE,
    title      VARCHAR(150) NOT NULL DEFAULT 'New Chat',
    created_at TIMESTAMPTZ  NOT NULL DEFAULT NOW(),
    updated_at TIMESTAMPTZ  NOT NULL DEFAULT NOW()
);
CREATE INDEX IF NOT EXISTS ix_ai_sessions_user_updated ON ai_sessions (user_id, updated_at);

CREATE TABLE IF NOT EXISTS ai_messages (
    id             UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    session_id     UUID          NOT NULL REFERENCES ai_sessions(id) ON DELETE CASCADE,
    role           VARCHAR(20)   NOT NULL,
    content        VARCHAR(4000) NOT NULL,
    matched_intent VARCHAR(80),
    lang           VARCHAR(5)    NOT NULL DEFAULT 'en',
    created_at     TIMESTAMPTZ   NOT NULL DEFAULT NOW(),
    updated_at     TIMESTAMPTZ   NOT NULL DEFAULT NOW()
);
CREATE INDEX IF NOT EXISTS ix_ai_messages_session_created ON ai_messages (session_id, created_at);

-- 8. GOVERNANCE & AUDIT (2 tables)
CREATE TABLE IF NOT EXISTS audit_logs (
    id            UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    actor_user_id UUID         REFERENCES users(id) ON DELETE SET NULL,
    action        VARCHAR(100) NOT NULL,
    entity_type   VARCHAR(80)  NOT NULL,
    entity_id     VARCHAR(120),
    ip_address    VARCHAR(64),
    metadata_json JSONB,
    created_at    TIMESTAMPTZ  NOT NULL DEFAULT NOW()
);
CREATE INDEX IF NOT EXISTS ix_audit_logs_action_date ON audit_logs (action, created_at);
CREATE INDEX IF NOT EXISTS ix_audit_logs_actor       ON audit_logs (actor_user_id);

CREATE TABLE IF NOT EXISTS system_settings (
    key           VARCHAR(100) PRIMARY KEY,
    value_json    JSONB       NOT NULL,
    updated_by_id UUID        REFERENCES users(id) ON DELETE SET NULL,
    updated_at    TIMESTAMPTZ NOT NULL DEFAULT NOW()
);
