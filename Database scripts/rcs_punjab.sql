CREATE DATABASE "RcsPunjabDB";

-- \c "RcsPunjabDB"; -- Uncomment when running directly against PostgreSQL

-- =============================================================================
-- Module 1 : Application Registration
-- This module stores the cooperative society registration workflow comprised of
-- three steps: (1) Society & Contact Details, (2) Members Details,
-- (3) Documents & Fees along with application lifecycle tracking.
-- =============================================================================

CREATE EXTENSION IF NOT EXISTS "uuid-ossp";

-- Master data -----------------------------------------------------------------

CREATE TABLE IF NOT EXISTS application_status (
    status_id       INTEGER PRIMARY KEY,
    status_name     VARCHAR(50) NOT NULL UNIQUE,
    description     TEXT,
    display_order   INTEGER NOT NULL DEFAULT 0,
    is_active       BOOLEAN NOT NULL DEFAULT TRUE
);

INSERT INTO application_status (status_id, status_name, description, display_order)
VALUES
    (1, 'Draft', 'Application is in progress and editable by applicant.', 1),
    (2, 'Submitted', 'Application submitted for nodal officer review.', 2),
    (3, 'Approved', 'Nodal officer approved the application.', 3),
    (4, 'Rejected', 'Nodal officer rejected the application.', 4)
ON CONFLICT (status_id) DO NOTHING;

CREATE TABLE IF NOT EXISTS type_of_society (
    type_id     SERIAL PRIMARY KEY,
    type_name   VARCHAR(100) NOT NULL UNIQUE,
    description TEXT,
    is_active   BOOLEAN NOT NULL DEFAULT TRUE
);

INSERT INTO type_of_society (type_name, description)
VALUES
    ('Agriculture', 'Agriculture based cooperative society'),
    ('Dairy', 'Dairy sector cooperative society'),
    ('Housing', 'Housing and real estate cooperative society'),
    ('Credit', 'Credit and finance cooperative society'),
    ('Rural Development', 'Rural development and multi-purpose cooperative society')
ON CONFLICT (type_name) DO NOTHING;

CREATE TABLE IF NOT EXISTS applicable_acts (
    act_id     SERIAL PRIMARY KEY,
    act_name   VARCHAR(200) NOT NULL UNIQUE,
    description TEXT,
    registration_fee NUMERIC(14, 2) NOT NULL DEFAULT 0,
    is_active  BOOLEAN NOT NULL DEFAULT TRUE
);

INSERT INTO applicable_acts (act_name, description, registration_fee, is_active)
VALUES
    ('The Punjab Cooperative Societies Act, 1961', 'Cooperative societies registered under the Punjab Cooperative Societies Act, 1961.', 10000, TRUE),
    ('The Punjab Self-Supporting Cooperative Societies Act, 2006', 'Cooperative societies registered under the Punjab Self-Supporting Cooperative Societies Act, 2006.', 500000, TRUE)
ON CONFLICT (act_name) DO NOTHING;

CREATE TABLE IF NOT EXISTS district (
    district_id   SERIAL PRIMARY KEY,
    district_name VARCHAR(100) NOT NULL UNIQUE,
    is_active     BOOLEAN NOT NULL DEFAULT TRUE
);

INSERT INTO district (district_name)
VALUES
    ('Amritsar'),
    ('Ludhiana'),
    ('Jalandhar'),
    ('Patiala'),
    ('Mohali')
ON CONFLICT (district_name) DO NOTHING;

CREATE TABLE IF NOT EXISTS designation (
    designation_id   SERIAL PRIMARY KEY,
    designation_name VARCHAR(100) NOT NULL UNIQUE,
    is_active        BOOLEAN NOT NULL DEFAULT TRUE
);

INSERT INTO designation (designation_name)
VALUES
    ('Promoter Member'),
    ('Chief Promoter'),
    ('Member')
ON CONFLICT (designation_name) DO NOTHING;

CREATE TABLE IF NOT EXISTS document_type (
    document_type_id   SERIAL PRIMARY KEY,
    document_type_name VARCHAR(150) NOT NULL UNIQUE,
    description        TEXT
);

INSERT INTO document_type (document_type_name, description)
VALUES
    ('ByeLaws', 'Proposed bye-laws of the society'),
    ('AddressProof', 'Address proof for the society office'),
    ('ResolutionCopy', 'Signed resolution to register the society'),
    ('BankCertificate', 'Bank certificate showing capital deposit'),
    ('NoticeBoardPhoto', 'Photo of notice board showing society name & address')
ON CONFLICT (document_type_name) DO NOTHING;

-- Sequence for generating application numbers ---------------------------------

CREATE SEQUENCE IF NOT EXISTS application_registration_number_seq
    START WITH 100000
    INCREMENT BY 1
    NO MINVALUE
    NO MAXVALUE
    CACHE 1;

