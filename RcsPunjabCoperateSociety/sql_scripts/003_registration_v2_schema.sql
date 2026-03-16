-- =============================================================================
-- 003_registration_v2_schema.sql (v2 – NCD exact field names)
-- Migration: 7-Step Registration Redesign with NCD API Integration
-- Based on: API_document_for_NCD_RCS_Integration_08082025.docx (v1.5)
--           Doc1/Doc2 Schema Upgradation (Nov 2025)
--           changes_in_schema_080825.docx
-- =============================================================================

-- ---------------------------------------------------------------------------
-- 0. Base Registration Table (Imported from old schema to fix missing relation)
-- ---------------------------------------------------------------------------
CREATE SEQUENCE IF NOT EXISTS application_registration_number_seq
    START WITH 100000
    INCREMENT BY 1
    NO MINVALUE
    NO MAXVALUE
    CACHE 1;

CREATE TABLE IF NOT EXISTS public.application_registration (
    application_id uuid NOT NULL PRIMARY KEY,
    applicant_user_id uuid NOT NULL,
    application_number character varying(25) DEFAULT ('RCS-'::text || lpad((nextval('public.application_registration_number_seq'::regclass))::text, 8, '0'::text)) NOT NULL,
    status_id integer NOT NULL,
    created_on timestamp with time zone DEFAULT now() NOT NULL,
    created_by uuid NOT NULL,
    last_updated_on timestamp with time zone DEFAULT now() NOT NULL,
    last_updated_by uuid NOT NULL,
    submitted_on timestamp with time zone,
    submitted_by uuid,
    submission_remarks text,
    is_active boolean DEFAULT true NOT NULL,
    current_status_code character varying(64),
    assigned_role character varying(64),
    assigned_user_id uuid
);

CREATE TABLE IF NOT EXISTS public.society_contact_details (
    application_id uuid NOT NULL PRIMARY KEY REFERENCES application_registration(application_id),
    proposed_society_name character varying(256) NOT NULL,
    type_of_society_id integer NOT NULL,
    area_of_operations text NOT NULL,
    district_id integer NOT NULL,
    block_id integer,
    primary_contact_person_name character varying(128) NOT NULL,
    contact_mobile character(10) NOT NULL,
    society_email character varying(256) NOT NULL,
    proposed_registered_address text NOT NULL,
    pin_code character(6) NOT NULL,
    updated_on timestamp with time zone DEFAULT now() NOT NULL,
    updated_by uuid NOT NULL,
    applicable_act_id integer NOT NULL
);

CREATE TABLE IF NOT EXISTS public.application_workflow_status_master (
    status_id integer NOT NULL PRIMARY KEY,
    status_code character varying(64) NOT NULL,
    display_name character varying(150) NOT NULL,
    sequence_no integer DEFAULT 0 NOT NULL,
    description text,
    is_active boolean DEFAULT true NOT NULL
);

CREATE TABLE IF NOT EXISTS public.application_status (
    status_id integer NOT NULL PRIMARY KEY,
    status_name character varying(50) NOT NULL,
    description text,
    display_order integer DEFAULT 0 NOT NULL,
    is_active boolean DEFAULT true NOT NULL
);

-- ---------------------------------------------------------------------------
-- 0.5. Fix imported User Management Tables (Missing Primary Keys in Dump)
-- ---------------------------------------------------------------------------
DO $$ 
BEGIN
    IF NOT EXISTS (SELECT 1 FROM pg_constraint WHERE conname = 'states_master_pkey') THEN
        ALTER TABLE states_master ADD CONSTRAINT states_master_pkey PRIMARY KEY (id);
    END IF;
    IF NOT EXISTS (SELECT 1 FROM pg_constraint WHERE conname = 'districts_master_pkey') THEN
        ALTER TABLE districts_master ADD CONSTRAINT districts_master_pkey PRIMARY KEY (id);
    END IF;
    IF NOT EXISTS (SELECT 1 FROM pg_constraint WHERE conname = 'block_master_pkey') THEN
        ALTER TABLE block_master ADD CONSTRAINT block_master_pkey PRIMARY KEY (id);
    END IF;
    IF NOT EXISTS (SELECT 1 FROM pg_constraint WHERE conname = 'users_pkey') THEN
        ALTER TABLE users ADD CONSTRAINT users_pkey PRIMARY KEY (id);
    END IF;
END $$;

