


CREATE DATABASE "rcs_punjabdb";

-- USERS TABLE
CREATE TABLE IF NOT EXISTS users (
    id UUID PRIMARY KEY NOT NULL,
    name VARCHAR(100) NOT NULL,
    email VARCHAR(100) UNIQUE,
    mobile VARCHAR(50) UNIQUE,
    password VARCHAR(100),
    aadhaar_number VARCHAR(100),
    user_type VARCHAR(100) NOT NULL,
    country VARCHAR(150),
    state VARCHAR(100),
    district VARCHAR(100),
    tehsil VARCHAR(100),
    circle VARCHAR(100),
    is_active BOOLEAN NOT NULL DEFAULT TRUE,
    is_deleted BOOLEAN NOT NULL DEFAULT FALSE,
    created_by       UUID,
    updated_by       UUID,
    deleted_by       UUID,
    created_at TIMESTAMP NOT NULL DEFAULT NOW(),
    updated_at TIMESTAMP NOT NULL DEFAULT NOW(),
    deleted_at TIMESTAMP
);

-- Partial unique indexes so NULLs are allowed more than once
CREATE UNIQUE INDEX IF NOT EXISTS idx_users_email_unique ON users (email) WHERE email IS NOT NULL;
CREATE UNIQUE INDEX IF NOT EXISTS idx_users_mobile_unique ON users (mobile) WHERE mobile IS NOT NULL;

-- Keep updated_at fresh
CREATE OR REPLACE FUNCTION set_users_updated_at()
RETURNS TRIGGER AS $$
BEGIN
  NEW.updated_at := NOW();
  RETURN NEW;
END; $$ LANGUAGE plpgsql;

DROP TRIGGER IF EXISTS trg_users_updated_at ON users;
CREATE TRIGGER trg_users_updated_at
BEFORE UPDATE ON users
FOR EACH ROW EXECUTE PROCEDURE set_users_updated_at();

CREATE TABLE IF NOT EXISTS user_change_log (
    id           BIGSERIAL PRIMARY KEY,
    user_id      UUID NOT NULL REFERENCES users(id) ON DELETE CASCADE,
    change_type  VARCHAR(20) NOT NULL CHECK (change_type IN ('CREATE','UPDATE','DELETE','RESTORE')),
    changed_by   UUID,
    changed_at   TIMESTAMP NOT NULL DEFAULT NOW(),
    old_values   JSONB,
    new_values   JSONB
);

CREATE TABLE states_master (
    state_id        BIGSERIAL PRIMARY KEY,
    state_code      VARCHAR(10) NOT NULL UNIQUE,  -- e.g. 'PB'
    state_name      VARCHAR(100) NOT NULL,        -- e.g. 'Punjab'
    is_active       BOOLEAN DEFAULT TRUE
);

CREATE TABLE districts_master (
    district_id     BIGSERIAL PRIMARY KEY,
    state_id        INT NOT NULL,
    district_code   INT NOT NULL UNIQUE,          -- e.g. 27 for AMRITSAR
    district_name   VARCHAR(100) NOT NULL,
    is_active       BOOLEAN DEFAULT TRUE,
    FOREIGN KEY (state_id) 
        REFERENCES states_master(state_id)
        ON UPDATE CASCADE
        ON DELETE RESTRICT
);

CREATE TABLE tehsil_master (
    tehsil_id        BIGSERIAL PRIMARY KEY,
    district_id     INT NOT NULL,
    tehsil_code      INT NOT NULL UNIQUE,          -- e.g. 210 for AJNALA
    tehsil_name      VARCHAR(100) NOT NULL,
    is_active       BOOLEAN DEFAULT TRUE,
    FOREIGN KEY (district_id)
        REFERENCES districts_master(district_id)
        ON UPDATE CASCADE
        ON DELETE RESTRICT
);

CREATE TABLE IF NOT EXISTS circles_master (
    circle_id       BIGSERIAL PRIMARY KEY,
    tehsil_id        INT NOT NULL,
    circle_code     VARCHAR(100) NOT NULL UNIQUE,
    circle_name     VARCHAR(100) NOT NULL,
    is_active       BOOLEAN DEFAULT TRUE,
    FOREIGN KEY (tehsil_id)
        REFERENCES tehsil_master(tehsil_id)
        ON UPDATE CASCADE
        ON DELETE RESTRICT
);

-- OTPS TABLE
CREATE TABLE IF NOT EXISTS otps (
    id UUID PRIMARY KEY,
    target VARCHAR(100) NOT NULL,
    channel VARCHAR(20) NOT NULL,
    otp VARCHAR(10) NOT NULL,
    ip_address VARCHAR(10) NOT NULL,
    is_verified BOOLEAN DEFAULT FALSE,
    created_at TIMESTAMP DEFAULT NOW()
);