-- Core tables -----------------------------------------------------------------

CREATE TABLE IF NOT EXISTS application_registration (
    application_id      UUID PRIMARY KEY,
    applicant_user_id   UUID NOT NULL,
    application_number  VARCHAR(25) NOT NULL UNIQUE
        DEFAULT ('RCS-' || LPAD(nextval('application_registration_number_seq')::TEXT, 8, '0')),
    status_id           INTEGER NOT NULL REFERENCES application_status(status_id),
    created_on          TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    created_by          UUID NOT NULL,
    last_updated_on     TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    last_updated_by     UUID NOT NULL,
    submitted_on        TIMESTAMPTZ,
    submitted_by        UUID,
    submission_remarks  TEXT,
    nodal_officer_id    UUID,
    is_active           BOOLEAN NOT NULL DEFAULT TRUE
);

CREATE INDEX IF NOT EXISTS idx_application_registration_applicant
    ON application_registration (applicant_user_id);

CREATE TABLE IF NOT EXISTS society_contact_details (
    application_id                 UUID PRIMARY KEY
        REFERENCES application_registration (application_id) ON DELETE CASCADE,
    proposed_society_name          VARCHAR(256) NOT NULL,
    type_of_society_id             INTEGER NOT NULL REFERENCES type_of_society (type_id),
    applicable_act_id              INTEGER NOT NULL REFERENCES applicable_acts (act_id),
    area_of_operations             TEXT NOT NULL,
    district_id                    INTEGER NOT NULL REFERENCES district_master (district_code),
    primary_contact_person_name    VARCHAR(128) NOT NULL,
    contact_mobile                 CHAR(10) NOT NULL,
    society_email                  VARCHAR(256) NOT NULL,
    proposed_registered_address    TEXT NOT NULL,
    pin_code                       CHAR(6) NOT NULL,
    updated_on                     TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    updated_by                     UUID NOT NULL
);

CREATE TABLE IF NOT EXISTS members_details (
    member_id       UUID PRIMARY KEY,
    application_id  UUID NOT NULL
        REFERENCES application_registration (application_id) ON DELETE CASCADE,
    full_name       VARCHAR(256) NOT NULL,
    aadhaar         CHAR(12) NOT NULL,
    full_address    TEXT,
    share_capital   NUMERIC(14, 2) NOT NULL,
    designation_id  INTEGER NOT NULL REFERENCES designation (designation_id),
    created_on      TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    created_by      UUID NOT NULL,
    updated_on      TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    updated_by      UUID NOT NULL,
    CONSTRAINT uq_member_application_aadhaar UNIQUE (application_id, aadhaar)
);

CREATE INDEX IF NOT EXISTS idx_members_details_application ON members_details (application_id);

CREATE TABLE IF NOT EXISTS member_csv_uploads (
    application_id UUID PRIMARY KEY
        REFERENCES application_registration (application_id) ON DELETE CASCADE,
    file_url       TEXT NOT NULL,
    uploaded_on    TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    uploaded_by    UUID NOT NULL
);

CREATE TABLE IF NOT EXISTS document_uploads_fee_details (
    document_id        UUID PRIMARY KEY,
    application_id     UUID NOT NULL
        REFERENCES application_registration (application_id) ON DELETE CASCADE,
    document_type_id   INTEGER NOT NULL REFERENCES document_type (document_type_id),
    original_file_name VARCHAR(256) NOT NULL,
    storage_path       TEXT NOT NULL,
    file_size_bytes    BIGINT NOT NULL,
    uploaded_on        TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    uploaded_by        UUID NOT NULL
);

CREATE INDEX IF NOT EXISTS idx_document_uploads_application ON document_uploads_fee_details (application_id);

CREATE TABLE IF NOT EXISTS fees_details (
    application_id               UUID PRIMARY KEY
        REFERENCES application_registration (application_id) ON DELETE CASCADE,
    total_members                INTEGER NOT NULL CHECK (total_members >= 1),
    share_capital                NUMERIC(14, 2) NOT NULL DEFAULT 0,
    estimated_registration_fee   NUMERIC(14, 2) NOT NULL DEFAULT 0,
    calculated_registration_fee  NUMERIC(14, 2) NOT NULL DEFAULT 0,
    calculated_on                TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    calculated_by                UUID NOT NULL
);

CREATE TABLE IF NOT EXISTS application_registration_timeline (
    timeline_id     BIGSERIAL PRIMARY KEY,
    application_id  UUID NOT NULL
        REFERENCES application_registration (application_id) ON DELETE CASCADE,
    status_id       INTEGER NOT NULL REFERENCES application_status (status_id),
    remarks         TEXT,
    changed_on      TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    changed_by      UUID NOT NULL
);

CREATE INDEX IF NOT EXISTS idx_registration_timeline_application
    ON application_registration_timeline (application_id, changed_on DESC);