-- ---------------------------------------------------------------------------
-- 1. Common Fields Table (Step 1 – NCD common parameters)
--    Maps to: cooperative_registrations (NCD main table)
-- ---------------------------------------------------------------------------
CREATE TABLE IF NOT EXISTS application_common_fields (
    id                          BIGSERIAL PRIMARY KEY,
    application_id              UUID        NOT NULL UNIQUE
                                    REFERENCES application_registration(application_id) ON DELETE CASCADE,

    cooperative_society_name    VARCHAR(255),
    local_langauge_society_name VARCHAR(255),
    registration_authoritie_id  INTEGER,
    reference_year              INTEGER,
    date_registration           DATE,
    registration_number         VARCHAR(255),
    cooperative_society_type_id INTEGER,
    area_of_operation_id        INTEGER,
    water_body_type_id          INTEGER,
    sector_of_operation_type    INTEGER,
    sector_of_operation         INTEGER,
    functional_status           INTEGER,
    location_of_head_quarter    INTEGER,
    state_code                  INTEGER REFERENCES states_master(id),
    district_code               INTEGER REFERENCES districts_master(id),
    block_code                  INTEGER REFERENCES block_master(id),
    gram_panchayat_code         INTEGER,
    is_coastal                  SMALLINT,
    village_code                INTEGER,
    urban_local_body_type_code  INTEGER,
    urban_local_body_code       INTEGER,
    locality_ward_code          INTEGER,
    pincode                     INTEGER,
    full_address                VARCHAR(255),
    contact_person              VARCHAR(255),
    designation                 INTEGER,
    mobile                      VARCHAR(15), 
    landline                    VARCHAR(17),
    email                       VARCHAR(255),
    members_of_society          INTEGER,
    financial_audit             SMALLINT,
    audit_complete_year         INTEGER,
    category_audit              INTEGER,
    is_profit_making            SMALLINT,
    annual_turnover             DECIMAL(17,2),
    annual_loss                 DECIMAL(17,3),
    is_dividend_paid            SMALLINT,
    dividend_rate               DECIMAL(10,3),
    operation_area_location     INTEGER,
    bank_type                   VARCHAR(10),
    cooperative_society_bank_id VARCHAR(150),
    other_bank                  VARCHAR(255),
    cooperative_id              VARCHAR(40),
    pacs_id                     VARCHAR(40),
    pan_no                      VARCHAR(12),
    gst_no                      VARCHAR(40),
    how_many_branches           INTEGER,
    full_time_secretary         CHAR(3),
    mobile_number_of_secretary  VARCHAR(15), 
    alternate_contact_no_for_pacs VARCHAR(15),

    is_affiliated_union         SMALLINT,
    affiliated_union_level      VARCHAR(255),
    affiliated_union_name       VARCHAR(255),

    created_by                  UUID REFERENCES users(id),
    created_on                  TIMESTAMPTZ NOT NULL DEFAULT now(),
    updated_by                  UUID REFERENCES users(id),
    updated_on                  TIMESTAMPTZ NOT NULL DEFAULT now()
);
CREATE INDEX IF NOT EXISTS ix_application_common_fields_app ON application_common_fields(application_id);


-- ---------------------------------------------------------------------------
-- 2. Society-Specific Form Data (Step 2 – NCD sector child tables)
--    Stored as JSONB. The `society_type_code` determines which NCD sector
--    child table the data maps to (e.g. "PACS", "DAIRY", "FISHERY", etc.)
-- ---------------------------------------------------------------------------
CREATE TABLE IF NOT EXISTS application_society_form_data (
    id                  BIGSERIAL PRIMARY KEY,
    application_id      UUID        NOT NULL UNIQUE
                            REFERENCES application_registration(application_id) ON DELETE CASCADE,
    society_type_id     INTEGER     NOT NULL,   -- NCD sector code
    society_type_code   VARCHAR(50) NOT NULL,   -- e.g. 'PACS', 'DAIRY', 'FISHERY'
    form_data           JSONB       NOT NULL DEFAULT '{}',  -- all sector-specific fields as JSON
    updated_by          UUID REFERENCES users(id),
    updated_on          TIMESTAMPTZ NOT NULL DEFAULT now()
);
CREATE INDEX IF NOT EXISTS ix_application_society_form_data_app ON application_society_form_data(application_id);
CREATE INDEX IF NOT EXISTS ix_application_society_form_data_type ON application_society_form_data(society_type_code);


