-- RCS Hub schema (PostgreSQL)

CREATE TABLE IF NOT EXISTS templates (
    id uuid PRIMARY KEY,
    name varchar(128) NOT NULL UNIQUE,
    description text,
    type int NOT NULL,
    locale varchar(10) NOT NULL,
    created_at timestamptz NOT NULL,
    created_by uuid,
    updated_at timestamptz,
    updated_by uuid,
    is_deleted boolean NOT NULL DEFAULT false,
    deleted_at timestamptz,
    deleted_by uuid
);
CREATE INDEX IF NOT EXISTS ix_templates_locale ON templates(locale);

CREATE TABLE IF NOT EXISTS template_versions (
    id uuid PRIMARY KEY,
    template_id uuid NOT NULL REFERENCES templates(id) ON DELETE CASCADE,
    version_number int NOT NULL,
    is_current boolean NOT NULL,
    payload_json jsonb NOT NULL,
    created_at timestamptz NOT NULL,
    created_by uuid,
    updated_at timestamptz,
    updated_by uuid
);
CREATE INDEX IF NOT EXISTS ix_template_versions_template ON template_versions(template_id);
CREATE UNIQUE INDEX IF NOT EXISTS ux_template_versions_template_version ON template_versions(template_id, version_number);

CREATE TABLE IF NOT EXISTS media_assets (
    id uuid PRIMARY KEY,
    template_version_id uuid NOT NULL REFERENCES template_versions(id) ON DELETE CASCADE,
    url text NOT NULL,
    mime_type varchar(128) NOT NULL,
    size_bytes bigint,
    width int,
    height int,
    created_at timestamptz NOT NULL,
    created_by uuid,
    updated_at timestamptz,
    updated_by uuid
);
CREATE INDEX IF NOT EXISTS ix_media_assets_version ON media_assets(template_version_id);

CREATE TABLE IF NOT EXISTS template_approvals (
    id uuid PRIMARY KEY,
    template_id uuid NOT NULL REFERENCES templates(id) ON DELETE CASCADE,
    provider varchar(64) NOT NULL,
    status int NOT NULL,
    provider_reference varchar(128),
    submitted_at timestamptz,
    approved_at timestamptz,
    created_at timestamptz NOT NULL,
    created_by uuid,
    updated_at timestamptz,
    updated_by uuid
);
CREATE UNIQUE INDEX IF NOT EXISTS ux_template_approvals_template_provider ON template_approvals(template_id, provider);

CREATE TABLE IF NOT EXISTS campaigns (
    id uuid PRIMARY KEY,
    name varchar(128) NOT NULL,
    description text,
    template_id uuid REFERENCES templates(id),
    segment_id uuid,
    status int NOT NULL,
    scheduled_at timestamptz,
    started_at timestamptz,
    completed_at timestamptz,
    fallback_strategy int NOT NULL,
    created_at timestamptz NOT NULL,
    created_by uuid,
    updated_at timestamptz,
    updated_by uuid
);
CREATE INDEX IF NOT EXISTS ix_campaigns_status ON campaigns(status);

CREATE TABLE IF NOT EXISTS campaign_steps (
    id uuid PRIMARY KEY,
    campaign_id uuid NOT NULL REFERENCES campaigns(id) ON DELETE CASCADE,
    sequence int NOT NULL,
    type int NOT NULL,
    template_id uuid REFERENCES templates(id),
    wait_duration interval,
    branch_condition text,
    override_fallback_strategy int,
    created_at timestamptz NOT NULL,
    created_by uuid,
    updated_at timestamptz,
    updated_by uuid
);
CREATE UNIQUE INDEX IF NOT EXISTS ux_campaign_steps_sequence ON campaign_steps(campaign_id, sequence);

