


CREATE DATABASE "RcsPunjabDB";

-- Notification and messaging tables
CREATE TABLE IF NOT EXISTS sms_notifications (
    id UUID PRIMARY KEY,
    subject TEXT,
    body TEXT,
    template_key TEXT,
    tokens JSONB DEFAULT '{}'::jsonb,
    
    priority TEXT NOT NULL,
    status TEXT NOT NULL,
    send_at TIMESTAMPTZ,
    created_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    created_by UUID,
    updated_at TIMESTAMPTZ,
    updated_by UUID,
    last_provider TEXT,
    retry_count INTEGER NOT NULL DEFAULT 0
);

CREATE INDEX IF NOT EXISTS idx_sms_notifications_status ON sms_notifications(status);
CREATE INDEX IF NOT EXISTS idx_sms_notifications_send_at ON sms_notifications(send_at);
CREATE INDEX IF NOT EXISTS idx_sms_notifications_created_at ON sms_notifications(created_at);

CREATE TABLE IF NOT EXISTS email_notifications (
    id UUID PRIMARY KEY,
    subject TEXT,
    body TEXT,
    template_key TEXT,
    tokens JSONB DEFAULT '{}'::jsonb,
    priority TEXT NOT NULL,
    status TEXT NOT NULL,
    send_at TIMESTAMPTZ,
    created_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    created_by UUID,
    updated_at TIMESTAMPTZ,
    updated_by UUID,
    last_provider TEXT,
    retry_count INTEGER NOT NULL DEFAULT 0
);

CREATE INDEX IF NOT EXISTS idx_email_notifications_status ON email_notifications(status);
CREATE INDEX IF NOT EXISTS idx_email_notifications_send_at ON email_notifications(send_at);
CREATE INDEX IF NOT EXISTS idx_email_notifications_created_at ON email_notifications(created_at);

CREATE TABLE IF NOT EXISTS sms_notification_recipients (
    id UUID PRIMARY KEY,
    notification_id UUID NOT NULL REFERENCES sms_notifications(id) ON DELETE CASCADE,
    address TEXT NOT NULL,
    name TEXT,
    status TEXT NOT NULL,
    created_at TIMESTAMPTZ NOT NULL DEFAULT NOW()
);

CREATE INDEX IF NOT EXISTS idx_sms_notification_recipients_notification_id ON sms_notification_recipients(notification_id);

CREATE TABLE IF NOT EXISTS email_notification_recipients (
    id UUID PRIMARY KEY,
    notification_id UUID NOT NULL REFERENCES email_notifications(id) ON DELETE CASCADE,
    address TEXT NOT NULL,
    name TEXT,
    status TEXT NOT NULL,
    created_at TIMESTAMPTZ NOT NULL DEFAULT NOW()
);

CREATE INDEX IF NOT EXISTS idx_email_notification_recipients_notification_id ON email_notification_recipients(notification_id);

CREATE TABLE IF NOT EXISTS sms_notification_logs (
    id UUID PRIMARY KEY,
    notification_id UUID NOT NULL REFERENCES sms_notifications(id) ON DELETE CASCADE,
    provider TEXT NOT NULL,
    attempt INTEGER NOT NULL,
    status_code INTEGER,
    status TEXT NOT NULL,
    error TEXT,
    raw_request TEXT,
    raw_response TEXT,
    external_reference TEXT,
    created_at TIMESTAMPTZ NOT NULL DEFAULT NOW()
);

CREATE INDEX IF NOT EXISTS idx_sms_notification_logs_notification_id ON sms_notification_logs(notification_id);
CREATE INDEX IF NOT EXISTS idx_sms_notification_logs_created_at ON sms_notification_logs(created_at);

CREATE TABLE IF NOT EXISTS email_notification_logs (
    id UUID PRIMARY KEY,
    notification_id UUID NOT NULL REFERENCES email_notifications(id) ON DELETE CASCADE,
    provider TEXT NOT NULL,
    attempt INTEGER NOT NULL,
    status_code INTEGER,
    status TEXT NOT NULL,
    error TEXT,
    raw_request TEXT,
    raw_response TEXT,
    external_reference TEXT,
    created_at TIMESTAMPTZ NOT NULL DEFAULT NOW()
);

CREATE INDEX IF NOT EXISTS idx_email_notification_logs_notification_id ON email_notification_logs(notification_id);
CREATE INDEX IF NOT EXISTS idx_email_notification_logs_created_at ON email_notification_logs(created_at);

CREATE TABLE IF NOT EXISTS providers (
    id UUID PRIMARY KEY,
    name TEXT NOT NULL UNIQUE,
    channel TEXT NOT NULL,
    is_enabled BOOLEAN NOT NULL DEFAULT TRUE,
    ordering INTEGER NOT NULL DEFAULT 1,
    created_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    updated_at TIMESTAMPTZ
);

CREATE TABLE IF NOT EXISTS provider_configs (
    provider_id UUID PRIMARY KEY REFERENCES providers(id) ON DELETE CASCADE,
    base_url TEXT NOT NULL,
    api_key TEXT,
    secret TEXT,
    timeout_seconds INTEGER NOT NULL DEFAULT 10,
    rate_per_sec INTEGER NOT NULL DEFAULT 10,
    max_retries INTEGER NOT NULL DEFAULT 3,
    extra JSONB
);

CREATE TABLE IF NOT EXISTS templates (
    id UUID PRIMARY KEY,
    key TEXT NOT NULL,
    channel TEXT NOT NULL,
    subject TEXT,
    body TEXT NOT NULL,
    locale TEXT NOT NULL DEFAULT 'en-IN',
    created_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    updated_at TIMESTAMPTZ
);

CREATE UNIQUE INDEX IF NOT EXISTS idx_templates_key_channel ON templates(key, channel);
