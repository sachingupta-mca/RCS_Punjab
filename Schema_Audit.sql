--
-- PostgreSQL database dump
--

\restrict dYTnQrheXitBsG3T0h4hElOee97Z2cTjLm0a97QEbRFrkJYbzZizoMELdsWzbOC

-- Dumped from database version 14.20
-- Dumped by pg_dump version 14.20

-- Started on 2026-01-05 12:45:54

SET statement_timeout = 0;
SET lock_timeout = 0;
SET idle_in_transaction_session_timeout = 0;
SET client_encoding = 'UTF8';
SET standard_conforming_strings = on;
SELECT pg_catalog.set_config('search_path', '', false);
SET check_function_bodies = false;
SET xmloption = content;
SET client_min_messages = warning;
SET row_security = off;

SET default_tablespace = '';

SET default_table_access_method = heap;

--
-- TOC entry 265 (class 1259 OID 17712)
-- Name: audit_calendar; Type: TABLE; Schema: public; Owner: postgres
--

CREATE TABLE public.audit_calendar (
    calendar_id bigint NOT NULL,
    society_id integer,
    circle_id bigint,
    financial_year character varying(9),
    scheduled_month smallint,
    actual_audit_date date,
    inspector_id uuid,
    inspector_audit_date timestamp with time zone DEFAULT now(),
    status text DEFAULT 'DRAFT'::text NOT NULL,
    srauditor_id uuid,
    srauditor_audit_date timestamp with time zone DEFAULT now(),
    auditofficer uuid,
    auditofficer_audit_date timestamp with time zone DEFAULT now(),
    cross_audit_flag boolean DEFAULT false,
    comments text,
    rejection_reason text,
    row_version bytea,
    statusbyauditofficer character varying(100) DEFAULT 'Pending'::character varying NOT NULL,
    to_scheduled_month smallint,
    report_type character varying(9) DEFAULT 'NORMAL'::character varying NOT NULL
);


ALTER TABLE public.audit_calendar OWNER TO postgres;

--
-- TOC entry 264 (class 1259 OID 17711)
-- Name: audit_calendar_calendar_id_seq; Type: SEQUENCE; Schema: public; Owner: postgres
--

ALTER TABLE public.audit_calendar ALTER COLUMN calendar_id ADD GENERATED ALWAYS AS IDENTITY (
    SEQUENCE NAME public.audit_calendar_calendar_id_seq
    START WITH 1
    INCREMENT BY 1
    NO MINVALUE
    NO MAXVALUE
    CACHE 1
);


--
-- TOC entry 267 (class 1259 OID 17750)
-- Name: audit_calendar_change_request; Type: TABLE; Schema: public; Owner: postgres
--

CREATE TABLE public.audit_calendar_change_request (
    change_req_id bigint NOT NULL,
    calendar_id bigint,
    requested_by_id uuid,
    from_month smallint,
    to_month smallint,
    reason text,
    status text DEFAULT 'PENDING'::text,
    decision_by_id uuid,
    decision_at timestamp with time zone,
    created_at timestamp with time zone DEFAULT now(),
    financial_year character varying(9)
);


ALTER TABLE public.audit_calendar_change_request OWNER TO postgres;

--
-- TOC entry 266 (class 1259 OID 17749)
-- Name: audit_calendar_change_request_change_req_id_seq; Type: SEQUENCE; Schema: public; Owner: postgres
--

ALTER TABLE public.audit_calendar_change_request ALTER COLUMN change_req_id ADD GENERATED ALWAYS AS IDENTITY (
    SEQUENCE NAME public.audit_calendar_change_request_change_req_id_seq
    START WITH 1
    INCREMENT BY 1
    NO MINVALUE
    NO MAXVALUE
    CACHE 1
);


--
-- TOC entry 269 (class 1259 OID 17770)
-- Name: audit_calendar_history; Type: TABLE; Schema: public; Owner: postgres
--

CREATE TABLE public.audit_calendar_history (
    history_id bigint NOT NULL,
    calendar_id bigint,
    old_values jsonb,
    new_values jsonb,
    action text,
    action_by_id uuid,
    action_at timestamp with time zone DEFAULT now(),
    comments text
);


ALTER TABLE public.audit_calendar_history OWNER TO postgres;