CREATE INDEX idx_otps_target_channel ON otps(target, channel);
CREATE INDEX idx_otps_created_at ON otps(created_at DESC);

-- ROLES TABLE
CREATE TABLE IF NOT EXISTS roles (
    id SERIAL PRIMARY KEY,
    role_name VARCHAR(50) UNIQUE NOT NULL,
    role_key VARCHAR(50) UNIQUE NOT NULL,
    hierarchy_level INTEGER NOT NULL,
    category VARCHAR(20),
    scope_level VARCHAR(20),
    description TEXT,
    created_at TIMESTAMP NOT NULL DEFAULT NOW(),
    updated_at TIMESTAMP NOT NULL DEFAULT NOW()
);

-- Keep updated_at fresh
CREATE OR REPLACE FUNCTION set_roles_updated_at()
RETURNS TRIGGER AS $$
BEGIN
  NEW.updated_at := NOW();
  RETURN NEW;
END; $$ LANGUAGE plpgsql;

DROP TRIGGER IF EXISTS trg_roles_updated_at ON roles;
CREATE TRIGGER trg_roles_updated_at
BEFORE UPDATE ON roles
FOR EACH ROW EXECUTE PROCEDURE set_roles_updated_at();

-- PERMISSIONS TABLE
CREATE TABLE IF NOT EXISTS permissions (
    id UUID PRIMARY KEY,
    permission_key VARCHAR(50) UNIQUE NOT NULL,
    description TEXT
);

-- ROLE_PERMISSIONS MAPPING
CREATE TABLE IF NOT EXISTS role_permissions (
    role_id SERIAL NOT NULL REFERENCES roles(id),
    permission_id UUID NOT NULL REFERENCES permissions(id),
    PRIMARY KEY (role_id, permission_id)
);

-- USER_ROLES MAPPING
CREATE TABLE IF NOT EXISTS user_roles (
    user_id UUID NOT NULL REFERENCES users(id),
    role_id SERIAL NOT NULL REFERENCES roles(id),
    PRIMARY KEY (user_id, role_id)
);

-- LOGIN SESSIONS
CREATE TABLE IF NOT EXISTS login_sessions (
    id UUID PRIMARY KEY,
    user_id UUID NOT NULL REFERENCES users(id),
    target VARCHAR(256) NOT NULL,
    ip_address VARCHAR(64),
    login_time TIMESTAMP DEFAULT NOW(),
    logout_time TIMESTAMP,
    is_active BOOLEAN DEFAULT TRUE,
    jwt_token TEXT,
    login_attempt_count INTEGER DEFAULT 1,
    last_attempt_time TIMESTAMP DEFAULT NOW(),
    created_at TIMESTAMP DEFAULT NOW()
);

CREATE INDEX idx_login_sessions_user ON login_sessions(user_id);
CREATE INDEX idx_login_sessions_device ON login_sessions(target);
CREATE INDEX idx_login_sessions_active ON login_sessions(is_active);

-- SESSION EVENTS
CREATE TABLE IF NOT EXISTS session_events (
    id UUID PRIMARY KEY,
    event_type VARCHAR(50),
    actor_user_id UUID REFERENCES users(id),
    target_user_id UUID REFERENCES users(id),
    ip_address VARCHAR(64),
    reason TEXT,
    created_at TIMESTAMP DEFAULT NOW()
);

CREATE INDEX idx_session_events_type ON session_events(event_type);
CREATE INDEX idx_session_events_user ON session_events(actor_user_id);

CREATE TABLE refresh_tokens (
    id UUID PRIMARY KEY,
    user_id UUID NOT NULL,
    token TEXT NOT NULL,
    jwt_id UUID NOT NULL,
    expires_at TIMESTAMP NOT NULL,
    is_revoked BOOLEAN DEFAULT FALSE,
    created_at TIMESTAMP DEFAULT CURRENT_TIMESTAMP,
    created_by_ip TEXT
);

-- FUNCTION: Reset login_attempt_count after 60 seconds
CREATE OR REPLACE FUNCTION reset_login_attempts()
RETURNS VOID AS $$
BEGIN
    UPDATE login_sessions
    SET login_attempt_count = 0
    WHERE last_attempt_time < NOW() - INTERVAL '60 seconds';
END;
$$ LANGUAGE plpgsql;

-- CRON/Trigger alternative:
-- Add pg_cron job: SELECT reset_login_attempts(); every minute