-- ---------------------------------------------------------------------------
-- 3. Payment Log (Step 5 – Two-phase payment: processing fee + registration fee)
-- ---------------------------------------------------------------------------
CREATE TABLE IF NOT EXISTS application_payment_log (
    payment_id          UUID        PRIMARY KEY DEFAULT gen_random_uuid(),
    application_id      UUID        NOT NULL
                            REFERENCES application_registration(application_id) ON DELETE CASCADE,

    payment_type        VARCHAR(30) NOT NULL    -- 'PROCESSING_FEE' | 'REGISTRATION_FEE'
                            CHECK (payment_type IN ('PROCESSING_FEE', 'REGISTRATION_FEE')),
    amount              DECIMAL(12,2) NOT NULL,
    payment_status      VARCHAR(20) NOT NULL DEFAULT 'PENDING'
                            CHECK (payment_status IN ('PENDING', 'SUCCESS', 'FAILED', 'CANCELLED')),

    payment_method      VARCHAR(50),            -- 'UPI' | 'NEFT' | 'RTGS' | 'CREDIT_CARD' etc.
    gateway             VARCHAR(50),            -- 'RAZORPAY' | 'PAYTM' | 'STATE_TREASURY' etc.
    gateway_order_id    VARCHAR(100),
    transaction_id      VARCHAR(100),
    gateway_response    TEXT,                   -- Raw gateway callback JSON

    initiated_by        UUID REFERENCES users(id),
    initiated_on        TIMESTAMPTZ NOT NULL DEFAULT now(),
    confirmed_by        UUID REFERENCES users(id),
    completed_on        TIMESTAMPTZ
);
CREATE INDEX IF NOT EXISTS ix_application_payment_log_app ON application_payment_log(application_id);
CREATE INDEX IF NOT EXISTS ix_application_payment_log_type ON application_payment_log(application_id, payment_type);
CREATE INDEX IF NOT EXISTS ix_application_payment_log_status ON application_payment_log(payment_status);


-- ---------------------------------------------------------------------------
-- 4. Add payment phase flags to application_registration (cache for fast joins)
-- ---------------------------------------------------------------------------
ALTER TABLE application_registration
    ADD COLUMN IF NOT EXISTS processing_fee_paid       BOOLEAN     NOT NULL DEFAULT FALSE,
    ADD COLUMN IF NOT EXISTS processing_fee_txid       VARCHAR(100),
    ADD COLUMN IF NOT EXISTS registration_fee_paid     BOOLEAN     NOT NULL DEFAULT FALSE,
    ADD COLUMN IF NOT EXISTS registration_fee_txid     VARCHAR(100);


-- ---------------------------------------------------------------------------
-- 5. New workflow status codes for two-phase payment flow
-- ---------------------------------------------------------------------------
INSERT INTO application_workflow_status_master (status_id, status_code, display_name, description, sequence_no)
VALUES
    (15, 'PROCESSING_FEE_PAID',     'Processing Fee Paid',        'Applicant paid Rs 600 processing fee',         15),
    (20, 'SUBMITTED',               'Submitted to DR',            'Application submitted to Dealing Hand / DR',   20),
    (25, 'APPROVED_PENDING_REG_FEE','Approved – Pending Reg Fee', 'DR approved; applicant must pay registration fee', 25),
    (30, 'REGISTRATION_FEE_PAID',   'Registration Fee Paid',      'Applicant paid registration fee',              30),
    (35, 'SUBMITTED_WITH_REG_FEE',  'Submitted with Reg Fee',     'Final submission after registration fee paid', 35),
    (40, 'APPROVED_FINAL',          'Finally Approved',           'DR gave final approval; certificate to be issued', 40)
ON CONFLICT (status_id) DO NOTHING;