--
-- TOC entry 268 (class 1259 OID 17769)
-- Name: audit_calendar_history_history_id_seq; Type: SEQUENCE; Schema: public; Owner: postgres
--

ALTER TABLE public.audit_calendar_history ALTER COLUMN history_id ADD GENERATED ALWAYS AS IDENTITY (
    SEQUENCE NAME public.audit_calendar_history_history_id_seq
    START WITH 1
    INCREMENT BY 1
    NO MINVALUE
    NO MAXVALUE
    CACHE 1
);


--
-- TOC entry 234 (class 1259 OID 17165)
-- Name: audit_logs; Type: TABLE; Schema: public; Owner: postgres
--

CREATE TABLE public.audit_logs (
    id integer NOT NULL,
    table_name text NOT NULL,
    record_id text NOT NULL,
    operation text NOT NULL,
    old_data jsonb,
    new_data jsonb,
    changed_at timestamp without time zone DEFAULT CURRENT_TIMESTAMP,
    changed_by uuid,
    CONSTRAINT audit_logs_operation_check CHECK ((operation = ANY (ARRAY['INSERT'::text, 'UPDATE'::text, 'DELETE'::text])))
);


ALTER TABLE public.audit_logs OWNER TO postgres;

--
-- TOC entry 233 (class 1259 OID 17164)
-- Name: audit_logs_id_seq; Type: SEQUENCE; Schema: public; Owner: postgres
--

CREATE SEQUENCE public.audit_logs_id_seq
    AS integer
    START WITH 1
    INCREMENT BY 1
    NO MINVALUE
    NO MAXVALUE
    CACHE 1;


ALTER TABLE public.audit_logs_id_seq OWNER TO postgres;

--
-- TOC entry 3553 (class 0 OID 0)
-- Dependencies: 233
-- Name: audit_logs_id_seq; Type: SEQUENCE OWNED BY; Schema: public; Owner: postgres
--

ALTER SEQUENCE public.audit_logs_id_seq OWNED BY public.audit_logs.id;


--
-- TOC entry 273 (class 1259 OID 17789)
-- Name: audit_paras; Type: TABLE; Schema: public; Owner: postgres
--

CREATE TABLE public.audit_paras (
    para_id bigint NOT NULL,
    report_id bigint NOT NULL,
    para_number integer NOT NULL,
    para_description text NOT NULL,
    amount_involved numeric(18,2),
    para_status character varying(20) DEFAULT 'ACTIVE'::character varying,
    status boolean DEFAULT true NOT NULL
);


ALTER TABLE public.audit_paras OWNER TO postgres;

--
-- TOC entry 272 (class 1259 OID 17788)
-- Name: audit_paras_para_id_seq; Type: SEQUENCE; Schema: public; Owner: postgres
--

ALTER TABLE public.audit_paras ALTER COLUMN para_id ADD GENERATED ALWAYS AS IDENTITY (
    SEQUENCE NAME public.audit_paras_para_id_seq
    START WITH 1
    INCREMENT BY 1
    NO MINVALUE
    NO MAXVALUE
    CACHE 1
);


--
-- TOC entry 271 (class 1259 OID 17780)
-- Name: audit_reports; Type: TABLE; Schema: public; Owner: postgres
--

CREATE TABLE public.audit_reports (
    report_id bigint NOT NULL,
    calendar_id bigint NOT NULL,
    report_type character varying(20) NOT NULL,
    normal_audit_type character varying(20),
    special_audit_type character varying(30),
    report_content_structured jsonb,
    report_content_free_text text,
    status character varying(30) NOT NULL,
    created_by uuid NOT NULL,
    created_on timestamp without time zone DEFAULT CURRENT_TIMESTAMP,
    isactive boolean DEFAULT true NOT NULL,
    srauditor uuid DEFAULT '00000000-0000-0000-0000-000000000000'::uuid NOT NULL,
    srauditor_updateddate timestamp without time zone DEFAULT CURRENT_TIMESTAMP,
    audit_officer_id uuid DEFAULT '00000000-0000-0000-0000-000000000000'::uuid NOT NULL,
    auditofficer_updateddate timestamp without time zone DEFAULT CURRENT_TIMESTAMP,
    chief_auditor_id uuid DEFAULT '00000000-0000-0000-0000-000000000000'::uuid NOT NULL,
    chiefauditor_updateddate timestamp without time zone DEFAULT CURRENT_TIMESTAMP
);