-- FUNCTION: Auto-expire inactive sessions after 30 minutes
CREATE OR REPLACE FUNCTION expire_inactive_sessions()
RETURNS VOID AS $$
BEGIN
    UPDATE login_sessions
    SET is_active = FALSE, logout_time = NOW()
    WHERE is_active = TRUE AND login_time < NOW() - INTERVAL '30 minutes';
END;
$$ LANGUAGE plpgsql;

-- Example CRON for above: Run every 15 minutes
-- SELECT expire_inactive_sessions();

---------------------------------------------------------------------------Audit Logs-----------------------------------------------------------------------
-- AUDIT LOG TABLE
CREATE TABLE IF NOT EXISTS audit_logs (
    id SERIAL PRIMARY KEY,
    table_name TEXT NOT NULL,
    record_id TEXT NOT NULL,
    operation TEXT NOT NULL CHECK (operation IN ('INSERT', 'UPDATE', 'DELETE')),
    old_data JSONB,
    new_data JSONB,
    changed_at TIMESTAMP DEFAULT CURRENT_TIMESTAMP,
    changed_by UUID NULL
);

-- HELPER TO DETERMINE A RECORD IDENTIFIER WHEN TABLES DO NOT EXPOSE AN `id`
CREATE OR REPLACE FUNCTION resolve_audit_record_id(payload JSONB)
RETURNS TEXT AS $$
BEGIN
    IF payload ? 'id' THEN
        RETURN payload->>'id';
    ELSIF payload ? 'user_id' AND payload ? 'role_id' THEN
        RETURN (payload->>'user_id') || ':' || (payload->>'role_id');
    ELSIF payload ? 'role_id' AND payload ? 'permission_id' THEN
        RETURN (payload->>'role_id') || ':' || (payload->>'permission_id');
    ELSIF payload ? 'user_id' THEN
        RETURN payload->>'user_id';
    ELSIF payload ? 'permission_id' THEN
        RETURN payload->>'permission_id';
    ELSE
        RETURN md5(payload::TEXT);
    END IF;
END;
$$ LANGUAGE plpgsql IMMUTABLE;

-- FUNCTION TO INSERT INTO AUDIT_LOGS
CREATE OR REPLACE FUNCTION log_audit_changes() RETURNS TRIGGER AS $$
DECLARE
    new_payload JSONB;
    old_payload JSONB;
    record_identifier TEXT;
BEGIN
    IF TG_OP = 'INSERT' THEN
        new_payload := to_jsonb(NEW);
        record_identifier := resolve_audit_record_id(new_payload);
        INSERT INTO audit_logs(table_name, record_id, operation, new_data)
        VALUES (TG_TABLE_NAME, record_identifier, 'INSERT', new_payload);
        RETURN NEW;
    ELSIF TG_OP = 'UPDATE' THEN
        new_payload := to_jsonb(NEW);
        old_payload := to_jsonb(OLD);
        record_identifier := resolve_audit_record_id(new_payload);
        IF record_identifier IS NULL THEN
            record_identifier := resolve_audit_record_id(old_payload);
        END IF;
        INSERT INTO audit_logs(table_name, record_id, operation, old_data, new_data)
        VALUES (TG_TABLE_NAME, record_identifier, 'UPDATE', old_payload, new_payload);
        RETURN NEW;
    ELSIF TG_OP = 'DELETE' THEN
        old_payload := to_jsonb(OLD);
        record_identifier := resolve_audit_record_id(old_payload);
        INSERT INTO audit_logs(table_name, record_id, operation, old_data)
        VALUES (TG_TABLE_NAME, record_identifier, 'DELETE', old_payload);
        RETURN OLD;
    END IF;
    RETURN NULL;
END;
$$ LANGUAGE plpgsql;

-- APPLY TRIGGERS TO TRACKED TABLES
DO $$ DECLARE
    r RECORD;
BEGIN
    FOR r IN SELECT table_name FROM information_schema.tables WHERE table_schema = 'public'
             AND table_name IN ('users', 'otps', 'roles', 'permissions', 'role_permissions', 'user_roles', 'login_sessions', 'session_events','refresh_tokens')
    LOOP
        IF EXISTS (
            SELECT 1
            FROM pg_trigger
            WHERE tgname = format('trg_audit_%s', r.table_name)
              AND tgrelid = to_regclass(format('public.%I', r.table_name))
        ) THEN
            EXECUTE format('DROP TRIGGER trg_audit_%I ON %I;', r.table_name, r.table_name);
        END IF;
        EXECUTE format('CREATE TRIGGER trg_audit_%I
                        AFTER INSERT OR UPDATE OR DELETE ON %I
                        FOR EACH ROW EXECUTE FUNCTION log_audit_changes();',
                       r.table_name, r.table_name);
    END LOOP;
END $$;