CREATE TABLE IF NOT EXISTS campaign_provider_statuses (
    id uuid PRIMARY KEY,
    campaign_id uuid NOT NULL REFERENCES campaigns(id) ON DELETE CASCADE,
    provider varchar(64) NOT NULL,
    status int NOT NULL,
    external_id varchar(128),
    created_at timestamptz NOT NULL,
    created_by uuid,
    updated_at timestamptz,
    updated_by uuid
);
CREATE UNIQUE INDEX IF NOT EXISTS ux_campaign_provider ON campaign_provider_statuses(campaign_id, provider);

CREATE TABLE IF NOT EXISTS contacts (
    id uuid PRIMARY KEY,
    phone_number varchar(32) NOT NULL UNIQUE,
    display_name varchar(128),
    country_code varchar(8),
    is_opted_in boolean NOT NULL DEFAULT false,
    opted_in_at timestamptz,
    capability_status int NOT NULL,
    capability_checked_at timestamptz,
    created_at timestamptz NOT NULL,
    created_by uuid,
    updated_at timestamptz,
    updated_by uuid
);

CREATE TABLE IF NOT EXISTS segments (
    id uuid PRIMARY KEY,
    name varchar(128) NOT NULL,
    description text,
    filter_expression text,
    created_at timestamptz NOT NULL,
    created_by uuid,
    updated_at timestamptz,
    updated_by uuid
);
CREATE UNIQUE INDEX IF NOT EXISTS ux_segments_name ON segments(name);

CREATE TABLE IF NOT EXISTS segment_memberships (
    id uuid PRIMARY KEY,
    segment_id uuid NOT NULL REFERENCES segments(id) ON DELETE CASCADE,
    contact_id uuid NOT NULL REFERENCES contacts(id) ON DELETE CASCADE,
    created_at timestamptz NOT NULL,
    created_by uuid
);
CREATE UNIQUE INDEX IF NOT EXISTS ux_segment_memberships ON segment_memberships(segment_id, contact_id);

CREATE TABLE IF NOT EXISTS opt_in_events (
    id uuid PRIMARY KEY,
    contact_id uuid NOT NULL REFERENCES contacts(id) ON DELETE CASCADE,
    channel varchar(32),
    occurred_at timestamptz NOT NULL,
    created_at timestamptz NOT NULL,
    created_by uuid
);

CREATE TABLE IF NOT EXISTS opt_out_events (
    id uuid PRIMARY KEY,
    contact_id uuid NOT NULL REFERENCES contacts(id) ON DELETE CASCADE,
    channel varchar(32),
    reason text,
    occurred_at timestamptz NOT NULL,
    created_at timestamptz NOT NULL,
    created_by uuid
);

CREATE TABLE IF NOT EXISTS conversations (
    id uuid PRIMARY KEY,
    contact_id uuid NOT NULL REFERENCES contacts(id),
    campaign_id uuid,
    is_assigned_to_agent boolean NOT NULL DEFAULT false,
    assigned_agent_id uuid,
    last_interaction_at timestamptz,
    created_at timestamptz NOT NULL,
    created_by uuid,
    updated_at timestamptz,
    updated_by uuid
);
CREATE INDEX IF NOT EXISTS ix_conversations_contact ON conversations(contact_id);

CREATE TABLE IF NOT EXISTS conversation_messages (
    id uuid PRIMARY KEY,
    conversation_id uuid NOT NULL REFERENCES conversations(id) ON DELETE CASCADE,
    agent_id uuid,
    direction int NOT NULL,
    channel int NOT NULL,
    body text NOT NULL,
    rcs_content jsonb,
    sent_at timestamptz NOT NULL,
    provider_message_id varchar(128)
);
CREATE INDEX IF NOT EXISTS ix_conversation_messages_conversation ON conversation_messages(conversation_id);

CREATE TABLE IF NOT EXISTS conversation_participants (
    id uuid PRIMARY KEY,
    conversation_id uuid NOT NULL REFERENCES conversations(id) ON DELETE CASCADE,
    participant_id uuid NOT NULL,
    type int NOT NULL,
    is_active boolean NOT NULL DEFAULT true
);