ALTER TABLE public.audit_reports OWNER TO postgres;

--
-- TOC entry 270 (class 1259 OID 17779)
-- Name: audit_reports_report_id_seq; Type: SEQUENCE; Schema: public; Owner: postgres
--

ALTER TABLE public.audit_reports ALTER COLUMN report_id ADD GENERATED ALWAYS AS IDENTITY (
    SEQUENCE NAME public.audit_reports_report_id_seq
    START WITH 1
    INCREMENT BY 1
    NO MINVALUE
    NO MAXVALUE
    CACHE 1
);


--
-- TOC entry 258 (class 1259 OID 17451)
-- Name: document_uploads_fee_details; Type: TABLE; Schema: public; Owner: postgres
--

CREATE TABLE public.document_uploads_fee_details (
    document_id uuid NOT NULL,
    application_id uuid NOT NULL,
    document_type_id integer NOT NULL,
    original_file_name character varying(256) NOT NULL,
    storage_path text NOT NULL,
    file_size_bytes bigint NOT NULL,
    uploaded_on timestamp with time zone DEFAULT now() NOT NULL,
    uploaded_by uuid NOT NULL
);


ALTER TABLE public.document_uploads_fee_details OWNER TO postgres;

--
-- TOC entry 263 (class 1259 OID 17559)
-- Name: transactions; Type: TABLE; Schema: public; Owner: postgres
--

CREATE TABLE public.transactions (
    payment_id integer NOT NULL,
    order_id integer NOT NULL,
    user_id uuid NOT NULL,
    payment_amount numeric(10,2) NOT NULL,
    payment_method character varying(50) NOT NULL,
    transaction_id character varying(100),
    payment_gateway character varying(50),
    currency character varying(10) DEFAULT 'INR'::character varying,
    payment_date timestamp without time zone DEFAULT CURRENT_TIMESTAMP,
    payment_status character varying(20) DEFAULT 'Pending'::character varying NOT NULL,
    created_date timestamp without time zone DEFAULT CURRENT_TIMESTAMP,
    society_id bigint
);


ALTER TABLE public.transactions OWNER TO postgres;

--
-- TOC entry 262 (class 1259 OID 17558)
-- Name: transactions_payment_id_seq; Type: SEQUENCE; Schema: public; Owner: postgres
--

CREATE SEQUENCE public.transactions_payment_id_seq
    AS integer
    START WITH 1
    INCREMENT BY 1
    NO MINVALUE
    NO MAXVALUE
    CACHE 1;


ALTER TABLE public.transactions_payment_id_seq OWNER TO postgres;

--
-- TOC entry 3559 (class 0 OID 0)
-- Dependencies: 262
-- Name: transactions_payment_id_seq; Type: SEQUENCE OWNED BY; Schema: public; Owner: postgres
--

ALTER SEQUENCE public.transactions_payment_id_seq OWNED BY public.transactions.payment_id;


--
-- TOC entry 3335 (class 2604 OID 17168)
-- Name: audit_logs id; Type: DEFAULT; Schema: public; Owner: postgres
--

ALTER TABLE ONLY public.audit_logs ALTER COLUMN id SET DEFAULT nextval('public.audit_logs_id_seq'::regclass);


--
-- TOC entry 3339 (class 2604 OID 17562)
-- Name: transactions payment_id; Type: DEFAULT; Schema: public; Owner: postgres
--

ALTER TABLE ONLY public.transactions ALTER COLUMN payment_id SET DEFAULT nextval('public.transactions_payment_id_seq'::regclass);


--
-- TOC entry 3536 (class 0 OID 17712)
-- Dependencies: 265
-- Data for Name: audit_calendar; Type: TABLE DATA; Schema: public; Owner: postgres
--