-- ---------------------------------------------------------------------------
-- 6. NCD Society-Specific Field Reference Comments
-- ---------------------------------------------------------------------------
-- The form_data JSONB in application_society_form_data stores fields as per
-- the NCD API document (v1.5 + Nov 2025 upgrades). Key sector tables and
-- their expected JSON keys are documented below.
--
-- SECTOR CODE → TABLE NAME → KEY FIELDS
-- ─────────────────────────────────────
--  1  PACS          cooperative_registration_pacs
--     has_building, building_type, has_land, land_owned, land_leased,
--     land_allotted, dry_storage_capicity, cold_storage_capicity,
--     milk_capicity_unit, pack_annual_fish_catch, pack_revenue_non_credit,
--     lgs_capacity, is_pest_dist, pest_qty_mt, is_fertilizer_centre,
--     fertilizer_qty_mt, is_pmksk, is_seed_dist, seed_qty_mt,
--     is_procurement, procurement_qty_mt, is_custom_hire_centre,
--     is_dry_storage, dry_storage_cap_mt, is_world_grain_storage,
--     is_cold_storage, cold_storage_cap_mt, is_milk_collection,
--     milk_per_day_litres, is_fishery, fish_catch_mt, is_food_processing,
--     is_csc, csc_revenue_per_month, is_fpo, is_lpg, is_petrol_diesel,
--     is_pmbjp, is_pm_kusum, is_bank_mitra, is_micro_atm,
--     authorised_share, paid_up_share, total_deposit,
--     pack_total_outstanding_loan, paid_up_share_date
--
--  2  DAIRY         cooperative_registration_dairy
--     milk_collection, credit_facility, credit_provided,
--     milk_collection_unit, milk_collection_capicity, transport_milk,
--     bulk_milk_unit, milk_testing, processing, other_facility,
--     is_bank_mitra, bank_mitra_details, is_micro_atm, micro_atm_details,
--     authorised_share, paid_up_share, total_deposit,
--     pack_total_outstanding_loan, paid_up_share_date
--
--  3  FISHERY       cooperative_registration_fishery
--     type_fish, has_building, building_type, has_land,
--     individual_member, institutional_member, total_members,
--     authorised_share, paid_up_members, paid_up_government_bodies,
--     paid_up_total, annual_fish_catch, total_credit_provided,
--     fish_processing, ice_plant, cold_storage, pack_annual_fish_catch,
--     pack_revenue_non_credit, total_deposit, pack_total_outstanding_loan,
--     paid_up_share_date
--
--  4  AGRICULTURE   cooperative_registrations_agriculture
--     type_society, farming_mech, irrigation_means, has_building,
--     building_type, has_land, land_owned, land_leased, land_allotted,
--     authorised_share, paid_up_members, paid_up_government_bodies,
--     paid_up_total, annual_turn_over, total_deposit,
--     pack_total_outstanding_loan, paid_up_share_date
--
--  5  PROCESSING    cooperative_registrations_processing
--     has_building, building_type, has_land, individual_member,
--     institutional_member, total_members, authorised_share,
--     paid_up_members, paid_up_government_bodies, paid_up_total,
--     annual_turn_over, type_raw, common_work_place, workplace_operate,
--     is_work_by_member, is_training_provide, is_raw_provide,
--     is_raw_easy_avail, is_waste_generate, is_waste_facility,
--     is_product_sale_out, facilities, total_deposit,
--     pack_total_outstanding_loan, paid_up_share_date
--
--  6  BEE           cooperative_registrations_bee
--     has_building, building_type, has_land, individual_member,
--     institutional_member, total_members, authorised_share,
--     paid_up_members, paid_up_government_bodies, paid_up_total,
--     annual_turn_over, type_product, common_work_place, workplace_operate,
--     is_work_by_member, is_training_provide, is_raw_provide,
--     is_raw_easy_avail, is_waste_generate, is_waste_facility,
--     is_operate_retail, no_of_retail, facilities, total_deposit,
--     pack_total_outstanding_loan, paid_up_share_date
--
--  7  CONSUMER      cooperative_registrations_consumer
--     has_building, building_type, individual_member, institutional_member,
--     total_members, authorised_share, paid_up_members,
--     paid_up_government_bodies, paid_up_total, annual_turn_over,
--     is_operate_retail, no_of_retail, facilities, total_deposit,
--     pack_total_outstanding_loan, paid_up_share_date
--
--  8  CREDIT_THRIFT cooperative_registrations_credit_thrift
--     type_society, has_building, building_type, individual_member,
--     institutional_member, total_members, authorised_share,
--     paid_up_members, paid_up_government_bodies, paid_up_total,
--     annual_turn_over, credit_provided, annual_expenses,
--     loan_outstanding, is_bank_mitra, bank_mitra_details,
--     is_micro_atm, micro_atm_details, facilities,
--     paid_up_share_date
--
--  9  EDUCATION     cooperative_registrations_education
--     type_society, has_building, building_type, has_land,
--     individual_member, institutional_member, authorised_share,
--     paid_up_members, paid_up_government_bodies, paid_up_total,
--     annual_turn_over, level_of_edu, duration_of_course,
--     course_in_audit, stu_in_audit, training_course_in_audit,
--     participants_in_audit, course_international_participant,
--     no_of_training_course, attended_training, society_recruit,
--     no_regular_faculty, no_other_faculty, facilities,
--     total_deposit, pack_total_outstanding_loan, paid_up_share_date
--
-- 10  FSS (Farmers Service Societies – same schema as PACS)
--
-- 11  HANDICRAFT    cooperative_registrations_handicraft
--     has_building, building_type, individual_member, institutional_member,
--     total_members, authorised_share, paid_up_members,
--     paid_up_government_bodies, paid_up_total, annual_turn_over,
--     type_raw, type_produce, common_work_place, workplace_operate,
--     is_work_by_member, is_training_provide, is_raw_provide,
--     is_raw_easy_avail, is_waste_generate, is_waste_facility,
--     is_operate_retail, no_of_retail, is_product_sale_out, facilities,
--     total_deposit, pack_total_outstanding_loan, paid_up_share_date
--
-- 12  HANDLOOM      cooperative_registrations_handloom
--     has_building, building_type, power_loom_type, hand_loom_type,
--     hand_loom_other_type, no_of_loom, raw_product_taken,
--     raw_material_available, waste_generate, waste_available,
--     operate_retail, no_of_retail, product_sale_out,
--     operated_member_themself, is_user_work_divide,
--     type_of_activities_khadi_gram, authorised_share, paid_up_members,
--     paid_up_government_bodies, paid_up_total, annual_turn_over,
--     total_deposit, pack_total_outstanding_loan, paid_up_share_date,
--     fswm_comp
--
-- 13  HOUSING       cooperative_registrations_housing
--     type_society, has_building, building_type, has_land,
--     authorised_share, paid_up_members, paid_up_government_bodies,
--     paid_up_total, annual_turn_over, annual_expenses,
--     loan_facilities, number_of_houses_audit_year,
--     number_of_houses_during_year, number_of_houses_construction,
--     facilities
--
-- 14  JUTE          cooperative_registrations_jute
--     has_building, building_type, authorised_share, annual_turn_over,
--     type_raw, type_produce, common_work_place, workplace_operate,
--     is_work_by_member, is_training_provide, is_raw_provide,
--     is_raw_easy_avail, is_waste_generate, is_waste_facility,
--     is_operate_retail, no_of_retail, is_product_sale_out, facilities,
--     total_deposit, pack_total_outstanding_loan, paid_up_share,
--     paid_up_share_date
--
-- 15  LABOUR        cooperative_registrations_labour
--     type_society, has_building, building_type,
--     authorised_share, paid_up_members, paid_up_government_bodies,
--     paid_up_total, annual_turn_over, annual_expenses,
--     work_allot_state_dist_federation, work_guide_state_dist_federation,
--     concession_state_gov, concession_centre_gov, facilities,
--     total_deposit, pack_total_outstanding_loan, paid_up_share_date
--
-- 16  LAMPS/FSS     (same schema as PACS + extra fields)
--
-- 17  LIVESTOCK     cooperative_registrations_livestock
--     type_society, type_produce, has_building, building_type,
--     individual_member, institutional_member, total_members,
--     authorised_share, paid_up_members, paid_up_government_bodies,
--     paid_up_total, annual_turn_over, facilities,
--     total_deposit, pack_total_outstanding_loan,
--     paid_up_share, paid_up_share_date
--
-- 18  MARKETING     cooperative_registrations_marketing
--     has_building, building_type, has_land, has_warehouses,
--     capacity_warehouses, authorised_share, paid_up_members,
--     paid_up_government_bodies, paid_up_total, annual_turn_over,
--     facilities, total_deposit, pack_total_outstanding_loan,
--     paid_up_share_date
--
-- 19  MISCELLANEOUS (CMISCELLANEOUS) cooperative_registrations_cmiscellaneous
--     has_building, building_type, facilities,
--     authorised_share, paid_up_members, paid_up_government_bodies,
--     paid_up_total, annual_turn_over,
--     total_deposit, pack_total_outstanding_loan, paid_up_share_date
--
-- 20  MULTI         cooperative_registrations_multi
--     sec_activity, facilities, has_building, building_type,
--     has_storage, storage_capacity, is_operate_retail, no_of_retail,
--     authorised_share, paid_up_members, paid_up_government_bodies,
--     paid_up_total, annual_turn_over,
--     total_deposit, pack_total_outstanding_loan, paid_up_share_date
--
-- 21  SERICULTURE   cooperative_registrations_sericulture
--     type_society, has_building, building_type, authorised_share,
--     annual_turn_over, common_work_place, no_rear_house,
--     is_work_by_member, is_training_provide, is_rear_appliance,
--     is_mulberry_easy_available, is_cleaning_facility_cocoon,
--     is_spinning_weav, is_waste_facility, is_operate_retail,
--     no_of_retail, facilities, total_deposit,
--     pack_total_outstanding_loan, paid_up_share_date
--
-- 22  SOCIAL        cooperative_registrations_social
--     type_social_culture_activity, type_society, has_building,
--     building_type, has_common, is_operate_by_member,
--     guidance_by_member, is_operate_vehicle, no_of_vehicle,
--     authorised_share, paid_up_members, paid_up_government_bodies,
--     paid_up_total, annual_turn_over, facilities,
--     total_deposit, pack_total_outstanding_loan, paid_up_share_date
--
-- 23  SUGAR         cooperative_registrations_sugar
--     has_building, building_type, authorised_share, paid_up_members,
--     paid_up_government_bodies, paid_up_total, suger_mills_no,
--     build_up_area, open_land_area, total_area, liecensed_capicity,
--     installed_capicity, crushing_period_start, crushing_period_end,
--     product_produced, retail_shops, retail_shops_no,
--     sugercane_input_provided, loan_facility, waste_management,
--     central_government_benefits, state_government_benefits,
--     annual_turn_over
--
-- 24  TOURISM       cooperative_registrations_tourism
--     type_society, has_building, building_type,
--     authorised_share, paid_up_members, paid_up_government_bodies,
--     paid_up_total, annual_turn_over, pool_resource,
--     any_resource_taken, is_right_vested, facilities
--
-- 25  TRANSPORT     cooperative_registrations_transport
--     type_society, type_owner, bus_type_detail, truck_type_detail,
--     other_type_detail, no_passenger_vehicle, no_member_travel,
--     no_freight_vehicle, quantity_good_transport, member_themself,
--     is_user_transport_facility, has_building, building_type,
--     authorised_share, paid_up_members, paid_up_government_bodies,
--     paid_up_total, annual_turn_over
--
-- 26  TRIBAL_SC_ST  cooperative_registrations_tribal
--     type_society, has_building, building_type,
--     authorised_share, paid_up_members, paid_up_government_bodies,
--     paid_up_total, annual_turn_over, state_district_federation,
--     society_provide_raw_material, facilities
--
-- 27  UCB (Urban Co-op Bank) cooperative_registrations_ucb
--     has_building, building_type, ucb_branch, has_nafcub,
--     authorised_share, annual_turn_over, annual_income,
--     annual_ucb_expenditr, asset_ucb, liability_ucb, total_deposit,
--     loan_outstanding, is_gov_scheme_implemented, is_computerized,
--     no_computer_working, have_ifsc, have_corebanking,
--     have_doorstepservice, is_aeps, offer_debitcard,
--     have_internetbanking, offer_creditcard, cibil_membership,
--     conducting_gab, cgtmsemli_member, is_saf_to_cust, networth,
--     fswm_comp
--
-- 28  WOCOOP (Women) cooperative_registrations_wocoop
--     type_society, has_building, building_type,
--     authorised_share, annual_turn_over, is_raw_material_taken,
--     facilities, wocoop_facilities
--
-- 29  KHADI_GRAM    cooperative_registrations_khadi_gram
--     type_of_activities_khadi_gram, has_building, building_type,
--     authorised_share, paid_up_members, paid_up_government_bodies,
--     paid_up_total, annual_turn_over, power_loom_type, hand_loom_type,
--     hand_loom_other_type, no_of_loom, raw_product_taken,
--     raw_material_available, waste_generate, waste_available,
--     operate_retail, no_of_retail, product_sale_out,
--     operated_member_themself, is_user_work_divide,
--     do_you_want_to_enter_type_products_produced, fswm_comp,
--     total_deposit, pack_total_outstanding_loan, paid_up_share_date
--
-- 30  LAMPS (Large Area Multipurpose) – same as PACS schema
-- =============================================================================