CREATE TABLE IF NOT EXISTS outbound_messages (
    id uuid PRIMARY KEY,
    campaign_id uuid,
    campaign_step_id uuid,
    conversation_id uuid,
    template_id uuid,
    recipient_contact_id uuid,
    recipient_number varchar(32) NOT NULL,
    channel int NOT NULL,
    status int NOT NULL,
    provider_message_id varchar(128),
    provider_name varchar(64),
    scheduled_at timestamptz,
    sent_at timestamptz,
    delivered_at timestamptz,
    error_code varchar(64),
    error_message text,
    content jsonb NOT NULL,
    sms_fallback jsonb,
    created_at timestamptz NOT NULL,
    created_by uuid,
    updated_at timestamptz,
    updated_by uuid
);
CREATE INDEX IF NOT EXISTS ix_outbound_messages_status_scheduled ON outbound_messages(status, scheduled_at);

CREATE TABLE IF NOT EXISTS inbound_messages (
    id uuid PRIMARY KEY,
    conversation_id uuid REFERENCES conversations(id),
    contact_id uuid REFERENCES contacts(id),
    sender_number varchar(32) NOT NULL,
    source_provider varchar(64) NOT NULL,
    payload_json jsonb NOT NULL,
    received_at timestamptz NOT NULL,
    is_webhook_verified boolean NOT NULL DEFAULT false
);

CREATE TABLE IF NOT EXISTS delivery_receipts (
    id uuid PRIMARY KEY,
    outbound_message_id uuid NOT NULL REFERENCES outbound_messages(id) ON DELETE CASCADE,
    provider_message_id varchar(128) NOT NULL,
    provider varchar(64) NOT NULL,
    status int NOT NULL,
    received_at timestamptz NOT NULL,
    raw_payload jsonb
);
CREATE UNIQUE INDEX IF NOT EXISTS ux_delivery_receipts_provider ON delivery_receipts(provider_message_id, provider);

CREATE TABLE IF NOT EXISTS delivery_events (
    id uuid PRIMARY KEY,
    outbound_message_id uuid NOT NULL REFERENCES outbound_messages(id),
    contact_id uuid NOT NULL REFERENCES contacts(id),
    provider varchar(64) NOT NULL,
    delivered_at timestamptz NOT NULL
);
CREATE INDEX IF NOT EXISTS ix_delivery_events_message ON delivery_events(outbound_message_id);

CREATE TABLE IF NOT EXISTS read_events (
    id uuid PRIMARY KEY,
    outbound_message_id uuid NOT NULL REFERENCES outbound_messages(id),
    contact_id uuid NOT NULL REFERENCES contacts(id),
    read_at timestamptz NOT NULL
);

CREATE TABLE IF NOT EXISTS reply_events (
    id uuid PRIMARY KEY,
    conversation_id uuid NOT NULL REFERENCES conversations(id),
    contact_id uuid NOT NULL REFERENCES contacts(id),
    reply_text text,
    replied_at timestamptz NOT NULL
);

CREATE TABLE IF NOT EXISTS click_events (
    id uuid PRIMARY KEY,
    outbound_message_id uuid NOT NULL REFERENCES outbound_messages(id),
    contact_id uuid NOT NULL REFERENCES contacts(id),
    action varchar(128) NOT NULL,
    uri text,
    clicked_at timestamptz NOT NULL
);

CREATE TABLE IF NOT EXISTS agent_response_metrics (
    id uuid PRIMARY KEY,
    conversation_id uuid NOT NULL REFERENCES conversations(id),
    agent_id uuid NOT NULL,
    response_time_ms bigint NOT NULL,
    captured_at timestamptz NOT NULL
);
CREATE INDEX IF NOT EXISTS ix_agent_response_agent ON agent_response_metrics(agent_id);