COPY public.audit_calendar (calendar_id, society_id, circle_id, financial_year, scheduled_month, actual_audit_date, inspector_id, inspector_audit_date, status, srauditor_id, srauditor_audit_date, auditofficer, auditofficer_audit_date, cross_audit_flag, comments, rejection_reason, row_version, statusbyauditofficer, to_scheduled_month, report_type) FROM stdin;
1	1	2	2025	0	\N	4d9676b1-70f4-4d59-83b0-e48cda23536d	2025-12-10 13:56:36.99096+05:30	DRAFT	\N	2025-12-10 13:56:36.99096+05:30	\N	2025-12-10 13:56:36.99096+05:30	t	\N	\N	\N	Pending	\N	NORMAL
2	1	2	2025	2	\N	4d9676b1-70f4-4d59-83b0-e48cda23536d	2025-12-10 18:41:46.088458+05:30	Approved	4d9676b1-70f4-4d59-83b0-e48cda23536d	2025-12-11 12:27:24.814746+05:30	4d9676b1-70f4-4d59-83b0-e48cda23536d	2025-12-11 12:16:28.146009+05:30	f	\N	\N	\N	Approved	\N	NORMAL
3	2	2	2025	1	\N	4d9676b1-70f4-4d59-83b0-e48cda23536d	2025-12-23 11:03:28.451365+05:30	DRAFT	\N	2025-12-23 11:03:28.451365+05:30	\N	2025-12-23 11:03:28.451365+05:30	f	\N	\N	\N	Pending	9	NORMAL
\.


--
-- TOC entry 3538 (class 0 OID 17750)
-- Dependencies: 267
-- Data for Name: audit_calendar_change_request; Type: TABLE DATA; Schema: public; Owner: postgres
--

COPY public.audit_calendar_change_request (change_req_id, calendar_id, requested_by_id, from_month, to_month, reason, status, decision_by_id, decision_at, created_at, financial_year) FROM stdin;
2	1	4d9676b1-70f4-4d59-83b0-e48cda23536d	0	0	xyz	PENDING	\N	\N	2025-12-12 13:06:38.934345+05:30	2025
\.


--
-- TOC entry 3540 (class 0 OID 17770)
-- Dependencies: 269
-- Data for Name: audit_calendar_history; Type: TABLE DATA; Schema: public; Owner: postgres
--

COPY public.audit_calendar_history (history_id, calendar_id, old_values, new_values, action, action_by_id, action_at, comments) FROM stdin;
\.


--
-- TOC entry 3544 (class 0 OID 17789)
-- Dependencies: 273
-- Data for Name: audit_paras; Type: TABLE DATA; Schema: public; Owner: postgres
--

COPY public.audit_paras (para_id, report_id, para_number, para_description, amount_involved, para_status, status) FROM stdin;
2	2	1	This is a NORMAL Audit Report	0.00	ACTIVE	t
3	3	1	This is a NORMAL Audit Report	0.00	ACTIVE	t
\.


--
-- TOC entry 3542 (class 0 OID 17780)
-- Dependencies: 271
-- Data for Name: audit_reports; Type: TABLE DATA; Schema: public; Owner: postgres
--

COPY public.audit_reports (report_id, calendar_id, report_type, normal_audit_type, special_audit_type, report_content_structured, report_content_free_text, status, created_by, created_on, isactive, srauditor, srauditor_updateddate, audit_officer_id, auditofficer_updateddate, chief_auditor_id, chiefauditor_updateddate) FROM stdin;
3	2	NORMAL	FIN_U15	\N	{"remarks": "Verified", "auditYear": "2024-25"}	Text	DRAFT	4d9676b1-70f4-4d59-83b0-e48cda23536d	2025-12-15 16:24:50.886716	t	00000000-0000-0000-0000-000000000000	2025-12-18 12:15:06.309739	00000000-0000-0000-0000-000000000000	2025-12-18 12:16:26.903717	00000000-0000-0000-0000-000000000000	2025-12-18 12:17:43.320084
2	2	NORMAL	FIN_U15	\N	{"remarks": "Verified", "auditYear": "2024-25"}	Text	COMPLETED	4d9676b1-70f4-4d59-83b0-e48cda23536d	2025-12-15 16:23:41.511273	t	00000000-0000-0000-0000-000000000000	2025-12-18 12:15:06.309739	00000000-0000-0000-0000-000000000000	2025-12-18 12:16:26.903717	00000000-0000-0000-0000-000000000000	2025-12-18 12:17:43.320084
\.


--
-- TOC entry 3532 (class 0 OID 17451)
-- Dependencies: 258
-- Data for Name: document_uploads_fee_details; Type: TABLE DATA; Schema: public; Owner: postgres
--

COPY public.document_uploads_fee_details (document_id, application_id, document_type_id, original_file_name, storage_path, file_size_bytes, uploaded_on, uploaded_by) FROM stdin;
\.


--
-- TOC entry 3534 (class 0 OID 17559)
-- Dependencies: 263
-- Data for Name: transactions; Type: TABLE DATA; Schema: public; Owner: postgres
--

COPY public.transactions (payment_id, order_id, user_id, payment_amount, payment_method, transaction_id, payment_gateway, currency, payment_date, payment_status, created_date, society_id) FROM stdin;
\.


--
-- TOC entry 3560 (class 0 OID 0)
-- Dependencies: 264
-- Name: audit_calendar_calendar_id_seq; Type: SEQUENCE SET; Schema: public; Owner: postgres
--

SELECT pg_catalog.setval('public.audit_calendar_calendar_id_seq', 3, true);


--
-- TOC entry 3561 (class 0 OID 0)
-- Dependencies: 266
-- Name: audit_calendar_change_request_change_req_id_seq; Type: SEQUENCE SET; Schema: public; Owner: postgres
--

SELECT pg_catalog.setval('public.audit_calendar_change_request_change_req_id_seq', 2, true);


--
-- TOC entry 3562 (class 0 OID 0)
-- Dependencies: 268
-- Name: audit_calendar_history_history_id_seq; Type: SEQUENCE SET; Schema: public; Owner: postgres
--

SELECT pg_catalog.setval('public.audit_calendar_history_history_id_seq', 1, false);


--
-- TOC entry 3563 (class 0 OID 0)
-- Dependencies: 233
-- Name: audit_logs_id_seq; Type: SEQUENCE SET; Schema: public; Owner: postgres
--

SELECT pg_catalog.setval('public.audit_logs_id_seq', 717, true);


--
-- TOC entry 3564 (class 0 OID 0)
-- Dependencies: 272
-- Name: audit_paras_para_id_seq; Type: SEQUENCE SET; Schema: public; Owner: postgres
--

SELECT pg_catalog.setval('public.audit_paras_para_id_seq', 3, true);


--
-- TOC entry 3565 (class 0 OID 0)
-- Dependencies: 270
-- Name: audit_reports_report_id_seq; Type: SEQUENCE SET; Schema: public; Owner: postgres
--

SELECT pg_catalog.setval('public.audit_reports_report_id_seq', 3, true);


--
-- TOC entry 3566 (class 0 OID 0)
-- Dependencies: 262
-- Name: transactions_payment_id_seq; Type: SEQUENCE SET; Schema: public; Owner: postgres
--

SELECT pg_catalog.setval('public.transactions_payment_id_seq', 1, false);


--
-- TOC entry 3374 (class 2606 OID 17758)
-- Name: audit_calendar_change_request audit_calendar_change_request_pkey; Type: CONSTRAINT; Schema: public; Owner: postgres
--

ALTER TABLE ONLY public.audit_calendar_change_request
    ADD CONSTRAINT audit_calendar_change_request_pkey PRIMARY KEY (change_req_id);


--
-- TOC entry 3376 (class 2606 OID 17777)
-- Name: audit_calendar_history audit_calendar_history_pkey; Type: CONSTRAINT; Schema: public; Owner: postgres
--

ALTER TABLE ONLY public.audit_calendar_history
    ADD CONSTRAINT audit_calendar_history_pkey PRIMARY KEY (history_id);


--
-- TOC entry 3372 (class 2606 OID 17723)
-- Name: audit_calendar audit_calendar_pkey; Type: CONSTRAINT; Schema: public; Owner: postgres
--

ALTER TABLE ONLY public.audit_calendar
    ADD CONSTRAINT audit_calendar_pkey PRIMARY KEY (calendar_id);


--
-- TOC entry 3365 (class 2606 OID 17174)
-- Name: audit_logs audit_logs_pkey; Type: CONSTRAINT; Schema: public; Owner: postgres
--

ALTER TABLE ONLY public.audit_logs
    ADD CONSTRAINT audit_logs_pkey PRIMARY KEY (id);


--
-- TOC entry 3380 (class 2606 OID 17796)
-- Name: audit_paras audit_paras_pkey; Type: CONSTRAINT; Schema: public; Owner: postgres
--

ALTER TABLE ONLY public.audit_paras
    ADD CONSTRAINT audit_paras_pkey PRIMARY KEY (para_id);


--
-- TOC entry 3378 (class 2606 OID 17787)
-- Name: audit_reports audit_reports_pkey; Type: CONSTRAINT; Schema: public; Owner: postgres
--

ALTER TABLE ONLY public.audit_reports
    ADD CONSTRAINT audit_reports_pkey PRIMARY KEY (report_id);


--
-- TOC entry 3367 (class 2606 OID 17458)
-- Name: document_uploads_fee_details document_uploads_fee_details_pkey; Type: CONSTRAINT; Schema: public; Owner: postgres
--

ALTER TABLE ONLY public.document_uploads_fee_details
    ADD CONSTRAINT document_uploads_fee_details_pkey PRIMARY KEY (document_id);


--
-- TOC entry 3370 (class 2606 OID 17568)
-- Name: transactions transactions_pkey; Type: CONSTRAINT; Schema: public; Owner: postgres
--

ALTER TABLE ONLY public.transactions
    ADD CONSTRAINT transactions_pkey PRIMARY KEY (payment_id);


--
-- TOC entry 3368 (class 1259 OID 17469)
-- Name: idx_document_uploads_application; Type: INDEX; Schema: public; Owner: postgres
--

CREATE INDEX idx_document_uploads_application ON public.document_uploads_fee_details USING btree (application_id);


--
-- TOC entry 3383 (class 2606 OID 17744)
-- Name: audit_calendar audit_calendar_auditofficer_fkey; Type: FK CONSTRAINT; Schema: public; Owner: postgres
--

ALTER TABLE ONLY public.audit_calendar
    ADD CONSTRAINT audit_calendar_auditofficer_fkey FOREIGN KEY (auditofficer) REFERENCES public.users(id);


--
-- TOC entry 3388 (class 2606 OID 17759)
-- Name: audit_calendar_change_request audit_calendar_change_request_calendar_id_fkey; Type: FK CONSTRAINT; Schema: public; Owner: postgres
--

ALTER TABLE ONLY public.audit_calendar_change_request
    ADD CONSTRAINT audit_calendar_change_request_calendar_id_fkey FOREIGN KEY (calendar_id) REFERENCES public.audit_calendar(calendar_id);


--
-- TOC entry 3389 (class 2606 OID 17764)
-- Name: audit_calendar_change_request audit_calendar_change_request_requested_by_id_fkey; Type: FK CONSTRAINT; Schema: public; Owner: postgres
--

ALTER TABLE ONLY public.audit_calendar_change_request
    ADD CONSTRAINT audit_calendar_change_request_requested_by_id_fkey FOREIGN KEY (requested_by_id) REFERENCES public.users(id);


--
-- TOC entry 3384 (class 2606 OID 17729)
-- Name: audit_calendar audit_calendar_circle_id_fkey; Type: FK CONSTRAINT; Schema: public; Owner: postgres
--

ALTER TABLE ONLY public.audit_calendar
    ADD CONSTRAINT audit_calendar_circle_id_fkey FOREIGN KEY (circle_id) REFERENCES public.circles_master(circle_id);


--
-- TOC entry 3385 (class 2606 OID 17734)
-- Name: audit_calendar audit_calendar_inspector_id_fkey; Type: FK CONSTRAINT; Schema: public; Owner: postgres
--

ALTER TABLE ONLY public.audit_calendar
    ADD CONSTRAINT audit_calendar_inspector_id_fkey FOREIGN KEY (inspector_id) REFERENCES public.users(id);


--
-- TOC entry 3386 (class 2606 OID 17724)
-- Name: audit_calendar audit_calendar_society_id_fkey; Type: FK CONSTRAINT; Schema: public; Owner: postgres
--

ALTER TABLE ONLY public.audit_calendar
    ADD CONSTRAINT audit_calendar_society_id_fkey FOREIGN KEY (society_id) REFERENCES public.type_of_society(type_id);


--
-- TOC entry 3387 (class 2606 OID 17739)
-- Name: audit_calendar audit_calendar_srauditor_id_fkey; Type: FK CONSTRAINT; Schema: public; Owner: postgres
--

ALTER TABLE ONLY public.audit_calendar
    ADD CONSTRAINT audit_calendar_srauditor_id_fkey FOREIGN KEY (srauditor_id) REFERENCES public.users(id);


--
-- TOC entry 3381 (class 2606 OID 17459)
-- Name: document_uploads_fee_details document_uploads_fee_details_application_id_fkey; Type: FK CONSTRAINT; Schema: public; Owner: postgres
--

ALTER TABLE ONLY public.document_uploads_fee_details
    ADD CONSTRAINT document_uploads_fee_details_application_id_fkey FOREIGN KEY (application_id) REFERENCES public.application_registration(application_id) ON DELETE CASCADE;


--
-- TOC entry 3382 (class 2606 OID 17464)
-- Name: document_uploads_fee_details document_uploads_fee_details_document_type_id_fkey; Type: FK CONSTRAINT; Schema: public; Owner: postgres
--

ALTER TABLE ONLY public.document_uploads_fee_details
    ADD CONSTRAINT document_uploads_fee_details_document_type_id_fkey FOREIGN KEY (document_type_id) REFERENCES public.document_type(document_type_id);


--
-- TOC entry 3390 (class 2606 OID 17797)
-- Name: audit_paras fk_audit_paras_report; Type: FK CONSTRAINT; Schema: public; Owner: postgres
--

ALTER TABLE ONLY public.audit_paras
    ADD CONSTRAINT fk_audit_paras_report FOREIGN KEY (report_id) REFERENCES public.audit_reports(report_id) ON DELETE CASCADE;


--
-- TOC entry 3550 (class 0 OID 0)
-- Dependencies: 265
-- Name: TABLE audit_calendar; Type: ACL; Schema: public; Owner: postgres
--

GRANT SELECT,INSERT,DELETE,UPDATE ON TABLE public.audit_calendar TO "RcsPunjab";


--
-- TOC entry 3551 (class 0 OID 0)
-- Dependencies: 267
-- Name: TABLE audit_calendar_change_request; Type: ACL; Schema: public; Owner: postgres
--

GRANT ALL ON TABLE public.audit_calendar_change_request TO "RcsPunjab";


--
-- TOC entry 3552 (class 0 OID 0)
-- Dependencies: 234
-- Name: TABLE audit_logs; Type: ACL; Schema: public; Owner: postgres
--

GRANT SELECT,INSERT,DELETE,UPDATE ON TABLE public.audit_logs TO "RcsPunjab";


--
-- TOC entry 3554 (class 0 OID 0)
-- Dependencies: 233
-- Name: SEQUENCE audit_logs_id_seq; Type: ACL; Schema: public; Owner: postgres
--

GRANT ALL ON SEQUENCE public.audit_logs_id_seq TO "RcsPunjab";


--
-- TOC entry 3555 (class 0 OID 0)
-- Dependencies: 273
-- Name: TABLE audit_paras; Type: ACL; Schema: public; Owner: postgres
--

GRANT SELECT,INSERT,DELETE,UPDATE ON TABLE public.audit_paras TO "RcsPunjab";


--
-- TOC entry 3556 (class 0 OID 0)
-- Dependencies: 271
-- Name: TABLE audit_reports; Type: ACL; Schema: public; Owner: postgres
--

GRANT SELECT,INSERT,DELETE,UPDATE ON TABLE public.audit_reports TO "RcsPunjab";


--
-- TOC entry 3557 (class 0 OID 0)
-- Dependencies: 258
-- Name: TABLE document_uploads_fee_details; Type: ACL; Schema: public; Owner: postgres
--

GRANT SELECT,INSERT,DELETE,UPDATE ON TABLE public.document_uploads_fee_details TO "RcsPunjab";


--
-- TOC entry 3558 (class 0 OID 0)
-- Dependencies: 263
-- Name: TABLE transactions; Type: ACL; Schema: public; Owner: postgres
--

GRANT ALL ON TABLE public.transactions TO "RcsPunjab";


-- Completed on 2026-01-05 12:45:55

--
-- PostgreSQL database dump complete
--

\unrestrict dYTnQrheXitBsG3T0h4hElOee97Z2cTjLm0a97QEbRFrkJYbzZizoMELdsWzbOC

