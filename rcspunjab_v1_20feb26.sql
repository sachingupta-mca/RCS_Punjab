--
-- PostgreSQL database dump
--

\restrict Q9dotvqh168c8BgVqFTe4h7LV5yjA8kCrAzRp8pZKvEtr9oxE8G9uxpJXD6tfCi

-- Dumped from database version 14.19 (Homebrew)
-- Dumped by pg_dump version 14.19 (Homebrew)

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

--
-- Name: uuid-ossp; Type: EXTENSION; Schema: -; Owner: -
--

CREATE EXTENSION IF NOT EXISTS "uuid-ossp" WITH SCHEMA public;


--
-- Name: EXTENSION "uuid-ossp"; Type: COMMENT; Schema: -; Owner: 
--

COMMENT ON EXTENSION "uuid-ossp" IS 'generate universally unique identifiers (UUIDs)';


--
-- Name: expire_inactive_sessions(); Type: FUNCTION; Schema: public; Owner: postgres
--

CREATE FUNCTION public.expire_inactive_sessions() RETURNS void
    LANGUAGE plpgsql
    AS $$
BEGIN
    UPDATE login_sessions
    SET is_active = FALSE, logout_time = NOW()
    WHERE is_active = TRUE AND login_time < NOW() - INTERVAL '30 minutes';
END;
$$;


ALTER FUNCTION public.expire_inactive_sessions() OWNER TO postgres;

--
-- Name: log_audit_changes(); Type: FUNCTION; Schema: public; Owner: postgres
--

CREATE FUNCTION public.log_audit_changes() RETURNS trigger
    LANGUAGE plpgsql
    AS $$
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
$$;


ALTER FUNCTION public.log_audit_changes() OWNER TO postgres;

--
-- Name: reset_login_attempts(); Type: FUNCTION; Schema: public; Owner: postgres
--

CREATE FUNCTION public.reset_login_attempts() RETURNS void
    LANGUAGE plpgsql
    AS $$
BEGIN
    UPDATE login_sessions
    SET login_attempt_count = 0
    WHERE last_attempt_time < NOW() - INTERVAL '60 seconds';
END;
$$;


ALTER FUNCTION public.reset_login_attempts() OWNER TO postgres;

--
-- Name: resolve_audit_record_id(jsonb); Type: FUNCTION; Schema: public; Owner: postgres
--

CREATE FUNCTION public.resolve_audit_record_id(payload jsonb) RETURNS text
    LANGUAGE plpgsql IMMUTABLE
    AS $$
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
$$;


ALTER FUNCTION public.resolve_audit_record_id(payload jsonb) OWNER TO postgres;

--
-- Name: set_roles_updated_at(); Type: FUNCTION; Schema: public; Owner: postgres
--

CREATE FUNCTION public.set_roles_updated_at() RETURNS trigger
    LANGUAGE plpgsql
    AS $$
BEGIN
  NEW.updated_at := NOW();
  RETURN NEW;
END; $$;


ALTER FUNCTION public.set_roles_updated_at() OWNER TO postgres;

--
-- Name: set_users_updated_at(); Type: FUNCTION; Schema: public; Owner: postgres
--

CREATE FUNCTION public.set_users_updated_at() RETURNS trigger
    LANGUAGE plpgsql
    AS $$
BEGIN
  NEW.updated_at := NOW();
  RETURN NEW;
END; $$;


ALTER FUNCTION public.set_users_updated_at() OWNER TO postgres;

--
-- Name: application_registration_number_seq; Type: SEQUENCE; Schema: public; Owner: postgres
--

CREATE SEQUENCE public.application_registration_number_seq
    START WITH 100000
    INCREMENT BY 1
    NO MINVALUE
    NO MAXVALUE
    CACHE 1;


ALTER TABLE public.application_registration_number_seq OWNER TO postgres;

SET default_tablespace = '';

SET default_table_access_method = heap;

--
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
-- Name: audit_logs_id_seq; Type: SEQUENCE OWNED BY; Schema: public; Owner: postgres
--

ALTER SEQUENCE public.audit_logs_id_seq OWNED BY public.audit_logs.id;


--
-- Name: block_master; Type: TABLE; Schema: public; Owner: postgres
--

CREATE TABLE public.block_master (
    id bigint NOT NULL,
    state_code integer NOT NULL,
    district_code integer NOT NULL,
    block_code integer NOT NULL,
    name character varying(100) NOT NULL,
    hindi_name character varying(100) NOT NULL,
    local_name character varying(100),
    is_active boolean DEFAULT true
);


ALTER TABLE public.block_master OWNER TO postgres;

--
-- Name: circle_master; Type: TABLE; Schema: public; Owner: postgres
--

CREATE TABLE public.circle_master (
    id bigserial NOT NULL,
    state_code integer NOT NULL,
    district_code integer NOT NULL,
    block_code integer NOT NULL,
    circle_code integer NOT NULL,
    name character varying(100) NOT NULL,
    hindi_name character varying(100),
    is_active boolean DEFAULT true NOT NULL
);


ALTER TABLE public.circle_master OWNER TO postgres;

--
-- Name: division_master; Type: TABLE; Schema: public; Owner: postgres
--

CREATE TABLE public.division_master (
    id bigserial NOT NULL,
    state_code integer NOT NULL,
    division_code integer NOT NULL,
    name character varying(100) NOT NULL,
    hindi_name character varying(100),
    is_active boolean DEFAULT true NOT NULL,
    CONSTRAINT division_master_division_code_key UNIQUE (division_code)
);


ALTER TABLE public.division_master OWNER TO postgres;

--
-- Name: districts_master; Type: TABLE; Schema: public; Owner: postgres
--

CREATE TABLE public.districts_master (
    id bigint NOT NULL,
    state_code integer NOT NULL,
    district_code integer NOT NULL,
    division_code integer NOT NULL DEFAULT 0,
    name character varying(100) NOT NULL,
    hindi_name character varying(100) NOT NULL,
    local_name character varying(100) NOT NULL,
    is_active boolean DEFAULT true
);


ALTER TABLE public.districts_master OWNER TO postgres;

--
-- Name: login_sessions; Type: TABLE; Schema: public; Owner: postgres
--

CREATE TABLE public.login_sessions (
    id uuid NOT NULL,
    user_id uuid NOT NULL,
    target character varying(256) NOT NULL,
    ip_address character varying(64),
    login_time timestamp without time zone DEFAULT now(),
    logout_time timestamp without time zone,
    is_active boolean DEFAULT true,
    jwt_token text,
    login_attempt_count integer DEFAULT 1,
    last_attempt_time timestamp without time zone DEFAULT now(),
    created_at timestamp without time zone DEFAULT now()
);


ALTER TABLE public.login_sessions OWNER TO postgres;

--
-- Name: permissions; Type: TABLE; Schema: public; Owner: postgres
--

CREATE TABLE public.permissions (
    id uuid NOT NULL,
    permission_key character varying(50) NOT NULL,
    description text
);


ALTER TABLE public.permissions OWNER TO postgres;

--
-- Name: refresh_tokens; Type: TABLE; Schema: public; Owner: postgres
--

CREATE TABLE public.refresh_tokens (
    id uuid NOT NULL,
    user_id uuid NOT NULL,
    token text NOT NULL,
    jwt_id uuid NOT NULL,
    expires_at timestamp without time zone NOT NULL,
    is_revoked boolean DEFAULT false,
    created_at timestamp without time zone DEFAULT CURRENT_TIMESTAMP,
    created_by_ip text
);


ALTER TABLE public.refresh_tokens OWNER TO postgres;

--
-- Name: role_permissions; Type: TABLE; Schema: public; Owner: postgres
--

CREATE TABLE public.role_permissions (
    role_id integer NOT NULL,
    permission_id uuid NOT NULL
);


ALTER TABLE public.role_permissions OWNER TO postgres;

--
-- Name: role_permissions_role_id_seq; Type: SEQUENCE; Schema: public; Owner: postgres
--

CREATE SEQUENCE public.role_permissions_role_id_seq
    AS integer
    START WITH 1
    INCREMENT BY 1
    NO MINVALUE
    NO MAXVALUE
    CACHE 1;


ALTER TABLE public.role_permissions_role_id_seq OWNER TO postgres;

--
-- Name: role_permissions_role_id_seq; Type: SEQUENCE OWNED BY; Schema: public; Owner: postgres
--

ALTER SEQUENCE public.role_permissions_role_id_seq OWNED BY public.role_permissions.role_id;


--
-- Name: roles; Type: TABLE; Schema: public; Owner: postgres
--

CREATE TABLE public.roles (
    id integer NOT NULL,
    role_name character varying(50) NOT NULL,
    role_key character varying(50) NOT NULL,
    hierarchy_level integer NOT NULL,
    category character varying(20),
    scope_level character varying(20),
    description text,
    created_at timestamp without time zone DEFAULT now() NOT NULL,
    updated_at timestamp without time zone DEFAULT now() NOT NULL
);


ALTER TABLE public.roles OWNER TO postgres;

--
-- Name: roles_id_seq; Type: SEQUENCE; Schema: public; Owner: postgres
--

CREATE SEQUENCE public.roles_id_seq
    AS integer
    START WITH 1
    INCREMENT BY 1
    NO MINVALUE
    NO MAXVALUE
    CACHE 1;


ALTER TABLE public.roles_id_seq OWNER TO postgres;

--
-- Name: roles_id_seq; Type: SEQUENCE OWNED BY; Schema: public; Owner: postgres
--

ALTER SEQUENCE public.roles_id_seq OWNED BY public.roles.id;


--
-- Name: session_events; Type: TABLE; Schema: public; Owner: postgres
--

CREATE TABLE public.session_events (
    id uuid NOT NULL,
    event_type character varying(50),
    actor_user_id uuid,
    target_user_id uuid,
    ip_address character varying(64),
    reason text,
    created_at timestamp without time zone DEFAULT now()
);


ALTER TABLE public.session_events OWNER TO postgres;

--
-- Name: states_master; Type: TABLE; Schema: public; Owner: postgres
--

CREATE TABLE public.states_master (
    id bigint NOT NULL,
    state_code integer NOT NULL,
    name character varying(100) NOT NULL,
    hindi_name character varying(100) NOT NULL,
    local_name character varying(100),
    state_or_ut character varying(10) NOT NULL,
    is_active boolean DEFAULT true
);


ALTER TABLE public.states_master OWNER TO postgres;

--
-- Name: states_master_state_id_seq; Type: SEQUENCE; Schema: public; Owner: postgres
--

CREATE SEQUENCE public.states_master_state_id_seq
    START WITH 1
    INCREMENT BY 1
    NO MINVALUE
    NO MAXVALUE
    CACHE 1;


ALTER TABLE public.states_master_state_id_seq OWNER TO postgres;

--
-- Name: states_master_state_id_seq; Type: SEQUENCE OWNED BY; Schema: public; Owner: postgres
--

ALTER SEQUENCE public.states_master_state_id_seq OWNED BY public.states_master.id;


--
-- Name: user_change_log; Type: TABLE; Schema: public; Owner: postgres
--

CREATE TABLE public.user_change_log (
    id bigint NOT NULL,
    user_id uuid NOT NULL,
    change_type character varying(20) NOT NULL,
    changed_by uuid,
    changed_at timestamp without time zone DEFAULT now() NOT NULL,
    old_values jsonb,
    new_values jsonb,
    CONSTRAINT user_change_log_change_type_check CHECK (((change_type)::text = ANY (ARRAY[('CREATE'::character varying)::text, ('UPDATE'::character varying)::text, ('DELETE'::character varying)::text, ('RESTORE'::character varying)::text])))
);


ALTER TABLE public.user_change_log OWNER TO postgres;

--
-- Name: user_change_log_id_seq; Type: SEQUENCE; Schema: public; Owner: postgres
--

CREATE SEQUENCE public.user_change_log_id_seq
    START WITH 1
    INCREMENT BY 1
    NO MINVALUE
    NO MAXVALUE
    CACHE 1;


ALTER TABLE public.user_change_log_id_seq OWNER TO postgres;

--
-- Name: user_change_log_id_seq; Type: SEQUENCE OWNED BY; Schema: public; Owner: postgres
--

ALTER SEQUENCE public.user_change_log_id_seq OWNED BY public.user_change_log.id;


--
-- Name: user_roles; Type: TABLE; Schema: public; Owner: postgres
--

CREATE TABLE public.user_roles (
    user_id uuid NOT NULL,
    role_id integer NOT NULL
);


ALTER TABLE public.user_roles OWNER TO postgres;

--
-- Name: user_roles_role_id_seq; Type: SEQUENCE; Schema: public; Owner: postgres
--

CREATE SEQUENCE public.user_roles_role_id_seq
    AS integer
    START WITH 1
    INCREMENT BY 1
    NO MINVALUE
    NO MAXVALUE
    CACHE 1;


ALTER TABLE public.user_roles_role_id_seq OWNER TO postgres;

--
-- Name: user_roles_role_id_seq; Type: SEQUENCE OWNED BY; Schema: public; Owner: postgres
--

ALTER SEQUENCE public.user_roles_role_id_seq OWNED BY public.user_roles.role_id;


--
-- Name: users; Type: TABLE; Schema: public; Owner: postgres
--

CREATE TABLE public.users (
    id uuid NOT NULL,
    name character varying(100) NOT NULL,
    email character varying(100),
    mobile character varying(50),
    password character varying(100),
    aadhaar_number character varying(100),
    country character varying(150) NOT NULL DEFAULT '',
    state text NOT NULL DEFAULT '',
    division text NOT NULL DEFAULT '',
    district text NOT NULL DEFAULT '',
    block text NOT NULL DEFAULT '',
    circle text NOT NULL DEFAULT '',
    is_active boolean DEFAULT true NOT NULL,
    is_deleted boolean DEFAULT false NOT NULL,
    created_by uuid,
    updated_by uuid,
    deleted_by uuid,
    created_at timestamp without time zone DEFAULT now() NOT NULL,
    updated_at timestamp without time zone DEFAULT now() NOT NULL,
    deleted_at timestamp without time zone
);


ALTER TABLE public.users OWNER TO postgres;

--
-- Name: otps; Type: TABLE; Schema: public; Owner: postgres
--

CREATE TABLE public.otps (
    id uuid NOT NULL DEFAULT public.uuid_generate_v4(),
    target character varying(256) NOT NULL,
    channel character varying(20) NOT NULL,
    otp_code character varying(10) NOT NULL,
    ip_address character varying(64),
    is_used boolean DEFAULT false NOT NULL,
    expires_at timestamp without time zone NOT NULL,
    created_at timestamp without time zone DEFAULT now() NOT NULL,
    CONSTRAINT otps_channel_check CHECK ((channel = ANY (ARRAY['email'::text, 'mobile'::text, 'both'::text])))
);


ALTER TABLE public.otps OWNER TO postgres;

--
-- Name: audit_logs id; Type: DEFAULT; Schema: public; Owner: postgres
--

ALTER TABLE ONLY public.audit_logs ALTER COLUMN id SET DEFAULT nextval('public.audit_logs_id_seq'::regclass);


--
-- Name: role_permissions role_id; Type: DEFAULT; Schema: public; Owner: postgres
--

ALTER TABLE ONLY public.role_permissions ALTER COLUMN role_id SET DEFAULT nextval('public.role_permissions_role_id_seq'::regclass);


--
-- Name: roles id; Type: DEFAULT; Schema: public; Owner: postgres
--

ALTER TABLE ONLY public.roles ALTER COLUMN id SET DEFAULT nextval('public.roles_id_seq'::regclass);


--
-- Name: states_master id; Type: DEFAULT; Schema: public; Owner: postgres
--

ALTER TABLE ONLY public.states_master ALTER COLUMN id SET DEFAULT nextval('public.states_master_state_id_seq'::regclass);


--
-- Name: user_change_log id; Type: DEFAULT; Schema: public; Owner: postgres
--

ALTER TABLE ONLY public.user_change_log ALTER COLUMN id SET DEFAULT nextval('public.user_change_log_id_seq'::regclass);


--
-- Name: user_roles role_id; Type: DEFAULT; Schema: public; Owner: postgres
--

ALTER TABLE ONLY public.user_roles ALTER COLUMN role_id SET DEFAULT nextval('public.user_roles_role_id_seq'::regclass);


--
-- Data for Name: audit_logs; Type: TABLE DATA; Schema: public; Owner: postgres
--

COPY public.audit_logs (id, table_name, record_id, operation, old_data, new_data, changed_at, changed_by) FROM stdin;
\.


--
-- Data for Name: block_master; Type: TABLE DATA; Schema: public; Owner: postgres
--

COPY public.block_master (id, state_code, district_code, block_code, name, hindi_name, local_name, is_active) FROM stdin;
1	1	1	1	ACHABAL	अचबल	\N	t
2	1	1	2	BRENG	ब्रेंग	\N	t
3	1	1	3	DACHNIPORA	दछनीपोरा	\N	t
4	1	622	4	DEVSAR	देवसर	\N	t
5	1	622	5	D.H. PORA	डी.एच. पोरा	\N	t
6	1	1	6	KHOVERIPORA	खोवेरीपोरा	\N	t
7	1	622	7	KULGAM	कुलगाम	\N	t
8	1	622	8	PAHLOO	पहलु	\N	t
9	1	622	9	QAIMOH	QAIMOH	\N	t
11	1	1	11	SHAHABAD	शाहाबाद	\N	t
12	1	1	12	SHANGUS	शंगस	\N	t
13	1	2	13	B.K.PORA	बी.के.पोरा	\N	t
14	1	2	14	BADGAM	बड़गाम	\N	t
15	1	2	15	BEERWAH	बीरवाह	\N	t
16	1	2	16	CHADOORA	चदूरा	\N	t
17	1	2	17	KHAG	खग	\N	t
18	1	2	18	KHAN-SAHIB	खान-साहब	\N	t
19	1	2	19	NAGAM	नागम	\N	t
20	1	2	20	NARBAL	नारबल	\N	t
21	1	623	21	BANDIPORA	बांदीपुरा	\N	t
22	1	3	22	BARAMULLA	बारामूला	\N	t
23	1	3	23	BONIYAR	बोनियार	\N	t
24	1	623	24	GUREZ	गुरेज	\N	t
25	1	623	25	HAJIN	हाजिन	\N	t
26	1	3	26	KUNZER	कुंजेर	\N	t
27	1	3	27	PATTAN	पट्टन	\N	t
28	1	3	28	RAFIABAD	रफियाबाद	\N	t
29	1	3	29	ROHAMA	रोहामा	\N	t
30	1	3	30	SINGHPORA	सिंहपुरा	\N	t
31	1	3	31	SOPORE	सोपोर	\N	t
32	1	623	32	SUMBAL	सुम्बल	\N	t
33	1	3	33	TANGMARAG	तंगमराग	\N	t
34	1	3	34	URI	यूआरआई	\N	t
35	1	3	35	WAGOORA	वागूरा	\N	t
36	1	3	36	ZAINGEER	ज़ैनगीर	\N	t
37	1	4	37	ASSAR	अस्सर	\N	t
38	1	621	38	BANIHAL	बनिहाल	BANIHAL	t
39	1	4	39	BHADERWAH	भद्रवाह	\N	t
40	1	4	40	BHAGWAH	भगवा	\N	t
41	1	4	41	BHALESSA(GANDOH)	भलेसा(गंदोह)	\N	t
42	1	620	42	DACHHAN	दच्छन	\N	t
43	1	4	43	DODA	डोडा	\N	t
44	1	620	44	DRABSHALLA	द्राबशाला	\N	t
45	1	4	45	GUNDANA	गुंदना	\N	t
46	1	620	46	INDERWAL	इंदरवाल	\N	t
47	1	620	47	KISHTWAR	किश्तवाड़	\N	t
48	1	4	48	MARMAT	मार्मैट	\N	t
49	1	620	49	MARWAH	मारवाह	\N	t
50	1	620	50	NAGSENI	नागसेनी	\N	t
51	1	620	51	PADDER	पैडर	\N	t
52	1	621	52	RAMBAN	रामबन	RAMBAN	t
53	1	621	53	RAMSOO	रामसू	RAMSOO	t
54	1	4	54	THATHRI	ठठरी	\N	t
55	1	620	55	WARWAN	वारवान	\N	t
56	1	5	56	AKHNOOR	अखनूर	\N	t
57	1	5	57	BHALWAL	भलवाल	\N	t
58	1	5	58	BISHNAH	बिश्नाह	\N	t
59	1	5	59	DANSAL	डंसल	\N	t
60	1	5	60	KHOUR	खौर	\N	t
61	1	5	61	MARH	मार्च	\N	t
62	1	624	62	PURMANDAL	पुरमंडल	\N	t
63	1	5	63	R.S.PURA	आर.एस.पुरा	\N	t
64	1	624	64	SAMBA	सांबा	\N	t
65	1	5	65	SATWARI	सतवारी	\N	t
66	1	624	66	VIJAYPUR	विजयपुर	\N	t
67	37	6	67	DRASS	द्रास	\N	t
68	37	6	68	KARGIL	कारगिल	\N	t
69	37	6	69	SANKOO	सांकू	\N	t
70	37	6	70	SHAKER CHAKTAN	शेकर चकतन	\N	t
71	37	6	71	SHARGOL	शारगोल	\N	t
72	37	6	72	TAISURU	तैसुरु	\N	t
73	37	6	73	ZANSKER	ज़ांस्कर	\N	t
74	1	7	74	BANI	बानी	\N	t
75	1	7	75	BARNOTI	बरनोटी	\N	t
76	1	7	76	BASOHLI	बसोहली	\N	t
77	1	7	77	BILLAWAR	बिलावर	\N	t
78	1	7	78	DUGGAN	दुग्गन	\N	t
79	1	624	79	GHAGWAL	घगवाल	\N	t
80	1	7	80	HIRANAGAR	हीरानगर	\N	t
81	1	7	81	KATHUA	कठुआ	\N	t
82	1	7	82	LOHAI-MALHAR	Lohai-मल्हार	\N	t
83	1	8	83	KALAROOCH	कलारूच	\N	t
84	1	8	84	KRALPORA	क्रालपोरा	\N	t
85	1	8	85	KUPWARA	कुपवाड़ा	\N	t
86	1	8	86	LANGATE	लैंगेट	\N	t
87	1	8	87	RAJWAR	रजवार	\N	t
88	1	8	88	RAMHAL	रामहाल	\N	t
89	1	8	89	SOGAM	SOGAM	\N	t
90	1	8	90	TANGDAR	तंगदार	\N	t
91	1	8	91	TEETWAL	टीटवाल	\N	t
92	1	8	92	trehgam	trehgam	Trehgam	t
93	1	8	93	WAVOORA	ववूरा	\N	t
94	37	9	94	DURBUK	डर्बुक	\N	t
95	37	9	95	KHALTSI	खलत्सी	\N	t
96	37	9	96	KHARU	खरू	\N	t
97	37	9	97	LEH	लेह	\N	t
98	37	9	98	Deskit	डेस्किट	Deskit	t
99	37	9	99	NYOMA	न्योमा	\N	t
100	1	10	100	BALAKOTE	बालाकोट	\N	t
101	1	10	101	BUFLIAZ	बुफलियाज़	\N	t
102	1	10	102	MANDI	मंडी	\N	t
103	1	10	103	MENDHAR	मेंढर	\N	t
700	8	104	700	AHORE	आहोर	\N	t
104	1	10	104	POONCH	पूंछ	\N	t
105	1	10	105	SURANKOTE	सूरनकोट	\N	t
106	1	11	106	KAKAPORA	काकापोरा	\N	t
108	1	11	108	PAMPORE	पंपोर	\N	t
109	1	11	109	PULWAMA	पुलवामा	\N	t
110	1	625	110	SHOPIAN	शोपियां	Shupiyan	t
111	1	11	111	TRAL	त्राल	\N	t
112	1	12	112	BUDHAL	बुधाल	\N	t
113	1	12	113	DARHAL	दरहाल	\N	t
114	1	12	114	KALAKOTE	कालाकोट	\N	t
115	1	12	115	MANJAKOTE	मंजाकोट	\N	t
116	1	12	116	NOWSHERA	नौशेरा	\N	t
117	1	12	117	RAJOURI	राजौरी	\N	t
118	1	12	118	SUNDERBANI	सुंदरबनी	\N	t
119	1	626	119	GANDERBAL	गांदरबल	\N	t
120	1	626	120	KANGAN	कंगन	\N	t
121	1	626	121	LAR	लार	\N	t
122	1	13	122	SRINAGAR	श्रीनगर	\N	t
123	1	627	123	ARNAS	अरनास	\N	t
124	1	14	124	CHENANI	चिनैनी	\N	t
125	1	14	125	DUDU	डूडू	\N	t
126	1	14	126	GHORDI	घोरडी	\N	t
127	1	621	127	GOOL	गूल	GOOL	t
128	1	627	128	MAHORE	महोर	\N	t
129	1	14	129	MAJALTA	मजाल्टा	\N	t
130	1	14	130	PANCHARI	पंचारी	\N	t
131	1	627	131	POUNI	पौनी	\N	t
132	1	14	132	RAMNAGAR	रामनगर	\N	t
133	1	627	133	REASI	रियासी	\N	t
134	1	14	134	UDHAMPUR	उधमपुर	\N	t
135	2	15	135	BILASPUR SADAR	बिलासपुर सदर	\N	t
136	2	15	136	JHANDUTTA	झंडूता	\N	t
137	2	15	137	GHUMARWIN	घुमारवीं	\N	t
138	2	16	138	BHATTIYAT	भटियात	\N	t
139	2	16	139	BHARMOUR	भरमौर	\N	t
140	2	16	140	CHAMBA	चंबा	\N	t
141	2	16	141	MEHLA	मैहला	\N	t
142	2	16	142	PANGI	पांगी	\N	t
143	2	16	143	SALUNI	सलूणी	\N	t
144	2	16	144	TISA	टीआईएसए	\N	t
145	2	17	145	BAMSON	बामसन	\N	t
146	2	17	146	BHORANJ	भोरंज	\N	t
147	2	17	147	BIJHRI	बिझरी	\N	t
148	2	17	148	HAMIRPUR	हमीरपुर	\N	t
149	2	17	149	NADAUN	नादौन	\N	t
150	2	17	150	TIRA SUJANPUR	टीरा सुजानपुर	\N	t
151	2	18	151	BAIJNATH	बैजनाथ	\N	t
152	2	18	152	BHAWARNA	भवारना	\N	t
153	2	18	153	DEHRA GOPIPUR	देहरा गोपीपुर	\N	t
154	2	18	154	FATEHPUR	फ़तेहपुर	\N	t
155	2	18	155	INDORA	इंदौरा	\N	t
156	2	18	156	KANGRA	कांगड़ा	\N	t
157	2	18	157	LAMBAGAON	लंबगांव	\N	t
158	2	18	158	NAGROTA BAGWAN	नगरोटा बगवां	\N	t
159	2	18	159	NAGROTA SURIAN	नगरोटा सूरियां	\N	t
160	2	18	160	NURPUR	नूरपुर	\N	t
161	2	18	161	PANCHRUKHI	पंचरुखी	\N	t
162	2	18	162	PRAGPUR	परागपुर	\N	t
163	2	18	163	RAIT	भिगना	\N	t
164	2	18	164	SULAH	सुलह	\N	t
165	2	19	165	KALPA	कल्प	\N	t
166	2	19	166	NICHAR	निचार	\N	t
167	2	19	167	POOH	पूह	\N	t
168	2	20	168	ANNI	एएनआई	\N	t
169	2	20	169	BANJAR	बंजर	\N	t
170	2	20	170	KULLU	कुल्लू	\N	t
171	2	20	171	NAGGAR	नग्गर	\N	t
172	2	20	172	NIRMAND	निरमंड	\N	t
173	2	21	173	LAHUL	लाहौल	\N	t
174	2	21	174	SPITI	स्पिति	\N	t
175	2	22	175	BALH	बल्ह	\N	t
176	2	22	176	GOHAR	गौहर	\N	t
177	2	22	177	CHAUNTRA	चौंतड़ा	\N	t
178	2	22	178	DHARMPUR	धर्मपुर	\N	t
179	2	22	179	DRANG	द्रांग	\N	t
180	2	22	180	GOPALPUR	गोपालपुर	\N	t
181	2	22	181	KARSOG	करसोग	\N	t
182	2	22	182	MANDI SADAR	मंडी सदर	\N	t
183	2	22	183	SERAJ	सेराज	\N	t
184	2	22	184	SUNDARNAGAR	सुंदरनगर	\N	t
185	2	23	185	BASANTPUR	बसंतपुर	\N	t
186	2	23	186	CHAUHARA	चौहारा	\N	t
187	2	23	187	CHAUPAL	चौपाल	\N	t
188	2	23	188	JUBBAL	जुब्बल	\N	t
189	2	23	189	MASHOBRA	मशोबरा	\N	t
190	2	23	190	NARKANDA	नारकंडा	\N	t
191	2	23	191	RAMPUR	रामपुर	\N	t
192	2	23	192	ROHRU	रोहड़ू	\N	t
193	2	23	193	THEOG	ठियोग	\N	t
194	2	24	194	NAHAN	नाहन	\N	t
195	2	24	195	PACHHAD	पच्छाद	\N	t
196	2	24	196	PAONTA SAHIB	पांवटा साहिब	\N	t
197	2	24	197	RAJGARH	राजगढ़	\N	t
198	2	24	198	SANGRAH	संगड़ाह	\N	t
199	2	24	199	SHILLAI	शिलाई	\N	t
200	2	25	200	DHARAMPUR	धर्मपुर	\N	t
201	2	25	201	KANDAGHAT	कंडाघाट	\N	t
202	2	25	202	KUNIHAR	कुनिहार	\N	t
203	2	25	203	NALAGARH	नालागढ़	\N	t
204	2	25	204	SOLAN	एक प्रकार का हंस	\N	t
205	2	26	205	AMB	एएमबी	\N	t
206	2	26	206	BANGANA	बंगाणा	\N	t
207	2	26	207	GAGRET	गगरेट	\N	t
208	2	26	208	HAROLI	हरोली	\N	t
209	2	26	209	UNA	ऊना	\N	t
210	3	27	210	AJNALA	अजनाला	\N	t
211	3	609	211	BHIKHI WIND-13	भीखी पवन-13	\N	t
212	3	27	212	CHOGAWAN	चोगावां	\N	t
213	3	609	213	CHOHLA SAHIB-8	चोहला साहिब-8	\N	t
214	3	609	214	GANDIWIND-9	गांडीविंड-9	\N	t
215	3	27	215	HARSHE CHHINA	हर्षे छीना	\N	t
216	3	27	216	JANDIALA GURU	जंडियाला गुरु	\N	t
217	3	609	217	KHADUR-SAHIB-10	खडूर-साहिब-10	\N	t
218	3	27	218	MAJITHA	मजीठा	\N	t
219	3	609	219	NAUSHEHRA PANNUAN-11	नौशहरा पन्नूआं-11	\N	t
220	3	609	220	PATTI-14	पट्टी-14	\N	t
221	3	27	221	RAYYA	रय्या	\N	t
222	3	609	222	TARN TARAN-12	तरनतारन-12	\N	t
223	3	27	223	TARSIKKA	तरसिका	\N	t
224	3	609	224	VALTOHA-15	वल्टोहा-15	\N	t
225	3	27	225	VERKA	वेरका	\N	t
226	3	28	226	BATHINDA	बठिंडा	\N	t
227	3	28	227	BHAGTA BHAIKA	भगत भाईका	\N	t
228	3	28	228	MAUR	मौर	\N	t
229	3	28	229	NATHANA	नथाना	\N	t
230	3	28	230	PHUL	फूल	\N	t
231	3	28	231	RAMPURA	रामपुरा	\N	t
232	3	28	232	SANGAT	संगत	\N	t
233	3	28	233	TALWANDI SABO	तलवंडी साबो	\N	t
234	3	29	234	FARIDKOT	फरीदकोट	\N	t
235	3	29	235	KOT KAPURA	कोट कपूरा	\N	t
236	3	30	236	AMLOH	अमलोह	\N	t
237	3	30	237	BASSI PATHANA	बस्सी पठाना	\N	t
238	3	30	238	KHAMANO	खमाणो	\N	t
239	3	30	239	KHERA	खेड़ा	\N	t
240	3	30	240	SIRHIND	सरहिंद	\N	t
241	3	651	241	ABOHAR	अबोहर	ਅਬੋਹਰ	t
242	3	651	242	FAZILKA	फाजिल्का	ਫਾਜਿਲਕਾ	t
243	3	31	243	FIROZPUR	फिरोजपुर	\N	t
244	3	31	244	GHALL KHURD	ग़ाल ख़ुर्द	\N	t
245	3	31	245	GURU HAR SAHAI	गुरु हर सहाय	\N	t
246	3	651	246	JALALABAD	जलालाबाद	ਜਲਾਲਾਬਾਦ	t
247	3	651	247	KHUIAN SARWAR	खुइयां सरवर	ਖੂਹੀਆ ਸਰਵਰ	t
248	3	31	248	MAKHU	मक्खू	\N	t
249	3	31	249	MAMDOT	मैमडॉट	\N	t
250	3	31	250	ZIRA	ज़ीरा	\N	t
251	3	662	251	BAMIAL	बामियाल	\N	t
252	3	32	252	BATALA	बटाला	\N	t
253	3	32	253	DERA BABA NANAK	डेरा बाबा नानक	\N	t
254	3	32	254	DHARIWAL	धारीवाल	\N	t
255	3	662	255	DHARKALAN	धारकलां	\N	t
256	3	32	256	DINANAGAR	दीनानगर	\N	t
257	3	32	257	DORANGLA	दोरांगला	\N	t
258	3	32	258	FATEHGARH CHURIAN	फतेहगढ़ चूड़ियां	\N	t
259	3	32	259	GURDASPUR	गुरदासपुर	\N	t
260	3	32	260	KAHNUWAN	काहनूवान	\N	t
261	3	32	261	KALANAUR	कालानौर	\N	t
262	3	662	262	NAROT JAIMAL SINGH	नरोट जयमल सिंह	\N	t
263	3	662	263	PATHANKOT	पठानकोट	\N	t
264	3	32	264	QADIAN	क़दियन	\N	t
265	3	32	265	SRI HARGOBINDPUR	श्री हरगोबिंदपुर	\N	t
266	3	662	266	SUJANPUR	सुजानपुर	\N	t
267	3	33	267	BHUNGA	भूंगा	\N	t
268	3	33	268	DASUYA	दसुया	\N	t
269	3	33	269	GARHSHANKAR	Garhshankar	\N	t
270	3	33	270	HAJIPUR	हाजीपुर	\N	t
271	3	33	271	HOSHIARPUR-I	होशियारपुर-I	\N	t
272	3	33	272	HOSHIARPUR-II	होशियारपुर-II	\N	t
273	3	33	273	MAHILPUR	माहिलपुर	\N	t
274	3	33	274	MUKERIAN	मुकेरियां	\N	t
275	3	33	275	TALWARA	तलवाड़ा	\N	t
276	3	33	276	TANDA	टांडा	\N	t
277	3	34	277	ADAMPUR	आदमपुर	\N	t
278	3	34	278	BHOGPUR	भोगपुर	\N	t
279	3	34	279	JALANDHAR - WEST	जालंधर - पश्चिम	\N	t
280	3	34	280	JALANDHAR-EAST	जालंधर-ईस्ट	\N	t
281	3	34	281	LOHIAN	लोहियां	\N	t
282	3	34	282	NAKODAR	नकोदर	\N	t
283	3	34	283	NURMAHAL	नूरमहल	\N	t
284	3	34	284	PHILLAUR	फिल्लौर	\N	t
285	3	34	285	RURKA KALAN	रुरका कलां	\N	t
286	3	34	286	SHAHKOT	शाहकोट	\N	t
287	3	35	287	DHILWAN	ढिलवां	\N	t
288	3	35	288	KAPURTHALA	कपूरथला	\N	t
289	3	35	289	NADALA	नडाला	\N	t
290	3	35	290	PHAGWARA	फगवाड़ा	\N	t
291	3	35	291	SULTANPUR LODHI	सुल्तानपुर लोधी	\N	t
292	3	36	292	DEHLON	डेहलों	\N	t
293	3	36	293	DORAHA	दोराहा	\N	t
294	3	36	294	JAGRAON	जगराओं	\N	t
295	3	36	295	KHANNA	खन्ना	\N	t
296	3	36	296	LUDHIANA-1	लुधियाना-1	\N	t
297	3	36	297	LUDHIANA-2	लुधियाना-2	\N	t
298	3	36	298	MACHHIWARA	Machhiwara	\N	t
299	3	36	299	PAKHOWAL	पक्खोवाल	\N	t
300	3	36	300	RAIKOT	रायकोट	\N	t
301	3	36	301	SAMRALA	समराला	\N	t
302	3	36	302	SIDHWAN BET	सिधवां बेट	\N	t
303	3	36	303	SUDHAR	सुधार	\N	t
304	3	37	304	BHIKHI	भीखी	\N	t
305	3	37	305	BUDHLADA	बुढलाडा	\N	t
306	3	37	306	JHUNIR	झुनीर	\N	t
307	3	37	307	MANSA	मानसा	\N	t
308	3	37	308	SARDULGARH	सरदूलगढ़	\N	t
309	3	38	309	BAGHAPURANA	बाघपुराना	\N	t
310	3	38	310	KOT-ISE-KHAN	KOT-आईएसई-KHAN	\N	t
311	3	38	311	MOGA-I	मोगा-I	\N	t
312	3	38	312	MOGA-II	MOGA-II	\N	t
313	3	38	313	NIHAL SINGH WALA	निहाल सिंह वाला	\N	t
314	3	39	314	GIDDERBAHA	गिद्दड़बाहा	\N	t
315	3	39	315	LAMBI	लैम्बी	\N	t
316	3	39	316	MALOUT	मलोट	\N	t
317	3	39	317	MUKTSAR	मुक्तसर	\N	t
318	3	40	318	AUR	मैं और	\N	t
319	3	40	319	BALACHAUR	बलाचौर	\N	t
320	3	40	320	BANGA	बंगा	\N	t
321	3	40	321	NAWANSHAHR	नवांशहर	\N	t
322	3	40	322	SAROYA	सरोया	\N	t
323	3	41	323	BHUNER HERI	भुनेर हेरी	\N	t
324	3	608	324	DERA BASSI	डेरा बस्सी	\N	t
325	3	41	325	GHANAUR	घनौर	\N	t
326	3	41	326	NABHA	नाभा	\N	t
327	3	41	327	PATIALA	पटियाला	\N	t
328	3	41	328	PATRAN	पाट्रान	\N	t
329	3	41	329	RAJPURA	राजपुरा	\N	t
330	3	41	330	SAMANA	समाना	\N	t
331	3	41	331	SANOUR	सनौर	\N	t
332	3	42	332	ANANDPUR SAHIB	आनंदपुर साहिब	ਅਨੰਦਪੁਰ ਸਾਹਿਬ	t
333	3	42	333	CHAMKAUR SAHIB	चमकौर साहिब	ਚਮਕੌਰ ਸਾਹਿਬ	t
334	3	608	334	KHARAR	खरड़	\N	t
335	3	608	335	MAJRI	माजरी	\N	t
336	3	42	336	MORINDA	मोरिंडा	ਮੋਰਿੰਡਾ	t
337	3	42	337	NURPUR BEDI	नूरपुर बेदी	ਨੂਰਪੁਰਬੇਦੀ	t
338	3	42	338	RUPNAGAR	रूपनगर	ਰੂਪਨਗਰ	t
339	3	737	339	Malerkotla H	मालेरकोटला एच	\N	t
340	3	43	340	ANDANA	अंडना	\N	t
341	3	605	341	BARNALA	बरनाला	\N	t
342	3	43	342	BHAWANI GARH	भवानी गढ़	\N	t
343	3	43	343	DHURI	धुरी	\N	t
344	3	43	344	LEHRAGAGA	लहरागागा	\N	t
345	3	737	345	Amargarh	अमरगढ़	\N	t
346	3	605	346	MEHAL KALAN	मेहल कलां	\N	t
347	3	43	347	SANGRUR	Sangrur	\N	t
348	3	605	348	SEHNA	सेहना	\N	t
349	3	43	349	SHERPUR	शेरपुर	\N	t
350	3	43	350	SUNAM	सुनाम	\N	t
351	4	44	351	CHANDIGARH	चंडीगढ़	\N	t
352	5	45	352	BHAISIYA CHHANA	भैसिया छाना	\N	t
353	5	45	353	BHIKIYASAIN	भिकियासैंण	\N	t
354	5	45	354	CHAUKHUTIYA	चौखुटिया	\N	t
355	5	45	355	DHAULADEVI	धौलादेवी	\N	t
356	5	45	356	DWARAHAT	द्वारहाट	\N	t
357	5	45	357	HAWALBAG	हवालबाग	\N	t
358	5	45	358	LAMGARA	लमगड़ा	\N	t
359	5	45	359	SULT	SULT	\N	t
360	5	45	360	SYALDEY	स्याल्दे	\N	t
361	5	45	361	TAKULA	ताकुला	\N	t
362	5	45	362	TARIKHET	ताड़ीखेत	\N	t
363	5	46	363	BAGESHWAR	बागेश्वर	\N	t
364	5	46	364	GARUR	गरूर	\N	t
365	5	46	365	KAPKOTE	कपकोट	\N	t
366	5	47	366	DASHOLI	दशोली	\N	t
367	5	47	367	DEWAL	देवल	\N	t
368	5	47	368	GAIRSAIN	गैरसैण	\N	t
369	5	47	369	GHAT	घाट	\N	t
370	5	47	370	JOSHIMATH	जोशीमठ	\N	t
371	5	47	371	KARNAPRAYAG	कर्णप्रयाग	\N	t
372	5	47	372	NARAYANBAGAR	नारायणबगड़	\N	t
373	5	47	373	POKHARI	पोखरी	\N	t
374	5	47	374	THARALI	थराली	\N	t
375	5	48	375	BARAKOT	बाराकोट	\N	t
376	5	48	376	CHAMPAWAT	चम्पावत	\N	t
377	5	48	377	LOHAGHAT	लोहाघाट	\N	t
378	5	48	378	PATI	पति	\N	t
379	5	49	379	CHAKRATA	चकराता	\N	t
380	5	49	380	DOIWALA	डोईवाला	\N	t
381	5	49	381	KALSI	कलसी	\N	t
382	5	49	382	RAIPUR	रायपुर	\N	t
383	5	49	383	SAHASPUR	सहसपुर	\N	t
384	5	49	384	VIKASNAGAR	विकासनगर	\N	t
385	5	50	385	BAHADRABAD	बहादराबाद	\N	t
386	5	50	386	BHAGWANPUR	भगवानपुर	\N	t
387	5	50	387	KHANPUR	खानपुर	\N	t
388	5	50	388	LAKSAR	लक्सर	\N	t
389	5	50	389	NARSAN	नारसन	\N	t
390	5	50	390	ROORKEE	रुड़की	\N	t
391	5	51	391	BETALGHAT	बेतालघाट	\N	t
392	5	51	392	BHIMTAL	भीमताल	\N	t
393	5	51	393	DHARI	धरी	\N	t
394	5	51	394	HALDWANI	Haldwani	\N	t
395	5	51	395	KOTABAG	कोटाबाग	\N	t
396	5	51	396	OKHALKANDA	ओखलकांडा	\N	t
397	5	51	397	RAMGARH	रामगढ़	\N	t
398	5	51	398	RAMNAGAR	रामनगर	\N	t
399	5	52	399	BIRONKHAL	बीरोंखाल	\N	t
400	5	52	400	DUGGADA	दुगड्डा	\N	t
401	5	52	401	DWARIKHAL	द्वारीखाल	\N	t
402	5	52	402	EKESHWAR	एकेश्वर	\N	t
403	5	52	403	KALJIKHAL	कल्जीखाल	\N	t
404	5	52	404	KHIRSU	खिर्सू	\N	t
405	5	52	405	KOT	कोट	\N	t
406	5	52	406	NAINIDANDA	नैनीडांडा	\N	t
407	5	52	407	PABAU	पाबौ	\N	t
408	5	52	408	PAURI	पौडी	\N	t
409	5	52	409	POKHRA	पोखरा	\N	t
410	5	52	410	RIKHNIKHAL	रिखणीखाल	\N	t
411	5	52	411	THALISAIN	थलीसैंण	\N	t
412	5	52	412	YAMKESHWAR	यमकेश्वर	\N	t
413	5	52	413	ZAHRIKHAL	जहरीखाल	\N	t
414	5	53	414	BERINAG	बेरीनाग	\N	t
415	5	53	415	DHARCHULA	धारचूला	\N	t
416	5	53	416	DIDIHAT	डीडीहाट	\N	t
417	5	53	417	GANGOLIHAT	गंगोलीहाट	\N	t
418	5	53	418	KANALICHINA	कनालीछीना	\N	t
419	5	53	419	MUNAKOT	मूनाकोट	\N	t
420	5	53	420	MUNSYARI	मुनस्यारी	\N	t
421	5	53	421	PITHORAGARH	पिथोरागढ़	\N	t
422	5	54	422	AUGUSTMUNI	ऑगस्टमुनि	\N	t
423	5	54	423	JAKHOLI	जखोली	\N	t
424	5	54	424	UKHIMATH	उखीमठ	\N	t
425	5	55	425	BHILANGNA	भिलंगना	\N	t
426	5	55	426	CHAMBA	चंबा	\N	t
427	5	55	427	DEOPRAYAG	देवप्रयाग	\N	t
428	5	55	428	JAKHNIDHAR	जाखणीधार	\N	t
429	5	55	429	JAUNPUR	जौनपुर	\N	t
430	5	55	430	KIRTINAGAR	कीर्तिनगर	\N	t
431	5	55	431	NARENDRA NAGAR	नरेंद्र नगर	\N	t
432	5	55	432	PRATAPNAGAR	प्रतापनगर	\N	t
433	5	55	433	THAULDHAR	थौलधार	\N	t
434	5	56	434	BAJPUR	बाजपुर	\N	t
435	5	56	435	GADARPUR	गदरपुर	\N	t
436	5	56	436	JASPUR	जसपुर	\N	t
437	5	56	437	KASHIPUR	काशीपुर	\N	t
438	5	56	438	KHATIMA	खटीमा	\N	t
439	5	56	439	RUDRAPUR	रुद्रपुर	\N	t
440	5	56	440	SITARGANJ	सितारगंज	\N	t
441	5	57	441	BHATWARI	भटवारी	\N	t
442	5	57	442	CHINYALISAUR	चिन्यालीसौड़	\N	t
443	5	57	443	DUNDA	डुंडा	\N	t
444	5	57	444	MORI	मोरी	\N	t
445	5	57	445	NAUGAON	नौगांव	\N	t
446	5	57	446	PUROLA	पुरोला	\N	t
447	6	58	447	AMBALA-I	अम्बाला-I	\N	t
448	6	58	448	AMBALA-II	अम्बाला-II	\N	t
449	6	58	449	BARARA	बराड़ा	\N	t
450	6	58	450	NARAINGARH	नारायणगढ़	\N	t
451	6	58	451	SAHA	साहा	\N	t
452	6	58	452	SHAHZADPUR	शहजादपुर	\N	t
453	6	701	453	BADHRA	बाढड़ा	\N	t
454	6	59	454	BAWANI KHERA	बवानी खेड़ा	\N	t
455	6	59	455	BEHAL	बहल	\N	t
456	6	59	456	BHIWANI	भिवानी	\N	t
459	6	59	459	KAIRU	कैरू	\N	t
460	6	59	460	LOHARU	लोहारू	\N	t
461	6	59	461	SIWANI	सिवानी	\N	t
462	6	59	462	TOSHAM	तोशाम	\N	t
463	6	60	463	BALLABGARH	बल्लभगढ़	\N	t
464	6	60	464	FARIDABAD	फरीदाबाद	\N	t
465	6	619	465	HASSANPUR	हसनपुर	\N	t
466	6	619	466	HATHIN	हथीन	\N	t
467	6	619	467	HODAL	होडल	\N	t
468	6	619	468	PALWAL	पलवल	\N	t
469	6	61	469	BHATTU KALAN	भट्टूकलां	\N	t
470	6	61	470	BHUNA	भूना	\N	t
471	6	61	471	FATEHABAD	फ़तेहाबाद	\N	t
472	6	61	472	JAKHAL	जाखल	\N	t
473	6	61	473	RATIA	रतिया	\N	t
474	6	61	474	TOHANA	टोहाना	\N	t
475	6	62	475	FARRUKH NAGAR	फर्रुखनगर	\N	t
476	6	604	476	FEROZEPUR JHIRKA	फिरोजपुर झिरका	\N	t
477	6	62	477	GURGAON	गुडगाँव	\N	t
478	6	604	478	NAGINA	नगीना	\N	t
479	6	604	479	NUH	नूह	\N	t
480	6	62	480	PATAUDI	पटौदी	\N	t
481	6	604	481	PUNAHANA	पुनहाना	\N	t
482	6	62	482	SOHNA	सोहना	\N	t
483	6	604	483	TAORU	तावडू	\N	t
484	6	63	484	ADAMPUR	आदमपुर	\N	t
485	6	63	485	AGROHA	अग्रोहा	\N	t
486	6	63	486	BARWALA	बरवाला	\N	t
487	6	63	487	HANSI-I	हांसी-I	\N	t
488	6	63	488	HANSI-II	हांसी-II	\N	t
489	6	63	489	HISAR-I	HISAR-I	\N	t
490	6	63	490	HISAR-II	HISAR-II	\N	t
491	6	63	491	NARNAUND	नारनौंद	\N	t
492	6	63	492	UKLANA	उकलाना	\N	t
493	6	64	493	BAHADURGARH	बहादुरगढ़	\N	t
494	6	64	494	BERI	बेरी	\N	t
495	6	64	495	JHAJJAR	झज्जर	\N	t
496	6	64	496	MATANNAIL	मटैनेल	\N	t
497	6	64	497	SALHAWAS	साल्हावास	\N	t
498	6	65	498	ALEWA	अलेवा	\N	t
499	6	65	499	JIND	जींद	\N	t
500	6	65	500	JULANA	जुलाना	\N	t
501	6	65	501	NARWANA	नरवाना	\N	t
502	6	65	502	PILLUKHERA	पिल्लूखेड़ा	\N	t
503	6	65	503	SAFIDON	सफीदों	\N	t
504	6	65	504	UCHANA	उचाना	\N	t
505	6	66	505	GUHLA	गुहला	\N	t
506	6	66	506	KAITHAL	कैथल	\N	t
507	6	66	507	KALAYAT	कलायत	\N	t
508	6	66	508	PUNDRI	पूंडरी	\N	t
509	6	66	509	RAJOUND	राजौंद	\N	t
510	6	66	510	SIWAN	सिवान	\N	t
511	6	67	511	ASSANDH	असंध	\N	t
512	6	67	512	GHARAUNDA (PART)	घरौंडा (भाग)	\N	t
513	6	67	513	INDRI	इंद्री	\N	t
514	6	67	514	KARNAL	करनाल	\N	t
515	6	67	515	NILOKHERI	नीलोखेड़ी	\N	t
516	6	67	516	NISSING	निसिंग	\N	t
517	6	68	517	BABAIN	बाबैन	\N	t
518	6	68	518	LADWA	लाडवा	\N	t
519	6	68	519	PEHOWA	पेहोवा	\N	t
520	6	68	520	SHAHBAD	शाहबाद	\N	t
521	6	68	521	THANESAR	थानेसर	\N	t
522	6	69	522	ATELI NANGAL	अटेली नांगल	\N	t
523	6	69	523	KANINA	कनीना	\N	t
524	6	69	524	MAHENDRAGARH	महेंद्रगढ़	\N	t
525	6	69	525	NANGAL CHAUDHRY	नांगल चौधरी	\N	t
526	6	69	526	NARNAUL	नारनौल	\N	t
527	6	70	527	BARWALA	बरवाला	\N	t
528	6	70	528	MORNI	मोरनी	\N	t
529	6	70	529	PINJORE	पिंजौर	\N	t
530	6	70	530	RAIPUR RANI	रायपुररानी	\N	t
531	6	71	531	BAPOLI	बापौली	\N	t
532	6	71	532	ISRANA	इसराना	\N	t
533	6	71	533	MADLAUDA	मदलौदा	\N	t
534	6	71	534	PANIPAT	पानीपत	\N	t
535	6	71	535	SAMALKHA	समालखा	\N	t
536	6	72	536	BAWAL	बावल	\N	t
537	6	72	537	JATUSANA	जाटूसाना	\N	t
538	6	72	538	KHOL AT REWARI	रेवाडी में खोलो	\N	t
539	6	72	539	NAHAR	नाहर	\N	t
540	6	72	540	REWARI	रेवाड़ी	\N	t
541	6	73	541	KALANAUR	कालानौर	\N	t
542	6	73	542	LAKHAN MAJRA	लाखन माजरा	\N	t
543	6	73	543	MAHAM	महम	\N	t
544	6	73	544	ROHTAK	रोहतक	\N	t
545	6	73	545	SAMPLA	सांपला	\N	t
546	6	74	546	BARAGUDHA	बड़ागुढ़ा	\N	t
547	6	74	547	DABWALI	डबवाली	\N	t
548	6	74	548	ELLENABAD	ऐलनाबाद	\N	t
549	6	74	549	NATHUSARI CHOPTA	नाथूसरी चोपटा	\N	t
550	6	74	550	ODHAN	ओढ़न	\N	t
551	6	74	551	RANIA	रनिया	\N	t
552	6	74	552	SIRSA	सिरसा	\N	t
553	6	75	553	GANAUR	गनौर	\N	t
554	6	75	554	GOHANA	गोहाना	\N	t
555	6	75	555	KATHURA	कथूरा	\N	t
556	6	75	556	KHARKHODA	खरखोदा	\N	t
557	6	75	557	MUNDLANA	मुंडलाना	\N	t
558	6	75	558	RAI	राय	\N	t
559	6	75	559	SONIPAT	सोनीपत	\N	t
560	6	76	560	BILASPUR	बिलासपुर	\N	t
561	6	76	561	CHHACHHRAULI	Chhachhrauli	\N	t
562	6	76	562	JAGADHRI	जगाधरी	\N	t
563	6	76	563	SARASWATI NAGAR	सरस्वती नगर	\N	t
564	6	76	564	RADAUR	रादौर	\N	t
565	6	76	565	SADAURA (PART)	साढौरा (भाग)	\N	t
566	8	86	566	ARAIN	अरेन	\N	t
567	8	86	567	BHINAY	भिनाय	\N	t
568	8	86	568	JAWAJA	जवाजा	\N	t
569	8	86	569	KEKRI	केकड़ी	\N	t
570	8	86	570	Kishangarh SILORA	किशनगढ़ सिलोरा	\N	t
571	8	86	571	MASOODA	मसूदा	\N	t
572	8	86	572	PISANGAN	पीसांगन	\N	t
573	8	86	573	SRINAGAR	श्रीनगर	\N	t
574	8	87	574	BANSUR	बानसूर	\N	t
575	8	87	575	BEHROR	बहरोड़	\N	t
576	8	87	576	KATHUMAR	कठूमर	\N	t
577	8	87	577	KISHANGARH BAS	किशनगढ़ बास	\N	t
578	8	87	578	KOTKASIM	कोट कासिम	\N	t
579	8	87	579	LAXMANGARH	लक्ष्मणगढ़	\N	t
580	8	87	580	MANDAWAR	मण्डावर	\N	t
581	8	87	581	NEEMRANA	नीमराना	\N	t
582	8	87	582	RAJGARH	राजगढ़	\N	t
583	8	87	583	RAMGARH	रामगढ़	\N	t
584	8	87	584	RENI	रेनी	\N	t
585	8	87	585	THANAGAZI	थानागाजी	\N	t
586	8	87	586	TIJARA	तिजारा	\N	t
587	8	87	587	UMREN	उमरेन	\N	t
588	8	88	588	ANANDPURI	आनंदपुरी	\N	t
589	8	88	589	BAGIDORA	बागीदौरा	\N	t
590	8	88	590	BANSWARA	बांसवाड़ा	\N	t
591	8	88	591	GARHI	गढ़ी	\N	t
592	8	88	592	GHATOL	घाटोल	\N	t
593	8	88	593	KUSHALGARH	कुशलगढ़	\N	t
594	8	629	594	PEEPAL KHOONT	पीपल खूंट	\N	t
595	8	88	595	SAJJANGARH	सज्जनगढ़	\N	t
596	8	89	596	ANTA	अंता	\N	t
597	8	89	597	ATRU	एटीआरयू	\N	t
598	8	89	598	BARAN (FULL)	बारां (पूर्ण)	\N	t
599	8	89	599	CHHABRA	छाबड़ा	\N	t
600	8	89	600	CHHIPABAROD	छीपाबड़ौद	\N	t
601	8	89	601	KISHANGANJ	किशनगंज	\N	t
602	8	89	602	SHAHBAD	शाहबाद	\N	t
603	8	90	603	BALTORA	बलतोरा	\N	t
604	8	90	604	BARMER	बाड़मेर	\N	t
605	8	90	605	BAYTOO	बायतू	\N	t
606	8	90	606	CHOHTAN	चौहटन	\N	t
607	8	90	607	DHORIMANNA	धोरीमन्ना	\N	t
608	8	90	608	SHEO	शीओ	\N	t
609	8	90	609	SINDHARI	सिणधरी	\N	t
610	8	90	610	SIWANA	सिवाना	\N	t
611	8	91	611	BAYANA	बयाना	\N	t
612	8	91	612	DEEG	डीग	\N	t
613	8	91	613	KAMAN	कमान	\N	t
614	8	91	614	KUMHER	कुम्हेर	\N	t
615	8	91	615	NADBAI	नदबई	\N	t
616	8	91	616	NAGAR PAHARI	नगर पहाड़ी	\N	t
617	8	91	617	RUPBAS	रूपबास	\N	t
618	8	91	618	SEWAR	SEWAR	\N	t
619	8	91	619	WEIR	मेड़	\N	t
620	8	92	620	ASIND	आसीन्द	\N	t
621	8	92	621	BANERA	बनेड़ा	\N	t
622	8	92	622	HURDA	हुर्दा	\N	t
623	8	92	623	JAHAZPUR	जहाजपुर	\N	t
624	8	92	624	KOTRI	कोटड़ी	\N	t
625	8	92	625	MANDAL	मंडल	\N	t
626	8	92	626	MANDALGARH	मांडलगढ़	\N	t
627	8	92	627	RAIPUR	रायपुर	\N	t
628	8	92	628	SAHARA	सहारा	\N	t
629	8	92	629	SHAHPURA	शाहपुरा	\N	t
630	8	92	630	SUWANA	सुवाणा	\N	t
631	8	93	631	BIKANER	बीकानेर	\N	t
632	8	93	632	KOLAYAT	कोलायत	\N	t
633	8	93	633	LUNKARANSAR	लूणकरणसर	\N	t
634	8	93	634	NOKHA	नोखा	\N	t
635	8	93	635	SRI DUNGARGARH	श्री डूंगरगढ़	\N	t
636	8	94	636	HINDOLI	हिण्डोली	\N	t
637	8	94	637	KESHORAIPATAN	केशवरायपाटन	\N	t
638	8	94	638	NAINWA	Nainwa	\N	t
639	8	94	639	TALERA	तलेरा	\N	t
640	8	629	640	ARNOD	अरनोद	\N	t
641	8	95	641	BARI SADRI	बड़ी सादड़ी	\N	t
642	8	95	642	BEGUN	शुरू कर दिया	\N	t
643	8	95	643	BHADESAR	भदेसर	\N	t
644	8	95	644	BHAINSRORGARH	भैंसरोडगढ़	\N	t
645	8	95	645	BHOPALSAGAR	भोपालसागर	\N	t
646	8	629	646	CHHOTI SADRI	छोटी सादड़ी	\N	t
647	8	95	647	CHITTORGARH	चित्तौड़गढ़	CHITTAURGARH	t
648	8	95	648	DUNGLA	डूंगला	\N	t
649	8	95	649	GANGRAR	गंगरार	\N	t
650	8	95	650	KAPASAN	कपासन	\N	t
651	8	95	651	NIMBAHERA	निंबाहेङा	\N	t
652	8	629	652	PRATAPGARH	प्रतापगढ़	\N	t
653	8	95	653	RASHMI	रश्मि	\N	t
654	8	96	654	CHURU	चुरू	\N	t
655	8	96	655	RAJGARH	राजगढ़	\N	t
656	8	96	656	RATANGARH	रतनगढ़	\N	t
657	8	96	657	SARDARSHAHAR	सरदार शहर	\N	t
658	8	96	658	SUJANGARH	सुजानगढ़	\N	t
659	8	96	659	TARANAGAR	तारानगर	\N	t
660	8	97	660	BANDIKUI	बांदीकुई	\N	t
661	8	97	661	DAUSA	दौसा	\N	t
662	8	97	662	LALSOT	लालसोट	\N	t
663	8	97	663	MAHWA	Manhwa	\N	t
664	8	97	664	SIKRAI	सिकराय	\N	t
665	8	98	665	BARI	बारी	\N	t
666	8	98	666	BASERI	बासेड़ी	\N	t
667	8	98	667	DHAULPUR	धौलपुर	\N	t
668	8	98	668	RAJAKHERA	राजाखेड़ा	\N	t
669	8	99	669	ASPUR	आसपुर	\N	t
670	8	99	670	BICHIWARA	बिछीवाड़ा	\N	t
671	8	99	671	DUNGARPUR	डूंगरपुर	\N	t
672	8	99	672	SAGWARA	सागवाड़ा	\N	t
673	8	99	673	SIMALWARA	सीमलवाड़ा	\N	t
674	8	100	674	ANUPGARH	अनुपगढ़	\N	t
675	8	100	675	GANGANAGAR	गंगानगर	\N	t
676	8	100	676	KARANPUR	करणपुर	\N	t
677	8	100	677	PADAMPUR	पदमपुर	\N	t
678	8	100	678	RAISINGHNAGAR	रायसिंह नगर	\N	t
679	8	100	679	SADULSHAHAR	Sadulshahar	\N	t
680	8	100	680	SURATGARH	सूरतगढ़	\N	t
681	8	101	681	BHADRA	भद्र	\N	t
682	8	101	682	HANUMANGARH	हनुमानगढ़	\N	t
683	8	101	683	NOHAR	नोहर	\N	t
684	8	102	684	AMBER	एम्बर	\N	t
685	8	102	685	BASSI	बस्सी	\N	t
686	8	102	686	CHAKSU	चाकसू	\N	t
687	8	102	687	DUDU	डूडू	\N	t
688	8	102	688	GOVINDGARH	गोविन्दगढ़	\N	t
689	8	102	689	JAMWA RAMGARH	जमवा रामगढ़	\N	t
690	8	102	690	JHOTWARA	झोटवाड़ा	\N	t
691	8	102	691	KOTPUTLI	कोटपुतली	\N	t
692	8	102	692	PHAGI	फागी	\N	t
693	8	102	693	SAMBHAR	सांभर	\N	t
694	8	102	694	SANGANER	सांगानेर	\N	t
695	8	102	695	SHAHPURA	शाहपुरा	\N	t
696	8	102	696	VIRATNAGAR	विराटनगर	\N	t
697	8	103	697	JAISALMER	जैसलमेर	\N	t
698	8	103	698	SAM	सैम	\N	t
699	8	103	699	SANKRA	सांकरा	\N	t
701	8	104	701	BHINMAL	भीनमाल	\N	t
702	8	104	702	JALORE	जालौर	\N	t
703	8	104	703	JASWANTPURA	जसवन्तपुरा	\N	t
704	8	104	704	RANIWARA	रानीवाड़ा	\N	t
705	8	104	705	SANCHORE	सांचोर	\N	t
706	8	104	706	SAYLA	सायला	\N	t
707	8	105	707	BAKANI	बकानी	\N	t
708	8	105	708	DAG	बड़ा तमंचा	\N	t
709	8	105	709	JHALRAPATAN	झालरापाटन	\N	t
710	8	105	710	KHANPUR	खानपुर	\N	t
711	8	105	711	MANOHARTHANA	मनोहरथाना	\N	t
712	8	105	712	PIRAWA (SUNEL)	पिरावा (सुनेल)	\N	t
713	8	106	713	ALSISAR	अलसीसर	\N	t
714	8	106	714	BUHANA	बुहाना	\N	t
715	8	106	715	CHIRAWA	चिड़ावा	\N	t
716	8	106	716	JHUNJHUNU	झुंझुनूं	\N	t
717	8	106	717	KHETRI	खेतड़ी	\N	t
718	8	106	718	NAWALGARH	नवलगढ़	\N	t
719	8	106	719	SURAJGARH	सूरजगढ़	\N	t
720	8	106	720	UDAIPURWATI	उदयपुरवाटी	\N	t
721	8	107	721	BALESAR	बालेसर	\N	t
722	8	107	722	BAP	बपतिस्मा	\N	t
723	8	107	723	BHOPALGARH	भोपालगढ़	\N	t
724	8	107	724	BILARA	बिलाड़ा	\N	t
725	8	107	725	LUNI	लूनी	\N	t
726	8	107	726	MANDOR	मंडोर	\N	t
727	8	107	727	OSIAN	ओसियान	\N	t
728	8	107	728	PHALODI	फलौदी	\N	t
729	8	107	729	SHERGARH	शेरगढ़	\N	t
730	8	108	730	HINDAUN	हिण्डौन	\N	t
731	8	108	731	KARAULI	करौली	\N	t
732	8	108	732	NADAUTI	नादौती	\N	t
733	8	108	733	SAPOTRA	सपोटरा	\N	t
734	8	108	734	TODABHIM	टोडाभीम	\N	t
735	8	109	735	ITAWA	इटावा	\N	t
736	8	109	736	KHAIRABAD	खैराबाद	\N	t
737	8	109	737	LADPURA	लाडपुरा	\N	t
738	8	109	738	SANGOD	सांगोद	\N	t
739	8	109	739	SULTANPUR	सुल्तानपुर	\N	t
740	8	110	740	DEGANA	डेगाना	\N	t
741	8	110	741	DIDWANA	डीडवाना	\N	t
742	8	110	742	JAYAL	जायल	\N	t
743	8	110	743	KUCHAMAN	कुचामन	\N	t
744	8	110	744	LADNU	लाडनूं	\N	t
745	8	110	745	MAKRANA	मकराना	\N	t
746	8	110	746	MERTA	मेर्टा	\N	t
747	8	110	747	MUNDWA	मूंडवा	\N	t
748	8	110	748	NAGAUR	नागौर	\N	t
749	8	110	749	PARBATSAR	परबतसर	\N	t
750	8	110	750	RIYAN BADI	रियान बड़ी	\N	t
751	8	111	751	BALI	बाली	\N	t
752	8	111	752	DESURI	देसूरी	\N	t
753	8	111	753	JAITARAN	जैतारण	\N	t
754	8	111	754	KHARCHI(MAR.JUN)	खरची(मार्च जून)	\N	t
755	8	111	755	PALI	पाली	\N	t
756	8	111	756	RAIPUR	रायपुर	\N	t
757	8	111	757	RANI STATION	रानी स्टेशन	\N	t
758	8	111	758	ROHAT	रोहत	\N	t
759	8	111	759	SOJAT	सोजत	\N	t
760	8	111	760	SUMERPUR	सुमेरपुर	\N	t
761	8	112	761	AMET	अमेट	\N	t
762	8	112	762	BHIM	भीम	\N	t
763	8	112	763	DEOGARH	देवगढ़	\N	t
764	8	112	764	KHAMNOR	खमनोर	\N	t
765	8	112	765	KUMBHALGARH	कुम्भलगढ़	\N	t
766	8	112	766	RAILMAGRA	रेलमगरा	\N	t
767	8	112	767	RAJSAMAND	राजसमंद	\N	t
768	8	113	768	BAMANWAS	बामनवास	\N	t
769	8	113	769	BONLI	बोनली	\N	t
770	8	113	770	GANGAPUR CITY	गंगापुर सिटी	\N	t
771	8	113	771	KHANDAR	खण्डार	\N	t
772	8	113	772	SAWAI MADHOPUR	सवाई माधोपुर	\N	t
773	8	114	773	DANTA RAMGARH	दांतारामगढ़	\N	t
774	8	114	774	DHOD	धोद	\N	t
775	8	114	775	FATEHPUR	फ़तेहपुर	\N	t
776	8	114	776	KHANDELA	खंडेला	\N	t
777	8	114	777	LACHHMANGARH	लछमनगर	\N	t
778	8	114	778	NEEM KA THANA	नीम का थाना	\N	t
779	8	114	779	PIPRALI	पिपराली	\N	t
780	8	114	780	SRI MADHOPUR	श्रीमाधोपुर	\N	t
781	8	115	781	ABU ROAD	आबू रोड	\N	t
782	8	115	782	PINDWARA	पिंडवाड़ा	\N	t
783	8	115	783	REODAR	रेओदर	\N	t
784	8	115	784	SHEOGANJ	श्योगंज	\N	t
785	8	115	785	SIROHI	सिरोही	\N	t
786	8	116	786	DEOLI	देवली	\N	t
787	8	116	787	MALPURA	मालपुरा	\N	t
788	8	116	788	NEWAI	निवाई	\N	t
789	8	116	789	TODARAISINGH	टोडारायसिंह	\N	t
790	8	116	790	TONK	टोंक	\N	t
791	8	116	791	UNIARA	उनियारा	\N	t
792	8	117	792	BARGAON	बड़ागांव	\N	t
793	8	117	793	BHINDER	भींडर	\N	t
794	8	629	794	DHARIAWAD	धरियावद	\N	t
795	8	117	795	GIRWA	गिरवा	\N	t
796	8	117	796	GOGUNDA	गोगुंदा	\N	t
797	8	117	797	JHADOL	झाड़ोल	\N	t
798	8	117	798	KHERWARA	खेरवाड़ा	\N	t
799	8	117	799	KOTRA	कोट्रा	\N	t
1095	9	140	1095	TARUN	तरूण	\N	t
800	8	117	800	MAVLI	मावली	\N	t
801	8	117	801	SALUMBAR	सलूम्बर	\N	t
802	8	117	802	SARADA	शारदा	\N	t
803	9	118	803	ACHHNERA	अछनेरा	\N	t
804	9	118	804	AKOLA	अकोला	\N	t
805	9	118	805	BAH	बाह	\N	t
806	9	118	806	BARAULI AHIR	बरौली अहीर	\N	t
807	9	118	807	BICHPURI	बिचपुरी	\N	t
808	9	118	808	ETMADPUR	एतमादपुर	\N	t
809	9	118	809	FATEHABAD	फ़तेहाबाद	\N	t
810	9	118	810	FATEHPUR SIKRI	फ़तेहपुर सीकरी	\N	t
811	9	118	811	JAGNER	जगनेर	\N	t
812	9	118	812	JAITPUR KALAN	जैतपुर कलां	\N	t
813	9	118	813	KHANDAULI	खंदौली	\N	t
814	9	118	814	KHERAGARH	खेरागढ़	\N	t
815	9	118	815	PINAHAT	पिनाहट	\N	t
816	9	118	816	SAIYAN	सैयान	\N	t
817	9	118	817	SHAMSABAD	शमसाबाद	\N	t
818	9	119	818	AKRABAD	अकराबाद	\N	t
819	9	119	819	ATRAULI	अतरौली	\N	t
820	9	119	820	BIJAULI	बिजौली	\N	t
821	9	119	821	CHANDAUS	चंडौस	\N	t
822	9	119	822	DHANIPUR	धनीपुर	\N	t
823	9	119	823	GANGIRI	गंगीरी	\N	t
824	9	119	824	GONDA	गोंडा	\N	t
825	9	119	825	IGLAS	इगलास	\N	t
826	9	119	826	JAWAN SIKANDERPUR	जवान सिकंदरपुर	\N	t
827	9	119	827	KHAIR	खैर	\N	t
828	9	119	828	LODHA	लोढ़ा	\N	t
829	9	119	829	TAPPAL	टप्पल	\N	t
830	9	120	830	BAHADURPUR	बहादुरपुर	\N	t
831	9	120	831	BAHRIA	बहरिया	\N	t
832	9	120	832	CHAKA	चाका	\N	t
833	9	120	833	DHANUPUR	धनुपुर	\N	t
834	9	120	834	HANDIA	हंडिया	\N	t
835	9	120	835	HOLAGARH	होलागढ़	\N	t
836	9	120	836	JASRA	जसरा	\N	t
837	9	120	837	KARCHHANA	करछना	\N	t
838	9	120	838	KAUDHIYARA	कौधियारा	\N	t
839	9	120	839	KAURIHAR	कौड़िहार	\N	t
840	9	120	840	KORAON	कोरॉव	\N	t
841	9	120	841	MANDA	मांडा	\N	t
842	9	120	842	MAUAIMA	मऊआइमा	\N	t
843	9	120	843	MEJA	मेजा	\N	t
844	9	120	844	PHULPUR	फूलपुर	\N	t
845	9	120	845	PRATAPPUR	प्रतापपुर	\N	t
846	9	120	846	SAIDABAD	सैदाबाद	\N	t
847	9	120	847	SHANKARGARH	शंकरगढ़	\N	t
848	9	120	848	SORAON	सोरांव	\N	t
849	9	120	849	URUWAN	उरुवां	\N	t
850	9	121	850	AKBARPUR	अकबरपुर	\N	t
851	9	121	851	BASKHARI	बसखारी	\N	t
852	9	121	852	BHITI	भीटी	\N	t
853	9	121	853	BHIYAWAN	भियावां	\N	t
854	9	121	854	JAHANGIR GANJ	जहांगीरगंज	\N	t
855	9	121	855	JALAL PUR	जलालपुर	\N	t
856	9	121	856	KATEHARI	कटेहरी	\N	t
857	9	121	857	RAM NAGAR	राम नगर	\N	t
858	9	121	858	TANDA	टांडा	\N	t
859	9	122	859	ACHCHALDA	अछल्दा	\N	t
860	9	122	860	AJITMAL	अजीतमल	\N	t
861	9	122	861	AURAIYA	औरैया	\N	t
862	9	122	862	BHAGYANAGAR	भाग्यनगर	\N	t
863	9	122	863	BIDHUNA	बिधूना	\N	t
864	9	122	864	ERWA KATRA	इरवा कटरा	\N	t
865	9	122	865	SAHAR	सहार	\N	t
866	9	123	866	AHIRAULA	अहिरौला	\N	t
867	9	123	867	ATRAULIA	अतरौलिया	\N	t
868	9	123	868	AZMATGARH	अजमतगढ़	\N	t
869	9	123	869	BILARIYAGANJ	बिलरियागंज	\N	t
870	9	123	870	HARAIYA	हरैया	\N	t
871	9	123	871	JAHANAGANJ	जहानागंज	\N	t
872	9	123	872	KOILSA	कोइलसा	\N	t
873	9	123	873	LALGANJ	लालगंज	\N	t
874	9	123	874	MAHRAJGANJ	महराजगंज	\N	t
875	9	123	875	MARTINGANJ	मार्टीनगंज	\N	t
876	9	123	876	MEHNAGAR	मेंहनगर	\N	t
877	9	123	877	MIRZAPUR	मिर्जापुर	\N	t
878	9	123	878	MOHAMMADPUR	मोहम्मदपुर	\N	t
879	9	123	879	PALHANA	पल्हना	\N	t
880	9	123	880	PALHANI	पल्हनी	\N	t
881	9	123	881	PAWAI	पवई	\N	t
882	9	123	882	PHULPUR	फूलपुर	\N	t
883	9	123	883	RANI KI SARAI	रानी की सराय	\N	t
884	9	123	884	SATHIYAON	सठियांव	\N	t
885	9	123	885	TAHBARPUR	तहबरपुर	\N	t
886	9	123	886	TARWA	तरवा	\N	t
887	9	123	887	THEKMA	ठेकमा	\N	t
888	9	124	888	BAGHPAT	बागपत	\N	t
889	9	124	889	BARAUT	बड़ौत	\N	t
890	9	124	890	BINAULI	बिनौली	\N	t
891	9	124	891	CHHAPRAULI	Chhaprauli	\N	t
892	9	124	892	KHEKRA	खेकड़ा	\N	t
893	9	124	893	PILANA	पिलाना	\N	t
894	9	125	894	BALAHA	बलाहा	\N	t
895	9	125	895	CHITAURA	चितौरा	\N	t
896	9	125	896	HUZOORPUR	हुजूरपुर	\N	t
897	9	125	897	JARWAL	जरवल	\N	t
898	9	125	898	KAISARGANJ	कैसरगंज लोक सभा निर्वाचन क्षेत्र	\N	t
899	9	125	899	MAHASI	महसी	\N	t
900	9	125	900	MIHINPURWA	Mihinpurwa	\N	t
901	9	125	901	NAWABGANJ	नवाबगंज	\N	t
902	9	125	902	PHAKHARPUR	फखरपुर	\N	t
903	9	125	903	PAYAGPUR	पयागपुर	PAYAGPUR	t
904	9	125	904	RISIA	रिसिया	\N	t
905	9	125	905	SHIVPUR	शिवपुर	\N	t
906	9	125	906	TEJWAPUR	तेजवापुर	TEJWAPUR	t
907	9	125	907	VISHESHWARGANJ	विशेश्वरगंज	\N	t
908	9	126	908	BAIRIA	बैरिया	\N	t
909	9	126	909	BANSDIH	बांसडीह	\N	t
910	9	126	910	BELHARI	बेलहरी	\N	t
911	9	126	911	BERUARBARI	बेरुआरबारी	\N	t
912	9	126	912	CHILKAHAR	चिलकहर	\N	t
913	9	126	913	DUBHAR	दुबहर	\N	t
914	9	126	914	GARWAR	गरवार	\N	t
915	9	126	915	HANUMANGANJ	हनुमानगंज	\N	t
916	9	126	916	MANIAR	मनियार	\N	t
917	9	126	917	MURLICHHAPRA	मुरलीछपरा	\N	t
918	9	126	918	NAGRA	नगरा	\N	t
919	9	126	919	NAVANAGAR	नवानगर	\N	t
920	9	126	920	PANDAH	पांडा	\N	t
921	9	126	921	RASRA	रसड़ा	\N	t
922	9	126	922	REOTI	रेवती	\N	t
923	9	126	923	SIAR	सायर	\N	t
924	9	126	924	SOHANV	सोहांव	\N	t
925	9	127	925	BALRAMPUR	बलरामपुर	\N	t
926	9	127	926	GAINDAS BUJURG	गैंदास बुजुर्ग	\N	t
927	9	127	927	GAISRI	GAISRI	\N	t
928	9	127	928	HARRIYA SATGHARWA	हररिया सतघरवा	\N	t
929	9	127	929	PACHPEDWA	पचपेड़वा	\N	t
930	9	127	930	REHERA BAZAAR	रेहेरा बाजार	\N	t
931	9	127	931	SHRIDUTTGANJ	श्रीदत्तगंज	\N	t
932	9	127	932	TULSIPUR	तुलसीपुर	\N	t
933	9	127	933	UTRAULA	उतरौला	\N	t
934	9	128	934	BABERU	बबेरू	\N	t
935	9	128	935	BADOKHAR KHURD	बड़ोखरखुर्द	\N	t
936	9	128	936	BISANDA	बिसंडा	\N	t
937	9	128	937	JASPURA	जसपुरा	\N	t
938	9	128	938	KAMASIN	कमासिन	\N	t
939	9	128	939	MAHUVA	महुवा	\N	t
940	9	128	940	NARAINI	नरैनी	\N	t
941	9	128	941	TINDWARI	तिंदवारी	\N	t
942	9	129	942	BANI KODAR	बनीकोडर	\N	t
943	9	129	943	BANKI	बांकी	\N	t
944	9	129	944	DARIYABAD	दरियाबाद	\N	t
945	9	129	945	DEWA	देव	\N	t
946	9	129	946	FATEHPUR	फ़तेहपुर	\N	t
947	9	129	947	HAIDARGARH	हैदरगढ़	\N	t
948	9	129	948	HARAKH	हरख	\N	t
949	9	129	949	MASAULI	मसौली	\N	t
951	9	129	951	NINDAURA	निन्दौरा	\N	t
952	9	129	952	PUREDALAI	पूरेदलाई	\N	t
953	9	129	953	RAMNAGAR	रामनगर	\N	t
954	9	140	954	RUDAULI	रुदौली	\N	t
955	9	129	955	SIDHAUR	सिद्धौर	\N	t
956	9	129	956	SIRAULI GAUSPUR	सिरौलीगौसपुर	\N	t
957	9	129	957	SURATGANJ	सूरतगंज	\N	t
958	9	129	958	TRIVEDIGANJ	त्रिवेदीगंज	\N	t
959	9	130	959	AALAMPUR JAFARABAD	आलमपुर जाफराबाद	\N	t
960	9	130	960	BAHERI	बहेरी	\N	t
961	9	130	961	BHADPURA	भदपुरा	\N	t
962	9	130	962	BHOJIPURA	भोजीपुरा	\N	t
963	9	130	963	BHUTA	भूत	\N	t
964	9	130	964	BITHIRI CHAINPUR	बिथरी चैनपुर	\N	t
965	9	130	965	DAMKHAUDA	दमखौदा	\N	t
966	9	130	966	FARIDPUR	फरीदपुर	\N	t
967	9	130	967	FATEHGANJ WEST	फतेहगंज पश्चिमी	\N	t
968	9	130	968	KYARA	क्यारा	\N	t
969	9	130	969	MAJHGAWAN	मझगवां	\N	t
970	9	130	970	MIRGANJ	मीरगंज	\N	t
971	9	130	971	NAWABGANJ	नवाबगंज	\N	t
972	9	130	972	RAMNAGAR	रामनगर	\N	t
973	9	130	973	SHERGARH	शेरगढ़	\N	t
974	9	131	974	BAHADURPUR	बहादुरपुर	\N	t
975	9	131	975	BANKATI	बनकटी	\N	t
976	9	131	976	BASTI	बस्ती	\N	t
977	9	131	977	DUBAULIYA	दुबौलिया	\N	t
978	9	131	978	GAUR	गौर	\N	t
979	9	131	979	HARRAIYA	हर्रैया	\N	t
980	9	131	980	KAPTANGANJ	कप्तानगंज	\N	t
981	9	131	981	KUDARAHA	कुदरहा	\N	t
982	9	131	982	PARAS RAMPUR	पारस रामपुर	\N	t
983	9	131	983	RAMNAGAR	रामनगर	\N	t
984	9	131	984	RUDAULI	रुदौली	\N	t
985	9	131	985	SALTAUA GOPAL PUR	सल्टौआ गोपाल पुर	\N	t
986	9	131	986	SAU GHAT	साऊ घाट	\N	t
987	9	131	987	VIKRAM JOT	विक्रम जोत	\N	t
988	9	132	988	AFZALGARH	अफजलगढ़	\N	t
989	9	132	989	BUDHANPUR SEOHARA	बुढ़ानपुर स्योहारा	\N	t
990	9	132	990	DHAMPUR	धामपुर	\N	t
991	9	132	991	HALDAUR(KHARI JHALU)	हल्दौर(खरी झालू)	\N	t
992	9	132	992	JALILPUR	जलीलपुर	\N	t
993	9	132	993	KIRATPUR	किरतपुर	\N	t
994	9	132	994	KOTWALI	कोतवाली	\N	t
995	9	132	995	MOHAMMEDPUR DEOMAL	मोहम्मदपुर देवमल	\N	t
996	9	132	996	NAJIBABAD	नजीबाबाद	\N	t
997	9	132	997	NEHTAUR	नहटौर	\N	t
998	9	132	998	NOORPUR	नूरपुर	\N	t
999	9	133	999	AMBIAPUR	अंबियापुर	\N	t
1000	9	133	1000	ASAFPUR	आसफपुर	\N	t
1001	9	133	1001	BISAULI	बिसौली	\N	t
1002	9	133	1002	DAHGAVAN	दहगवां	\N	t
1003	9	133	1003	DATAGANJ	दातागंज	\N	t
1004	9	659	1004	GUNNAUR	गुन्नौर	\N	t
1005	9	133	1005	ISLAMNAGAR	इस्लामनगर	\N	t
1006	9	133	1006	JAGAT	जगत	\N	t
1007	9	659	1007	JUNAWAI	जुनावई	\N	t
1008	9	133	1008	MION	MION	\N	t
1009	9	133	1009	QADAR CHOWK	क़दर चौक	\N	t
1010	9	659	1010	RAJPURA	राजपुरा	\N	t
1011	9	133	1011	SAHASWAN	सहसवान	\N	t
1012	9	133	1012	SALARPUR	सलारपुर	\N	t
1013	9	133	1013	SAMRER	समरेर	\N	t
1014	9	133	1014	UJHANI	उझानी	\N	t
1015	9	133	1015	USAWAN	उसावान	\N	t
1016	9	133	1016	WAZIRGANJ	Wazirganj	\N	t
1017	9	134	1017	AGAUTA	अगौता	\N	t
1018	9	134	1018	ANUPSHAHR	अनूपशहर	\N	t
1019	9	134	1019	ARANIYA	अरनिया	\N	t
1020	9	134	1020	BHAWAN BAHADUR NAGAR	भवन बहादुर नगर	\N	t
1021	9	134	1021	BULANDSHAHR	बुलन्दशहर	\N	t
1022	9	134	1022	DANPUR	दानपुर	\N	t
1023	9	134	1023	DIBAI	डिबाई	\N	t
1024	9	134	1024	GULAOTHI	गुलौठी	\N	t
1025	9	134	1025	JAHANGIRABAD	जहांगीराबाद	\N	t
1026	9	134	1026	KHURJA	खुर्जा	\N	t
1027	9	134	1027	LAKHAOTHI	लाखाउठी	\N	t
1028	9	134	1028	PAHASU	पहासू	\N	t
1029	9	134	1029	SHIKARPUR	शिकारपुर	\N	t
1030	9	134	1030	SIKANDRABAD	सिकंदराबाद	\N	t
1031	9	134	1031	SYANA	स्याना	\N	t
1032	9	134	1032	UNCHAGAON	ऊंचागांव	\N	t
1033	9	135	1033	BERAHANI	बरहनी	\N	t
1034	9	135	1034	CHAHNIYA	चहनियाँ	\N	t
1035	9	135	1035	CHAKIYA	चकिया	\N	t
1036	9	135	1036	CHANDAULI	चंदौली	\N	t
1037	9	135	1037	DHANAPUR	धानापुर	\N	t
1038	9	135	1038	NAUGARH	नौगढ़	\N	t
1039	9	135	1039	NIYAMATABAD	नियामताबाद	\N	t
1040	9	135	1040	SAHABGANJ	साहबगंज	\N	t
1041	9	135	1041	SAKALDIHA	Sakaldiha	\N	t
1042	9	136	1042	KARWI	कर्वी	\N	t
1043	9	136	1043	MANIKPUR	मानिकपुर	\N	t
1044	9	136	1044	MAU	मऊ	\N	t
1045	9	136	1045	PAHARI	पहाड़ी	\N	t
1046	9	136	1046	RAMNAGAR	रामनगर	\N	t
1047	9	137	1047	BAITALPUR	बैतालपुर	\N	t
1048	9	137	1048	BANKATA	बनकटा	\N	t
1049	9	137	1049	BARHAJ	बरहज	\N	t
1050	9	137	1050	BHAGALPUR	भागलपुर	\N	t
1051	9	137	1051	BHALUANI	भलुअनी	\N	t
1052	9	137	1052	BHATNI	भटनी	\N	t
1053	9	137	1053	BHATPAR RANI	भाटपार रानी	\N	t
1054	9	137	1054	DEORIA SADAR	देवरिया सदर	\N	t
1055	9	137	1055	DESAI DEORIA	देसई देवरिया	\N	t
1056	9	137	1056	GAURI BAZAR	गौरीबाजार	\N	t
1057	9	137	1057	LAR	लार	\N	t
1058	9	137	1058	PATHAR DEWA	पत्थरदेवा	\N	t
1059	9	137	1059	RAMPUR KARKHANA	रामपुर कारखाना	\N	t
1060	9	137	1060	RUDRAPUR	रुद्रपुर	\N	t
1061	9	137	1061	SALEMPUR	सलेमपुर	\N	t
1062	9	137	1062	TARKALUA	तरकलुआ	\N	t
1063	9	138	1063	ALIGANJ	अलीगंज	\N	t
1064	9	633	1064	AMANPUR	अमांपुर	\N	t
1065	9	138	1065	AWAGARH	अवागढ़	\N	t
1066	9	633	1066	GANJ DUNDWARA	गंज डुंडवारा	\N	t
1067	9	138	1067	JAITHARA	जैथरा	\N	t
1068	9	138	1068	JALESAR	जलेसर	\N	t
1069	9	633	1069	KASGANJ	कासगंज	\N	t
1070	9	138	1070	MAREHRA	मारहरा	\N	t
1071	9	138	1071	NIDHAULI KALAN	निधौलीकलां	\N	t
1072	9	633	1072	PATIYALI	पटियाली	\N	t
1073	9	633	1073	SAHAWAR	सहावर	\N	t
1074	9	138	1074	SAKIT	साकित	\N	t
1075	9	138	1075	SHITALPUR	शीतलपुर	\N	t
1076	9	633	1076	SIDHPURA	सिढ़पुरा	\N	t
1077	9	633	1077	SORON	सोरों	\N	t
1078	9	139	1078	BARHPURA	बरहपुरा	\N	t
1079	9	139	1079	BASREHAR	बसरेहर	\N	t
1080	9	139	1080	BHARTHANA	भरथना	\N	t
1081	9	139	1081	CHAKARNAGAR	चकरनगर	\N	t
1082	9	139	1082	JASWANTNAGAR	जसवन्तनगर	\N	t
1083	9	139	1083	MAHEWA	महेवा	\N	t
1084	9	139	1084	SEFAI	SEFAI	\N	t
1085	9	139	1085	TAKHA	ताखा	\N	t
1086	9	140	1086	AMANIGANJ	अमानीगंज	\N	t
1087	9	140	1087	BIKAPUR	बीकापुर	\N	t
1088	9	140	1088	HARIYANGATANGANJ	हरियाणगटनगंज	\N	t
1089	9	140	1089	MASODHA	मसौधा	\N	t
1090	9	140	1090	Mawai	मवई	\N	t
1091	9	140	1091	MAYA BAZAR	माया बाजार	\N	t
1092	9	140	1092	MILKIPUR	मिल्कीपुर	\N	t
1093	9	140	1093	PURA BAZAR	पूरा बाजार	\N	t
1094	9	140	1094	SOHAWAL	सोहावल	\N	t
1096	9	141	1096	BARHPUR	बरहपुर	\N	t
1097	9	141	1097	KAIMGANJ	कायमगंज	\N	t
1098	9	141	1098	KAMALGANJ	कमालगंज	\N	t
1099	9	141	1099	MOHAMDABAD	मोहम्मदाबाद	\N	t
1100	9	141	1100	NAWABGANJ	नवाबगंज	\N	t
1101	9	141	1101	RAJEPUR	राजेपुर	\N	t
1102	9	141	1102	SHAMSABAD	शमसाबाद	\N	t
1103	9	142	1103	AIRAYAN	ऐरायण	\N	t
1104	9	142	1104	AMAULI	अमौली	\N	t
1105	9	142	1105	ASOTHAR	असोथर	\N	t
1106	9	142	1106	BAHUA	बहुआ	\N	t
1107	9	142	1107	BHITAURA	भिटौरा	\N	t
1108	9	142	1108	DEVMAI	देवमाई	\N	t
1109	9	142	1109	DHATA	धाता	\N	t
1110	9	142	1110	HASWA	हसवा	\N	t
1111	9	142	1111	HATHGAON	हथगांव	\N	t
1112	9	142	1112	KHAJUHA	खजुहा	\N	t
1113	9	142	1113	MALWAN	मालवन	\N	t
1114	9	142	1114	TELYANI	तेलयानी	\N	t
1115	9	142	1115	VIJAYIPUR	विजयपुर	\N	t
1116	9	143	1116	ARAON	अरांव	\N	t
1117	9	143	1117	EKA	इकेए	\N	t
1118	9	143	1118	FIROZABAD	फिरोजाबाद	\N	t
1119	9	143	1119	HATHWANT	हाथवंत	\N	t
1120	9	143	1120	JASRANA	जसराना	\N	t
1121	9	143	1121	MADANPUR	मदनपुर	\N	t
1122	9	143	1122	NARKHI	नारखी	\N	t
1123	9	143	1123	SHIKOHABAD	शिकोहाबाद	\N	t
1124	9	143	1124	TUNDLA	टुंडला	\N	t
1125	9	144	1125	BISRAKH	बिसरख	\N	t
1126	9	144	1126	DADRI	दादरी	\N	t
1127	9	144	1127	DANKAUR	Dankaur	\N	t
1128	9	144	1128	JEWAR	जेवर	\N	t
1129	9	145	1129	BHOJPUR	भोजपुर	\N	t
1130	9	661	1130	DHAULANA	धौलाना	\N	t
1131	9	661	1131	GARH MUKTESHWAR	गढ़ मुक्तेश्वर	\N	t
1132	9	661	1132	HAPUR	हापुड़	\N	t
1133	9	145	1133	LONI	लोनी	\N	t
1134	9	145	1134	MURADNAGAR	मुरादनगर	\N	t
1135	9	145	1135	RAJAPUR	राजापुर	\N	t
1136	9	661	1136	SIMBHAWALI	सिंभावली	\N	t
1137	9	146	1137	BHADAURA	भदौरा	\N	t
1138	9	146	1138	BHANWARKOL	भांवरकोल	\N	t
1139	9	146	1139	DEVKALI	देवकली	\N	t
1140	9	146	1140	GHAZIPUR	गाजीपुर	\N	t
1141	9	146	1141	JAKHANIA	जखनिया	\N	t
1142	9	146	1142	KARANDA	करंडा	\N	t
1143	9	146	1143	KASIMABAD	कासिमाबाद	\N	t
1144	9	146	1144	MANIHARI	मनिहारी	\N	t
1145	9	146	1145	MARDAH	मरदह	\N	t
1146	9	146	1146	MOHAMMADABAD	मोहम्मदाबाद	\N	t
1147	9	146	1147	REVATIPUR	रेवतीपुर	\N	t
1148	9	146	1148	SADAT	सादात	\N	t
1149	9	146	1149	SAIDPUR	सईदपुर	\N	t
1150	9	146	1150	VARACHAKWAR	वराचकर	\N	t
1151	9	146	1151	VIRNO	विरनो	\N	t
1152	9	146	1152	ZAMANIA	ज़मानिया	\N	t
1153	9	147	1153	BABHANJOT	बभनजोत	\N	t
1154	9	147	1154	BELSAR	बेलसर	\N	t
1155	9	147	1155	CHHAPIA	छपिया	\N	t
1156	9	147	1156	COLONELGANJ	कर्नलगंज	\N	t
1157	9	147	1157	HALDHARMAU	हलधरमऊ	\N	t
1158	9	147	1158	ITIATHOK	इटियाथोक	\N	t
1159	9	147	1159	JHANJHARI	झांझरी	\N	t
1160	9	147	1160	KATRA BAZAR	कटरा बाजार	\N	t
1161	9	147	1161	MANKAPUR	मनकापुर	\N	t
1162	9	147	1162	MUJEHANA	मुजेहना	\N	t
1163	9	147	1163	NAWABGANJ	नवाबगंज	\N	t
1164	9	147	1164	PANDRI KRIPAL	पंडरी कृपाल	\N	t
1165	9	147	1165	PARASPUR	परसपुर	\N	t
1166	9	147	1166	RUPAIDEEH	रुपईडीहा	\N	t
1167	9	147	1167	TARABGANJ	तरबगंज	\N	t
1168	9	147	1168	WAZIRGANJ	Wazirganj	\N	t
1169	9	148	1169	BANSGAON	बांसगांव	\N	t
1170	9	148	1170	BARHALGANJ	बड़हलगंज	\N	t
1171	9	148	1171	BELGHAT	बेलघाट	\N	t
1172	9	148	1172	BHATHAT	भटहट	\N	t
1173	9	148	1173	BRAHMPUR	ब्रह्मपुर	\N	t
1174	9	148	1174	CAMPIERGANJ	कैम्पियरगंज	\N	t
1175	9	148	1175	CHARGAWAN	चरगावां	\N	t
1176	9	148	1176	GAGAHA	गगहा	\N	t
1177	9	148	1177	GOLA	गोला	\N	t
1178	9	148	1178	JANGAL KAUDIA	जंगल कौड़िया	\N	t
1179	9	148	1179	KAURI RAM	कौरि राम	\N	t
1180	9	148	1180	KHAJNI	खजनी	\N	t
1181	9	148	1181	KHORABAR	खोराबार	\N	t
1182	9	148	1182	PALI	पाली	\N	t
1183	9	148	1183	PIPRAICH	पिपराइच	\N	t
1184	9	148	1184	PIPRAULI	पिपरौली	\N	t
1185	9	148	1185	SAHJANAWA	सहजनवा	\N	t
1186	9	148	1186	SARDARNAGAR	सरदारनगर	\N	t
1187	9	148	1187	URUWA	उरुवा	\N	t
1188	9	149	1188	GOHAND	गोहाण्ड	\N	t
1189	9	149	1189	KURARA	कुरारा	\N	t
1190	9	149	1190	MAUDAHA	मौदहा	\N	t
1191	9	149	1191	MUSKARA	मुस्करा	\N	t
1192	9	149	1192	RATH	रथ	\N	t
1193	9	149	1193	SARILA	सरीला	\N	t
1194	9	149	1194	SUMERPUR	सुमेरपुर	\N	t
1195	9	150	1195	AHIRORI	अहिरोरी	\N	t
1196	9	150	1196	BAWAN	बावन	\N	t
1197	9	150	1197	BEHENDAR	बेहेंडर	\N	t
1198	9	150	1198	BHARAWAN	भरावन	\N	t
1199	9	150	1199	BHARKHANI	भरखनी	\N	t
1200	9	150	1200	BILGRAM	बिलग्राम	\N	t
1201	9	150	1201	HARIYAWAN	हरियावां	\N	t
1202	9	150	1202	HARPALPUR	हरपालपुर	\N	t
1203	9	150	1203	KACHAUNA	कछौना	\N	t
1204	9	150	1204	KOTHAWAN	कोथावां	\N	t
1205	9	150	1205	MADHOGANJ	माधोगंज	\N	t
1206	9	150	1206	MALLAWAN	मल्लावां	\N	t
1207	9	150	1207	PIHANI	पिहानी	\N	t
1208	9	150	1208	SANDI	सांडी	\N	t
1209	9	150	1209	SANDILA	संडीला	\N	t
1210	9	150	1210	SHAHABAD	शाहाबाद	\N	t
1211	9	150	1211	SURSA	सुरसा	\N	t
1212	9	150	1212	TANDIYAWAN	टंडियावां	\N	t
1213	9	150	1213	TODARPUR	टोडरपुर	\N	t
1214	9	151	1214	DAKORE	डकोर	\N	t
1215	9	151	1215	JALAUN	जालौन	\N	t
1216	9	151	1216	KADAURA	कदौरा	\N	t
1217	9	151	1217	KONCH	कोंच	\N	t
1218	9	151	1218	KUTHAUND	कुठौंद	\N	t
1219	9	151	1219	MADHOGARH	माधोगढ़	\N	t
1220	9	151	1220	MAHEVA	महेवा	\N	t
1221	9	151	1221	NADIGAON	नदीगांव	\N	t
1222	9	151	1222	RAMPURA	रामपुरा	\N	t
1223	9	152	1223	BADLA PUR	बदला पुर	\N	t
1224	9	152	1224	BAKSHA	बक्शा	\N	t
1225	9	152	1225	BARASATHI	बरसाती	\N	t
1226	9	152	1226	DHARMA PUR	धर्मपुर	\N	t
1227	9	152	1227	DOBHI	डोभी	\N	t
1228	9	152	1228	JALAL PUR	जलालपुर	\N	t
1229	9	152	1229	KARANJA KALA	करंजा कला	\N	t
1230	9	152	1230	KERAKAT	केराकत	\N	t
1231	9	152	1231	KHUTHAN	खुटहन	\N	t
1232	9	152	1232	MACHCHALI SHAHAR	मछलीशहर	\N	t
1233	9	152	1233	MAHARAJ GANJ	महाराजगंज	\N	t
1234	9	152	1234	MARIYAHU	मड़ियाहूं	\N	t
1235	9	152	1235	MUFTI GANJ	मुफ्तीगंज	\N	t
1236	9	152	1236	MUNGRA BADSHAH PUR	मुंगरा बादशाहपुर	\N	t
1237	9	152	1237	RAM NAGAR	राम नगर	\N	t
1238	9	152	1238	RAM PUR	राम पुर	\N	t
1239	9	152	1239	SHAH GANJ	शाहगंज	\N	t
1240	9	152	1240	SIKRARA	सिकरारा	\N	t
1241	9	152	1241	SIRKONI	सिरकोनी	\N	t
1242	9	152	1242	SUITHA KALA	सुइथा कला	\N	t
1243	9	152	1243	SUJAN GANJ	सुजानगंज	\N	t
1244	9	153	1244	BABINA	बबीना	\N	t
1245	9	153	1245	BADAGAON	बड़ागांव	\N	t
1246	9	153	1246	BAMAUR	बामौर	\N	t
1247	9	153	1247	BANGRA	बंगरा	\N	t
1248	9	153	1248	CHIRGAON	चिरगांव	\N	t
1249	9	153	1249	GURSARAI	गुरसराय	\N	t
1250	9	153	1250	MAURANIPUR	मऊरानीपुर	\N	t
1251	9	153	1251	MOTH	कीट	\N	t
1252	9	154	1252	AMROHA	अमरोहा	\N	t
1253	9	154	1253	DHANAURA	धनौरा	\N	t
1254	9	154	1254	GAJRAULA	गजरौला	\N	t
1255	9	154	1255	GANGESHWARI	गंगेश्वरी	\N	t
1256	9	154	1256	HASANPUR	हसनपुर	\N	t
1257	9	154	1257	JOYA	जोया	\N	t
1258	9	155	1258	CHHIBRAMAU	छिबरामऊ	\N	t
1259	9	155	1259	GUGHRAPUR	घुघरापुर	\N	t
1260	9	155	1260	HASERAN	हसेरन	\N	t
1261	9	155	1261	JALALABAD	जलालाबाद	\N	t
1262	9	155	1262	KANNAUJ	कन्नौज	\N	t
1263	9	155	1263	SAURIKH	सौरिख	\N	t
1264	9	155	1264	TALGRAM	तालग्राम	\N	t
1265	9	155	1265	UMARDA	उमरदा	\N	t
1266	9	156	1266	AKBARPUR	अकबरपुर	\N	t
1267	9	156	1267	AMRODHA	अमरोधा	\N	t
1268	9	156	1268	DERAPUR	डेरापुर	\N	t
1269	9	156	1269	JHINJHAK	झींझक	\N	t
1270	9	156	1270	MAITHA	मैथा	\N	t
1271	9	156	1271	MALASA	मलासा	\N	t
1272	9	156	1272	RAJPUR	राजपुर	\N	t
1273	9	156	1273	RASULABAD	रसूलाबाद	\N	t
1274	9	156	1274	SANDALPUR	संदलपुर	\N	t
1275	9	156	1275	SARBANKHERA	सरबनखेड़ा	\N	t
1276	9	157	1276	BHITARGAON	भीतरगांव	\N	t
1277	9	157	1277	BILHAUR	बिल्हौर	\N	t
1278	9	157	1278	CHAUBEYPUR	चौबेपुर	\N	t
1279	9	157	1279	GHATAMPUR	घाटमपुर	\N	t
1280	9	157	1280	KAKWAN	ककवन	\N	t
1281	9	157	1281	KALYANPUR	कल्याणपुर	\N	t
1282	9	157	1282	PATARA	पतारा	\N	t
1283	9	157	1283	SARSOL	सारसोल	\N	t
1284	9	157	1284	SHIVRAJPUR	शिवराजपुर	\N	t
1285	9	157	1285	VIDHUNU	विधुनु	\N	t
1286	9	158	1286	CHAIL	चैल	\N	t
1287	9	158	1287	KARA	काड़ा	\N	t
1288	9	158	1288	KAUSHAMBI	कौशांबी	\N	t
1289	9	158	1289	MANJHANPUR	मंझनपुर	\N	t
1290	9	158	1290	MOORATGANJ	मूरतगंज	\N	t
1291	9	158	1291	NEVADA	नेवादा	\N	t
1292	9	158	1292	SARSAWAN	सरसावां	\N	t
1293	9	158	1293	SIRATHU	सिराथू	\N	t
1294	9	159	1294	BANKEYGANJ	बांकेगंज	\N	t
1295	9	159	1295	BEHJAM	बेहजम	\N	t
1296	9	159	1296	BIJUWA	बिजुवा	\N	t
1297	9	159	1297	DHAURHARA	धौरहरा	\N	t
1298	9	159	1298	ISANAGAR	ईसानगर	\N	t
1299	9	159	1299	KUMBHIGOLA	कुंभीगोला	\N	t
1300	9	159	1300	LAKHIMPUR	लखीमपुर	\N	t
1301	9	159	1301	MITAULI	मितौली	\N	t
1302	9	159	1302	MOHAMMADI	मोहम्मदी	\N	t
1303	9	159	1303	NAKAHA	नकहा	\N	t
1304	9	159	1304	NIGHASAN	निघासन	\N	t
1305	9	159	1305	PALIA	पलिया	\N	t
1306	9	159	1306	PASGAWAN	पसगवां	\N	t
1307	9	159	1307	PHOOLBEHAR	फूलबिहार	\N	t
1308	9	159	1308	RAMIA BEHAR	रमिया बिहार	\N	t
1309	9	160	1309	DUDHAHI	दुदही	\N	t
1310	9	160	1310	FAZILNAGAR	फाजिल नगर	\N	t
1311	9	160	1311	HATA	हठ	\N	t
1312	9	160	1312	KAPTAINGANJ	कप्तानगंज	\N	t
1313	9	160	1313	KASAYA	कसया	\N	t
1314	9	160	1314	KHADDA	खड्डा	\N	t
1315	9	160	1315	MOTICHAK	मोतीचक	\N	t
1316	9	160	1316	NEBUA NAURANGIA	नेबुआ नौरंगिया	\N	t
1317	9	160	1317	PADRAUNA	पडरौना	\N	t
1318	9	160	1318	RAMKOLA	रामकोला	\N	t
1319	9	160	1319	SEORAHI	सेवरही	\N	t
1320	9	160	1320	SUKRAULI	सुकरौली	\N	t
1321	9	160	1321	TAMKUHIRAJ	तमकुहीराज	\N	t
1322	9	160	1322	VISHUNPURA	विशुनपुरा	\N	t
1323	9	161	1323	BAR	छड़	\N	t
1324	9	161	1324	BIRDHA	बिरधा	\N	t
1325	9	161	1325	JAKHAURA	जखौरा	\N	t
1326	9	161	1326	MANDAWARA	मण्डावरा	\N	t
1327	9	161	1327	MEHRONI	महरौनी	\N	t
1328	9	161	1328	TALBEHAT	तालबेहट	\N	t
1329	9	162	1329	BAKSHI-KA-TALAB	बख्शी-का-तालाब	\N	t
1330	9	162	1330	CHINHAT	Chinhat	\N	t
1331	9	162	1331	GOSAIGANJ	गोसाईगंज	\N	t
1332	9	162	1332	KAKORI	काकोरी	\N	t
1333	9	162	1333	MAL	मल	\N	t
1334	9	162	1334	MALIHABAD	मलीहाबाद	\N	t
1335	9	162	1335	MOHANLALGANJ	मोहनलालगंज	\N	t
1336	9	162	1336	SAROJANINAGAR	सरोजनीनगर	\N	t
1337	9	163	1337	HASAYAN	हसायन	\N	t
1338	9	163	1338	HATHRAS	हाथरस	\N	t
1339	9	163	1339	MURSAN	मुरसान	\N	t
1340	9	163	1340	SADABAD	सादाबाद	\N	t
1341	9	163	1341	SASNI	सासनी	\N	t
1342	9	163	1342	SEHPAU	सहपऊ	\N	t
1343	9	163	1343	SIKANDRARAO	सिकंदराराऊ	\N	t
1344	9	164	1344	BRIDGEMANGANJ	ब्रिजमैनगंज	\N	t
1345	9	164	1345	DHANI	धानी	\N	t
1346	9	164	1346	GHUGHLI	घुघली	\N	t
1347	9	164	1347	LAKSHMIPUR	लक्ष्मीपुर	\N	t
1348	9	164	1348	MAHRAJGANJ	महराजगंज	\N	t
1349	9	164	1349	MITHAURA	मिठौरा	\N	t
1350	9	164	1350	NAUTANWA	नौतनवा	\N	t
1351	9	164	1351	NICHLAUL	निचलौल	\N	t
1352	9	164	1352	PANIYARA	पनियरा	\N	t
1353	9	164	1353	PARTAWAL	परतावल	\N	t
1354	9	164	1354	PHARENDA	फरेंदा	\N	t
1355	9	164	1355	SISWA	सिसवा	\N	t
1356	9	165	1356	CHARKHARI	चरखारी	\N	t
1357	9	165	1357	JAITPUR	जैतपुर	\N	t
1358	9	165	1358	KABRAI	कबरई	\N	t
1359	9	165	1359	PANWARI	पनवाड़ी	\N	t
1360	9	166	1360	BARNAHAL	बरनाहल	\N	t
1361	9	166	1361	BEWAR	सावधान	\N	t
1362	9	166	1362	GHIROR	घिरोर	\N	t
1363	9	166	1363	JAGEER	जागीर	\N	t
1364	9	166	1364	KARHAL	करहल	\N	t
1365	9	166	1365	KISHNI	किशनी	\N	t
1366	9	166	1366	KURAOLI	कुरावली	\N	t
1367	9	166	1367	MAINPURI	मैनपुरी	\N	t
1368	9	166	1368	SULTANGANJ	सुल्तानगंज	\N	t
1369	9	167	1369	BALDEO	बलदेव	\N	t
1370	9	167	1370	CHAUMUHA	चौमुहा	\N	t
1371	9	167	1371	CHHATA	छाता	\N	t
1372	9	167	1372	FARAH	फराह	\N	t
1373	9	167	1373	GOVARDHAN	गोवर्धन	\N	t
1374	9	167	1374	MAT	चटाई	\N	t
1375	9	167	1375	MATHURA	मथुरा	\N	t
1376	9	167	1376	NANDGAON	नंदगांव	\N	t
1377	9	167	1377	NOHJHIL	नौहझील	\N	t
1378	9	167	1378	RAYA	राया	\N	t
1379	9	168	1379	BADRAON	बदरांव	\N	t
1380	9	168	1380	DOHRI GHAT	दोहरीघाट	\N	t
1381	9	168	1381	FATEHPUR MADAUN	फ़तेहपुर मदाऊं	\N	t
1382	9	168	1382	GHOSI	घोसी	\N	t
1383	9	168	1383	KOPAGANJ	कोपागंज	\N	t
1384	9	168	1384	MOHAMMADABAD GOHANA	मोहम्मदाबाद गोहना	\N	t
1385	9	168	1385	PARDAHA	परदहा	\N	t
1386	9	168	1386	RANIPUR	रानीपुर	\N	t
1387	9	168	1387	RATANPURA	रतनपुरा	\N	t
1388	9	169	1388	DAURALA	दौराला	\N	t
1389	9	169	1389	HASTINAPUR	हस्तिनापुर	\N	t
1390	9	169	1390	JANIKHURD	जानीखुर्द	\N	t
1391	9	169	1391	KHARKHODA	खरखोदा	\N	t
1392	9	169	1392	MACHRA	माछरा	\N	t
1393	9	169	1393	MAWANA KALAN	मवाना कलां	\N	t
1394	9	169	1394	MEERUT	मेरठ	\N	t
1395	9	169	1395	PARIKSHITGARH	परीक्षितगढ़	\N	t
1396	9	169	1396	RAJPURA	राजपुरा	\N	t
1397	9	169	1397	ROHTA	रोहटा	\N	t
1398	9	169	1398	SARDHANA	सरधना	\N	t
1399	9	169	1399	SARURPUR KHURD	सरूरपुर खुर्द	\N	t
1400	9	170	1400	CHHANVEY	छानवे	\N	t
1401	9	170	1401	HALLIA	हलिया	\N	t
1402	9	170	1402	JAMALPUR	जमालपुर	\N	t
1403	9	170	1403	KON	कॉन	\N	t
1404	9	170	1404	LALGANJ	लालगंज	\N	t
1405	9	170	1405	MAJHAWA	मझौवा	\N	t
1406	9	170	1406	NAGAR (CITY)	नगर (शहर)	\N	t
1407	9	170	1407	NARAINPUR	नारायणपुर	\N	t
1408	9	170	1408	PAHARI	पहाड़ी	\N	t
1409	9	170	1409	PATEHRA	पटेहरा	\N	t
1410	9	170	1410	RAJGARH	राजगढ़	\N	t
1411	9	170	1411	SHIKHAR	शिखर	\N	t
1412	9	659	1412	ASMAULI	असमौली	\N	t
1413	9	659	1413	BAHJOI	बहज़ोई	\N	t
1414	9	659	1414	BANIYAKHERA	बनियाखेड़ा	\N	t
1415	9	171	1415	BHAGATPUR TANDA	भगतपुर टांडा	\N	t
1416	9	171	1416	BILARI	बिलारी	\N	t
1417	9	171	1417	CHHAJLET	छजलेट	\N	t
1418	9	171	1418	DILARI	डिलारी	\N	t
1419	9	171	1419	KUNDARKI	कुंदरकी	\N	t
1420	9	171	1420	MORADABAD	मुरादाबाद	\N	t
1421	9	171	1421	MUNDA PANDEY	मुंडा पांडे	\N	t
1422	9	659	1422	PANWASA	पंवासा	\N	t
1423	9	659	1423	SAMBHAL	संभल	\N	t
1424	9	171	1424	THAKURDWARA	ठाकुरद्वारा	\N	t
1425	9	172	1425	BAGHARA	बघाड़ा	\N	t
1426	9	172	1426	BUDHANA	Budhana	\N	t
1427	9	172	1427	CHARTHAWAL	चरथावल	\N	t
1428	9	172	1428	JANSATH	जानसठ	\N	t
1429	9	660	1429	KAIRANA	कैराना	\N	t
1430	9	660	1430	KANDHLA	कांधला	\N	t
1431	9	172	1431	KHATAULI	खतौली	\N	t
1432	9	172	1432	MORNA	मोरना	\N	t
1433	9	172	1433	MUZAFFARNAGAR	मुजफ्फरनगर	\N	t
1434	9	172	1434	PURKAJI	पुरकाजी	\N	t
1435	9	172	1435	SHAHPUR	शाहपुर	\N	t
1436	9	660	1436	SHAMLI	शामली	\N	t
1437	9	660	1437	THANA BHAWAN	थाना भवन	\N	t
1438	9	660	1438	UN	संयुक्त राष्ट्र	\N	t
1439	9	173	1439	AMARIYA	अमरिया	\N	t
1440	9	173	1440	BARKHERA	बरखेरा	\N	t
1441	9	173	1441	BILSANDA	बिलसंडा	\N	t
1442	9	173	1442	BISALPUR	बीसलपुर	\N	t
1443	9	173	1443	LALAURIKHERA	ललौरीखेड़ा	\N	t
1444	9	173	1444	MARORI	मरोरी	\N	t
1445	9	173	1445	PURANPUR	पूरनपुर	\N	t
1446	9	174	1446	ASPUR DEOSARA	आसपुर देवसरा	\N	t
1447	9	174	1447	BABA BELKHARNATH DHAM	बाबा बेलखरनाथ धाम	\N	t
1448	9	174	1448	BABAGANJ	बाबागंज	\N	t
1449	9	174	1449	BIHAR	बिहार	\N	t
1450	9	174	1450	GAURA	गौर	\N	t
1451	9	174	1451	KALAKANKAR	कालाकांकर	\N	t
1452	9	174	1452	KUNDA	कुंदा	\N	t
1453	9	174	1453	LAKSHAMANPUR	लक्ष्मणपुर	\N	t
1454	9	174	1454	LALGANJ	लालगंज	\N	t
1455	9	174	1455	MAGRAURA	मगरौरा	\N	t
1456	9	174	1456	MANDHATA	मंधाता	\N	t
1457	9	174	1457	PATTI	पट्टी	\N	t
1458	9	174	1458	PRATAPGARH (SADAR)	प्रतापगढ़ (सदर)	\N	t
1459	9	174	1459	RAMPUR SANRAMGARH	रामपुर संग्रामगढ़	\N	t
1460	9	174	1460	SANDWA CHANDRIKA	संडवा चन्द्रिका	\N	t
1461	9	174	1461	SANGIPUR	सांगीपुर	\N	t
1462	9	174	1462	SHIVGARH	शिवगढ़	\N	t
1463	9	175	1463	AMAWAN	अमावां	\N	t
1464	9	175	1464	BACHHARAWAN	बछरावां	\N	t
1465	9	640	1465	BAHADURPUR	बहादुरपुर	\N	t
1466	9	175	1466	CHHATOH	छतोहा	\N	t
1467	9	175	1467	DALMAU	डलमऊ	\N	t
1468	9	175	1468	DEENSHAH GAURA	दीनशाह गौरा	\N	t
1469	9	175	1469	DIH	डीआईएच	\N	t
1470	9	175	1470	HARCHANDPUR	हरचंदपुर	\N	t
1471	9	175	1471	JAGATPUR	जगतपुर	\N	t
1472	9	175	1472	KHIRON	खीरों	\N	t
1473	9	175	1473	LALGANJ	लालगंज	\N	t
1474	9	175	1474	MAHRAJGANJ	महराजगंज	\N	t
1475	9	175	1475	RAHI	राही	\N	t
1476	9	175	1476	ROHANIA	रोहनिया	\N	t
1477	9	175	1477	SALON	सैलून	\N	t
1478	9	175	1478	SARENI	सरेनी	\N	t
1479	9	175	1479	SATAON	सतांव	\N	t
1480	9	175	1480	SHIVGARH	शिवगढ़	\N	t
1481	9	640	1481	SINGHPUR	सिंहपुर	\N	t
1482	9	640	1482	TILOI	तिलोई	\N	t
1483	9	175	1483	UNCHAHAR	ऊंचाहार	\N	t
1484	9	176	1484	BILASPUR	बिलासपुर	\N	t
1485	9	176	1485	CHAMRAON	चमरौन	\N	t
1486	9	176	1486	MILAK	मिलक	\N	t
1487	9	176	1487	SAIDNAGAR	सैदनगर	\N	t
1488	9	176	1488	SHAHABAD	शाहाबाद	\N	t
1489	9	176	1489	SUAR	सुअर	\N	t
1490	9	177	1490	BALLIA KHERI	बलिया खीरी	\N	t
1491	9	177	1491	DEOBAND	देवबंद	\N	t
4026	23	638	4026	BAIDHAN	Waidhan	\N	t
1492	9	177	1492	GANGOH	गंगोह	\N	t
1493	9	177	1493	MUZAFFARABAD	मुजफ्फराबाद	\N	t
1494	9	177	1494	NAGAL	नागल	\N	t
1495	9	177	1495	NAKUR	नकुड़	\N	t
1496	9	177	1496	NANAUTA	नानौता	\N	t
1497	9	177	1497	PUWARKA	पुवारका	\N	t
1498	9	177	1498	RAMPUR MANIHARAN	रामपुर मनिहारान	\N	t
1499	9	177	1499	SADAULI QADEEM	सादौली क़दीम	\N	t
1500	9	177	1500	SARSAWAN	सरसावां	\N	t
1501	9	178	1501	BAGHAULI	बघौली	\N	t
1502	9	178	1502	BELHAR KALA	बेलहर कला	\N	t
1503	9	178	1503	HAINSAR BAZAR	हैंसर बाजार	\N	t
1504	9	178	1504	KHALILABAD	खलीलाबाद	\N	t
1505	9	178	1505	MEHDAWAL	मेहदावल	\N	t
1506	9	178	1506	NATH NAGAR	नाथनगर	\N	t
1507	9	178	1507	PAULI	पाउली	\N	t
1508	9	178	1508	SANTHA	संथा	\N	t
1509	9	178	1509	SEMARIYAWAN	सेमरियावां	\N	t
1510	9	179	1510	ABHAULI	अभौली	ABHAULI	t
1511	9	179	1511	AURAI	औराई	\N	t
1512	9	179	1512	BHADOHI	भदोही	\N	t
1513	9	179	1513	DEEGH	डीघ	\N	t
1514	9	179	1514	GYANPUR	ज्ञानपुर	\N	t
1515	9	179	1515	SURIYAVAN	सुरियावां	\N	t
1516	9	180	1516	BANDA	बाँदा	\N	t
1517	9	180	1517	BHAWAL KHERA	भावल खेड़ा	\N	t
1518	9	180	1518	DADROL	दादरोल	\N	t
1519	9	180	1519	JAITIPUR	जैतीपुर	\N	t
1520	9	180	1520	JALALABAD	जलालाबाद	\N	t
1521	9	180	1521	KALAN	कलाँ	\N	t
1522	9	180	1522	KANTH	कैंथ	\N	t
1523	9	180	1523	KHUDAGANJ KATRA	खुदागंज कटरा	\N	t
1524	9	180	1524	KHUTAR	खुटार	\N	t
1525	9	180	1525	MADNAPUR	मदनापुर	\N	t
1526	9	180	1526	MIRZAPUR	मिर्जापुर	\N	t
1527	9	180	1527	NIGOHI	निगोही	\N	t
1528	9	180	1528	POWAYAN	पुवायां	\N	t
1529	9	180	1529	SINDHAULI	सिंधौली	\N	t
1530	9	180	1530	TILHAR	तिलहर	\N	t
1531	9	181	1531	EKONA	एकोना	\N	t
1532	9	181	1532	GILAULA	गिलौला	\N	t
1533	9	181	1533	HARIHARPUR RANI	हरिहरपुर रानी	\N	t
1534	9	181	1534	JAMUNAHA	जमुनहा	\N	t
1535	9	181	1535	SIRSIYA	सिरसिया	\N	t
1536	9	182	1536	BANSI	बांसी	\N	t
1537	9	182	1537	BARHNI	बरहनी	\N	t
1538	9	182	1538	BHANWAPUR	भनवापुर	\N	t
1539	9	182	1539	BIRDPUR	बर्डपुर	\N	t
1540	9	182	1540	DOMARIYAGANJ	डुमरियागंज लोक सभा निर्वाचन क्षेत्र	\N	t
1541	9	182	1541	ITWA	यह वा	\N	t
1542	9	182	1542	JOGIA	जोगिया	\N	t
1543	9	182	1543	KHESRAHA	खेसरहा	\N	t
1544	9	182	1544	KHUNIYAON	खुनियांव	\N	t
1545	9	182	1545	LOTAN	लोटन	\N	t
1546	9	182	1546	MITHWAL	मिठवल	\N	t
1547	9	182	1547	NAUGARH	नौगढ़	\N	t
1548	9	182	1548	SHOHARATGARH	शोहरतगढ़	\N	t
1549	9	182	1549	USKA BAZAR	उसका बाजार	\N	t
1550	9	183	1550	AILIYA	अइलिया	\N	t
1551	9	183	1551	BEHTA	बहता	\N	t
1552	9	183	1552	BISWAN	बिसवां	\N	t
1553	9	183	1553	GONDLAMAU	गोंदलामऊ	\N	t
1554	9	183	1554	HARGAON	हरगांव	\N	t
1555	9	183	1555	KASMANDA	कसमंडा	\N	t
1556	9	183	1556	KHAIRABAD	खैराबाद	\N	t
1557	9	183	1557	LAHARPUR	लहरपुर	\N	t
1558	9	183	1558	MACHHREHTA	मछरेहटा	\N	t
1559	9	183	1559	MAHMUDABAD	महमूदाबाद	\N	t
1560	9	183	1560	MAHOLI	महोली	\N	t
1561	9	183	1561	MISRIKH	मिसरिख	\N	t
1562	9	183	1562	PAHALA	पहला	\N	t
1563	9	183	1563	PARSENDI	परसेंडी	\N	t
1564	9	183	1564	PISAWAN	पिसावां	\N	t
1565	9	183	1565	RAMPUR MATHURA	रामपुर मथुरा	\N	t
1566	9	183	1566	REUSA	REUSA	\N	t
1567	9	183	1567	SAKRAN	सकरन	\N	t
1568	9	183	1568	SIDHAULI	सिधौली	\N	t
1569	9	184	1569	BABHANI	बभनी	\N	t
1570	9	184	1570	CHATRA	चतरा	\N	t
1571	9	184	1571	CHOPAN	चोपन	\N	t
1572	9	184	1572	DUDHI	दुदही	\N	t
1573	9	184	1573	GHORAWAL	घोरावल	\N	t
1574	9	184	1574	MYORPUR	म्योरपुर	\N	t
1575	9	184	1575	NAGWA	नाग्वा	\N	t
1576	9	184	1576	ROBERTSGANJ	रोबेर्त्स्गंज	\N	t
1577	9	185	1577	AKHAND NAGAR	अखण्डनगर	\N	t
1578	9	640	1578	AMETHI	अमेठी	\N	t
1579	9	185	1579	BALDIRAI	बल्दीराय	BALDIRAI	t
1580	9	185	1580	BHADAIYA	भदैंया	\N	t
1581	9	640	1581	BHADAR	भादर	\N	t
1582	9	640	1582	BHETUA	भेटुआ	\N	t
1583	9	185	1583	DHANPATGANJ	धनपतगंज	\N	t
1584	9	185	1584	DOSTPUR	दोस्तपुर	\N	t
1585	9	185	1585	DUBEPUR	दुबेपुर	\N	t
1586	9	640	1586	GAURIGANJ	गौरीगंज	\N	t
1587	9	640	1587	JAGDISHPUR	जगदीशपुर	\N	t
1588	9	185	1588	JAISINGHPUR	जयसिंहपुर	\N	t
1589	9	640	1589	JAMO	जामो	\N	t
1590	9	185	1590	KADIPUR	कादीपुर	\N	t
1591	9	185	1591	KUREBHAR	कूरेभार	\N	t
1592	9	185	1592	KURWAR	कुरवार	\N	t
1593	9	185	1593	LAMBHUA	लम्भुआ	\N	t
1594	9	185	1594	MOTIGARPUR	मोतिगरपुर	\N	t
1595	9	640	1595	MUSAFIR KHANA	मुसाफिरखाना	\N	t
1596	9	185	1596	P.P.KAMAICHA	पी.पी.कमैचा	\N	t
1597	9	640	1597	SANGRAMPUR	संग्रामपुर	\N	t
1598	9	640	1598	SHAHGARH	शाहगढ़	\N	t
1599	9	640	1599	SHUKUL BAZAR	शुकुलबाजार	\N	t
1600	9	186	1600	ASOHA	असोहा	\N	t
1601	9	186	1601	AURAS	औरस	\N	t
1602	9	186	1602	BANGARMAU	बांगरमऊ	\N	t
1603	9	186	1603	BICHHIYA	बिछिया	\N	t
1604	9	186	1604	BIGHAPUR	बीघापुर	\N	t
1605	9	186	1605	FATEHPUR CHAURASI	फ़तेहपुर चौरासी	\N	t
1606	9	186	1606	GANJ MORADABAD	गंजमुरादाबाद	\N	t
1607	9	186	1607	HASANGANJ	हसनगंज	\N	t
1608	9	186	1608	HILAULI	हिलौली	\N	t
1609	9	186	1609	MIANGANJ	मियांगंज	\N	t
1610	9	186	1610	NAWABGANJ	नवाबगंज	\N	t
1611	9	186	1611	PURWA	पूर्वा	\N	t
1612	9	186	1612	SAFIPUR	सफीपुर	\N	t
1613	9	186	1613	SIKANDARPUR KARAN	सिकंदरपुर करण	\N	t
1614	9	186	1614	SIKANDARPUR SARAUSI	सिकंदरपुर सरौसी	\N	t
1615	9	186	1615	SUMERPUR	सुमेरपुर	\N	t
1616	9	187	1616	ARAJILINE	आराजीलाइन	\N	t
1617	9	187	1617	BARAGAON	बारागॉंव	\N	t
1618	9	187	1618	CHIRAIGAON	चिरईगांव	\N	t
1619	9	187	1619	CHOLAPUR	चोलापुर	\N	t
1620	9	187	1620	HARAHUA	हरहुआ	\N	t
1621	9	187	1621	KASHI VIDYAPEETH	काशी विद्यापीठ	\N	t
1622	9	187	1622	PINDRA	पिंडरा	\N	t
1623	9	187	1623	SEVAPURI	सेवापुरी	\N	t
1624	10	188	1624	ARARIA	अररिया	\N	t
1625	10	188	1625	BHARGAMA	भरगामा	\N	t
1626	10	188	1626	FORBESGANJ	फोर्बेस्गंज	\N	t
1627	10	188	1627	JOKIHAT	जोकीहाट	\N	t
1628	10	188	1628	KURSAKANTA	कुर्साकांटा	\N	t
1629	10	188	1629	NARPATGANJ	नरपतगंज	\N	t
1630	10	188	1630	PALASI	पलासी	\N	t
1631	10	188	1631	RANIGANJ	रानीगंज	\N	t
1632	10	188	1632	SIKTY	सिकटी	\N	t
1633	10	189	1633	AURANGABAD	औरंगाबाद	औरंगाबाद	t
1634	10	189	1634	BARUN	वरुण	बारुण	t
1635	10	189	1635	DAUDNAGAR	दौडनगर	दाउदनगर	t
1636	10	189	1636	DEO	डियो	देव	t
1637	10	189	1637	GOH	गोह	गोह	t
1638	10	189	1638	HASPURA	हसपुरा	हसपुरा	t
1639	10	189	1639	KUTUMBA	कुटुम्ब	कुटुम्बा	t
1640	10	189	1640	MADANPUR	मदनपुर	मदनपुर	t
1641	10	189	1641	NABINAGAR	नबीनगर	नबीनगर	t
1642	10	189	1642	OBRA	obra	ओबरा	t
1643	10	189	1643	RAFIGANJ	रफीगंज	रफीगंज	t
1644	10	190	1644	AMARPUR	अमरपुर	\N	t
1645	10	190	1645	BANKA	बांका	\N	t
1646	10	190	1646	BARAHAT	बाराहाट	\N	t
1647	10	190	1647	BAUSI	बौंसी	\N	t
1648	10	190	1648	BELHAR	बेलहर	\N	t
1649	10	190	1649	CHANDAN	चंदन	\N	t
1650	10	190	1650	DHURAIYA	धुरैया	\N	t
1651	10	190	1651	FULLIDUMAR	फुल्लीडुमर	\N	t
1652	10	190	1652	KATORIA	कटोरिया प्रखण्ड	\N	t
1653	10	190	1653	RAJAUN	रजौन	\N	t
1654	10	190	1654	SHAMBHUGANJ	शंभुगंज	\N	t
1655	10	191	1655	BACHHWARA	बछवाड़ा	बछवाड़ा	t
1656	10	191	1656	BAKHRI	बखरी	बखरी	t
1657	10	191	1657	BALLIA	बलिया	बलिया	t
1658	10	191	1658	BARAUNI	बरौनी	बरौनी	t
1659	10	191	1659	BEGUSARAI	बेगूसराय	बेगूसराय	t
1660	10	191	1660	BHAGWANPUR	भगवानपुर	भगवानपुर	t
1661	10	191	1661	BIRPUR	बीरपुर	वीरपुर	t
1662	10	191	1662	CHERIA BARIARPUR	चेरिया बरियारपुर	चेरियाबरियारपुर	t
1663	10	191	1663	CHHAURAHI	छौराही	छौड़ाही	t
1664	10	191	1664	DANDARI	डंडारी	डंडारी	t
1665	10	191	1665	GADHPURA	गढ़पुरा	गढ़पुरा	t
1666	10	191	1666	KHODAWANDPUR	खोदावंदपुर	खोदावन्दपुर	t
1667	10	191	1667	MANSURCHAK	मंसूरचक	मंसूरचक	t
1668	10	191	1668	MATIHANI	मटिहानी	मटिहानी	t
1669	10	191	1669	NAWKOTHI	नावकोठी	नावकोठी	t
1670	10	191	1670	SAHEBPUR KAMAL	साहेबपुर कमाल	साहेबपुरकमाल	t
1671	10	191	1671	SAMHO AKHA KURHA	समहो आखा कुरहा	शाम्हो अकहा कुरहा	t
1672	10	191	1672	TEGHRA	तेघरा	तेघड़ा	t
1673	10	192	1673	BIHPUR	बिहपुर	\N	t
1674	10	192	1674	Kahalgaon	कहलगांव	Colgong	t
1675	10	192	1675	GOPALPUR	गोपालपुर	\N	t
1676	10	192	1676	GORADIH	गोराडीह	\N	t
1677	10	192	1677	ISMAILPUR	इस्माइलपुर	\N	t
1678	10	192	1678	JAGDISHPUR	जगदीशपुर	\N	t
1679	10	192	1679	KHARIK	खरीक	\N	t
1680	10	192	1680	NARAYANPUR	नारायणपुर	\N	t
1681	10	192	1681	NATHNAGAR	नाथनगर	\N	t
1682	10	192	1682	NAUGACHHIA	नौगछिया	\N	t
1683	10	192	1683	PIRPAINTI	Pirpainti	\N	t
1684	10	192	1684	RANGRACHOWK	रंगराचौक	\N	t
1685	10	192	1685	SABOUR	सबौर	\N	t
1686	10	192	1686	SHAHKUND	शाहकुंड	\N	t
1687	10	192	1687	SONHAULA	सोनहौला	\N	t
1688	10	192	1688	SULTANGANJ	सुल्तानगंज	\N	t
1689	10	193	1689	AGIAON	अगिआंव	\N	t
1690	10	193	1690	ARA	आरा	\N	t
1691	10	193	1691	BARHARA	बरहरा	\N	t
1692	10	193	1692	BEHEA	बेहया	\N	t
1693	10	193	1693	CHARPOKHARI	चरपोखरी	\N	t
1694	10	193	1694	GARHANI	गड़हनी	गड़हनी	t
1695	10	193	1695	JAGDISHPUR	जगदीशपुर	\N	t
1696	10	193	1696	KOILWAR	कोईलवर	\N	t
1697	10	193	1697	PIRO	पिरो	\N	t
1698	10	193	1698	SAHAR	सहार	सहार	t
1699	10	193	1699	SANDESH	संदेश	\N	t
1700	10	193	1700	SHAHPUR	शाहपुर	\N	t
1701	10	193	1701	TARARI	तरारी	\N	t
1702	10	193	1702	UDWANTNAGAR	उदवंतनगर	उदवंतनगर	t
1703	10	194	1703	BRAHMPUR	ब्रह्मपुर	\N	t
1704	10	194	1704	BUXAR	बक्सर	\N	t
1705	10	194	1705	CHAKKI	चक्की	\N	t
1706	10	194	1706	CHAUSA	चौसा	\N	t
1707	10	194	1707	CHOUGAIN	चौगाईं	\N	t
1708	10	194	1708	DUMRAON	दुमरांव	\N	t
1709	10	194	1709	ITARHI	इटाढ़ी	\N	t
1710	10	194	1710	KESATH	केसठ	\N	t
1711	10	194	1711	NAWANAGAR	नवानगर	\N	t
1712	10	194	1712	RAJPUR	राजपुर	\N	t
1713	10	194	1713	SIMRI	सिमरी	\N	t
1714	10	195	1714	ALINAGAR	अलीनगर	अलीनगर	t
1715	10	195	1715	BAHADURPUR	बहादुरपुर	बहादुरपुर	t
1716	10	195	1716	BAHERI	बहेरी	बहेरी	t
1717	10	195	1717	BENIPUR	बेनीपुर	बेनीपुर	t
1718	10	195	1718	BIRAUL	बिरौल	बिरौल	t
1719	10	195	1719	DARBHANGA	दरभंगा	दरभंगा	t
1720	10	195	1720	GAURABAURAM	गौराबौराम	गौरबौरम	t
1721	10	195	1721	GHANSHYAMPUR	घनश्यामपुर	घनश्यामपुर	t
1722	10	195	1722	HANUMAN NAGAR	हनुमान नगर	हनुमाननगर	t
1723	10	195	1723	HAYAGHAT	हायाघाट	हायाघाट	t
1724	10	195	1724	JALE	जले	जाले	t
1725	10	195	1725	KEOTIRUNWAY	केओतिरुनवे	केवटी	t
1726	10	195	1726	KIRATPUR	किरतपुर	किरतपुर	t
1727	10	195	1727	KUSHESHWAR ASTHAN	कुशेश्वरस्थान	कुशेश्वर स्थान	t
1728	10	195	1728	KUSHESWAR ASTHAN EAST	कुशेश्वर स्थान पूर्वी	कुशेश्वर स्थान पूर्वी	t
1729	10	195	1729	MANIGACHHI	मनीगाछी	मनीगाछी	t
1730	10	195	1730	SINGHWARA	सिंहवाड़ा	सिंघवारा	t
1731	10	195	1731	TARDIH	तारडीह	तारडीह	t
1732	10	196	1732	AMAS	AMAS	आमस	t
1733	10	196	1733	ATRI	अत्री	\N	t
1734	10	196	1734	BANKEY BAZAR	बांकी बाजार	\N	t
1735	10	196	1735	BARACHATTI	बाराचट्टी	बाराचट्टी	t
1736	10	196	1736	BELAGANJ	बेलागंज	\N	t
1737	10	196	1737	BODHGAYA	बोधगया	\N	t
1738	10	196	1738	DOBHI	डोभी	\N	t
1739	10	196	1739	DUMARIA	डुमरिया	\N	t
1740	10	196	1740	FATEHPUR	फ़तेहपुर	\N	t
1741	10	196	1741	GAYA TOWN	गया शहर	\N	t
1742	10	196	1742	GURARU	गुरारू	\N	t
1743	10	196	1743	GURUA	गुरुआ	\N	t
1744	10	196	1744	IMAMGANJ	इमामगंज	\N	t
1745	10	196	1745	KHIZARSARAI	खिजरसराय	खिज़रसराय	t
1746	10	196	1746	KONCH	कोंच	\N	t
1747	10	196	1747	MANPUR	मानपुर	\N	t
1748	10	196	1748	MOHANPUR	मोहनपुर	\N	t
1749	10	196	1749	MOHRA	मोहरा	\N	t
1750	10	196	1750	NEEMCHAK BATHANI	नीमचक बथानी	\N	t
1751	10	196	1751	PARAIYA	परैया	\N	t
1752	10	196	1752	SHERGHATTY	शेरघाटी	\N	t
1753	10	196	1753	TANKUPPA	टनकुप्पा	\N	t
1754	10	196	1754	TEKARI	टेकारी	\N	t
1755	10	196	1755	WAZIRGANJ	Wazirganj	\N	t
1756	10	197	1756	BAIKUNTHPUR	बैकुंठपुर	\N	t
1757	10	197	1757	BARAULI	बरौली	\N	t
1758	10	197	1758	BHOREY	भोरे	\N	t
1759	10	197	1759	BIJAIPUR	बिजयपुर	\N	t
1760	10	197	1760	GOPALGANJ	गोपालगंज	\N	t
1761	10	197	1761	HATHUA	हथुआ	\N	t
1762	10	197	1762	KATAIYA	कटैया	\N	t
1763	10	197	1763	KUCHAIKOTE	कुचायकोटे प्रखण्ड	\N	t
1764	10	197	1764	MANJHA	मांझा	\N	t
1765	10	197	1765	PANCHDEORI	पंचदेवरी	\N	t
1766	10	197	1766	PHULWARIYA	फुलवरिया	\N	t
1767	10	197	1767	SIDHWALIYA	सिधवलिया	\N	t
1768	10	197	1768	THAWE	थावे	\N	t
7440	8	102	7440	ANDHI	अँधी	\N	t
1769	10	197	1769	UCHKAGAON	उचकागांव	\N	t
1770	10	198	1770	BARHAT	बरहट	\N	t
1771	10	198	1771	CHAKAI	चकाई	चकाई	t
1772	10	198	1772	GIDHOR	गिद्धौर	\N	t
1773	10	198	1773	ISLAMNAGAR ALIGANJ	इस्लामनगर अलीगंज	\N	t
1774	10	198	1774	JAMUI	जमुई	\N	t
1775	10	198	1775	JHAJHA	झाझा	\N	t
1776	10	198	1776	KHAIRA	खैरा	\N	t
1777	10	198	1777	LAXMIPUR	लक्ष्मीपुर	\N	t
1778	10	198	1778	SIKANDRA	सिकंदरा	\N	t
1779	10	198	1779	SONO	सोनो	\N	t
1780	10	199	1780	GHOSHI	घोषी	घोषी	t
1781	10	199	1781	HULASGANJ	हुलासगंज	हुलासगंज	t
1782	10	199	1782	JEHANABAD	जहानाबाद	जहानाबाद	t
1783	10	199	1783	KAKO	काको	काको	t
1784	10	199	1784	MAKHDUMPUR	मखदुमपुर	मखदुमपुर	t
1785	10	199	1785	MODANGANJ	मोदनगंज	मोदनगंज	t
1786	10	199	1786	RATNI FARIDPUR	रतनी फरीदपुर	रतनीफरीदपुर	t
1787	10	200	1787	ADHAURA	अधौरा	\N	t
1788	10	200	1788	BHABUA	भभुआ	\N	t
1789	10	200	1789	BHAGWANPUR	भगवानपुर	\N	t
1790	10	200	1790	CHAINPUR	चैनपुर	\N	t
1791	10	200	1791	CHAND	चांद	\N	t
1792	10	200	1792	DURGAWATI	दुर्गावती	\N	t
1793	10	200	1793	KUDRA	कुदरा	\N	t
1794	10	200	1794	MOHANIA	मोहनिया	\N	t
1795	10	200	1795	NUAON	नुआंव	\N	t
1796	10	200	1796	RAMGARH	रामगढ़	\N	t
1797	10	200	1797	RAMPUR	रामपुर	\N	t
1798	10	201	1798	AMDABAD	अहमदाबाद	\N	t
1799	10	201	1799	AZAMNAGAR	आजमनगर	\N	t
1800	10	201	1800	BALRAMPUR	बलरामपुर	\N	t
1801	10	201	1801	BARARI	बरारी	\N	t
1802	10	201	1802	BARSOI	बरसोई	बारसोई	t
1803	10	201	1803	DANDKHORA	डंडखोरा	डंडखोरा	t
1804	10	201	1804	FALKA	फलका	\N	t
1805	10	201	1805	HASANGANJ	हसनगंज	\N	t
1806	10	201	1806	KADWA	कदवा	\N	t
1807	10	201	1807	KATIHAR	कटिहार	\N	t
1808	10	201	1808	KORHA	कोरहा	\N	t
1809	10	201	1809	KURSELA	कुरसेला	\N	t
1810	10	201	1810	MANIHARI	मनिहारी	\N	t
1811	10	201	1811	MANSAHI	मनसाही	\N	t
1812	10	201	1812	PRANPUR	प्राणपुर	\N	t
1813	10	201	1813	SAMELI	समेली	\N	t
1814	10	202	1814	ALAULI	अलौली	\N	t
1815	10	202	1815	BELDAUR	बेलदौर	\N	t
1816	10	202	1816	CHAUTHAM	चौथम	\N	t
1817	10	202	1817	GOGRI	गोगरी	\N	t
1818	10	202	1818	KHAGARIA	खगरिया	\N	t
1819	10	202	1819	MANSI	मानसी	\N	t
1820	10	202	1820	PARBATTA	परबत्ता	\N	t
1821	10	203	1821	BAHADURGANJ	बहादुरगंज	\N	t
1822	10	203	1822	DIGHALBANK	दिघलबैंक	\N	t
1823	10	203	1823	KISHANGANJ	किशनगंज	\N	t
1824	10	203	1824	KOCHADHAMAN	कोचाधामन	\N	t
1825	10	203	1825	POTHIA	पोठिया	\N	t
1826	10	203	1826	TERHAGACHH	टेढ़ागाछ	\N	t
1827	10	203	1827	THAKURGANJ	ठाकुरगंज	\N	t
1828	10	204	1828	BARAHIYA	बड़हिया प्रखण्ड	\N	t
1829	10	204	1829	CHANNAN	चान्नन	\N	t
1830	10	204	1830	HALSI	HALSI	\N	t
1831	10	204	1831	LAKHISARAI	लखीसराय	\N	t
1832	10	204	1832	PIPARIYA	पिपरिया	\N	t
1833	10	204	1833	RAMGARH CHOWK	रामगढ चौक	\N	t
1834	10	204	1834	SURAJGARHA	सूरजगढ़ा	\N	t
1835	10	205	1835	ALAMNAGAR	आलमनगर	आलमनगर	t
1836	10	205	1836	BIHARIGANJ	बिहारीगंज	बिहारीगंज	t
1837	10	205	1837	CHAUSA	चौसा	चौसा	t
1838	10	205	1838	GAMHARIYA	गम्हरिया	गम्हरिया	t
1839	10	205	1839	GHELARH	घेलढ़	घेलाढ	t
1840	10	205	1840	GWALPARA	ग्वालपारा	ग्वालपारा	t
1841	10	205	1841	KUMARKHAND	कुमारखंड	कुमारखंड	t
1842	10	205	1842	MADHEPURA	मधेपुरा	मधेपुरा	t
1843	10	205	1843	MURLIGANJ	मुरलीगंज	मुरलीगंज	t
1844	10	205	1844	PURANI	पुरानी	पुरैनी	t
1845	10	205	1845	SHANKARPUR	शंकरपुर	शंकरपुर	t
1846	10	205	1846	SINGHESHWAR	सिंगेश्वर-स्थान प्रखण्ड	सिंघेश्वर	t
1847	10	205	1847	UDAKISHUNGANJ	उदाकिशुनगंज	उदाकिशुनगंज	t
1848	10	206	1848	ANDHRATHARHI	अंधराठारी	अंधराठाढ़ी	t
1849	10	206	1849	BABU BARHI	बाबू बरही	बाबूबरही	t
1850	10	206	1850	BASOPATTI	बासोपट्टी	बासोपट्टी	t
1851	10	206	1851	BENIPATTI	बेनीपट्टी	बेनीपट्टी	t
1852	10	206	1852	BISFI	बिस्फी	बिस्फी	t
1853	10	206	1853	GHOGHARDIHA	घोघरडीहा	घोघरडीहा	t
1854	10	206	1854	HARLAKHI	हरलाखी	हरलाखी	t
1855	10	206	1855	JAINAGAR	जयनगर	जयनगर	t
1856	10	206	1856	JHANJHARPUR	झंझारपुर	झंझारपुर	t
5837	29	538	5837	ALAND	भूमि	\N	t
1857	10	206	1857	KALUAHI	कलुआही	कलुआही	t
1858	10	206	1858	KHAJAULI	खजौली	खजौली	t
1859	10	206	1859	LADANIA	लदनिया	लदनिया	t
1860	10	206	1860	LAKHNAUR	लखनौर	लखनौर	t
1861	10	206	1861	LAUKAHA (KHUTAUNA)	लौकहा (खुटौना)	खुटौना	t
1862	10	206	1862	LAUKAHI	लौकही	लौकही	t
1863	10	206	1863	MADHEPUR	मधेपुर	मधेपुर	t
1864	10	206	1864	RAHIKA	रहिका	रहिका	t
1865	10	206	1865	MADHWAPUR	मधवापुर प्रखण्ड	मधवापुर	t
1866	10	206	1866	PANDAUL	पंडौल	पंडौल	t
1867	10	206	1867	PHULPARAS	फुलपरास	फुलपरास	t
1868	10	206	1868	RAJNAGAR	राजनगर	राजनगर	t
1869	10	207	1869	ASARGANJ	असरगंज	\N	t
1870	10	207	1870	BARIYARPUR	बरियारपुर	\N	t
1871	10	207	1871	DHARHARA	धरहरा	\N	t
1872	10	207	1872	JAMALPUR	जमालपुर	\N	t
1873	10	207	1873	KHARAGPUR	खड़गपुर	\N	t
1874	10	207	1874	MUNGER SADAR	मुंगेर सदर	\N	t
1875	10	207	1875	SANGRAMPUR	संग्रामपुर	\N	t
1876	10	207	1876	TARAPUR	तारापुर	\N	t
1877	10	207	1877	TETIABAMBAR	टेटियाबंबर	\N	t
1878	10	208	1878	AURAI	औराई	\N	t
1879	10	208	1879	BANDRA	बांद्रा	\N	t
1880	10	208	1880	BOCHAHAN	बोचहां	\N	t
1881	10	208	1881	GAIGHAT	गायघाट	\N	t
1882	10	208	1882	KANTI	कांति	काँटी	t
1883	10	208	1883	KATRA	कटरा	\N	t
1884	10	208	1884	KURHANI	कुरहनी	\N	t
1885	10	208	1885	MARWAN	मरवन	\N	t
1886	10	208	1886	MINAPUR	मीनापुर	\N	t
1887	10	208	1887	MOTIPUR	मोतीपुर	\N	t
1888	10	208	1888	MURAUL	मुरौल	\N	t
1889	10	208	1889	MUSHAHARI	मुशहरी	\N	t
1890	10	208	1890	PAROO	पारू	\N	t
1891	10	208	1891	SAHEBGANJ	साहेबगंज	\N	t
1892	10	208	1892	SAKRA	सकरा	\N	t
1893	10	208	1893	SARAIYA	सरैया	\N	t
1894	10	209	1894	ASTHAWAN	अस्थावां	\N	t
1895	10	209	1895	BEN	बेन	\N	t
1896	10	209	1896	BIHARSHARIF	बिहारशरीफ	\N	t
1897	10	209	1897	BIND	बाँध	\N	t
1898	10	209	1898	CHANDI	चंडी	\N	t
1899	10	209	1899	EKANGARSARAI	एकंगरसराय	\N	t
1900	10	209	1900	GIRIAK	गिरियक	\N	t
1901	10	209	1901	HARNAUT	हरनौत	\N	t
1902	10	209	1902	HILSA	हिलसा	\N	t
1903	10	209	1903	ISLAMPUR	इस्लामपुर	\N	t
1904	10	209	1904	KARAI PARSURAI	कराय परसुराय	\N	t
1905	10	209	1905	KATRISARAI	कतरीसराय	\N	t
1906	10	209	1906	NAGAR NAUSA	नगर नौसा	\N	t
1907	10	209	1907	NOORSARAI	नूरसराय	\N	t
1908	10	209	1908	PARBALPUR	परबलपुर	\N	t
1909	10	209	1909	RAHUI	राहुई	\N	t
1910	10	209	1910	RAJGIR	राजगीर	\N	t
1911	10	209	1911	SARMERA	सरमेरा	\N	t
1912	10	209	1912	SILAO	सिलाओ	\N	t
1913	10	209	1913	THARTHARI	थरथरी	\N	t
1914	10	210	1914	AKBARPUR	अकबरपुर	\N	t
1915	10	210	1915	GOBINDPUR	गोविंदपुर	\N	t
1916	10	210	1916	HISUA	हिसुआ	\N	t
1917	10	210	1917	KASHICHAK	काशीचक	\N	t
1918	10	210	1918	KAWAKOLE	कावाकोले	\N	t
1919	10	210	1919	MESCAUR	मेसकौर	\N	t
1920	10	210	1920	NARDIGANJ	नारदीगंज	\N	t
1921	10	210	1921	NARHAT	नरहट	\N	t
1922	10	210	1922	NAWADA	नवादा	\N	t
1923	10	210	1923	PAKRI BARAWAN	पकरीबरावां	PAKRIBARAWAN	t
1924	10	210	1924	RAJAULI	रजौली	\N	t
1925	10	210	1925	ROH	आरओएच	\N	t
1926	10	210	1926	SIRDALA	सिरदला	\N	t
1927	10	210	1927	WARISALIGANJ	वारिसलीगंज	\N	t
1928	10	211	1928	BAGAHA-I	बगहा-1	बगहा-1	t
1929	10	211	1929	BAGAHA-II	बगहा-II	बगहा-2	t
1930	10	211	1930	BAIRIA	बैरिया	बैरिया	t
1931	10	211	1931	BETTIAH	बेतिया	बेतिया	t
1932	10	211	1932	BHITAHA	भितहा	भितहां	t
1933	10	211	1933	CHANPATIA	चनपटिया	चनपटिया	t
1934	10	211	1934	GAUNAHA	गौनाहा	गौनाहा	t
1935	10	211	1935	JOGAPATTI	जोगापट्टी	योगापट्टी	t
1936	10	211	1936	LAURIYA	लौरिया	लौरिया	t
1937	10	211	1937	MADHUBANI	मधुबनी	मधुबनी	t
1938	10	211	1938	MAINATAND	मैनाटांड़	मैनाटांड	t
1939	10	211	1939	MAJHAULIA	मझौलिया	मझौलिया	t
1940	10	211	1940	NARKATIAGANJ	नरकटियागंज	नरकटियागंज	t
1941	10	211	1941	NAUTAN	नौतन	नौतन	t
1942	10	211	1942	PIPRASI	पिपरासी	पिपरासी	t
1943	10	211	1943	RAMNAGAR	रामनगर	रामनगर	t
1944	10	211	1944	SIKTA	सिक्ता	सिकटा	t
1945	10	211	1945	THAKRAHAN	ठकराहां	ठकराहां	t
1946	10	212	1946	ATHAMALGOLA	अथमलगोला	अथमलगोला	t
1947	10	212	1947	BAKHTIARPUR	बख्तियारपुर	बख्तियारपुर	t
1948	10	212	1948	BARH	बाढ़	बाढ	t
1949	10	212	1949	BELCHCHI	बेल्ची	बेलछी	t
1950	10	212	1950	BIHTA	बिहटा	बिहटा	t
1951	10	212	1951	BIKRAM	बिक्रम	बिक्रम	t
1952	10	212	1952	DANIYAWAN	दनियावां	दनियावां	t
1953	10	212	1953	DHANARUA	धनरुआ	धनरूआ	t
1954	10	212	1954	DINAPUR	दीनापुर	दानापुर	t
1955	10	212	1955	DULHIN BAZAR	दुल्हिन बाजार	दुल्हिन बाजार	t
1956	10	212	1956	FATUHA	फतुहा	फतुहॉ	t
1957	10	212	1957	GHOSWARI	घोसवारी	घोसवरी	t
1958	10	212	1958	KHUSRUPUR	खुसरूपुर	खुसरुपुर	t
1959	10	212	1959	MANER	मनेर	मनेर	t
1960	10	212	1960	MASAURHI	मसौर्ही	मसौढ़ी	t
1961	10	212	1961	MOKAMA	मोकामा	मोकामा	t
1962	10	212	1962	NAUBATPUR	नौबतपुर	नौबतपुर	t
1963	10	212	1963	PALIGANJ	पालीगंज	पालीगंज	t
1964	10	212	1964	PANDARAK	पंडारक	पंडारक	t
1965	10	212	1965	PATNA SADAR	पटना सदर	पटना सदर	t
1966	10	212	1966	PHULWARI	फुलवारी	फुलवारीशरीफ	t
1967	10	212	1967	PUNPUN	पुनपुन	पुनपुन	t
1968	10	212	1968	SAMPATCHAK	संपतचक	संपतचक	t
1969	10	213	1969	ADAPUR	आदापुर	\N	t
1970	10	213	1970	ARERAJ	अरेराज	\N	t
1971	10	213	1971	BANJARIYA	बंजरिया	\N	t
1972	10	213	1972	BANKATWA	बनकटवा	\N	t
1973	10	213	1973	CHAKIA (PIPRA)	चकिया (पिपरा)	\N	t
1974	10	213	1974	CHAWRADANO	छौरादानो	\N	t
1975	10	213	1975	CHIRAIYA	चिरैया	\N	t
1976	10	213	1976	DHAKA	ढाका	\N	t
1977	10	213	1977	GHORASAHAN	घोड़ासहन	\N	t
1978	10	213	1978	HARSIDHI	हरसिद्धि	\N	t
1979	10	213	1979	KALYANPUR	कल्याणपुर	\N	t
1980	10	213	1980	KESARIA	केसरिया	\N	t
1981	10	213	1981	KOTWA	कोटवा	\N	t
1982	10	213	1982	MADHUBAN	मधुबन	\N	t
1983	10	213	1983	MEHSI	मेहसी	\N	t
1984	10	213	1984	MOTIHARI	मोतिहारी	\N	t
1985	10	213	1985	PAHARPUR	पहाड़पुर	\N	t
1986	10	213	1986	PAKRIDAYAL	पकड़ीदयाल	\N	t
1987	10	213	1987	PATAHI	पताही	\N	t
1988	10	213	1988	PHENHARA	फेनहारा	\N	t
1989	10	213	1989	PIPRA KOTHI	पिपराकोठी	\N	t
1990	10	213	1990	RAMGARHWA	रामगढ़वा	\N	t
1991	10	213	1991	RAXAUL	रक्सौल	\N	t
1992	10	213	1992	SANGRAMPUR	संग्रामपुर	\N	t
1993	10	213	1993	SUGAULI	सुगौली	\N	t
1994	10	213	1994	TETARIYA	तेतरिया	\N	t
1995	10	213	1995	TURKAULIA	तुरकौलिया	\N	t
1996	10	214	1996	AMOUR	प्रणय	\N	t
1997	10	214	1997	BAISA	बैसा	\N	t
1998	10	214	1998	BAISI	बैसी	\N	t
1999	10	214	1999	BANMANKHI	बनमनखी	\N	t
2000	10	214	2000	BARHARA	बरहरा	\N	t
2001	10	214	2001	BHAWANIPUR	भवानीपुर	\N	t
2002	10	214	2002	DAGRAUA	डगरुआ	\N	t
2003	10	214	2003	DHAMDAHA	धमदाहा	\N	t
2004	10	214	2004	JALALGARH	जलालगढ़	\N	t
2005	10	214	2005	KASBA	कस्बा	\N	t
2006	10	214	2006	KRITYANAND NAGAR	कृत्यानंद नगर	\N	t
2007	10	214	2007	PURNIA EAST	पूर्णिया पूर्व	\N	t
2008	10	214	2008	RUPOULI	रुपौली	\N	t
2009	10	214	2009	SRINAGAR	श्रीनगर	\N	t
2010	10	215	2010	AKORHIGOLA	अकोढ़ीगोला	अकोढ़ीगोला	t
2011	10	215	2011	BIKRAMGANJ	बिक्रमगंज	बिक्रमगंज	t
2012	10	215	2012	CHENARI	चेनारी	चेनारी	t
2013	10	215	2013	DAWATH	दावथ	दावथ	t
2014	10	215	2014	DEHRI	डेहरी	डेहरी	t
2015	10	215	2015	DINARA	दिनारा	दिनारा	t
2016	10	215	2016	KARAKAT	काराकाट लोक सभा निर्वाचन क्षेत्र	काराकाट	t
2017	10	215	2017	KARGAHAR	करगहर	करगहर	t
2018	10	215	2018	KOCHAS	कोचस	कोचस	t
2019	10	215	2019	NASRIGANJ	Nasriganj	नासरीगंज	t
2020	10	215	2020	NAWHATTA	नौहट्टा	नौहट्टा	t
2021	10	215	2021	NOKHA	नोखा	नोखा	t
2022	10	215	2022	RAJPUR	राजपुर	राजपुर	t
2023	10	215	2023	ROHTAS	रोहतास	रोहतास	t
2024	10	215	2024	SANJHOULI	संझौली	संझौली	t
2025	10	215	2025	SASARAM	सासाराम	सासाराम	t
2026	10	215	2026	SHEOSAGAR	श्योसागर	शिवसागर	t
2027	10	215	2027	SURAJPURA	सूरजपुरा	सूर्यपुरा	t
2028	10	215	2028	TILOUTHU	तिलौथू	तिलौथू	t
2029	10	216	2029	BANMA ITAHARI	बनमा इटाहारी	बनमा इटहरी	t
2030	10	216	2030	KAHARA	कहारा	कहरा	t
2031	10	216	2031	MAHISHI	महिषी	महिषी	t
2032	10	216	2032	NAUHATTA	नौहट्टा	नवहट्टा	t
2033	10	216	2033	PATARGHAT	पतरघट	पतरघट	t
2034	10	216	2034	SALKHUA	सलखुआ	सलखुआ	t
2035	10	216	2035	SATTAR KATTAIYA	सत्तार कटैया	सत्तरकटैया	t
2036	10	216	2036	SIMRI BAKHTIARPUR	सिमरी बख्तियारपुर	सिमरीबख्तियारपुर	t
2037	10	216	2037	SONBARSA	सोनबरसा	सोनबरसा	t
2038	10	216	2038	SOUR BAZAR	सौरबाजार	सौरबाजार	t
2039	10	217	2039	BIBHUTPUR	बिभूतपुर	\N	t
2040	10	217	2040	BITHAN	बिथान	\N	t
2041	10	217	2041	DALSINGHSARAI	Dalsinghsarai	\N	t
2042	10	217	2042	HASANPUR	हसनपुर	\N	t
2043	10	217	2043	KALYANPUR	कल्याणपुर	\N	t
2044	10	217	2044	KHANPUR	खानपुर	\N	t
2045	10	217	2045	MOHANPUR	मोहनपुर	\N	t
2046	10	217	2046	MOHIUDDINAGAR	मोहिउद्दीननगर	\N	t
2047	10	217	2047	MORWA	मोरवा	\N	t
2048	10	217	2048	PATORI	पटोरी	\N	t
2049	10	217	2049	PUSA	पूसा	\N	t
2050	10	217	2050	ROSERA	रोसेरा	\N	t
2051	10	217	2051	SAMASTIPUR	समस्तीपुर	\N	t
2052	10	217	2052	SARAIRANJAN	सरायरंजन	\N	t
2053	10	217	2053	SHIVAJI NAGAR	शिवाजी नगर	\N	t
2054	10	217	2054	SINGHIA	सिंघिया	\N	t
2055	10	217	2055	TAJPUR	ताजपुर	\N	t
2056	10	217	2056	UJIARPUR	उजियारपुर लोक सभा निर्वाचन क्षेत्र	\N	t
2057	10	217	2057	VIDYAPATI NAGAR	विद्यापति नगर	\N	t
2058	10	217	2058	WARISNAGAR	वारिसनगर	\N	t
2059	10	218	2059	AMNOUR	अमनौर	\N	t
2060	10	218	2060	BANIAPUR	बनियापुर	\N	t
2061	10	218	2061	CHHAPRA	छपरा	\N	t
2062	10	218	2062	DARIAPUR	दरियापुर	\N	t
2063	10	218	2063	DIGHWARA	दिघवारा	\N	t
2064	10	218	2064	EKMA	एकमा	\N	t
2065	10	218	2065	GARKHA	गरखा	\N	t
2066	10	218	2066	ISUAPUR	इसुआपुर	\N	t
2067	10	218	2067	JALALPUR	जलालपुर	\N	t
2068	10	218	2068	LAHLADPUR	लहलादपुर	\N	t
2069	10	218	2069	MAKER	निर्माता	\N	t
2070	10	218	2070	MANJHI	मांझी	\N	t
2071	10	218	2071	MARHAURAH	मढ़ौरा	\N	t
2072	10	218	2072	MASHRAKH	मशरख	\N	t
2073	10	218	2073	NAGRA	नगरा	\N	t
2074	10	218	2074	PANAPUR	पानापुर	\N	t
2075	10	218	2075	PARSA	परसा	\N	t
2076	10	218	2076	REVELGANJ	रिवेलगंज	\N	t
2077	10	218	2077	SONEPUR	सोनेपुर	\N	t
2078	10	218	2078	TARAIYA	तरैया	\N	t
2079	10	219	2079	ARIARI	अरियारी	अरियरी	t
2080	10	219	2080	BARBIGHA	बरबीघा	बरबीघा	t
2081	10	219	2081	CHEWARA	चेवारा	चेवाड़ा	t
2082	10	219	2082	GHATKUSUMBHA	घाटकुसुम्भा	घाटकुसुम्भा	t
2083	10	219	2083	SHEKHOPUR SARAI	शेखोपुर सराय	शेखोपुरसराय	t
2084	10	219	2084	SHEIKHPURA	शेखपुरा	शेखपुरा	t
2085	10	220	2085	DUMARI KATSARI	डुमरी कटसरी	डुमरी कटसरी	t
2086	10	220	2086	PIPRAHI	पिपराही	पिपराही	t
2087	10	220	2087	PURNAHIYA	पुरनहिया	पुरनहिया	t
2088	10	220	2088	SHEOHAR	शिवहर	शिवहर	t
2089	10	220	2089	TARIYANI	तरियानी	तरियानी	t
2090	10	221	2090	BAIRGANIA	बैरगनिया	\N	t
2091	10	221	2091	BAJPATTI	बाजपट्टी	\N	t
2092	10	221	2092	BATHANAHA	बथनाहा	\N	t
2093	10	221	2093	BELSAND	बेलसंड	\N	t
2094	10	221	2094	BOKHRA	बोखड़ा	\N	t
2095	10	221	2095	CHORAUT	चोरौत	\N	t
2096	10	221	2096	DUMRA	डुमरा	\N	t
2097	10	221	2097	MAJORGANJ	मेजरगंज	\N	t
2098	10	221	2098	NANPUR	नानपुर	\N	t
2099	10	221	2099	PARIHAR	परिहार	\N	t
2100	10	221	2100	PARSAUNI	परसौनी	\N	t
2101	10	221	2101	PUPRI	पुपरी	\N	t
2102	10	221	2102	RIGA	रीगा	\N	t
2103	10	221	2103	RUNNISAIDPUR	रून्नीसैदपुर	\N	t
2104	10	221	2104	SONBARSA	सोनबरसा	\N	t
2105	10	221	2105	SUPPI	सुप्पी	\N	t
2106	10	221	2106	SURSAND	सुरसंड	\N	t
2107	10	222	2107	ANDAR	अंदर	आन्दर	t
2108	10	222	2108	BARHARIA	बड़हरिया	बड़हरिया	t
2109	10	222	2109	BASANTPUR	बसंतपुर	बसंतपुर	t
2110	10	222	2110	BHAGWANPUR HAT	भगवानपुर हाट	भगवानपुर हाट	t
2111	10	222	2111	DARAULI	दरौली	दरौली	t
2112	10	222	2112	DARAUNDHA	दरौंदा	दरौन्दा	t
2113	10	222	2113	GORIAKOTHI	गोरियाकोठी	गोरेयाकोठी	t
2114	10	222	2114	GUTHANI	गुठनी	गुठनी	t
2115	10	222	2115	HASAN PURA	हसन पुरा	हसनपुरा	t
2116	10	222	2116	HUSSAINGANJ	Hussainganj	हुसैनगंज	t
2117	10	222	2117	LAKRI NABIGANJ	लकरी नबीगंज	लकड़ी नबीगंज	t
2118	10	222	2118	MAHARAJGANJ	महाराजगंज	महराजगंज	t
2119	10	222	2119	MAIRWA	मैरवा	मैरवा	t
2120	10	222	2120	NAUTAN	नौतन	नौतन	t
2121	10	222	2121	PACHRUKHI	पचरुखी	पचरुखी	t
2122	10	222	2122	RAGHUNATHPUR	रघुनाथपुर	रघुनाथपुर	t
2123	10	222	2123	SISWAN	सिसवन	सिसवन	t
2124	10	222	2124	SIWAN	सिवान	सिवान सदर	t
2125	10	222	2125	ZIRADEI	ज़िरादेई	जीरादेई	t
2126	10	223	2126	BASANTPUR	बसंतपुर	\N	t
2127	10	223	2127	CHHATAPUR	छातापुर	\N	t
2128	10	223	2128	KISHANPUR	किशनपुर	\N	t
2129	10	223	2129	MARAUNA	मरौना	\N	t
2130	10	223	2130	NIRMALI	निर्मली	\N	t
2131	10	223	2131	PIPRA	पिपरा	\N	t
2132	10	223	2132	PRATAPGANJ	प्रतापगंज	\N	t
2133	10	223	2133	RAGHOPUR	राघोपुर	\N	t
2134	10	223	2134	SARAIGARH BHAPTIYAHI	सरायगढ़ भपटियाही	\N	t
2135	10	223	2135	SUPAUL	सुपौल	\N	t
2136	10	223	2136	TRIBENIGANJ	ट्राइबेनीगंज	\N	t
2137	10	224	2137	BHAGWANPUR	भगवानपुर	\N	t
2138	10	224	2138	BIDUPUR	बिदुपुर	\N	t
2139	10	224	2139	CHEHRAKALA	चेहराकला	\N	t
2140	10	224	2140	DESRI	देसरी	\N	t
2141	10	224	2141	GARAUL	गरौल	\N	t
2142	10	224	2142	HAJIPUR	हाजीपुर	\N	t
2143	10	224	2143	JANDAHA	जंदाहा	\N	t
2144	10	224	2144	LALGANJ	लालगंज	\N	t
2145	10	224	2145	MAHNAR	महनार	\N	t
2146	10	224	2146	MAHUA	महुआ	\N	t
2147	10	224	2147	PATEDHI BELSAR	पटेढ़ी बेलसर	\N	t
2148	10	224	2148	PATEPUR	पातेपुर	\N	t
2149	10	224	2149	RAGHOPUR	राघोपुर	\N	t
2150	10	224	2150	RAJAPAKAR	राजापाकर	\N	t
2151	10	224	2151	SAHDEI BUZURG	सहदेई बुजुर्ग	\N	t
2152	10	224	2152	VAISHALI	वैशाली	\N	t
2153	11	225	2153	NANDOK	नंदोक	\N	t
2154	11	741	2154	PAKYONG	पाकयोंग	\N	t
2155	11	226	2155	CHUNGTHANG	चुंगथांग	\N	t
2156	11	226	2156	MANGAN	मंगन	\N	t
2157	11	227	2157	NAMCHI	नामची	\N	t
2158	11	227	2158	RAVANGLA	Ravangla	\N	t
2159	11	228	2159	GYALSHING	गेजिंग	\N	t
2160	11	742	2160	SORENG	सोरेंग	\N	t
2161	12	229	2161	BORDUMSA	बोर्डुम्सा	\N	t
2162	12	229	2162	CHANGLANG	चांगलांग	\N	t
2166	12	229	2166	Khagam-Miao	खगम-मियाओ	\N	t
2167	12	229	2167	NAMPONG	नामपोंग	NAMPONG	t
2169	12	230	2169	ANINI-MEPI	अनिनी-मेपी	\N	t
2172	12	231	2172	BAMENG	बामेंग	BAMENG	t
2174	12	231	2174	CHAYANGTAJO	चायंगताजो	\N	t
2175	12	723	2175	PAKKEKESSANG	पक्केकेसांग	\N	t
2180	12	231	2180	SEPPA	सेप्पा	\N	t
2186	12	232	2186	MEBO	मेबो	\N	t
2189	12	679	2189	PANGIN	पैंगिन	\N	t
2192	12	677	2192	CHAMBANG	चंबांग	\N	t
2193	12	233	2193	DAMIN	डेमिन	\N	t
2195	12	233	2195	KOLORIANG	कोलोरियांग	\N	t
2196	12	233	2196	NYAPIN	न्यापिन	\N	t
2197	12	677	2197	PALIN	पॉलिन	\N	t
2202	12	677	2202	TALI	ताली	\N	t
2207	12	628	2207	HAWAI-WALONG	हवाई-वालोंग	\N	t
2208	12	628	2208	HAYULIANG	ह्युलिआंग	\N	t
2214	12	234	2214	TEZU	तेजु	\N	t
2216	12	234	2216	WAKRO	वाकरो	\N	t
2218	12	235	2218	HUNLI-KRONLI	हुनली-क्रोनली	HUNLI KRONLI	t
2222	12	235	2222	ROING	रोइंग	\N	t
2225	12	236	2225	HONG-HARI	हाँग-हरि	HONG-HARI	t
2232	12	718	2232	TAMEN-RAGA	तामें-रागा	TAMEN-RAGA	t
2233	12	236	2233	ZIRO-I	जीरो-I	ZIRO-I	t
2236	12	236	2236	ZIRO-II	जीरो-द्वितीय	\N	t
2238	12	237	2238	DOIMUKH	दोईमुख	\N	t
2243	12	237	2243	SAGALEE	सागाली	\N	t
2247	12	238	2247	JANG-THINGBU	जंग-थिंगबू	\N	t
2249	12	238	2249	LUMLA	लुमला	\N	t
2251	12	238	2251	TAWANG	तवांग	\N	t
2270	12	240	2270	MARIYANG	मरियांग	\N	t
2271	12	240	2271	TUTING	तूतिंग	\N	t
2272	12	240	2272	YINGKIONG	यिंगकियोंग	\N	t
2275	12	241	2275	GIBA	गीबा	\N	t
2276	12	241	2276	DAPORIJO	डेपोरिजो	\N	t
2278	12	241	2278	DUMPORIJO	डम्पोरिजो	\N	t
2281	12	241	2281	NACHO	नाचो	\N	t
2285	12	241	2285	TALIHA	तलिहा	\N	t
2287	12	242	2287	DIRANG	दिरांग	\N	t
2289	12	242	2289	KALAKTANG	कलाक्तंग	\N	t
2294	12	242	2294	THRIZINO	थ्रिज़िनो	\N	t
2299	12	243	2299	ALONG WEST	पश्चिम के साथ	\N	t
2300	12	724	2300	BASAR	बसर	\N	t
2303	12	719	2303	GENSI	जेनसी	\N	t
2305	12	679	2305	KAYING PAYUM	कायिंग पायुम	\N	t
2307	12	243	2307	LIROMOBA-YOMCHA	लिरोमोबा-योमचा	\N	t
2309	12	725	2309	MECHUKA-TATO	मेचुका-टाटो	\N	t
2311	12	679	2311	RUMGONG	रमगोंग	\N	t
2313	13	244	2313	DHANSIRIPAR	धनसिरीपार	\N	t
2314	13	244	2314	KUHUBOTO	कुहुबोटो	\N	t
2315	13	244	2315	MEDZIPHEMA	मेडज़िपेमा	\N	t
2316	13	244	2316	NIULAND	न्यूलैंड	\N	t
2317	13	245	2317	CHIEPHOBOZOU	चीफ़ोबोज़ोउ	\N	t
2318	13	245	2318	JAKHAMA	जखामा	\N	t
2319	13	613	2319	JALUKIE	जलुकी	\N	t
2320	13	245	2320	KOHIMA	कोहिमा	\N	t
2321	13	613	2321	PEREN	पेरेन	\N	t
2322	13	613	2322	TENNING	टेनिंग	\N	t
2323	13	245	2323	TSEMINYU	त्सेमिन्यु	\N	t
2324	13	246	2324	CHANGTONGYA	चांगटोंग्या	\N	t
2325	13	246	2325	KUBOLONG	कुबोलोंग	\N	t
2326	13	246	2326	LONGCHEM	लॉन्गकेम	\N	t
2327	13	246	2327	MANGKOLEMBA	मैंगकोलेम्बा	\N	t
2328	13	246	2328	ONGPANGKONG(NORTH)	ओंगपांगकोंग(उत्तर)	\N	t
2329	13	246	2329	ONGPANGKONG(SOUTH)	ओंगपांगकोंग(दक्षिण)	\N	t
2330	13	247	2330	CHEN	चेन	\N	t
2331	13	247	2331	MON	सोमवार	\N	t
2332	13	247	2332	PHOMCHING	फोमचिंग	\N	t
2333	13	247	2333	TIZIT	टिज़िट	\N	t
2334	13	247	2334	TOBU	टोबू	\N	t
2335	13	247	2335	WAKCHING	वाकिंग	\N	t
2336	13	248	2336	KIKRUMA	किक्रुमा	\N	t
2337	13	248	2337	MELURI	मेलुरी	\N	t
2338	13	248	2338	PFUTSERO	PFUTSERO	\N	t
2339	13	248	2339	PHEK	PHEK	\N	t
2340	13	248	2340	SEKRUZU	SEKRUZU	\N	t
2341	13	249	2341	CHARE	चरे	\N	t
2342	13	249	2342	CHESSORE	चेसोर	\N	t
2343	13	249	2343	LONGKHIM	लोंगखिम	\N	t
2344	13	249	2344	NOKLAK	नोक्लाक	\N	t
2345	13	249	2345	NOKSEN	नोकसेन	\N	t
2346	13	249	2346	SANGSANGYU	संगसांग्यु	\N	t
2347	13	249	2347	SHAMATOR	शमेटर	\N	t
2348	13	249	2348	THONOKNYU	Thonoknyu	\N	t
2349	13	250	2349	BHANDARI	भंडारी	\N	t
2350	13	250	2350	CHUKITONG	चुकिटोंग	\N	t
2351	13	250	2351	SANIS	SANIS	\N	t
2352	13	250	2352	WOKHA	वोखा	\N	t
2353	13	250	2353	WOZHURO-RALAN	वोज़ुरो-रालान	\N	t
2354	13	251	2354	AKULUTO	अकुलुतो	\N	t
2355	13	251	2355	GHATHASHI	घाटशी	\N	t
2356	13	251	2356	SATAKHA	सताखा	\N	t
2357	13	251	2357	TOKIYE	टोकिये	\N	t
2358	13	251	2358	ZUNHEBOTO	जुन्हेबोटो	\N	t
2359	14	252	2359	BISHNUPUR	बिश्नुपुर	\N	t
2360	14	252	2360	MOIRANG	मोइरांग	\N	t
2361	14	253	2361	CHAKPIKARONG	चकपिकरोंग	\N	t
2362	14	253	2362	CHANDEL	चंदेल	\N	t
2363	14	716	2363	MACHI	माची	\N	t
2364	14	716	2364	TENGNOUPAL	टेंग्नोउपल	\N	t
2368	14	256	2368	HAORANGSABAL	हाओरंगसबल	HAORANGSABAL	t
2369	14	256	2369	WANGOI	वांगोई	WANGOI	t
2370	14	712	2370	KANGPOKPI	कांगपोकपी	\N	t
2371	14	257	2371	PAOMATA	पाओमाटा	\N	t
2372	14	257	2372	PURUL	पुरुल	\N	t
2373	14	712	2373	SAIKUL	सैकुल	\N	t
2374	14	712	2374	SAITU GAMPHAZOL	सैतु गम्फाज़ोल	\N	t
2375	14	257	2375	TADUBI	ताडुबी	\N	t
2376	14	714	2376	NUNGBA	नुंगबा	\N	t
2377	14	258	2377	TAMEI	तमई	\N	t
2378	14	258	2378	TAMENGLONG	तामेंगलांग	\N	t
2379	14	258	2379	TOUSEM	TOUSEM	\N	t
2380	14	711	2380	KAKCHING	कचिंग	\N	t
2381	14	259	2381	THOUBAL	थौबल	\N	t
2382	14	260	2382	CHINGAI	चिंगाई	\N	t
2383	14	717	2383	KAMJONG	कामजोंग	\N	t
2384	14	717	2384	KASOM KHULLEN	कसोम खुल्लेन	\N	t
2385	14	717	2385	PHUNGYAR	फुंगयार	\N	t
2386	14	260	2386	UKHRUL	उखरूल	\N	t
2387	15	261	2387	AIBAWK	एआईबीओके	\N	t
2388	15	261	2388	DARLAWN	डार्लॉन	\N	t
2389	15	727	2389	PHULLEN	फुललेन	\N	t
2390	15	261	2390	THINGSULTHLIAH	थिंग्सुल्थलिया	\N	t
2391	15	261	2391	TLANGNUAM	TLANGNUAM	\N	t
2392	15	262	2392	KHAWBUNG	ख्वाबुंग	\N	t
2393	15	728	2393	KHAWZAWL	ख्वाज़वल	\N	t
2394	15	727	2394	NGOPA	एनजीओपीए	\N	t
2395	15	263	2395	THINGDAWL	थिंगडॉल	\N	t
2396	15	264	2396	BUNGTLANG SOUTH	बंग्लांग दक्षिण	\N	t
2397	15	264	2397	CHAWNGTE	चावंगते	\N	t
2398	15	264	2398	LAWNGTLAI	लॉन्गत्लाई	\N	t
2399	15	264	2399	SANGAU	संगौ	\N	t
2400	15	265	2400	BUNGHMUN	बंगमुन	\N	t
2401	15	726	2401	HNAHTHIAL	हनाथियाल	\N	t
2402	15	265	2402	LUNGLEI	लुंगलेई	\N	t
2403	15	265	2403	LUNGSEN	लुंगसेन	\N	t
2404	15	266	2404	REIEK	रेइक	\N	t
2405	15	266	2405	WEST PHAILENG	वेस्ट फेलेन्ग	\N	t
2406	15	266	2406	ZAWLNUAM	ज़वलनुआम	\N	t
2407	15	267	2407	SAIHA	सैहा	\N	t
2409	15	267	2409	TUIPANG	तुइपांग	\N	t
2410	16	269	2410	Ambassa	अंबासा	আমবাসা	t
2411	16	269	2411	Chawmanu	चौमनु	ছাওমনু	t
2412	16	269	2412	Dumburnagar	डुम्बुरनगर	ডম্বুরনগর	t
2413	16	269	2413	Manu	मनु	মনু	t
2414	16	269	2414	Salema	सलेमा	সালেমা	t
2415	16	270	2415	Damcherra	दमचेर्रा	দামছড়া	t
2416	16	270	2416	Dasda	दसदा	দশদা	t
2417	16	655	2417	Gournagar	गौरनगर	গৌরনগর	t
2418	16	270	2418	Jampui Hills	जम्पुई हिल्स	জম্পুইহিলস	t
2419	16	270	2419	Kadamtala	कदमताला	কদমতলা	t
2420	16	655	2420	Kumarghat	कुमारघाट	কুমারঘাট	t
2421	16	270	2421	Panisagar	पानीसागर	পানিসাগর	t
2422	16	655	2422	Pecharthal	पिचरथल	পেঁচারথল	t
2423	16	654	2423	Amarpur	अमरपुर	অমরপুর	t
2424	16	271	2424	Bokafa	बोकाफा	বকাফা	t
2425	16	271	2425	Hrishyamukh	हृष्यमुख	ঋষ্যমুখ	t
2426	16	654	2426	Kakraban	ककराबन	কাঁকড়াবন	t
2427	16	654	2427	Karbook	कारबुक	করবুক	t
2428	16	654	2428	Killa	किल्ला	কিল্লা	t
2429	16	654	2429	Matabari	माताबारी	মাতাবাড়ী	t
2430	16	654	2430	Ompi	ओमपी	ওম্পি	t
2431	16	271	2431	Rajnagar	राजनगर	রাজনগর	t
2432	16	271	2432	Rupaichari	रुपइचारी	রুপাইছড়ি	t
2433	16	271	2433	Satchand	शतचंद	সাঁতচাদ	t
2434	16	653	2434	Bishalgarh	बिशालगढ़	বিশালগড়	t
2435	16	653	2435	Boxanagar	बक्सानगर	বক্সনগর	t
2436	16	272	2436	Dukli	डुकली	ডুকলি	t
2437	16	272	2437	Hezamara	हेज़ामारा	হেজামারা	t
2438	16	653	2438	Jampuijala	जम्पुइजाला	জম্পুইজলা	t
2439	16	272	2439	Jirania	जिरानिया	জিরানিয়া	t
2440	16	652	2440	Kalyanpur	कल्याणपुर	কল্যাণপুর	t
2441	16	653	2441	Kathalia	कथलिया	কাঁঠালিয়া	t
2442	16	652	2442	Khowai	खोवाई	খোয়াই	t
2443	16	272	2443	Mandwai	मांडवई	মান্দাই	t
2444	16	653	2444	Nalchar	नलचर	নলছর	t
2445	16	272	2445	Mohanpur	मोहनपुर	মোহনপুর	t
2446	16	652	2446	Mungiakami	मुंगियाकामी	মুঙ্গিয়াকামী	t
2447	16	652	2447	Padmabil	पद्माबिल	পদ্মবিল	t
2448	16	652	2448	Teliamura	तेलियामुरा	তেলিয়ামুড়া	t
2449	16	652	2449	Tulashikhar	तुलाशिखर	তুলাশিখর	t
2450	17	273	2450	DAMBO RONGJENG	डम्बो रोंगजेंग	\N	t
2451	17	656	2451	KHARKUTTA	खरकुट्टा	\N	t
2452	17	656	2452	RESUBELPARA	Resubelpara	\N	t
2453	17	273	2453	SAMANDA	समंदा	\N	t
2454	17	273	2454	SONGSAK	सोंगसाक	\N	t
2455	17	274	2455	KHADARSHNONG-LAITKROH	खदरश्नोंग-लाइत्क्रोह	\N	t
2456	17	274	2456	MAWKYNREW	मावकिनरेव	\N	t
2457	17	274	2457	MAWPHLANG	मावफलांग	\N	t
2458	17	274	2458	MAWRYNGKNENG	मावरिंगकेनेंग	\N	t
2459	17	274	2459	MAWSYNRAM	मौसिनराम	\N	t
2460	17	274	2460	MYLLIEM	माइलीम	\N	t
2461	17	274	2461	PYNURSLA	पाइनुरस्ला	\N	t
2462	17	274	2462	SHELLA BHOLAGANJ	शैला भोलागंज	\N	t
2463	17	275	2463	AMLAREM	अमलरेम	\N	t
2464	17	657	2464	KHLIEHRIAT	खलीहरियात	\N	t
2465	17	275	2465	LASKEIN	लास्केन	\N	t
2466	17	657	2466	SAIPUNG	सैपुंग	\N	t
2467	17	275	2467	THADLASKEIN	थड्लास्केन	\N	t
2468	17	276	2468	JIRANG	जिरांग	\N	t
2469	17	276	2469	UMLING	उमलिंग	\N	t
2470	17	276	2470	UMSNING	उम्सनिंग	\N	t
2471	17	277	2471	BAGHMARA	बाघमारा	\N	t
2472	17	277	2472	CHOKPOT	चोकपोट	\N	t
2473	17	277	2473	GASUAPARA	गैसुआपारा	\N	t
2474	17	277	2474	RONGARA	रोंगारा	\N	t
2475	17	663	2475	BETASING	शर्त लगाना	\N	t
2476	17	278	2476	DADENGGIRI	दादेंगिरि	DADENGGIRI	t
2477	17	278	2477	DALU	डालू	\N	t
2478	17	278	2478	GAMBEGRE	गैम्बेग्रे	\N	t
2479	17	278	2479	RONGRAM	रोन्ग्राम	\N	t
2480	17	278	2480	SALSELLA	साल्सेला	\N	t
2481	17	278	2481	TIKRIKILLA	टिकरीकिल्ला	\N	t
2482	17	663	2482	ZIKZAK	ज़िकज़ैक	\N	t
2483	17	740	2483	MAIRANG	मायरंग	\N	t
2484	17	658	2484	MAWKYRWAT	मावकीरवाट	\N	t
2485	17	279	2485	MAWSHYNRUT	मावशिनरुट	\N	t
2486	17	740	2486	MAWTHADRAISHAN	मावठरायशान	\N	t
2487	17	279	2487	NONGSTOIN	नोंगस्टोइन	\N	t
2488	17	658	2488	RANIKOR	रानीकोर	\N	t
2489	18	739	2489	BAJALI	बाजाली	\N	t
2490	18	280	2490	BARPETA	बारपेटा	\N	t
2491	18	739	2491	BHABANIPUR	भबनिपुर	\N	t
2492	18	280	2492	CHAKCHAKA	चकाचक	\N	t
2493	18	280	2493	CHENGA	चेंगा	\N	t
2494	18	280	2494	GOBARDHANA	गोबर्धना	\N	t
2495	18	280	2495	GOMAPHULBARI	गोमाफुलबाड़ी	\N	t
2496	18	616	2496	JALAH	जलाहा	\N	t
2497	18	280	2497	MANDIA	मंडिया	\N	t
2498	18	280	2498	PAKABETBARI	पकाबेटबारी	\N	t
2499	18	280	2499	RUPOSHI	रूपोशी	\N	t
2500	18	280	2500	SARUKHETRI	सरुखेत्री	\N	t
2501	18	281	2501	BOITAMARI	बोइटामारी	\N	t
2502	18	612	2502	BOROBAZAR	बोरोबाजार	\N	t
2503	18	281	2503	DANGTOL	डांगटोल	\N	t
2504	18	612	2504	MANIKPUR	मानिकपुर	\N	t
2505	18	612	2505	SIDLI-CHIRANG	सिडली-चिरांग	\N	t
2506	18	281	2506	SRIJANGRAM	सृजनग्राम	\N	t
2507	18	281	2507	TAPATTARY	टेपटरी	\N	t
2508	18	282	2508	BANSKANDI	बांसकांडी	\N	t
2509	18	282	2509	BARJALENGA	बरजालेंगा	\N	t
2510	18	282	2510	BINNAKANDI	बिन्नाकांडी	\N	t
2511	18	282	2511	BORKHOLA	बोरखोला	\N	t
2512	18	282	2512	KALAIN	कलैन	\N	t
2513	18	282	2513	KATIGORAH	कटिगोराह	\N	t
2514	18	282	2514	LAKHIPUR	लखीपुर	\N	t
2515	18	282	2515	NARSINGPUR	नरसिंहपुर	\N	t
2516	18	282	2516	PALONGHAT	पालोंघाट	\N	t
2517	18	282	2517	RAJABAZAR	Rajabazar	\N	t
2518	18	282	2518	SALCHAPRA	सलचपरा	\N	t
2519	18	282	2519	SILCHAR	सिलचर	\N	t
2520	18	282	2520	SONAI	सोनाई	\N	t
2521	18	282	2521	TAPANG	तपंग	\N	t
2522	18	282	2522	UDHARBOND	उधारबॉन्ड	\N	t
2523	18	283	2523	BECHIMARI	बेचिमारी	\N	t
2527	18	283	2527	DALGAON-SIALMARI	दलगांव-सियालमारी	\N	t
2528	18	283	2528	KALAIGAON	कलाईगांव	\N	t
2535	18	283	2535	PACHIM-MANGALDAI	पछिम-मंगलदै	\N	t
2537	18	283	2537	PUB-MANGALDAI	पब-मंगलदाई	\N	t
2540	18	283	2540	SIPAJHAR	सिपाझार	\N	t
2544	18	284	2544	SISSIBORGAON	सिसिबोरगांव	\N	t
2545	18	284	2545	BORDOLONI	बोर्डोलोनी	\N	t
2546	18	284	2546	DHEMAJI	धेमाजी	\N	t
2547	18	284	2547	MACHKHOWA	मचखोवा	\N	t
2548	18	284	2548	MURKONGSELEK	मुरकोंगसेलेक	\N	t
2549	18	285	2549	AGOMANI	एगोमानी	\N	t
2550	18	294	2550	BILASIPARA	बिलासीपारा	\N	t
2551	18	285	2551	BIRSHING-JARUA	बिरशिंग-जरूआ	\N	t
2552	18	294	2552	CHAPAR SALKOCHA	छापर सालकोचा	\N	t
2553	18	294	2553	DEBITOLA	डेबिटोला	\N	t
2554	18	707	2554	FEKAMARI	फेकमारी	\N	t
2555	18	285	2555	GAURIPUR	गौरीपुर	\N	t
2556	18	294	2556	GOLAKGANJ	गोलकगंज	\N	t
2557	18	285	2557	JAMADARHAT	जमादारहाट	\N	t
2558	18	294	2558	MAHAMAYA	महामाया	\N	t
2559	18	707	2559	MANKACHAR	मनकाचर	\N	t
2560	18	285	2560	NAYERALGA	नायरलगा	\N	t
2561	18	294	2561	RUPSHI	रूपशी	\N	t
2562	18	285	2562	SOUTH SALMARA	दक्षिण सलमारा	\N	t
2563	18	286	2563	BARBARUAH	बरबरूआ	\N	t
2564	18	286	2564	JOYPUR	जॉयपुर	\N	t
2565	18	286	2565	KHOWANG	खोवांग	\N	t
2566	18	286	2566	LAHOAL	लाहौल	\N	t
2567	18	286	2567	PANITOLA	पैनिटोला	\N	t
2568	18	286	2568	TENGAKHAT	तेंगाखाट	\N	t
2569	18	286	2569	TINGKHONG	तिंगखोंग	\N	t
2570	18	287	2570	BALIJANA	बलियाना	\N	t
2571	18	287	2571	JALESWAR	जलेश्वर	\N	t
2572	18	287	2572	KHARMUZA	खरमुजा	\N	t
2573	18	287	2573	KRISHNAI	कृष्णाय	\N	t
2574	18	287	2574	KUCHDHOWA	कुचढ़ौआ	\N	t
2575	18	287	2575	LAKHIPUR	लखीपुर	\N	t
2576	18	287	2576	MATIA	मटिया	\N	t
2577	18	287	2577	RONGJULI	रोंगजूली	\N	t
2578	18	288	2578	GOLAGHAT CENTRAL	गोलाघाट सेंट्रल	\N	t
2579	18	288	2579	GOLAGHAT EAST	गोलाघाट पूर्व	\N	t
2580	18	288	2580	GOLAGHAT NORTH	गोलाघाट उत्तर	\N	t
2581	18	288	2581	GOLAGHAT SOUTH	गोलाघाट दक्षिण	\N	t
2582	18	288	2582	GOLAGHAT WEST	गोलाघाट पश्चिम	\N	t
2583	18	288	2583	GOMARIGURI	गोमारिगुड़ी	\N	t
2584	18	288	2584	KAKODONGA	काकोदोंगा	\N	t
2585	18	288	2585	MORONGI	मोरोंगी	\N	t
2586	18	289	2586	ALGAPUR	अल्गापुर	\N	t
2587	18	289	2587	HAILAKANDI	हैलाकांडी	\N	t
2588	18	289	2588	KATLICHERRA	कैटलीचेर्रा	\N	t
2589	18	289	2589	LALA	लाला	\N	t
2590	18	289	2590	SOUTH HAILAKANDI	दक्षिण हैलाकांडी	\N	t
2591	18	290	2591	JORHAT	जोरहाट	\N	t
2592	18	290	2592	JORHAT CENTRAL	जोरहाट सेंट्रल	\N	t
2593	18	290	2593	JORHAT EAST	जोरहाट पूर्व	\N	t
2594	18	290	2594	KALIAPANI	कालियापानी	\N	t
2595	18	706	2595	MAJULI	माजुली	\N	t
2596	18	290	2596	NORTH WEST JORHAT	उत्तर पश्चिम जोरहाट	\N	t
2597	18	290	2597	TITABOR	टिटाबोर	\N	t
2598	18	706	2598	UJANI MAJULI	उझानी माजुली	\N	t
2599	18	291	2599	BEZERA	बेजेरा	\N	t
2600	18	291	2600	BIHDIA -JAJIKONA	बिहड़िया-जाजीकोना	\N	t
2601	18	291	2601	BOKO	नाक	\N	t
2602	18	291	2602	BONGAON	बनगांव	\N	t
2603	18	291	2603	CHAMARIA	चमरिया	\N	t
2604	18	618	2604	CHANDRAPUR	चंद्रपुर	\N	t
2605	18	291	2605	CHAYANI	चयानी	\N	t
2606	18	291	2606	CHAYGAON	छयगांव	\N	t
2607	18	618	2607	DIMORIA	डिमोरिया	\N	t
2608	18	756	2608	GORESWAR	गोरेश्वर	\N	t
2609	18	291	2609	GOROIMARI	गोरोइमारी	\N	t
2610	18	291	2610	HAJO	हाजो	\N	t
2611	18	291	2611	KAMALPUR	कमालपुर	\N	t
2612	18	291	2612	RAMPUR	रामपुर	\N	t
2613	18	291	2613	RANGIA	रंगिया	\N	t
2614	18	291	2614	RANI	रानी	\N	t
2615	18	291	2615	SUALKUCHI	सुआलकुची	\N	t
2616	18	710	2616	AMRI	अमरी	\N	t
2617	18	292	2617	BOKAJAN	बोकाजान	\N	t
2618	18	710	2618	CHINTHONG	चिनथोंग	\N	t
2619	18	292	2619	HOWRAGHAT	हावड़ाघाट	\N	t
2620	18	292	2620	LANGSOMEPI	लैंगसोमेपि	\N	t
2621	18	292	2621	LUMBAJONG	लुंबाजोंग	\N	t
2622	18	292	2622	NILIP	निलिप	\N	t
2623	18	710	2623	RONGKHANG	रोंगखांग	\N	t
2624	18	292	2624	RONGMONGWE	रोंगमोंगवे	\N	t
2625	18	292	2625	SAMELANGSO	सैमलांग्सो	\N	t
2626	18	710	2626	SOCHENG	सोचेंग	\N	t
2627	18	293	2627	BADARPUR	बदरपुर	\N	t
2628	18	293	2628	DULLAVCHERRA	दुल्लावचेर्रा	\N	t
2629	18	293	2629	LOWAIRPOA	लोएरपोआ	\N	t
2630	18	293	2630	NORTH KARIMGANJ	उत्तर करीमगंज	\N	t
2631	18	293	2631	PATHARKANDI	पथरकंडी	\N	t
2632	18	293	2632	RAMKRISHNA NAGAR	रामकृष्ण नगर	\N	t
2633	18	293	2633	SOUTH KARIMGANJ	दक्षिण करीमगंज	\N	t
2634	18	294	2634	Dotma	Dotma	\N	t
2635	18	294	2635	Gossaigaon	गोसाईगांव	\N	t
2636	18	294	2636	Hatidhura	हाथीधुरा	\N	t
2637	18	294	2637	Kachugaon	कचुगांव	\N	t
2638	18	294	2638	Kokrajhar	कोकराझार	\N	t
2640	18	295	2640	BIHPURIA	बिहपुरिया	\N	t
2641	18	295	2641	BOGINADI	बोगिनाडी	\N	t
2642	18	295	2642	DHAKUAKHANA	ढकुआखाना	\N	t
2643	18	295	2643	GHILAMARA	घिलामारा	\N	t
2644	18	295	2644	KARUNABARI	करुणाबाड़ी	\N	t
2645	18	295	2645	LAKHIMPUR	लखीमपुर	\N	t
2646	18	295	2646	NARAYANPUR	नारायणपुर	\N	t
2647	18	295	2647	NOWBOICHA	अबोइचा	\N	t
2648	18	295	2648	TELAHI	तेलाही	\N	t
2649	18	296	2649	BATABRABA (PART)	बटाबराबा (भाग)	\N	t
2650	18	296	2650	BHURBANDHA	भुरबंधा	\N	t
2651	18	296	2651	DOLONGGHAT (PART)	डोलोंगघाट (भाग)	\N	t
2652	18	296	2652	KAPILI	कपिली	\N	t
2653	18	296	2653	LAHARIGHAT	लहरीघाट	\N	t
2654	18	296	2654	MAYANG	मायंग	\N	t
2655	18	296	2655	MOIRABARI	मोइराबारी	\N	t
2656	18	297	2656	BAJIAGAON	बाजीगांव	\N	t
2657	18	297	2657	BARHAMPUR	बरहामपुर	\N	t
2658	18	297	2658	BATADRAVA	बातद्रवा	\N	t
2659	18	709	2659	BINAKANDI	बीनाकांडी	\N	t
2660	18	709	2660	DHALPUKHURI	धालपुखुरी	\N	t
2661	18	297	2661	DOLONGGHAT	डोलोंगघाट	\N	t
2662	18	709	2662	JUGIJAN	जुगिजन	\N	t
2663	18	297	2663	JURIA	जुरिया	\N	t
2664	18	297	2664	KALIABOR	कलियाबोर	\N	t
2665	18	297	2665	KAPILI PT.I	कपिली पीटी.आई	\N	t
2666	18	297	2666	KATHIATOLI	कठियाटोली	\N	t
2667	18	297	2667	KHAGARIJAN	खगड़ीजान	\N	t
2668	18	297	2668	LAOKHOWA	लाओखोवा	\N	t
2669	18	709	2669	LUMDING	लुमडिंग	\N	t
2670	18	297	2670	MOIRABARI PART	मोइराबारी भाग	\N	t
2671	18	297	2671	PACHIM KALIABOR	पछिम कलियाबोर	\N	t
2672	18	297	2672	PAKHIMORIA	पाखीमोरिया	\N	t
2673	18	297	2673	RAHA	राहा	\N	t
2674	18	297	2674	RUPAHI	रुपही	\N	t
2675	18	709	2675	UDALI	उदाली	\N	t
2676	18	616	2676	BARAMA	बारामा	\N	t
2677	18	298	2677	BARIGOG BANBHAG	बरिगोग बनभाग	\N	t
2678	18	298	2678	BARKHETRI	बरखेतरी	\N	t
2679	18	616	2679	BASKA	बास्का	\N	t
2680	18	298	2680	BORBHAG	बोरबाग	\N	t
2681	18	616	2681	DHAMDHAMA	धमधमा	\N	t
2682	18	298	2682	MADHUPUR	मधुपुर	\N	t
2683	18	756	2683	NAGRIJULI	नागरिजुली	\N	t
2684	18	298	2684	PASCHIM NALBARI	पश्चिम नलबारी	\N	t
2685	18	298	2685	PUB NALBARI	पब नलबारी	\N	t
2686	18	756	2686	TAMULPUR	तामुलपुर	\N	t
2687	18	298	2687	TIHU	TIHU	\N	t
2688	18	299	2688	DIYANG VALLEY	डियांग घाटी	\N	t
2689	18	299	2689	DIYUNGBRA	DIYUNGBRA	\N	t
2690	18	299	2690	HARANGAJAO	हरनगाजाओ	\N	t
2691	18	299	2691	JATINGA VALLEY	जटिंगा घाटी	\N	t
2692	18	299	2692	NEW SANGBAR	नया संगबार	\N	t
2693	18	300	2693	AMGURI	अमगुरी	\N	t
2694	18	300	2694	DEMOW	डेमो	\N	t
2695	18	300	2695	GAURISAGAR	गौरीसागर	\N	t
2696	18	708	2696	LAKUWA	लकुवा	\N	t
2697	18	300	2697	NAZIRA	नाज़िरा	\N	t
2698	18	708	2698	SAPEKHATI	सापेखाती	\N	t
2699	18	300	2699	SIVASAGAR	शिवसागर	\N	t
2700	18	708	2700	SONARI	सोनारी	\N	t
2701	18	708	2701	WEST ABHAIPUR	पश्चिम अभयपुर	\N	t
2702	18	705	2702	BAGHMARA	बाघमारा	\N	t
2703	18	301	2703	BALIPARA	बलिपारा	\N	t
2704	18	705	2704	BEHALI	बेहली	\N	t
2705	18	301	2705	BIHAGURI	बिहागुड़ी	\N	t
2706	18	705	2706	BISWANATH	बिश्वनाथ	\N	t
2707	18	301	2707	BORCHALA	बोरचला	\N	t
2708	18	705	2708	CHAIDUAR	चैदुआर	\N	t
2709	18	301	2709	DHEKIAJULI	Dhekiajuli	\N	t
2710	18	301	2710	GABHORU	गभोरू	\N	t
2711	18	301	2711	NADUAR	नाडुआर	\N	t
2712	18	705	2712	PUB CHAIDUAR	पब चैदुआर	\N	t
2713	18	301	2713	RANGAPARA	रंगपारा	\N	t
2714	18	705	2714	SAKOMATHA	साकोमाथा	\N	t
2715	18	705	2715	SOOTEA	SOOTEA	\N	t
2716	18	302	2716	GUIJAN	गुइजान	\N	t
2717	18	302	2717	HAPJAN	हपजान	\N	t
2718	18	302	2718	ITAKHULI	इटाखुली	\N	t
2719	18	302	2719	KAKOPATHAR	काकोपाथर	\N	t
2720	18	302	2720	MARGHERITA	मार्गेरिटा	\N	t
2721	18	302	2721	SADIYA	सादिया	\N	t
2722	18	302	2722	SAIKHOWA	सैखोवा	\N	t
2723	19	303	2723	AMDANGA	अमडांगा	\N	t
2724	19	303	2724	BADURIA	बदुरिया	\N	t
2725	19	303	2725	BAGDA	बगदा	\N	t
2726	19	303	2726	BARASAT-I	बारासात-I	\N	t
2727	19	303	2727	BARASAT-II	बारासात-II	\N	t
2728	19	303	2728	BARRACKPUR-I	बैरकपुर-I	\N	t
2729	19	303	2729	BARRACKPUR-II	बैरकपुर-II	\N	t
2730	19	303	2730	BASIRHAT-I	बशीरहाट-I	\N	t
2731	19	303	2731	BASIRHAT-II	बशीरहाट-II	\N	t
2732	19	303	2732	BONGAON	बनगांव	\N	t
2733	19	303	2733	DEGANGA	डेगांगा	\N	t
2734	19	303	2734	GAIGHATA	गायघाटा	\N	t
2735	19	303	2735	HABRA-I	हाबरा-I	\N	t
2736	19	303	2736	HABRA-II	हाबरा-द्वितीय	\N	t
2737	19	303	2737	HAROA	हरोआ	\N	t
2738	19	303	2738	HASNABAD	हसनाबाद	\N	t
2739	19	303	2739	HINGALGANJ	हिंगलगंज	\N	t
2740	19	303	2740	MINAKHAN	Minakhan	\N	t
2741	19	303	2741	RAJARHAT	राजारहाट	\N	t
2742	19	303	2742	SANDESHKHALI-I	संदेशखाली-I	\N	t
2743	19	303	2743	SANDESHKHALI-II	संदेशखाली-II	\N	t
2744	19	303	2744	SWARUPNAGAR	स्वरूपनगर	\N	t
2745	19	304	2745	BARUIPUR	बरूईपुर	\N	t
2746	19	304	2746	BASANTI	बसंती	\N	t
2747	19	304	2747	BHANGAR-I	भांगर-I	\N	t
2748	19	304	2748	BHANGAR-II	भांगर-II	\N	t
2749	19	304	2749	BISHNUPUR-I	बिष्णुपुर-I	\N	t
2750	19	304	2750	BISHNUPUR-II	बिष्णुपुर-II	\N	t
2751	19	304	2751	BUDGE BUDGE-I	बज बज-I	\N	t
2752	19	304	2752	BUDGE BUDGE-II	बज बज-II	\N	t
2753	19	304	2753	CANNING-I	कैनिंग-I	\N	t
2754	19	304	2754	CANNING-II	कैनिंग-II	\N	t
2755	19	304	2755	DIAMOND HARBOUR-I	डायमंड हार्बर-I	\N	t
2756	19	304	2756	DIAMOND HARBOUR-II	डायमंड हार्बर-II	\N	t
2757	19	304	2757	FALTA	फाल्टा	\N	t
2758	19	304	2758	GOSABA	गोसाबा	\N	t
2759	19	304	2759	JAYNAGAR-I	जयनगर-I	\N	t
2760	19	304	2760	JAYNAGAR-II	जयनगर-II	\N	t
2761	19	304	2761	KAK DWIP	काक द्वीप	\N	t
2762	19	304	2762	KULPI	कुलपी	\N	t
2763	19	304	2763	KULTALI	कुलतली	\N	t
2764	19	304	2764	MAGRA HAT-I	मगरा टोपी-I	\N	t
2765	19	304	2765	MAGRA HAT-II	मगरा टोपी-द्वितीय	\N	t
2766	19	304	2766	MANDIRBAZAR	मंदिरबाजार	\N	t
2767	19	304	2767	MATHURAPUR I	मथुरापुर I	\N	t
2768	19	304	2768	MATHURAPUR-II	मथुरापुर-द्वितीय	\N	t
2769	19	304	2769	NAMKHANA	नामखाना	\N	t
2770	19	304	2770	PATHAR PRATIMA	पथर प्रतिमा	\N	t
2771	19	304	2771	SAGAR	सागर	\N	t
2772	19	304	2772	SONARPUR	सोनारपुर	\N	t
2773	19	304	2773	THAKURPUKUR MAHESTOLA	ठाकुरपुकुर महेस्तोला	\N	t
2774	19	305	2774	BANKURA-I	बांकुरा-I	\N	t
2775	19	305	2775	BANKURA-II	बांकुरा-II	\N	t
2776	19	305	2776	BARJORA	Barjora	\N	t
2777	19	305	2777	CHHATNA	छतना	\N	t
2778	19	305	2778	GANGAJAL GHATI	गंगाजल घाटी	\N	t
2779	19	305	2779	HIRBANDH	हिरबंध	\N	t
2780	19	305	2780	INDPUR	इन्दपुर	\N	t
2781	19	305	2781	INDUS	सिंधु	\N	t
2782	19	305	2782	JAYPUR	जयपुर	\N	t
2783	19	305	2783	KHATRA-I	खतरा-I	\N	t
2784	19	305	2784	KOTULPUR	कोतुलपुर	\N	t
2785	19	305	2785	MEJHIA	मेझिया	\N	t
2786	19	305	2786	ONDA	ओंडा	\N	t
2787	19	305	2787	PATRASAYER	पैट्रसयेर	\N	t
2788	19	305	2788	RAIPUR-I	रायपुर-I	\N	t
2789	19	305	2789	RANIBUNDH	रानीबांध	\N	t
2790	19	305	2790	SALTORA	साल्टोरा	\N	t
2791	19	305	2791	SARENGA	सारेंगा	\N	t
2792	19	305	2792	SIMLAPAL	सिमलापाल	\N	t
2793	19	305	2793	SONAMUKHI	सोनामुखी	\N	t
2794	19	305	2794	TALDANGRA	तालडंगरा	\N	t
2795	19	305	2795	VISHNUPUR	विष्णुपुर	\N	t
2796	19	306	2796	AUSGRAM-I	ऑसग्राम-I	\N	t
2797	19	306	2797	AUSGRAM-II	ऑसग्राम-II	\N	t
2798	19	704	2798	BARABANI	बाराबनी	\N	t
2799	19	306	2799	BHATAR	भतार	\N	t
2800	19	306	2800	BURDWAN-I	बर्दवान-I	\N	t
2801	19	306	2801	BURDWAN-II	बर्दवान-II	\N	t
2802	19	704	2802	FARIDPUR - DURGAPUR	फरीदपुर-दुर्गापुर	\N	t
2803	19	306	2803	GALSI -I	गलसी-आई	\N	t
2804	19	306	2804	GALSI-II	GALSI-II	\N	t
2805	19	306	2805	JAMAL PUR	जमालपुर	\N	t
2806	19	704	2806	JAMURIA	जमुरिया	\N	t
2807	19	306	2807	KALNA II	कलना द्वितीय	\N	t
2808	19	306	2808	KALNA-I	कलना-I	\N	t
2809	19	704	2809	KANKSA	कांकसा	\N	t
2810	19	306	2810	KATWA-I	कटवा-I	\N	t
2811	19	306	2811	KATWA-II	कटवा-II	\N	t
2812	19	306	2812	KETUGRAM-II	केतुग्राम-II	\N	t
2813	19	306	2813	KETUGRAM_I	केतुग्राम_I	\N	t
2814	19	306	2814	KHANDAGHOSH	खंडघोष	\N	t
2815	19	306	2815	MANGOLKOTE	मंगोलकोट	\N	t
2816	19	306	2816	MANTESWAR	मंतेश्वर	\N	t
2817	19	306	2817	MEMARI-1	मेमारी-1	\N	t
2818	19	306	2818	MEMARI-II	मेमारी-II	\N	t
2819	19	704	2819	ONDAL	ओन्डाल	\N	t
2820	19	704	2820	PANDABESWAR	पण्डाबेश्वर	\N	t
2821	19	306	2821	PURBASTHALI-I	पूर्बस्थली-I	\N	t
2822	19	306	2822	PURBASTHALI-II	पूर्बस्थली-II	\N	t
2823	19	306	2823	RAINA-I	रैना-I	\N	t
2824	19	306	2824	RAINA-II	रैना-II	\N	t
2825	19	704	2825	RANIGANJ	रानीगंज	\N	t
2826	19	704	2826	SALANPUR	सालानपुर	\N	t
2827	19	307	2827	BOLPUR-SRINIKETAN	बोलपुर-श्रीनिकेतन	\N	t
2828	19	307	2828	DUBRAJPUR	दुबराजपुर	\N	t
2829	19	307	2829	ILLAMBAZAR	इलमबाजार	\N	t
2830	19	307	2830	KHOYRASOL	खोयरासोल	\N	t
2831	19	307	2831	LABPUR	लबपुर	\N	t
2832	19	307	2832	MAYURESWAR-I	MAYURESWAR-मैं	\N	t
2833	19	307	2833	MAYURESWAR-II	मयूरेश्वर-II	\N	t
2834	19	307	2834	MOHAMMAD BAZAR	मोहम्मद बाजार	\N	t
2835	19	307	2835	MURARAI-I	मुरारई-I	\N	t
2836	19	307	2836	MURARAI-II	MURARAI द्वितीय	\N	t
2837	19	307	2837	NALHATI-I	नलहाटी-I	\N	t
2838	19	307	2838	NALHATI-II	नलहाटी द्वितीय	\N	t
2839	19	307	2839	NANOOR	नानूर	\N	t
2840	19	307	2840	RAJNAGAR	राजनगर	\N	t
2841	19	307	2841	RAMPURHAT-I	रामपुरहाट-I	\N	t
2842	19	307	2842	RAMPURHAT-II	रामपुरहाट-II	\N	t
2843	19	307	2843	SAINTHIA	सैंथिया	\N	t
2844	19	307	2844	SURI-I	सूरी-मैं	\N	t
2845	19	307	2845	SURI-II	सूरी-द्वितीय	\N	t
2846	19	308	2846	COOCH BEHAR II	कूचबिहार II	\N	t
2847	19	308	2847	COOCHBEHAR I	कूचबिहार I	\N	t
2848	19	308	2848	DINHATA-I	दिनहाटा-I	\N	t
2849	19	308	2849	DINHATA-II	दिनहाटा-II	\N	t
2850	19	308	2850	HALDIBARI	हल्दीबारी	\N	t
2851	19	308	2851	MATHABHANGA II	माथाभंगा II	\N	t
2852	19	308	2852	MATHABHANGA-I	माथाभांगा-I	\N	t
2853	19	308	2853	MEKLIGANJ	मेकलीगंज	\N	t
2854	19	308	2854	SITAI	सीताई	\N	t
2855	19	308	2855	SITALKUCHI	सीतलकुची	\N	t
2856	19	308	2856	TUFANGANJ-I	तुफानगंज-I	\N	t
2857	19	308	2857	TUFANGANJ-II	तुफानगंज-II	\N	t
2858	19	309	2858	DARJEELING-PULBAZAR	दार्जिलिंग-पुलबाजार	\N	t
2859	19	702	2859	GORUBATHAN	गोरुबथान	\N	t
2860	19	309	2860	JORE BUNGLOW-SUKIAPOKHRI	जोर बंगला-सुकियापोखरी	\N	t
2861	19	702	2861	KALIMPONG-I	कालिम्पोंग-I	\N	t
2862	19	702	2862	Lava	लावा	\N	t
2863	19	309	2863	KHARIBARI	खरीबारी	\N	t
2864	19	309	2864	KURSEONG	कुर्सियांग	\N	t
2865	19	309	2865	MATIGARA	मतिग्र	\N	t
2866	19	309	2866	MIRIK	मिरिक	\N	t
2867	19	309	2867	NAXAL BARI	नक्सली बाड़ी	\N	t
2868	19	309	2868	PHANSIDEWA	फाँसीदेवा	\N	t
2869	19	309	2869	RANGLI RANGLIOT	रंगली रंगलियोट	\N	t
2870	19	310	2870	BALURGHAT	बेलूरघाट	\N	t
2871	19	310	2871	BANSIHARI	बंशीहारी	\N	t
2872	19	310	2872	GANGARAMPUR	गंगारामपुर	\N	t
2873	19	310	2873	HARIRAMPUR	हरिरामपुर	\N	t
2874	19	310	2874	HILI	हिलि	\N	t
2875	19	310	2875	KUMARGANJ	कुमारगंज	\N	t
2876	19	310	2876	KUSHMANDI	कुशमंडी	\N	t
2877	19	310	2877	TAPAN	तपन	\N	t
2878	19	311	2878	CHOPRA	चोपड़ा	\N	t
2879	19	311	2879	GOALPOKHAR II	गोलपोखर II	\N	t
2880	19	311	2880	GOALPOKHAR-I	गोलपोखर-I	\N	t
2881	19	311	2881	HEMTABAD	हेमताबाद	\N	t
2882	19	311	2882	ISLAMPUR	इस्लामपुर	\N	t
2883	19	311	2883	ITAHAR	इटाहार	\N	t
2884	19	311	2884	KALIAGANJ	कालियागंज	\N	t
2885	19	311	2885	KARANDIGHI	करणदिघी	\N	t
2886	19	311	2886	RAIGANJ	रायगंज	\N	t
2887	19	312	2887	ARAMBAGH	आरामबाग	\N	t
2888	19	312	2888	BALAGARH	बालागढ़	\N	t
2889	19	312	2889	CHANDITALA-I	चंडीतला-I	\N	t
2890	19	312	2890	CHANDITALA-II	चंडीतला-II	\N	t
2891	19	312	2891	CHINSURAH-MAGRAH	चिनसुराह-मगरा	\N	t
2892	19	312	2892	DHANIAKHALI	Dhaniakhali	\N	t
2893	19	312	2893	GOGHAT-I	गोघाट-I	\N	t
2894	19	312	2894	GOGHAT-II	गोघाट-II	\N	t
2895	19	312	2895	HARIPAL	हरिपाल	\N	t
2896	19	312	2896	JANGIPARA	जंगीपाड़ा	\N	t
2897	19	312	2897	KHANAKUL-I	खानाकुल-I	\N	t
2898	19	312	2898	KHANAKUL-II	खानाकुल-द्वितीय	\N	t
2899	19	312	2899	PANDUA	पांडुआ	\N	t
2900	19	312	2900	POLBA-DADPUR	पोल्बा-दादपुर	\N	t
2901	19	312	2901	PURSURAH	पुरसूरा	\N	t
2902	19	312	2902	SINGUR	सिंगूर	\N	t
2903	19	312	2903	SIRAMPUR-UTTARPARA	सिरमपुर-उत्तरपारा	\N	t
2904	19	312	2904	TARAKESWAR	तारकेश्वर	\N	t
2905	19	313	2905	AMTA-I	AMTA-I	\N	t
2906	19	313	2906	AMTA-II	एएमटीए-II	\N	t
2907	19	313	2907	BAGNAN-I	बैगनान-I	\N	t
2908	19	313	2908	BAGNAN-II	बैगनान-द्वितीय	\N	t
2909	19	313	2909	BALLY-JAGACHA	बल्ली-जगाछा	\N	t
2910	19	313	2910	DOMJUR	डोम्जुर	\N	t
2911	19	313	2911	JAGATBALLAVPUR	जगतबल्लवपुर	\N	t
2912	19	313	2912	PANCHLA	पंचला	\N	t
2913	19	313	2913	SANKRAIL	सांकराइल	\N	t
2914	19	313	2914	SHYAMPUR-I	श्यामपुर-I	\N	t
2915	19	313	2915	SHYAMPUR-II	श्यामपुर-द्वितीय	\N	t
2916	19	313	2916	UDAYNARAYANPUR	उदयनारायणपुर	\N	t
2917	19	313	2917	ULUBERIA-I	उलूबेरिया-I	\N	t
2918	19	313	2918	ULUBERIA-II	उलूबेरिया द्वितीय	\N	t
2919	19	664	2919	ALIPURDUAR-I	अलीपुरद्वार-I	\N	t
2920	19	664	2920	ALIPURDUAR-II	अलीपुरद्वार-II	\N	t
2921	19	314	2921	DHUPGURI	धूपगुड़ी	\N	t
2922	19	664	2922	FALAKATA	फालाकाटा	\N	t
2923	19	314	2923	JALPAIGURI	जलपाईगुड़ी	\N	t
2924	19	664	2924	KALCHINI	कालचीनी	\N	t
2925	19	664	2925	KUMARGRAM	कुमारग्राम	\N	t
2926	19	664	2926	MADARIHAT	मदारीहाट	\N	t
2927	19	314	2927	MAL	मल	\N	t
2928	19	314	2928	MATIALI	मटियाली	\N	t
2929	19	314	2929	MAYNAGURI	Maynaguri	\N	t
2930	19	314	2930	NAGRAKATA	नागराकाटा	\N	t
2931	19	314	2931	RAJGANJ	राजगंज	\N	t
2932	19	316	2932	BAMONGOLA	बमोंगोला	\N	t
2933	19	316	2933	CHANCHAL-I	चंचल-I	\N	t
2934	19	316	2934	CHANCHAL-II	चंचल-II	\N	t
2935	19	316	2935	ENGLISH BAZAR	अंग्रेजी बाज़ार	\N	t
2936	19	316	2936	GAZOLE	गज़ोल	\N	t
2937	19	316	2937	HABIBPUR	हबीबपुर	\N	t
2938	19	316	2938	HARISHCHANDRAPUR-I	हरिश्चंद्रपुर-I	\N	t
2939	19	316	2939	HARISHCHANDRAPUR-II	हरिश्चंद्रपुर-II	\N	t
2940	19	316	2940	KALIACHAK-I	कालियाचक-I	\N	t
2941	19	316	2941	KALIACHAK-II	कालियाचक-द्वितीय	\N	t
2942	19	316	2942	KALIACHAK-III	कालियाचक-तृतीय	\N	t
2943	19	316	2943	MANIKCHAK	मानिकचक	\N	t
2944	19	316	2944	OLD MALDA	पुराना मालदा	\N	t
2945	19	316	2945	RATUA-I	रतुआ-I	\N	t
2946	19	316	2946	RATUA-II	रतुआ-II	\N	t
2947	19	317	2947	BHAGAWANPUR-I	भगवानपुर-I	\N	t
2948	19	317	2948	BHAGAWANPUR-II	भगवानपुर-II	\N	t
2949	19	317	2949	CHANDIPUR	चांदीपुर	\N	t
2950	19	317	2950	CONTAI-I	CONTAI-I	\N	t
2951	19	317	2951	CONTAI-III	CONTAI-III	\N	t
2952	19	317	2952	DESHAPRAN	देशप्राण	\N	t
2953	19	317	2953	EGRA-I	EGRA-I	\N	t
2954	19	317	2954	EGRA-II	EGRA-II	\N	t
2955	19	317	2955	HALDIA	हल्दिया	\N	t
2956	19	317	2956	KHEJURI-I	खेजुरी-I	\N	t
2957	19	317	2957	KHEJURI-II	खेजुरी-II	\N	t
2958	19	317	2958	KOLAGHAT	कोलाघाट	\N	t
2959	19	317	2959	MAHISHADAL	महिषादल	\N	t
2960	19	317	2960	MOYNA	मोयना	\N	t
2961	19	317	2961	NANDAKUMAR	नंदकुमार	\N	t
2962	19	317	2962	NANDIGRAM-I	नंदीग्राम-I	\N	t
2963	19	317	2963	NANDIGRAM-II	नंदीग्राम-II	\N	t
2964	19	317	2964	PANSKURA-I	पांस्कुरा-I	\N	t
2965	19	317	2965	PATASHPUR-I	पटाशपुर-I	\N	t
2966	19	317	2966	PATASHPUR-II	पटाशपुर-II	\N	t
2967	19	317	2967	RAMNAGAR-I	रामनगर-I	\N	t
2968	19	317	2968	RAMNAGAR-II	रामनगर-II	\N	t
2969	19	317	2969	SHAHID MATANGINI	शाहिद मातंगिनी	\N	t
2970	19	317	2970	SUTAHATA	सुताहटा	\N	t
2971	19	317	2971	TAMLUK	तामलुक	\N	t
2972	19	703	2972	BINPUR-I	बिनपुर-I	\N	t
2973	19	703	2973	BINPUR-II	बिनपुर-II	\N	t
2974	19	318	2974	CHANDRAKONA-I	चंद्रकोना-I	\N	t
2975	19	318	2975	CHANDRAKONA-II	चंद्रकोण-II	\N	t
2976	19	318	2976	DANTAN-I	दांतन-I	\N	t
2977	19	318	2977	DANTAN-II	दांतन-द्वितीय	\N	t
2978	19	318	2978	DASPUR-I	दासपुर-I	\N	t
2979	19	318	2979	DASPUR-II	दासपुर-II	\N	t
2980	19	318	2980	DEBRA	डेबरा	\N	t
2981	19	318	2981	GARBETA-I	गारबेटा-I	\N	t
2982	19	318	2982	GARBETA-II	गार्बेटा-II	\N	t
2983	19	318	2983	GARBETA-III	गार्बेटा-III	\N	t
2984	19	318	2984	GHATAL	घाटल	\N	t
2985	19	703	2985	GOPIBALLAV PUR -II	गोपीबल्लव पुर-II	\N	t
2986	19	703	2986	GOPIBALLAVPUR-I	गोपीबल्लवपुर-I	\N	t
2987	19	703	2987	JAMBANI	जामबानी	\N	t
2988	19	703	2988	JHARGRAM	झारग्राम	\N	t
2989	19	318	2989	KESHIARY	केशियारी	\N	t
2990	19	318	2990	KESHPUR	केशपुर	\N	t
2991	19	318	2991	KHARAGPUR-I	खड़गपुर-I	\N	t
2992	19	318	2992	KHARAGPUR-II	खड़गपुर-II	\N	t
2993	19	318	2993	MIDNAPORE	मिदनापुर	\N	t
2994	19	318	2994	MOHANPUR	मोहनपुर	\N	t
2995	19	318	2995	NARAYANGARH	नारायणगढ़	\N	t
2996	19	703	2996	NAYAGRAM	नयाग्राम	\N	t
2997	19	318	2997	PINGLA	पिंगला	\N	t
2998	19	318	2998	SABANG	सबांग	\N	t
2999	19	318	2999	SALBANI	सालबनी	\N	t
3000	19	703	3000	SANKRAIL	सांकराइल	\N	t
3001	19	319	3001	BELDANGA-I	बेलडांगा-I	\N	t
3002	19	319	3002	BELDANGA-II	बेलडांगा-II	\N	t
3003	19	319	3003	BERHAMPORE	बरहामपुर	\N	t
3004	19	319	3004	BHAGABANGOLA-II	भागबंगोला-II	\N	t
3005	19	319	3005	BHAGAWANGOLA-I	भगवानगोला-I	\N	t
3006	19	319	3006	BHARATPUR-I	भरतपुर-I	\N	t
3007	19	319	3007	BHARATPUR-II	भरतपुर-द्वितीय	\N	t
3008	19	319	3008	BURWAN	बरवां	\N	t
3009	19	319	3009	DOMKAL	डोमकल	\N	t
3010	19	319	3010	FARAKKA	फरक्का	\N	t
3011	19	319	3011	HARIHARPARA	हरिहरपारा	\N	t
3012	19	319	3012	JALANGI	जलांगी	\N	t
3013	19	319	3013	KANDI	कंडी	\N	t
3014	19	319	3014	KHARGRAM	खरग्राम	\N	t
3015	19	319	3015	LALGOLA	लालगोला	\N	t
3016	19	319	3016	MURSHIDABAD-JIAGUNJ	मुर्शिदाबाद-जियागंज	\N	t
3017	19	319	3017	NABAGRAM	नबाग्राम	\N	t
3018	19	319	3018	NAWDA	नवादा	\N	t
3019	19	319	3019	RAGHUNATHGANJ-I	रघुनाथगंज-प्रथम	\N	t
3020	19	319	3020	RAGHUNATHGANJ-II	रघुनाथगंज-द्वितीय	\N	t
3021	19	319	3021	RANINAGAR-I	रानीनगर-I	\N	t
3022	19	319	3022	RANINAGAR-II	रानीनगर-द्वितीय	\N	t
3023	19	319	3023	SAGARDIGHI	सागरदिघी	\N	t
3024	19	319	3024	SHAMSHERGANJ	शमशेरगंज	\N	t
3025	19	319	3025	SUTI-I	Suti-मैं	\N	t
3026	19	319	3026	SUTI-II	सुति-II	\N	t
3027	19	320	3027	CHAKDAH	चकदह	\N	t
3028	19	320	3028	CHAPRA	छपरा	\N	t
3029	19	320	3029	HANSKHALI	हंसखाली	\N	t
3030	19	320	3030	HARINGHATA	हरिनघाटा	\N	t
3031	19	320	3031	KALIGANJ	कालीगंज	\N	t
3032	19	320	3032	KARIMPUR-1	करीमपुर-1	\N	t
3033	19	320	3033	KARIMPUR-II	करीमपुर-II	\N	t
3034	19	320	3034	KRISHNAGANJ	कृष्णागंज	\N	t
3035	19	320	3035	KRISHNAGAR-I	कृष्णानगर-I	\N	t
3036	19	320	3036	KRISHNAGAR-II	कृष्णानगर-II	\N	t
3037	19	320	3037	NABADWIP	नवद्वीप	\N	t
3038	19	320	3038	NAKASHIPARA	नकाशीपारा	\N	t
3039	19	320	3039	RANAGHAT-I	राणाघाट-I	\N	t
3040	19	320	3040	RANAGHAT-II	राणाघाट-II	\N	t
3041	19	320	3041	SANTIPUR	शांतिपुर	\N	t
3042	19	320	3042	TEHATTA-I	तेहत्ता-I	\N	t
3043	19	320	3043	TEHATTA-II	तेहट्टा-II	\N	t
3044	19	321	3044	ARSHA	अर्शा	\N	t
3045	19	321	3045	BAGMUNDI	बागमुंडी	\N	t
3046	19	321	3046	BALARAMPUR	बलरामपुर	\N	t
3047	19	321	3047	BARABAZAR	बाराबाजार	\N	t
3048	19	321	3048	BUNDWAN	बुंदवान	\N	t
3049	19	321	3049	HURA	हुरा	\N	t
3050	19	321	3050	JAIPUR	जयपुर	\N	t
3051	19	321	3051	JHALDA-I	झालदा-मैं	\N	t
3052	19	321	3052	JHALDA-II	झालदा-II	\N	t
3053	19	321	3053	KASHIPUR	काशीपुर	\N	t
3054	19	321	3054	MANBAZAR-I	मनबाज़ार-I	\N	t
3055	19	321	3055	MANBAZAR-II	मनबाज़ार-II	\N	t
3056	19	321	3056	NETURIA	नेटुरिया	\N	t
3057	19	321	3057	PARA	पैरा	\N	t
3058	19	321	3058	PUNCHA	पुंछा	\N	t
3059	19	321	3059	PURULIA-I	पुरुलिया-I	\N	t
3060	19	321	3060	PURULIA-II	पुरुलिया-II	\N	t
3061	19	321	3061	RAGHUNATH PUR-I	रघुनाथपुर-I	\N	t
3062	19	321	3062	RAGHUNATHPUR-II	रघुनाथपुर द्वितीय	\N	t
3063	19	321	3063	SANTURI	सैंटुरी	\N	t
3064	20	322	3064	BERMO	बेरमो	\N	t
3065	20	322	3065	CHANDANKIYARI	चंदनकियारी	\N	t
3066	20	322	3066	CHAS	चास	\N	t
3067	20	322	3067	GOMIA	गोमिया	\N	t
3068	20	322	3068	JARIDIH	जरीडीह	\N	t
3069	20	322	3069	KASMAR	कसमार	\N	t
3070	20	322	3070	NAWADIH	नवादाडीह	\N	t
3071	20	322	3071	PETERWAR	पीटरवार	\N	t
3072	20	323	3072	CHATRA	चतरा	\N	t
3073	20	323	3073	GIDDHOR	गिद्धौर	\N	t
3074	20	323	3074	SHALIGRAM RAM NARAYANPUR ALIAS HUNTERGANJ	शालिग्राम राम नारायणपुर उर्फ	\N	t
3075	20	323	3075	ITKHORI	इटखोरी	\N	t
3076	20	323	3076	KUNDA	कुंदा	\N	t
3077	20	323	3077	LAWALONG	लॉवालॉन्ग	\N	t
3078	20	323	3078	PATHALGADA	पत्थलगडा	\N	t
3079	20	323	3079	PRATAPPUR	प्रतापपुर	\N	t
3080	20	323	3080	SIMARIA	सिमरिया	\N	t
3081	20	323	3081	TANDWA	टंडवा	\N	t
3082	20	324	3082	DEOGHAR	देवघर	\N	t
3083	20	324	3083	DEVIPUR	देवीपुर	\N	t
3084	20	324	3084	KAROWN	कैरोउन	\N	t
3085	20	324	3085	MADHUPUR	मधुपुर	\N	t
3086	20	324	3086	MOHANPUR	मोहनपुर	\N	t
3087	20	324	3087	PALOJORI	पालोजोरी	\N	t
3088	20	324	3088	SARATH	सरत	\N	t
3089	20	324	3089	SARWAN	सारवां	\N	t
3090	20	325	3090	BAGHMARA	बाघमारा	\N	t
3091	20	325	3091	BALIAPUR	बलियापुर	\N	t
3092	20	325	3092	DHANBAD	धनबाद	\N	t
3093	20	325	3093	GOVINDPUR	गोविंदपुर	\N	t
3095	20	325	3095	NIRSA	निरसा	\N	t
3096	20	325	3096	TOPCHANCHI	तोपचांची	\N	t
3097	20	325	3097	TUNDI	टुंडी	\N	t
3098	20	326	3098	DUMKA	दुमका	\N	t
3099	20	326	3099	GOPIKANDER	गोपीकांदर	\N	t
3100	20	326	3100	JAMA	जामा	\N	t
3101	20	326	3101	JARMUNDI	जरमुण्डी	\N	t
3102	20	326	3102	KATHIKUND	काठीकुंड	\N	t
3103	20	326	3103	MASALIYA	मसलिया	\N	t
3104	20	326	3104	RAMGARH	रामगढ़	\N	t
3105	20	326	3105	RANISHWAR	रानीश्वर	\N	t
3106	20	326	3106	SARAIYAHAT	सरैयाहाट	\N	t
3107	20	326	3107	SIKARIPARA	सिकरीपाड़ा	\N	t
3108	20	327	3108	BAHRAGORA	बहरागोड़ा	\N	t
3109	20	327	3109	CHAKULIA	चाकुलिया	\N	t
3110	20	327	3110	DHALBHUMGARH	Dhalbhumgarh	\N	t
3111	20	327	3111	DUMARIA	डुमरिया	\N	t
3112	20	327	3112	GHATSHILA	घाटशिला	\N	t
3113	20	327	3113	GOLMURI CUM JUGSALAI	गोलमुरी सह जुगसलाई	\N	t
3114	20	327	3114	MUSABANI	मुसाबनी	\N	t
3115	20	327	3115	PATAMDA	पटमदा	\N	t
3116	20	327	3116	POTKA	पोटका	\N	t
3117	20	328	3117	BHANDARIA	भंडरिया	\N	t
3118	20	328	3118	BHAWNATHPUR	भवनाथपुर	\N	t
3119	20	328	3119	CHINIA	चिनिया	\N	t
3120	20	328	3120	DANDAI	डंडई	\N	t
3121	20	328	3121	DHURKI	धुरकी	\N	t
3122	20	328	3122	GARHWA	गढ़वा	\N	t
3123	20	328	3123	KANDI	कंडी	\N	t
3124	20	328	3124	KHARAUNDHI	खरौंधी	\N	t
3125	20	328	3125	MANJHIAON	मंझियाआंव	\N	t
3126	20	328	3126	MERAL	मेराल	\N	t
3127	20	328	3127	NAGAR UNTARI	नगर उंटारी	\N	t
3128	20	328	3128	RAMKANDA	रमकंडा	\N	t
3129	20	328	3129	RAMNA	रमना	\N	t
3130	20	328	3130	RANKA	रांका	\N	t
3131	20	329	3131	BAGODAR	बगोदर	\N	t
3132	20	329	3132	BENGABAD	बेंगाबाद	\N	t
3133	20	329	3133	BIRNI	बिरनी	\N	t
3134	20	329	3134	DEORI	देवरी	\N	t
3135	20	329	3135	DHANWAR	धनवार	\N	t
3136	20	329	3136	DUMRI	डुमरी	\N	t
3137	20	329	3137	GANDEY	गांडेय	\N	t
3138	20	329	3138	GAWAN	गावां	\N	t
3139	20	329	3139	GIRIDIH	गिरिडीह	\N	t
3140	20	329	3140	JAMUA	जमुआ	\N	t
3141	20	329	3141	PIRTAND	पीरटांड	\N	t
3142	20	329	3142	TISRI	तिसरी	\N	t
3143	20	330	3143	BOARIJOR	बोआरिजोर	\N	t
3144	20	330	3144	GODDA	गोड्डा	\N	t
3145	20	330	3145	MAHAGAMA	महगामा	\N	t
3146	20	330	3146	MEHARMA	मेहरमा	\N	t
3147	20	330	3147	PATHARGAMA	पथरगामा	\N	t
3148	20	330	3148	PORAIYAHAT	पोरैयाहाट	\N	t
3149	20	330	3149	SUNDARPAHARI	सुंदरपहाड़ी	\N	t
3150	20	330	3150	THAKURGANGTI	ठाकुरगंगटी	\N	t
3151	20	331	3151	BASIA	बसिया	\N	t
3152	20	331	3152	BHARNO	भरनो	\N	t
3153	20	331	3153	BISHUNPUR	बिशुनपुर	\N	t
3154	20	331	3154	CHAINPUR	चैनपुर	\N	t
3155	20	331	3155	DUMRI	डुमरी	\N	t
3156	20	331	3156	GHAGHRA	घाघरा	\N	t
3157	20	331	3157	GUMLA	गुमला	\N	t
3158	20	331	3158	KAMDARA	कामदरा	\N	t
3159	20	331	3159	PALKOT	पालकोट	\N	t
3160	20	331	3160	RAIDIH	रायडीह	\N	t
3161	20	331	3161	SISAI	सिसई	\N	t
3162	20	332	3162	BARHI	बरही	\N	t
3163	20	332	3163	BARKAGAON	बरकागांव	\N	t
3164	20	332	3164	BARKATHA	बरकट्ठा	\N	t
3165	20	332	3165	BISHNUGARH	विष्णुगढ़	\N	t
3166	20	332	3166	CHOUPARAN	चौपारण	\N	t
3167	20	332	3167	CHURCHU	चुरचू	\N	t
3168	20	607	3168	GOLA	गोला	\N	t
3169	20	332	3169	ICHAK	इचाक	\N	t
3170	20	332	3170	KATKAMSANDI	कटकमसांडी	\N	t
3171	20	332	3171	KEREDARI	केरेडारी	\N	t
3172	20	607	3172	MANDU	मांडू	\N	t
3173	20	332	3173	PADMA	पद्मा	\N	t
3174	20	607	3174	PATRATU	पतरातू	\N	t
3175	20	607	3175	RAMGARH	रामगढ़	\N	t
3176	20	332	3176	SADAR	सदर	\N	t
3177	20	333	3177	JAMTARA	जामताड़ा	\N	t
3178	20	333	3178	KUNDHIT	कुंडहित	\N	t
3179	20	333	3179	NALA	नाला	\N	t
3180	20	333	3180	NARAYANPUR	नारायणपुर	\N	t
3181	20	334	3181	CHANDWARA	चंदवारा	\N	t
3182	20	334	3182	JAINAGAR	जयनगर	\N	t
3183	20	334	3183	KODERMA	कोडरमा	\N	t
3184	20	334	3184	MARKACHO	मार्काचो	\N	t
3185	20	334	3185	SATGAWAN	सतगावां	\N	t
3186	20	335	3186	BALUMATH	बालूमाथ	\N	t
3187	20	335	3187	BARWADIH	बरवाडीह	\N	t
3188	20	335	3188	CHANDWA	चंदवा	\N	t
3189	20	335	3189	GARU	गारू	\N	t
3190	20	335	3190	LATEHAR	लातेहार	\N	t
3191	20	335	3191	MAHUADANR	महुआडांड़	\N	t
3192	20	335	3192	MANIKA	मणिका	\N	t
3193	20	336	3193	BHANDRA	भंडरा	\N	t
3194	20	336	3194	KISKO	किस्को	\N	t
3195	20	336	3195	KURU	कुरु	\N	t
3196	20	336	3196	LOHARDAGA	लोहरदगा	\N	t
3197	20	336	3197	SENHA	सेन्हा	\N	t
3198	20	337	3198	AMRAPARA	अम्रपाड़ा	\N	t
3199	20	337	3199	HIRANPUR	हिरणपुर	\N	t
3200	20	337	3200	LITTIPARA	लिट्टीपाड़ा	\N	t
3201	20	337	3201	MAHESHPUR	महेशपुर	\N	t
3202	20	337	3202	PAKUR	पाकुर	\N	t
3203	20	337	3203	PAKURIA	पाकुड़िया	\N	t
3204	20	338	3204	BISHRAMPUR	बिश्रामपुर	\N	t
3205	20	338	3205	CHAINPUR	चैनपुर	\N	t
3206	20	338	3206	CHHATARPUR	छतरपुर	\N	t
3207	20	338	3207	MEDININAGAR	मेदिनीनगर	\N	t
3208	20	338	3208	HAIDERNAGAR	हैदरनगर	\N	t
3209	20	338	3209	HARIHARGANJ	हरिहरगंज	\N	t
3210	20	338	3210	HUSSAINABAD	हुसैनाबाद	\N	t
3211	20	338	3211	LESLIGANJ	लेस्लीगंज	\N	t
3212	20	338	3212	MANATU	मनातू	\N	t
3213	20	338	3213	PANDU	पाण्डु	\N	t
3214	20	338	3214	PANKI	पनकी	\N	t
3215	20	338	3215	PATAN	पाटन	\N	t
3216	20	338	3216	SATBARWA	सतबरवा	\N	t
3217	20	339	3217	ANGARA	अंगारा	\N	t
3218	20	606	3218	ARKI	अर्की	\N	t
3219	20	339	3219	BERO	बेरो	\N	t
3220	20	339	3220	BUNDU	बुंडू	\N	t
3221	20	339	3221	BURMU	बर्मू	\N	t
3222	20	339	3222	CHANHO	चान्हो	\N	t
3223	20	339	3223	KANKE	कांके	\N	t
3224	20	606	3224	KARRA	कर्रा	\N	t
3225	20	606	3225	KHUNTI	खूंटी	\N	t
3226	20	339	3226	LAPUNG	लापुंग	\N	t
3227	20	339	3227	MANDAR	मंदार	\N	t
3228	20	606	3228	MURHU	मुरहू	\N	t
3229	20	339	3229	NAMKUM	Namkum	\N	t
3230	20	339	3230	ORMANJHI	ओरमांझी	\N	t
3231	20	606	3231	RANIA	रनिया	\N	t
3232	20	339	3232	RATU	रातू	\N	t
3233	20	339	3233	SILLI	सिल्ली	\N	t
3234	20	339	3234	SONAHATU	सोनाहातू	\N	t
3235	20	339	3235	TAMAR	तामार	\N	t
3236	20	606	3236	TORPA	तोरपा	\N	t
3237	20	340	3237	BARHAIT	बरहेट	\N	t
3238	20	340	3238	BARHARWA	बरहरवा	\N	t
3239	20	340	3239	BORIO	बोरियो	\N	t
3240	20	340	3240	MANDRO	मांड्रो	\N	t
3241	20	340	3241	PATHNA	पथना	\N	t
3242	20	340	3242	RAJMAHAL	राजमहल	\N	t
3243	20	340	3243	SAHIBGANJ	साहिबगंज	\N	t
3244	20	340	3244	TALJHARI	तालझारी	\N	t
3245	20	340	3245	UDHWA	उधवा	\N	t
3246	20	341	3246	CHANDIL	चांडिल	\N	t
3247	20	341	3247	GAMHARIA	गम्हरिया	\N	t
3248	20	341	3248	ICHAGARH	इच्छागढ़	\N	t
3249	20	341	3249	KHARSAWAN	खरसावां	\N	t
3250	20	341	3250	KUCHAI	कुचाई	\N	t
3251	20	341	3251	NIMDIH	NIMDIH	\N	t
3252	20	341	3252	RAJNAGAR	राजनगर	\N	t
3253	20	341	3253	SERAIKELLA	सरायकेला	\N	t
3254	20	342	3254	BANO	बनो	\N	t
3255	20	342	3255	BOLBA	बोल्बा	\N	t
3256	20	342	3256	JALDEGA	जलडेगा	\N	t
3257	20	342	3257	KOLEBIRA	कोलेबिरा	\N	t
3258	20	342	3258	KURDEG	कुरडेग	\N	t
3259	20	342	3259	SIMDEGA	सिमडेगा	\N	t
3260	20	342	3260	THETHAITANGER	Thethaitanger	\N	t
3261	20	343	3261	BANDGAON	बंदगांव	\N	t
3262	20	343	3262	CHAIBASA	चाईबासा	\N	t
3263	20	343	3263	CHAKRADHARPUR	चक्रधरपुर	\N	t
3264	20	343	3264	GOELKERA	गोइलकेरा	\N	t
3265	20	343	3265	JAGANNATHPUR	जगन्नाथपुर	\N	t
3266	20	343	3266	JHINKPANI	झींकपानी	\N	t
3267	20	343	3267	KHUNTPANI	खूंटपानी	\N	t
3268	20	343	3268	KUMARDUNGI	कुमारदुंगी	\N	t
3269	20	343	3269	MANJHARI	मंझारी	\N	t
3270	20	343	3270	MANJHGAON	मंझगांव	\N	t
3271	20	343	3271	MANOHARPUR	मनोहरपुर	\N	t
3272	20	343	3272	NOAMUNDI	नोवामुंडी	\N	t
3273	20	343	3273	SONUA	सोनुआ	\N	t
3274	20	343	3274	TANTNAGAR	तांतनगर	\N	t
3275	20	343	3275	TONTO	टोंटो	\N	t
3276	21	344	3276	ANUGUL	अनुगुल	\N	t
3277	21	344	3277	ATHMALLIK	अथमलिक	\N	t
3278	21	344	3278	BANARPAL	बनारसपाल	\N	t
3279	21	344	3279	CHHENDIPADA	छेंडिपाड़ा	\N	t
3280	21	344	3280	KANIHA	कनिहा	\N	t
3281	21	344	3281	KISHORENAGAR	किशोरनगर	\N	t
3282	21	344	3282	PALALAHADA	पलालाहाडा	\N	t
3283	21	344	3283	TALACHER	तालचेर	\N	t
3284	21	345	3284	AGALPUR	अगलपुर	\N	t
3285	21	345	3285	BALANGIR	बलांगीर	\N	t
3286	21	345	3286	BANGOMUNDA	बंगोमुंडा	\N	t
3287	21	345	3287	BELPARA	बेलपारा	\N	t
3288	21	345	3288	DEOGAON	देवगांव	\N	t
3289	21	345	3289	GUDVELLA	गुडवेला	\N	t
3290	21	345	3290	KHAPRAKHOL	खपराखोल	\N	t
3291	21	345	3291	LOISINGA	लोइसिंगा	\N	t
3292	21	345	3292	MURIBAHAL	मुरीबहाल	\N	t
3293	21	345	3293	PATNAGARH	पटनागढ़	\N	t
3294	21	345	3294	PUINTALA	पुइन्ताला	\N	t
3295	21	345	3295	SAINTALA	सैंटाला	\N	t
3296	21	345	3296	TITLAGARH	टिटलागढ़	\N	t
3297	21	345	3297	TUREKELA	तुरेकेला	\N	t
3298	21	346	3298	BAHANAGA	बहनागा	\N	t
3299	21	346	3299	BALESHWAR	बालेश्वर	\N	t
3300	21	346	3300	BALIAPAL	बलियापाल	\N	t
3301	21	346	3301	BASTA	बस्ता	\N	t
3302	21	346	3302	BHOGRAI	भोगराई	\N	t
3303	21	346	3303	JALESWAR	जलेश्वर	\N	t
3304	21	346	3304	KHAIRA	खैरा	\N	t
3305	21	346	3305	NILGIRI	नीलगिरि	\N	t
3306	21	346	3306	OUPADA	उपपाडा	\N	t
3307	21	346	3307	REMUNA	रेमुना	\N	t
3308	21	346	3308	SIMULIA	सिमुलिया	\N	t
3309	21	346	3309	SORO	सोरो	\N	t
3310	21	347	3310	AMBABHONA	अम्बाभोना	\N	t
3311	21	347	3311	ATTABIRA	Attabira	\N	t
3312	21	347	3312	BARGARH	बारगढ़	\N	t
3313	21	347	3313	BARPALI	बरपाली	\N	t
3314	21	347	3314	BHATLI	भटली	\N	t
3315	21	347	3315	BHEDEN	भेडें	\N	t
3316	21	347	3316	BIJEPUR	बीजेपुर	\N	t
3317	21	347	3317	GAISILET	गैसिलेट	\N	t
3318	21	347	3318	JHARBANDH	झारबंध	\N	t
3319	21	347	3319	PADAMPUR	पदमपुर	\N	t
3320	21	347	3320	PAIKMAL	पैकमल	\N	t
3321	21	347	3321	SOHELLA	सोहेला	\N	t
3322	21	348	3322	BASUDEVPUR	बासुदेवपुर	\N	t
3323	21	348	3323	BHADRAK	भद्रक	\N	t
3324	21	348	3324	BHANDARIPOKHARI	Bhandaripokhari	\N	t
3325	21	348	3325	BONTH	बोंथ	\N	t
3326	21	348	3326	CHANDABALI	चांदबली	\N	t
3327	21	348	3327	DHAMANAGAR	धामनगर	\N	t
3328	21	348	3328	TIHIDI	तिहिडी	\N	t
3329	21	349	3329	BOUDH	बौध	\N	t
3330	21	349	3330	HARABHANGA	हरभंगा	\N	t
3331	21	349	3331	KANTAMAL	कांतमल	\N	t
3332	21	350	3332	ATHAGAD	आठगढ़	\N	t
3333	21	350	3333	BADAMBA	बदामबा	\N	t
3334	21	350	3334	BANKI	बांकी	\N	t
3335	21	350	3335	BANKI- DAMPARA	बांकी-डंपाड़ा	\N	t
3336	21	350	3336	BARANGA	बारंगा	\N	t
3337	21	350	3337	CUTTACKSADAR	कटकसादर	\N	t
3338	21	350	3338	KANTAPADA	कांटापाड़ा	\N	t
3339	21	350	3339	MAHANGA	महंगा	\N	t
3340	21	350	3340	NARASINGHPUR	नरसिंहपुर	\N	t
3341	21	350	3341	NIALI	नियाली	\N	t
3342	21	350	3342	NISCHINTA KOILI	निश्चिंत कोइली	\N	t
3343	21	350	3343	SALEPUR	सालेपुर	\N	t
3344	21	350	3344	TANGI CHOUDWAR	टांगी चौद्वार	\N	t
3345	21	350	3345	TIGIRIA	टिगिरिया	\N	t
3346	21	351	3346	BARKOTE	बरकोट	\N	t
3347	21	351	3347	REAMAL	रीमल	\N	t
3348	21	351	3348	TILEIBANI	तिलेइबानी	\N	t
3349	21	352	3349	BHUBAN	भुबन	\N	t
3350	21	352	3350	DHENKANAL SADAR	ढेंकनाल सदर	\N	t
3351	21	352	3351	GONDIA	गोंदिया	\N	t
3352	21	352	3352	HINDOL	हिंडोल	\N	t
3353	21	352	3353	KAMAKHYANAGAR	कमाख्यानगर	\N	t
3354	21	352	3354	KANKADA HAD	कांकडा के पास था	\N	t
3355	21	352	3355	ODAPADA	ओडापाडा	\N	t
3356	21	352	3356	PARJANG	परजंग	\N	t
3357	21	353	3357	GOSANI	गोसानी	\N	t
3358	21	353	3358	GUMMA	गुम्मा	\N	t
3359	21	353	3359	KASINAGAR	काशीनगर	\N	t
3360	21	353	3360	MOHANA	मोहन	MOHANA	t
3361	21	353	3361	NUAGADA	नुआगाड़ा	\N	t
3362	21	353	3362	R.UDAYAGIRI	आर.उदयगिरी	\N	t
3363	21	353	3363	RAYAGADA	रायगढ़	\N	t
3364	21	354	3364	ASKA	ASKA	\N	t
3365	21	354	3365	BEGUNIAPADA	बेगुनियापाड़ा	\N	t
3366	21	354	3366	BELLAGUNTHA	बेलागुंठा	\N	t
3367	21	354	3367	BHANJANAGAR	भंजनगर	\N	t
3368	21	354	3368	BUGUDA	बुगुडा	\N	t
3369	21	354	3369	CHATRAPUR	छत्रपुर	\N	t
3370	21	354	3370	CHIKITI	चिकिटी	\N	t
3371	21	354	3371	DHARAKOTE	धाराकोट	\N	t
3372	21	354	3372	DIGAPAHANDI	डिगपहंडी	\N	t
3373	21	354	3373	GANJAM	गंजम	\N	t
3374	21	354	3374	HINJILICUT	हिन्जिलिकट	\N	t
3375	21	354	3375	JAGANNATHPRASAD	जगन्नाथप्रसाद	\N	t
3376	21	354	3376	KABISURYANAGAR	कबीसूर्यानगर	\N	t
3377	21	354	3377	KHALLIKOTE	Khallikote	\N	t
3378	21	354	3378	KUKUDAKHANDI	कुकुड़ाखंडी	\N	t
3379	21	354	3379	PATRAPUR	पात्रपुर	\N	t
3380	21	354	3380	POLOSARA	Polasara	\N	t
3381	21	354	3381	PURUSHOTTAMPUR	पुरूषोत्तमपुर	\N	t
3382	21	354	3382	RANGEILUNDA	रेंजीलुंडा	\N	t
3383	21	354	3383	SANAKHEMUNDI	सनाखेमुंडी	\N	t
3384	21	354	3384	SHERAGADA	शेरागड़ा	\N	t
3385	21	354	3385	SURADA	सुरदा	\N	t
3386	21	355	3386	BALIKUDA	बालीकुड़ा	\N	t
3387	21	355	3387	BIRIDI	बिरिडी	\N	t
3388	21	355	3388	ERASAMA	इरासामा	\N	t
3389	21	355	3389	JAGATSINGHPUR	जगतसिंहपुर	\N	t
3390	21	355	3390	KUJANG	कुजंग	\N	t
3391	21	355	3391	NAUGAON	नौगांव	\N	t
3392	21	355	3392	RAGHUNATHPUR	रघुनाथपुर	\N	t
3393	21	355	3393	TIRTOL	टिर्टोल	\N	t
3394	21	356	3394	BADCHANA	बड़चना	\N	t
3395	21	356	3395	BARI	बारी	\N	t
3396	21	356	3396	BINJHARPUR	बिंझरपुर	\N	t
3397	21	356	3397	DAHRMASALA	Dahrmasala	\N	t
3398	21	356	3398	DANAGADI	दानगड़ी	\N	t
3399	21	356	3399	DASARATHAPUR	दशरथपुर	\N	t
3400	21	356	3400	JAJPUR	जाजपुर	\N	t
3401	21	356	3401	KOREI	कोरिया	\N	t
3402	21	356	3402	RASULPUR	रसूलपुर	\N	t
3403	21	356	3403	SUKINDA	सुकिंदा	\N	t
3404	21	357	3404	JHARSUGUDA	झारसुगुडा	\N	t
3405	21	357	3405	KIRMIRA	किरमिरा	\N	t
3406	21	357	3406	KOLABIRA	कोलाबीरा	\N	t
3407	21	357	3407	LAIKERA	लाइकेरा	\N	t
3408	21	357	3408	LAKHANPUR	लखनपुर	\N	t
3409	21	358	3409	BHAWANIPATNA	भवानीपटना	\N	t
3410	21	358	3410	DHARAMAGARH	धर्मगढ़	\N	t
3411	21	358	3411	GOLAMUNDA	गोलामुंडा	\N	t
3412	21	358	3412	JAYAPATNA	जयपटना	\N	t
3413	21	358	3413	JUNAGARH	जूनागढ़	\N	t
3414	21	358	3414	KALAMPUR	कलामपुर	\N	t
3415	21	358	3415	KARLAMUNDA	कार्लामुंडा	\N	t
3416	21	358	3416	KESINGA	केसिंगा	\N	t
3417	21	358	3417	KOKASARA	कोकसरा	\N	t
3418	21	358	3418	LANJIGARH	लांजीगढ़	\N	t
3419	21	358	3419	MADANPUR RAMPUR	मदनपुर रामपुर	\N	t
3420	21	358	3420	NARALA	नराला	\N	t
3421	21	358	3421	THUAMUL RAM PUR	थुआमुल रामपुर	\N	t
3422	21	359	3422	BALIGUDA	बालीगुडा	\N	t
3423	21	359	3423	CHAKAPAD	चकपाड़	\N	t
3424	21	359	3424	DARINGIBADI	Daringbadi	\N	t
3425	21	359	3425	G.UDAYAGIRI	जी.उदयगिरि	\N	t
3426	21	359	3426	K.NUAGAN	के.नुआगन	\N	t
3427	21	359	3427	KHAJURIPADA	खजुरीपाड़ा	\N	t
3428	21	359	3428	KOTAGARH	कोटागढ़	\N	t
3429	21	359	3429	PHIRINGIA	फ़िरिंगिया	\N	t
3430	21	359	3430	PHULBANI	फूलबनी	\N	t
3431	21	359	3431	RAIKIA	रायकिया	\N	t
3432	21	359	3432	TIKABALI	टिकाबली	\N	t
3433	21	359	3433	TUMUDIBANDH	तुमुडीबांध	\N	t
3434	21	360	3434	AUL	ओल	\N	t
3435	21	360	3435	DERABISH	डेराबिश	\N	t
3436	21	360	3436	GARADAPUR	गरदापुर	\N	t
3437	21	360	3437	KENDRAPADA	केंद्रपाड़ा	\N	t
3438	21	360	3438	MAHAKALAPADA	महाकालपद	\N	t
3439	21	360	3439	MARSAGHAI	मार्साघई	\N	t
3440	21	360	3440	PATTAMUNDAI	पट्टामुंडाई	\N	t
3441	21	360	3441	RAJKANIKA	राजकनिका	\N	t
3442	21	360	3442	RAJNAGAR	राजनगर	\N	t
3443	21	361	3443	ANANDAPUR	आनंदपुर	\N	t
3444	21	361	3444	BANSAPAL	बांसपाल	\N	t
3445	21	361	3445	CHAMPUA	चंपुआ	\N	t
3446	21	361	3446	GHASIPURA	घासीपुरा	\N	t
3447	21	361	3447	GHATGAON	घाटगांव	\N	t
3448	21	361	3448	HARICHADANPUR	हरिचादनपुर	\N	t
3449	21	361	3449	HATADIHI	हाताडीही	\N	t
3450	21	361	3450	JHUMPURA	झुमपुरा	\N	t
3451	21	361	3451	JODA	जोडा	\N	t
3452	21	361	3452	KENDUJHAR SADAR	केंदुझर सदर	\N	t
3453	21	361	3453	PATANA	पटना	\N	t
3454	21	361	3454	SAHARAPADA	सहारापाड़ा	\N	t
3455	21	361	3455	TELKOI	Telkoi	\N	t
3456	21	362	3456	BALIANTA	बालियंता	\N	t
3457	21	362	3457	BALIPATNA	बालीपटना	\N	t
3458	21	362	3458	BANAPUR	बानापुर	\N	t
3459	21	362	3459	BEGUNIA	बेगुनिया	\N	t
3460	21	362	3460	BHUBANESWAR	भुवनेश्वर	\N	t
3461	21	362	3461	BOLAGARH	बोलागढ़	\N	t
3462	21	362	3462	CHILIKA	चिलका	\N	t
3463	21	362	3463	JATNI	जाटनी	\N	t
3464	21	362	3464	KHORDHA	खोरधा	\N	t
3465	21	362	3465	TANGI	टांगी	\N	t
3466	21	363	3466	BANDHUGAON	बंधुगांव	\N	t
3467	21	363	3467	BOIPARIGUDA	बोइपरिगुडा	\N	t
3468	21	363	3468	BORIGUMMA	बोरिगुमा	\N	t
3469	21	363	3469	DASAMANTAPUR	दशमंतपुर	\N	t
3470	21	363	3470	JEYPORE	जयपोर	\N	t
3471	21	363	3471	KORAPUT	कोरापुट	\N	t
3472	21	363	3472	KOTPAD	कोटपाड	\N	t
3473	21	363	3473	KUNDURA	कुंडुरा	\N	t
3474	21	363	3474	LAMTAPUT	लामतापुत	\N	t
3475	21	363	3475	LAXMIPUR	लक्ष्मीपुर	\N	t
3476	21	363	3476	NANDAPUR	नंदपुर	\N	t
3477	21	363	3477	NARAYAN PATANA	नारायणपटना	\N	t
3478	21	363	3478	POTTANGI	पोट्टांगी	\N	t
3479	21	363	3479	SEMILIGUDA	सेमिलिगुडा	\N	t
3480	21	364	3480	KALIMELA	कालीमेला	\N	t
3481	21	364	3481	KHAIRAPUT	खैरापुट	\N	t
3482	21	364	3482	KORUKONDA	कोरुकोंडा	\N	t
3483	21	364	3483	CHITRAKONDA	चित्रकोंडा	CHITRAKONDA	t
3484	21	364	3484	MALKANGIRI	मल्कानगिरी	\N	t
3485	21	364	3485	MATHILI	मैथिली	\N	t
3486	21	364	3486	PODIA	पोडिया	\N	t
3487	21	365	3487	BADASAHI	बादशाही	\N	t
3488	21	365	3488	BAHALDA	बहलदा	\N	t
3489	21	365	3489	BANGRIPOSI	बंग्रिपोसी	\N	t
3490	21	365	3490	BARIPADA	बारीपाड़ा	\N	t
3491	21	365	3491	BETNOTI	बेट्नोटी	\N	t
3492	21	365	3492	BIJATALA	बिजाटाला	\N	t
3493	21	365	3493	BISOI	बिसोई	\N	t
3494	21	365	3494	GOPABANDHUNAGAR	गोपबन्धुनगर	\N	t
3495	21	365	3495	JAMDA	जामदा	\N	t
3496	21	365	3496	JOSHIPUR	जोशीपुर	\N	t
3497	21	365	3497	KAPTIPADA	कप्टिपाड़ा	\N	t
3498	21	365	3498	KARANJIA	करंजिया	\N	t
3499	21	365	3499	KHUNTA	खूंटा	\N	t
3500	21	365	3500	KULIANA	कुलियाना	\N	t
3501	21	365	3501	KUSUMI	कुसुमी	\N	t
3502	21	365	3502	MORADA	मोरादा	\N	t
3503	21	365	3503	RAIRANGPUR	रायरंगपुर	\N	t
3504	21	365	3504	RARUAN	ररुअन	\N	t
3505	21	365	3505	RASGOVINDPUR	रसगोविंदपुर	\N	t
3506	21	365	3506	SAMAKHUNTA	समाखुंटा	\N	t
3507	21	365	3507	SARASKANA	सरस्काना	\N	t
3508	21	365	3508	SUKRULI	सुक्रौली	\N	t
3509	21	365	3509	SULIAPADA	सुलियापाड़ा	\N	t
3510	21	365	3510	THAKURMUNDA	ठाकुरमुंडा	\N	t
3511	21	365	3511	TIRING	थकाऊ	\N	t
3512	21	365	3512	UDALA	उडाला	\N	t
3513	21	366	3513	CHANDAHANDI	चंदाहांडी	\N	t
3514	21	366	3514	DABUGAM	डबुगम	\N	t
3515	21	366	3515	JHARIGAM	झरिगाम	\N	t
3516	21	366	3516	KOSAGUMUDA	कोसागुमुडा	\N	t
3517	21	366	3517	NABARANGPUR	नबरंगपुर	\N	t
3518	21	366	3518	NANDAHANDI	नंदाहांडी	\N	t
3519	21	366	3519	PAPADAHANDI	पापदाहांडी	\N	t
3520	21	366	3520	RAIGHAR	रायघर	\N	t
3521	21	366	3521	TENTULIKHUNTI	Tentulikhunti	\N	t
3522	21	366	3522	UMERKOTE	उमरकोटे	\N	t
3523	21	367	3523	BHAPUR	भापुर	\N	t
3524	21	367	3524	DASAPALLA	दशपल्ला	\N	t
3525	21	367	3525	GANIA	गनिया	\N	t
3526	21	367	3526	KHANDAPARA	खंडापारा	\N	t
3527	21	367	3527	NAYAGARH	नयागढ़	\N	t
3528	21	367	3528	NUAGAON	नौगांव	\N	t
3529	21	367	3529	ODAGAON	ओडागांव	\N	t
3530	21	367	3530	RANAPUR	राणापुर	\N	t
3531	21	368	3531	BODEN	Boden	\N	t
3532	21	368	3532	KHARIAR	खारियर	\N	t
3533	21	368	3533	KOMNA	कोमना	\N	t
3534	21	368	3534	NUAPADA	नुआपाड़ा	\N	t
3535	21	368	3535	SINAPALI	सिनापाली	\N	t
3536	21	369	3536	ASTARANGA	अस्तरंग	\N	t
3537	21	369	3537	BRAHMAGIRI	ब्रह्मगिरी	\N	t
3538	21	369	3538	DELANGA	डेलंगा	\N	t
3539	21	369	3539	GOP	जीओपी	\N	t
3540	21	369	3540	KAKAT PUR	काकतपुर	\N	t
3541	21	369	3541	KANAS	कनास	\N	t
3542	21	369	3542	KRUSHNAPRASAD	कृष्णप्रसाद	\N	t
3543	21	369	3543	NIMAPADA	नीमापाड़ा	\N	t
3544	21	369	3544	PIPILI	पिपिली	\N	t
3545	21	369	3545	SADAR	सदर	\N	t
3546	21	369	3546	SATYABADI	सत्यबाड़ी	\N	t
3547	21	370	3547	BISSAMCUTTACK	बिस्समकटक	\N	t
3548	21	370	3548	CHANDRAPUR	चंद्रपुर	\N	t
3549	21	370	3549	GUDARI	गुदड़ी	\N	t
3550	21	370	3550	GUNUPUR	गुनुपुर	\N	t
3551	21	370	3551	KALYANSINGPUR	कल्याणसिंहपुर	\N	t
3552	21	370	3552	KASIPUR	काशीपुर	\N	t
3553	21	370	3553	KOLNARA	कोलनारा	\N	t
3554	21	370	3554	MUNIGUDA	मुनिगुड़ा	\N	t
3555	21	370	3555	PADMAPUR	पदमपुर	\N	t
3556	21	370	3556	RAMANAGUDA	रमनागुडा	\N	t
3557	21	370	3557	RAYAGADA	रायगढ़	\N	t
3558	21	371	3558	BAMRA	बामड़ा	\N	t
3559	21	371	3559	DHANKAUDA	धनकौड़ा	\N	t
3560	21	371	3560	JAMANKIRA	जमनकिरा	\N	t
3561	21	371	3561	JUJOMURA	जुजोमुरा	\N	t
3562	21	371	3562	KUCHINDA	कुचिंडा	\N	t
3563	21	371	3563	MANESWAR	मानेस्वर	\N	t
3564	21	371	3564	NAKTIDEUL	NAKTIDEUL	\N	t
3565	21	371	3565	RAIRAKHOL	रायराखोल	\N	t
3566	21	371	3566	RENGALI	रेंगाली	\N	t
3567	21	372	3567	BINIKA	बिनका	\N	t
3568	21	372	3568	BIRMAHARAJPUR	बीरमहाराजपुर	\N	t
3569	21	372	3569	DUNGURIPALI	डूंगुरीपाली	\N	t
3570	21	372	3570	SONEPUR	सोनेपुर	\N	t
3571	21	372	3571	TARBHA	तारभा	\N	t
3572	21	372	3572	ULLUNDA	उलुंडा	\N	t
3573	21	373	3573	BALISANKARA	बलिसंकरा	\N	t
3574	21	373	3574	BARGAON	बड़ागांव	\N	t
3575	21	373	3575	BISRA	बिसरा	\N	t
3576	21	373	3576	BONAIGARH	बोनाईगढ़	\N	t
3577	21	373	3577	GURUNDIA	गुरुंडिया	\N	t
3578	21	373	3578	HEMGIR	हेमगिर	\N	t
3579	21	373	3579	KOIDA	कोइदा	\N	t
3580	21	373	3580	KUARMUNDA	कुआरमुंडा	\N	t
3581	21	373	3581	KUTRA	कुतरा	\N	t
3582	21	373	3582	LAHUNIPARA	लहुनिपारा	\N	t
3583	21	373	3583	LATHIKATA	लाठीकटा	\N	t
3584	21	373	3584	LEPHRIPARA	लेफ्रिपारा	\N	t
3585	21	373	3585	NUAGAON	नौगांव	\N	t
3586	21	373	3586	RAJGANGPUR	Rajgangpur	\N	t
3587	21	373	3587	SUBDEGA	सबडेगा	\N	t
3588	21	373	3588	SUNDARGARH	सुंदरगढ़	\N	t
3589	21	373	3589	TANGARPALI	टांगरपाली	\N	t
3590	22	643	3590	BADERAJPUR	बड़ेराजपुर	बदेराजपुर	t
3591	22	374	3591	BAKAWAND	बकावंड	बकावंड	t
3592	22	374	3592	BASTANAR	बास्तानार	बस्तानर	t
3593	22	374	3593	BASTAR	बस्तर	बस्तर	t
3594	22	374	3594	DARBHA	दरभा	दरभा	t
3595	22	374	3595	JAGDALPUR	जगदलपुर	जगदलपुर	t
3596	22	643	3596	KESHKAL	केशकल	केशकाल	t
3597	22	643	3597	KONDAGAON	कोंडागांव	कोंडागांव	t
3598	22	374	3598	LOHANDIGUDA	लोहंडीगुड़ा	लोहान्दिगुदा	t
3599	22	643	3599	MAKDI	माकड़ी	माकडी	t
3600	22	637	3600	NARAYANPUR	नारायणपुर	नारायणपुर	t
3601	22	637	3601	ORCHHA(ABHUJMAD)	ओरछा(अभुजमाड़)	ओरछा	t
3602	22	643	3602	PHARASGAON	फरसगांव	फरसगांव	t
3603	22	374	3603	TOKAPAL	टोकापाल	तोकापाल	t
3604	22	375	3604	BELHA	बेल्हा	बेल्हा	t
3605	22	734	3605	GAURELLA-1	गौरेला-1	गौरेल्ला-1	t
3606	22	734	3606	GAURELLA-2	गौरेला-2	गौरेल्ला-2	t
3607	22	375	3607	KOTA	कोटा	कोटा	t
3608	22	647	3608	LORMI	लोरमी	लोरमी	t
3609	22	734	3609	MARWAHI	मरवाही	मरवाही	t
3610	22	375	3610	MASTURI	मस्तूरी	मस्तुरी	t
3611	22	647	3611	MUNGELI	मुंगेली	मुंगेली	t
3612	22	647	3612	PATHARIYA	पथरिया	पथरिया	t
3613	22	375	3613	TAKHATPUR	तखतपुर	तखतपुर	t
3614	22	636	3614	BHAIRAMGARH	भैरमगढ़	भैरमगढ़	t
3615	22	636	3615	BHOPAL PATNAM	भोपालपटनम	भोपाल पटनम	t
3616	22	636	3616	BIJAPUR	बीजापुर	बीजापुर	t
3617	22	642	3617	CHHINDGARH	छिंदगढ़	छिन्द्गढ़	t
3618	22	376	3618	DANTEWADA	दंतेवाड़ा	दंतेवाडा	t
3619	22	376	3619	GEEDAM	गीदम	गीदम	t
3620	22	376	3620	KATEKALYAN	कटेकल्याण	कटेकल्याण	t
3621	22	642	3621	KONTA	कोंटा	कोंटा	t
3622	22	376	3622	KUWAKONDA	कुवाकोंडा	कुवाकोंडा	t
3623	22	642	3623	SUKMA	सुकमा	सुकमा	t
3624	22	636	3624	USOOR	उसूर	उसूर	t
3625	22	377	3625	DHAMTARI	धमतरी	धमतरी	t
3626	22	377	3626	KURUD	कुरुद	कुरूद	t
3627	22	377	3627	MAGARLOD	मगरलोड	मगरलोड	t
3628	22	377	3628	NAGARI	नगरी	नगरी	t
3629	22	646	3629	BALOD	बालोद	बालोद	t
3630	22	650	3630	BEMETARA	बेमेतरा	बेमेतरा	t
3631	22	650	3631	BERLA	बेरला	बेरला	t
3632	22	378	3632	DHAMDHA	धमधा	धमधा	t
3633	22	646	3633	DONDI	डोंडी	डोंडी	t
3634	22	646	3634	DONDILOHARA	डौंडीलोहारा	डोंडीलोहरा	t
3635	22	378	3635	DURG	दुर्ग	दुर्ग	t
3636	22	646	3636	GUNDERDEHI	Gunderdehi	गुन्दरदेही	t
3637	22	646	3637	GURUR	गुरुर	गुरुर	t
3638	22	650	3638	NAWAGARH	नवागढ़	नवागढ़	t
3639	22	378	3639	PATAN	पाटन	पाटन	t
3640	22	650	3640	SAJA	साजा	साजा	t
3641	22	379	3641	AKALTARA	अकलतरा	अकलतरा	t
3642	22	379	3642	BAMHINDIH	बम्हंडीडीह	बम्हनीडीह	t
3643	22	379	3643	BALODA	बलोदा	बलोदा	t
3644	22	379	3644	DABHARA	डभरा	डभरा	t
3645	22	379	3645	JAIJAIPUR	जैजैपुर	जैजैपुर	t
3646	22	379	3646	MALKHARODA	मालखरौदा	मालखरोदा	t
3647	22	379	3647	NAWAGARH	नवागढ़	नवागढ़	t
3648	22	379	3648	PAMGARH	पामगढ़	पामगढ़	t
3649	22	379	3649	SAKTI	सक्ती	सकती	t
3650	22	380	3650	BAGICHA	बगीचा	बागीचा	t
3651	22	380	3651	DULDULA	दुलदुला	दुलदुला	t
3652	22	380	3652	JASHPUR	जशपुर	जशपुर	t
3653	22	380	3653	KANSABEL	कांसाबेल	कांसाबेल	t
3654	22	380	3654	KUNKURI	कुनकुरी	कुनकुरी	t
3655	22	380	3655	MANORA	मनोरा	मनोरा	t
3656	22	380	3656	PATTHALGAON	पत्थलगांव	पत्थलगांव	t
3657	22	380	3657	PHARSABAHAR	फरसाबहार	फरसाबहार	t
3658	22	381	3658	ANTAGARH	अंतागढ़	अंतागढ़	t
3659	22	381	3659	BHANUPRATAPPUR	भानुप्रतापपुर	भानुप्रतापपुर	t
3660	22	381	3660	CHARAMA	चारामा	चारामा	t
3661	22	381	3661	DURGUKONDAL	दुर्गूकोंदल	दुर्गुकोंदल	t
3662	22	381	3662	KANKER	कांकेर	कांकेर	t
3663	22	381	3663	KOILEBEDA	कोइलेबेड़ा	कोइलबेड़ा	t
3664	22	381	3664	NARHARPUR	नरहरपुर	नरहरपुर	t
3665	22	382	3665	BODLA	बोदला	बोडला	t
3666	22	382	3666	KAWARDHA	कवर्धा	कवर्धा	t
3667	22	382	3667	PANDARIYA	पंडरिया	पंडरिया	t
3668	22	382	3668	S.LOHARA	एस.लोहारा	स.लोहरा	t
3669	22	383	3669	KARTALA	करतला	करतला	t
3670	22	383	3670	KATGHORA	कटघोरा	कटघोरा	t
3671	22	383	3671	KORBA	कोरबा	कोरबा	t
3672	22	383	3672	PALI	पाली	पाली	t
3673	22	383	3673	PODI UPARODA	पोड़ी उपरोडा	पोड़ी उपरोड़ा	t
3675	22	760	3675	BHARATPUR	भरतपुर	भरतपुर	t
3676	22	384	3676	KHADGAWANA	खड़गवां	खडगवां	t
3677	22	384	3677	MANENDRAGARH	मनेन्द्रगढ़	मनेन्द्रगढ़	t
3678	22	384	3678	SONHAT	सोनहत	सोनहत	t
3679	22	385	3679	BAGBAHARA	बागबहरा	बागबाहरा	t
3680	22	385	3680	BASNA	बसना	बसना	t
3681	22	385	3681	MAHASAMUND	महासमुंद	महासमुंद	t
3682	22	385	3682	PITHORA	पिथौरा	पिथोरा	t
3683	22	385	3683	SARAIPALI	सरायपाली	सरईपाली	t
3684	22	386	3684	BARAMKELA	बारामकेला	बरमकेला	t
3685	22	386	3685	DHARAMJAIGARH	धरमजयगढ़	धरमजैगढ़	t
3686	22	386	3686	GHARGHODA	घरघोडा	घरघोड़ा	t
3687	22	386	3687	KHARSIA	खरसिया	खरसिया	t
3688	22	386	3688	LAILUNGA	लैलूंगा	लैलूंगा	t
3689	22	386	3689	PUSSORE	पुसौर	पुससौर	t
3690	22	386	3690	RAIGARH	रायगढ़	रायगढ़	t
3691	22	386	3691	SARANGARH	सारंगढ़	सारंगगढ़	t
3692	22	386	3692	TAMNAR	तमनार	तमनार	t
3693	22	387	3693	ABHANPUR	अभनपुर	अभनपुर	t
3694	22	387	3694	ARANG	आरंग	आरंग	t
3695	22	644	3695	BALODA BAZAR	बलौदाबाजार	बलोदा बाज़ार	t
3696	22	644	3696	BHATAPARA	भाटापारा	भाटापारा	t
3697	22	644	3697	BILAIGARH	बिलाईगढ़	बिलाईगढ़	t
3698	22	645	3698	CHHURRA	छुर्रा	छुरा	t
3699	22	645	3699	DEOBHOG	देवभोग	देवभोग	t
3700	22	387	3700	DHARSIWA	धरसीवा	धरसीवा	t
3701	22	645	3701	FINGESHWAR	फिंगेश्वर	फिंगेश्वर	t
3702	22	645	3702	GARIYABAND	गरियाबंद	गरियाबंद	t
3703	22	644	3703	KASDOL	कसडोल	कसडोल	t
3704	22	645	3704	MAINPUR	मैनपुर	मैनपुर	t
3705	22	644	3705	PALARI	पलारी	पलारी	t
3706	22	644	3706	SIMGA	SIMGA	सिमगा	t
3707	22	387	3707	TILDA	टिल्डा	तिल्दा	t
3708	22	388	3708	A.CHOWKI (TD)	ए.चौकी (टीडी)	अ.चौकी(तद)	t
3709	22	388	3709	CHHUIKHADAN	छुईखदान	छुईखदान	t
3710	22	388	3710	CHHURIYA	छुरिया	छुरिया	t
3711	22	388	3711	DONGARGAON	डोंगरगांव	डोंगरगांव	t
3712	22	388	3712	DONGARGHAR	डोंगरघर	दोंगढ़ार	t
3713	22	388	3713	KHAIRAGARH	खैरागढ़	खैरागढ़	t
3714	22	388	3714	MANPUR (TD)	मानपुर (टीडी)	मानपुर(तद)	t
3715	22	388	3715	MOHALA (TD)	मोहला (टीडी)	मोहला (तद)	t
3716	22	388	3716	RAJNANDGAON	राजनंदगांव	राजनांदगांव	t
3717	22	389	3717	AMBIKAPUR	अंबिकापुर	अंबिकापुर	t
3718	22	649	3718	BALRAMPUR	बलरामपुर	बलरामपुर	t
3719	22	389	3719	BATAULI	बतौली	बतौली	t
3720	22	648	3720	BHAIYATHAN	भैयाथान	भैयाथान	t
3721	22	649	3721	KUSMI	कुसमी	कुसमी	t
3722	22	389	3722	LAKHANPUR	लखनपुर	लखनपुर	t
3723	22	389	3723	LUNDRA	लुंड्रा	लुन्द्रा	t
3724	22	389	3724	MAINPAT	मैनपाट	मैनपाट	t
3725	22	648	3725	ODAGI	ODAGI	ओडागी	t
3726	22	648	3726	PRATAPPUR	प्रतापपुर	प्रतापपुर	t
3727	22	648	3727	PREMNAGAR	प्रेमनगर	प्रेमनगर	t
3728	22	649	3728	RAJPUR	राजपुर	राजपुर	t
3729	22	648	3729	RAMANUJNAGAR	रामानुजनगर	रामानुजनगर	t
3730	22	649	3730	RAMCHANDRAPUR	रामचन्द्रपुर	रामचन्द्रपुर	t
3731	22	649	3731	SHANKARGARH	शंकरगढ़	शंकरगढ़	t
3732	22	389	3732	SITAPUR	सीतापुर	सीतापुर	t
3733	22	648	3733	SURAJPUR	Surajpur	सूरजपुर	t
3734	22	389	3734	UDAIPUR	उदयपुर	उदयपुर	t
3735	22	649	3735	WADRAFNAGAR	वाड्रफनगर	वाड्रफनगर	t
3736	23	390	3736	ANUPPUR	अनुपपुर	\N	t
3737	23	390	3737	JAITHARI	जैतहरी	\N	t
3738	23	390	3738	KOTMA	कोतमा	\N	t
3739	23	390	3739	PUSHPRAJGARH	पुष्पराजगढ़	\N	t
3740	23	391	3740	ASHOKNAGAR	अशोकनगर	\N	t
3741	23	391	3741	CHANDERI	चंदेरी	\N	t
3742	23	391	3742	ISAGARH	ईसागढ़	\N	t
3743	23	391	3743	MUNGAOLI	मुंगावली	\N	t
3744	23	392	3744	BAIHAR	बैहर	\N	t
3745	23	392	3745	BALAGHAT	बालाघाट	\N	t
3746	23	392	3746	BIRSA	बिरसा	\N	t
3747	23	392	3747	KATANGI	कटंगी	\N	t
3748	23	392	3748	KHAIRLANJI	खैरलांजी	\N	t
3749	23	392	3749	KIRNAPUR	किरनापुर	\N	t
3750	23	392	3750	LALBARRA	लालबर्रा	\N	t
3751	23	392	3751	LANJI	लांजी	\N	t
3752	23	392	3752	PARASWADA	परसवाड़ा	\N	t
3753	23	392	3753	WARASEONI	वारसोनी	\N	t
3754	23	393	3754	BARWANI	बड़वानी	बड़वानी	t
3755	23	393	3755	NEWALI	NEWALI	निवाली	t
3756	23	393	3756	PANSEMAL	पानसेमल	पानसेमल	t
3757	23	393	3757	PATI	पति	पाटी	t
3758	23	393	3758	RAJPUR	राजपुर	राजपुर	t
3759	23	393	3759	SENDHAWA	सेंधवा	सेंधवा	t
3760	23	393	3760	THIKRI	ठीकरी	ठीकरी	t
3761	23	394	3761	AMLA	आंवला	\N	t
3762	23	394	3762	ATHNER	आठनेर	\N	t
3763	23	394	3763	BETUL	बेतुल	\N	t
3764	23	394	3764	BHAINSDEHI	भैंसदेही	\N	t
3765	23	394	3765	BHIMPUR	भीमपुर	\N	t
3766	23	394	3766	CHICHOLI	चिचोली	\N	t
3767	23	394	3767	GHORADONGRI	घोड़ाडोंगरी	\N	t
3768	23	394	3768	MULTAI	मुल्ताई	\N	t
3769	23	394	3769	PRABHAT PATTAN	प्रभात पट्टन	\N	t
3770	23	394	3770	SHAHPUR	शाहपुर	\N	t
3771	23	395	3771	ATER	अटर	\N	t
3772	23	395	3772	BHIND	भिंड	\N	t
3773	23	395	3773	GOHAD	गोहाद	\N	t
3774	23	395	3774	LAHAR	लहार	\N	t
3775	23	395	3775	MEHGAON	मेहगांव	\N	t
3776	23	395	3776	RAON	रौन	\N	t
3777	23	396	3777	BERASIA	बैरसिया	\N	t
3778	23	396	3778	PHANDA	फंदा	\N	t
3779	23	397	3779	BURHANPUR	बुरहानपुर	\N	t
3780	23	397	3780	KHAKNAR	खकनार	\N	t
3781	23	398	3781	BADA MALEHARA	बड़ा मलेहरा	\N	t
3782	23	398	3782	BARIGARH	बारीगढ़	\N	t
3783	23	398	3783	BIJAWAR	बिजावर	\N	t
3784	23	398	3784	BUXWAHA	बक्सवाहा	\N	t
3785	23	398	3785	CHHATARPUR	छतरपुर	\N	t
3786	23	398	3786	LAUNDI	लौंडी	\N	t
3787	23	398	3787	NOWGONG	नौगांव	\N	t
3788	23	398	3788	RAJNAGAR	राजनगर	\N	t
3789	23	399	3789	AMARWARA	अमरवाड़ा	\N	t
3790	23	399	3790	BICHHUA	बिछुआ	\N	t
3791	23	399	3791	CHAURAI	चौरई	\N	t
3792	23	399	3792	CHHINDWARA	छिंदवाड़ा	\N	t
3793	23	399	3793	HARRAI	हर्रई	\N	t
3794	23	399	3794	JAMAI	जमाई	\N	t
3795	23	399	3795	MOHKHED	मोहखेड़	\N	t
3796	23	399	3796	PANDHURNA	पंधुरना	\N	t
3797	23	399	3797	PARASIA	परासिया	\N	t
3798	23	399	3798	SAUSAR	सौसर	\N	t
3799	23	399	3799	TAMIA	तामिया	\N	t
3800	23	400	3800	BATIYAGARH	बटियागढ़	\N	t
3801	23	400	3801	DAMOH	दमोह	\N	t
3802	23	400	3802	HATTA	हट्टा	\N	t
3803	23	400	3803	JABERA	जबेरा	\N	t
3804	23	400	3804	PATERA	एक प्रकार का बरतन	\N	t
3805	23	400	3805	PATHARIYA	पथरिया	\N	t
3806	23	400	3806	TENDUKHEDA	Tendukheda	\N	t
3807	23	401	3807	BHANDER	भांडेर	भांडेर	t
3808	23	401	3808	DATIA	दतिया	दतिया	t
3809	23	401	3809	SEONDHA	स्योंधा	सियोंदा	t
3810	23	402	3810	BAGLI	बागली	\N	t
3811	23	402	3811	DEWAS	देवास	\N	t
3812	23	402	3812	KANNOD	कन्नोड	\N	t
3813	23	402	3813	KHATEGAON	खातेगांव	\N	t
3814	23	402	3814	SONKATCH	सोनकैच	\N	t
3815	23	402	3815	TONK KHURD	टोंक खुर्द	\N	t
3816	23	403	3816	BADNAWAR	बदनावर	\N	t
3817	23	403	3817	BAGH	बाग	\N	t
3818	23	403	3818	DAHI	दही	\N	t
3819	23	403	3819	DHAR	धार	\N	t
3820	23	403	3820	DHARAMPURI	धरमपुरी	\N	t
3821	23	403	3821	GANDHWANI	गंधवानी	\N	t
3822	23	403	3822	KUKSHI	कुक्षी	\N	t
3823	23	403	3823	MANAWAR	मनावर	\N	t
3824	23	403	3824	NALCHHA	नालछा	\N	t
3825	23	403	3825	NISARPUR	निसरपुर	\N	t
3826	23	403	3826	SARDARPUR	सरदारपुर	\N	t
3827	23	403	3827	TIRLA	तिरला	\N	t
3828	23	403	3828	UMARBAN	उमरबन	\N	t
3829	23	404	3829	AMARPUR	अमरपुर	\N	t
3830	23	404	3830	BAJAG	बजाग	\N	t
3831	23	404	3831	DINDORI	डिंडोरी	\N	t
3832	23	404	3832	KARANJIYA	करंजिया	\N	t
3833	23	404	3833	MEHANDWANI	मेहंदवानी	\N	t
3834	23	404	3834	SAMNAPUR	समनापुर	\N	t
3835	23	404	3835	SHAHPURA	शाहपुरा	\N	t
3836	23	405	3836	BALADI	बैलाडी	\N	t
3837	23	405	3837	CHHAIGAON MAKHAN	छैगांव माखन	\N	t
3838	23	405	3838	HARSUD	हरसूद	\N	t
3839	23	405	3839	KHALWA	खालवा	\N	t
3840	23	405	3840	KHANDWA	खंडवा	\N	t
3841	23	405	3841	PANDHANA	पंधाना	\N	t
3842	23	405	3842	PUNASA	पुनासा	\N	t
3843	23	406	3843	ARON	एरन	\N	t
3844	23	406	3844	BAMORI	बमोरी	\N	t
3845	23	406	3845	CHANCHODA	चांचौड़ा	\N	t
3846	23	406	3846	GUNA	गुना	\N	t
3847	23	406	3847	RAGHOGARH	राघोगढ़	\N	t
3848	23	407	3848	BHITARWAR	भितरवार	\N	t
3849	23	407	3849	DABRA	डबरा	\N	t
3850	23	407	3850	GHATIGAON	घाटीगांव	\N	t
3851	23	407	3851	MORAR	मोरार	\N	t
3852	23	408	3852	HARDA	हरदा	\N	t
3853	23	408	3853	KHIRKIYA	खिरकिया	\N	t
3854	23	408	3854	TIMARNI	टिमरनी	\N	t
3855	23	409	3855	BABAI	बाबाई	\N	t
3856	23	409	3856	BANKHEDI	बनखेड़ी	\N	t
3857	23	409	3857	HOSHANGABAD	होशंगाबाद	\N	t
3858	23	409	3858	KESLA	केसला	\N	t
3859	23	409	3859	PIPARIYA	पिपरिया	\N	t
3860	23	409	3860	SEONI MALWA	सिवनी मालवा	\N	t
3861	23	409	3861	SOHAGPUR	सोहागपुर	\N	t
3862	23	410	3862	DEPALPUR	देपालपुर	\N	t
3863	23	410	3863	INDORE	इंदौर	\N	t
3864	23	410	3864	MHOW	महू	\N	t
3865	23	410	3865	SANWER	सांवेर	\N	t
3866	23	411	3866	JABALPUR	जबलपुर	\N	t
3867	23	411	3867	KUNDAM	कुंडम	\N	t
3868	23	411	3868	MAJHOULI	मझौली	\N	t
3869	23	411	3869	PANAGAR	पनागर	\N	t
3870	23	411	3870	PATAN	पाटन	\N	t
3871	23	411	3871	SHAHPURA	शाहपुरा	\N	t
3872	23	411	3872	SIHORA	सिहोरा	\N	t
3873	23	639	3873	ALIRAJPUR	अलीराजपुर	\N	t
3874	23	639	3874	BHABRA	भाबरा	\N	t
3875	23	412	3875	JHABUA	झाबुआ	\N	t
3876	23	639	3876	JOBAT	जोबट	\N	t
3877	23	639	3877	KATTHIWADA	कट्ठीवाड़ा	\N	t
3878	23	412	3878	MEGHNAGAR	मेघनगर	\N	t
3879	23	412	3879	PETLAWAD	पेटलावद	\N	t
3880	23	412	3880	RAMA	राम अ	\N	t
3881	23	412	3881	RANAPUR	राणापुर	\N	t
3882	23	639	3882	SONDWA	सोंडवा	\N	t
3883	23	412	3883	THANDLA	थांदला	\N	t
3884	23	639	3884	UDAIGARH	उदयगढ़	\N	t
3885	23	413	3885	BADWARA	बड़वारा	\N	t
3886	23	413	3886	BAHORIBAND	बहोरीबंद	\N	t
3887	23	413	3887	DHEEMERKHEDA	ढीमरखेड़ा	\N	t
3888	23	413	3888	KATNI	कटनी	\N	t
3889	23	413	3889	RITHI	रीठी	\N	t
3890	23	413	3890	VIJAYRAGHAVGARH	विजयराघवगढ़	\N	t
3891	23	414	3891	BARWAH	बड़वाह	\N	t
3892	23	414	3892	BHAGVANPURA	भगवानपुरा	\N	t
3893	23	414	3893	BHIKANGAON	भीकनगांव	\N	t
3894	23	414	3894	GOGAWAN	गोगावां	\N	t
3895	23	414	3895	KASRAWAD	कसरावद	\N	t
3896	23	414	3896	KHARGONE	खरगोन	\N	t
3897	23	414	3897	MAHESHWAR	महेश्वर	\N	t
3898	23	414	3898	SEGAON	सेगांव	\N	t
3899	23	414	3899	ZIRANYA	ज़िरान्या	\N	t
3900	23	415	3900	BICHHIYA	बिछिया	\N	t
3901	23	415	3901	BIJADANDI	बीजाडांडी	\N	t
3902	23	415	3902	GHUGHRI	घुघरी	\N	t
3903	23	415	3903	MANDLA	मंडला	\N	t
3904	23	415	3904	MAWAI	मवई	\N	t
3905	23	415	3905	MOHGAON	मोहगांव	\N	t
3906	23	415	3906	NAINPUR	नैनपुर	\N	t
3907	23	415	3907	NARAYANGANJ	नारायणगंज	\N	t
3908	23	415	3908	NIWAS	निवास	\N	t
3909	23	416	3909	BHANPURA	भानपुरा	\N	t
3910	23	416	3910	GAROTH	गरोठ	\N	t
3911	23	416	3911	MALHARGARH	मल्हारगढ़	\N	t
3912	23	416	3912	MANDSAUR	मन्दसौर	\N	t
3913	23	416	3913	SITAMAU	सीतामऊ	\N	t
3914	23	417	3914	AMBAH	अम्बाह	\N	t
3915	23	417	3915	JOURA	जोउरा	\N	t
3916	23	417	3916	KAILARAS	कैलारस	\N	t
3917	23	417	3917	MORENA	मुरैना	\N	t
3918	23	417	3918	PAHADGARH	पहाडग़ढ़	\N	t
3919	23	417	3919	PORSA	पोरसा	\N	t
3920	23	417	3920	SABALGARH	सबलगढ़	\N	t
3921	23	418	3921	BABAI CHICHALI	बाबाई चीचली	\N	t
3922	23	418	3922	CHAWARPATHA	चांवरपाठा	\N	t
3923	23	418	3923	GOTEGAON	गोटेगांव	\N	t
3924	23	418	3924	KARELI	करेली	\N	t
3925	23	418	3925	NARSIMHAPUR	नरसिंहपुर	\N	t
3926	23	418	3926	SAINKHEDA	साईंखेड़ा	\N	t
3927	23	419	3927	JAWAD	जवाद	\N	t
3928	23	419	3928	MANASA	मनसा	\N	t
3929	23	419	3929	NEEMUCH	नीमच	\N	t
3930	23	420	3930	AJAIGARH	अजयगढ़	\N	t
3931	23	420	3931	GUNOUR	गुनौर	\N	t
3932	23	420	3932	PANNA	पन्ना	\N	t
3933	23	420	3933	PAWAI	पवई	\N	t
3934	23	420	3934	SHAHNAGAR	शाहनगर	\N	t
3935	23	421	3935	BADI	बाड़ी	\N	t
3936	23	421	3936	BEGAMGANJ	बेगमगंज	\N	t
3937	23	421	3937	GAIRATGANJ	गैरतगंज	\N	t
3938	23	421	3938	OBAIDALLAGANJ	औबेदल्लागंज	\N	t
3939	23	421	3939	SANCHI	सांची	\N	t
3940	23	421	3940	SILWANI	सिलवानी	\N	t
3941	23	421	3941	UDAIPURA	उदयपुरा	\N	t
3942	23	422	3942	BIAORA	ब्यावरा	\N	t
3943	23	422	3943	KHILCHIPUR	खिलचीपुर	\N	t
3944	23	422	3944	NARSINGHGARH	नरसिंहगढ़	\N	t
3945	23	422	3945	RAJGARH	राजगढ़	\N	t
3946	23	422	3946	SARANGPUR	सारंगपुर	\N	t
3947	23	422	3947	ZIRAPUR	जीरापुर	\N	t
3948	23	423	3948	ALOT	बहुत	\N	t
3949	23	423	3949	BAJNA	बाजना	\N	t
3950	23	423	3950	JAORA	जावरा	\N	t
3951	23	423	3951	PIPLODA	पिपलौदा	\N	t
3952	23	423	3952	RATLAM	रतलाम	\N	t
3953	23	423	3953	SAILANA	सैलाना	\N	t
3954	23	424	3954	GANGEV	गंगेव	\N	t
3955	23	424	3955	HANUMANA	हनुमान	\N	t
3956	23	424	3956	JAWA	जावा	\N	t
3957	23	424	3957	MAUGANJ	मऊगंज	\N	t
3958	23	424	3958	NAIGARHI	नईगढ़ी	\N	t
3959	23	424	3959	RAIPUR KARCHULIYAN	रायपुर कर्चुलियान	\N	t
3960	23	424	3960	REWA	रीवा	\N	t
3961	23	424	3961	SIRMOUR	सिरमौर	\N	t
3962	23	424	3962	TEONTHAR	त्योंथर	\N	t
3963	23	425	3963	BANDA	बाँदा	\N	t
3964	23	425	3964	BINA	बीना	\N	t
3965	23	425	3965	DEORI	देवरी	\N	t
3966	23	425	3966	JAISINAGAR	जैसीनगर	\N	t
3967	23	425	3967	KESLI	केसली	\N	t
3968	23	425	3968	KHURAI	खुरई	\N	t
3969	23	425	3969	MALTHONE	मालथोन	\N	t
3970	23	425	3970	RAHATGARH	राहतगढ़	\N	t
3971	23	425	3971	REHLI	रहली	\N	t
3972	23	425	3972	SAGAR	सागर	\N	t
3973	23	425	3973	SHAHGARH	शाहगढ़	\N	t
3974	23	426	3974	AMARPATAN	अमरपाटन	\N	t
3975	23	426	3975	MAIHAR	मैहर	\N	t
3976	23	426	3976	MAJHGAWAN	मझगवां	\N	t
3977	23	426	3977	NAGOD	नागोद	\N	t
3978	23	426	3978	RAMNAGAR	रामनगर	\N	t
3979	23	426	3979	RAMPUR BAGHELAN	रामपुर बाघेलन	\N	t
3980	23	426	3980	SOHAWAL	सोहावल	\N	t
3981	23	426	3981	UNCHAHARA	ऊंचाहारा	\N	t
3982	23	427	3982	ASHTA	अष्ट	\N	t
3983	23	427	3983	BUDNI	बुदनी	\N	t
3984	23	427	3984	ICHHAWAR	Ichhawar	\N	t
3985	23	427	3985	NASRULLAGANJ	नसरुल्लागंज	\N	t
3986	23	427	3986	SEHORE	सीहोर	\N	t
3987	23	428	3987	BARGHAT	बरघाट	\N	t
3988	23	428	3988	CHHAPARA	छपारा	\N	t
3989	23	428	3989	DHANAURA	धनौरा	\N	t
3990	23	428	3990	KAHNAPAS(GHANSAUR)	कन्नपास(घंसौर)	\N	t
3991	23	428	3991	KEOLARI	केओलारी	\N	t
3992	23	428	3992	KURAI	कुरई	\N	t
3993	23	428	3993	LAKHNADON	लखनादौन	\N	t
3994	23	428	3994	SEONI	सिवनी	\N	t
3995	23	429	3995	BEOHARI	ब्यौहारी	\N	t
3996	23	429	3996	BURHAR	बुरहर	\N	t
3997	23	429	3997	GOHPARU	गोहपारू	\N	t
3998	23	429	3998	JAISINGHNAGAR	जयसिंहनगर	\N	t
3999	23	429	3999	SOHAGPUR	सोहागपुर	\N	t
4000	23	667	4000	AGAR	आगर	\N	t
4001	23	667	4001	BAROD	बड़ोद	\N	t
4002	23	430	4002	KALAPIPAL	कालापीपल	\N	t
4003	23	430	4003	MOMAN BADODIA	मोमन बड़ोदिया	\N	t
4004	23	667	4004	NALKHEDA	नलखेड़ा	\N	t
4005	23	430	4005	SHAJAPUR	शाजापुर	\N	t
4006	23	430	4006	SHUJALPUR	शुजालपुर	\N	t
4007	23	667	4007	SUSNER	सुसनेर	\N	t
4008	23	431	4008	KARAHAL	कराहल	\N	t
4009	23	431	4009	SHEOPUR	श्योपुर	\N	t
4010	23	431	4010	VIJAYPUR	विजयपुर	\N	t
4011	23	432	4011	BADARWAS	बदरवास	\N	t
4012	23	432	4012	KARERA	करेरा	\N	t
4013	23	432	4013	KHANIADHANA	खनियाधाना	\N	t
4014	23	432	4014	KOLARAS	कोलारस	\N	t
4015	23	432	4015	NARWAR	नरवर	\N	t
4016	23	432	4016	PICHHORE	पिछोर	\N	t
4017	23	432	4017	POHRI	पोहरी	\N	t
4018	23	432	4018	SHIVPURI	शिवपुरी	\N	t
4019	23	638	4019	CHITRANGI	चित्रंगी	\N	t
4020	23	638	4020	DEVSAR	देवसर	\N	t
4021	23	433	4021	KUSMI	कुसमी	\N	t
4022	23	433	4022	MAJHAULI	मझौली	\N	t
4023	23	433	4023	RAMPUR NAIKIN	रामपुर नैकिन	\N	t
4024	23	433	4024	SIDHI	सीधी	\N	t
4025	23	433	4025	SIHAWAL	सिहावल	\N	t
4027	23	434	4027	BALDEOGARH	बल्देवगढ़	\N	t
4028	23	434	4028	JATARA	जतारा	\N	t
4029	23	722	4029	NIWARI	निवाड़ी	\N	t
4030	23	434	4030	PALERA	पलेरा	\N	t
4031	23	722	4031	PRITHVIPUR	पृथ्वीपुर	\N	t
4032	23	434	4032	TIKAMGARH	टीकमगढ़	\N	t
4033	23	435	4033	BADNAGAR	बड़नगर	\N	t
4034	23	435	4034	GHATIYA	घटिया	\N	t
4035	23	435	4035	KHACHAROD	खाचरौद	\N	t
4036	23	435	4036	MAHIDPUR	महिदपुर	\N	t
4037	23	435	4037	TARANA	तराना	\N	t
4038	23	435	4038	UJJAIN	उज्जैन	\N	t
4039	23	436	4039	KARKELI	करकेली	\N	t
4040	23	436	4040	MANPUR	मानपुर	\N	t
4041	23	436	4041	PALI	पाली	\N	t
4042	23	437	4042	BASODA	बासौदा	\N	t
4043	23	437	4043	GYARASPUR	ग्यारसपुर	\N	t
4044	23	437	4044	KURWAI	कुरवाई	\N	t
4045	23	437	4045	LATERI	बाद में मैं	\N	t
4046	23	437	4046	NATERAN	नटेरन	\N	t
4047	23	437	4047	SIRONJ	सिरोंज	\N	t
4048	23	437	4048	VIDISHA	विदिशा	\N	t
4049	24	438	4049	AHMADABAD CITY	अहमदाबाद शहर	અમદાવાદ (સીટી)	t
4050	24	676	4050	BARVALA	बरवाला	બરવાળા	t
4051	24	438	4051	BAVLA	बावला	બાવળા	t
4052	24	438	4052	DASKROI	दस्क्रोई	દસક્રોઇ	t
4053	24	438	4053	DETROJ RAMPURA	डेट्रोज रामपुरा	દેત્રોજ - રામપુરા	t
4054	24	438	4054	DHANDHUKA	Dhandhuka	ધંધુકા	t
4055	24	438	4055	DHOLKA	ढोलका	ધોળકા	t
4056	24	438	4056	MANDAL	मंडल	માંડલ	t
4057	24	676	4057	RANPUR	रानपुर	રાણપુર	t
4058	24	438	4058	SANAND	साणंद	સાણંદ	t
4059	24	438	4059	VIRAMGAM	विरमगाम	વીરમગામ	t
4060	24	439	4060	AMRELI	अमरेली	અમરેલી	t
4061	24	439	4061	BABRA	बाबरा	બાબરા	t
4062	24	439	4062	BAGASARA	बागसरा	બગસરા	t
4063	24	439	4063	DHARI	धरी	ધારી	t
4064	24	439	4064	JAFRABAD	जफराबाद	જાફરાબાદ	t
4065	24	439	4065	KHAMBHA	खंभा	ખાંભા	t
4066	24	439	4066	KUNKAVAV -VADIA	कुंकावव-वाडिया	કુકાવાવ	t
4067	24	439	4067	LATHI	लाठी	લાઠી	t
4068	24	439	4068	LILIA	लिलिया	લીલીયા	t
4069	24	439	4069	RAJULA	राजुला	રાજુલા	t
4070	24	439	4070	SAVERKUNDLA	सावरकुंडला	સાવરકુંડલા	t
4071	24	440	4071	ANAND	आनन्द	આણંદ	t
4072	24	440	4072	ANKLAV	अंकलाव	આંકલાવ	t
4073	24	440	4073	BORSAD	बोरसाद	બોરસદ	t
4074	24	440	4074	KHAMBHAT	खंभात	ખંભાત	t
4075	24	440	4075	PETLAD	पेटलाड	પેેટલાદ	t
4076	24	440	4076	SOJITRA	सोजित्रा	સોજીત્રા	t
4077	24	440	4077	TARAPUR	तारापुर	તારાપુર	t
4078	24	440	4078	UMRETH	उमरेठ	ઉમરેઠ	t
4079	24	441	4079	AMIRGADH	अमीरगढ़	અમીરગઢ	t
4080	24	441	4080	BHABHAR	भाभर	ભાભર	t
4081	24	441	4081	DANTA	दंता	દાંતા	t
4082	24	441	4082	DANTIVADA	दांतीवाड़ा	દાંતીવાડા	t
4083	24	441	4083	DEESA	डीसा	ડીસા	t
4084	24	441	4084	DEODAR	देवदार	દીઓદર	t
4085	24	441	4085	DHANERA	धनेरा	ધાનેરા	t
4086	24	441	4086	KANKREJ	कांकरेज	કાંકરેેેજ	t
4087	24	441	4087	PALANPUR	पालनपुर	પાલનપુર	t
4088	24	441	4088	THARAD	थराद	થરાદ	t
4089	24	441	4089	VADGAM	वडगाम	વડગામ	t
4090	24	441	4090	VAV	वीएवी	વાવ	t
4091	24	442	4091	AMOD	अमोद	આમોદ	t
4092	24	442	4092	ANKLESVAR	अंकलेश्वर	અંકલેશ્વર	t
4093	24	442	4093	BHARUCH	भरूच	ભરૂચ	t
4094	24	442	4094	HANSOT	हंसोत	હાંસોટ	t
4095	24	442	4095	JAMBUSAR	जम्बूसर	જંબુસર	t
4096	24	442	4096	JHAGADIA	झगडिया	ઝગડીઆ	t
4097	24	442	4097	VAGRA	वगरा	વાગરા	t
4098	24	442	4098	VALIA	वालिया	વાલીયા	t
4099	24	443	4099	BHAVNAGAR	भावनगर	ભાવનગર	t
4100	24	676	4100	BOTAD	बोटाड	બોટાદ	t
4101	24	676	4101	GADHADA	गढ़ाडा	ગઢડા	t
4102	24	443	4102	GARIADHAR	गरियाधर	ગારીયાધાર	t
4103	24	443	4103	GHOGHA	घोघा	ઘોઘા	t
4104	24	443	4104	MAHUVA	महुवा	મહુવા	t
4105	24	443	4105	PALITANA	पालिताना	પાલીતાણા	t
4106	24	443	4106	SIHOR	सीहोर	સીહોર	t
4107	24	443	4107	TALAJA	तलाजा	તળાજા	t
4108	24	443	4108	UMRALA	उम्राला	ઉમરાળા	t
4109	24	443	4109	VALLABHIPUR	वल्लभीपुर	વલ્લભીપુર	t
4110	24	444	4110	AHWA	अहवा	આહવા	t
4111	24	445	4111	DAHOD	दाहोद	દાહોદ	t
4112	24	445	4112	DEVGAD BARIYA	देवगढ़ बैरिया	દેવગઢ બારીયા	t
4113	24	445	4113	DHANPUR	धनपुर	ધાનપુર	t
4114	24	445	4114	FATEPURA	फतेपुरा	ફતેપુરા	t
4115	24	445	4115	GARBADA	गरबाडा	ગરબાડા	t
4116	24	445	4116	JHALOD	झालोद	ઝાલોદ	t
4117	24	445	4117	LIMKHEDA	लिमखेड़ा	લીમખેડા	t
4118	24	446	4118	DEHGAM	देहगाम	દેહગામ	t
4119	24	446	4119	GANDHINAGAR	गांधीनगर	ગાંધીનગર	t
4120	24	446	4120	KALOL	कलोल	કલોલ	t
4121	24	446	4121	MANSA	मानसा	માણસા	t
4122	24	674	4122	BHANVAD	भाणवड़	ભાણવડ	t
4123	24	447	4123	DHROL	ध्रोल	ધ્રોલ	t
4124	24	447	4124	JAMJODHPUR	जामजोधपुर	જામજોધપુર	t
4125	24	447	4125	JAMNAGAR	जामनगर	જામનગર	t
4126	24	447	4126	JODIYA	जोड़िया	જોડીયા	t
4127	24	447	4127	KALAVAD	कलावद	કાલાવાડ	t
4128	24	674	4128	KALYANPUR	कल्याणपुर	કલ્યાણપુર	t
4129	24	674	4129	KHAMBHALIA	खंभालिया	ખંભાળીયા	t
4130	24	447	4130	LALPUR	लालपुर	લાલપુર	t
4131	24	674	4131	OKHAMANDAL	ओखामंडल	ઓખામંડળ	t
4132	24	448	4132	BHESAN	भेसन	ભેસાણ	t
4133	24	448	4133	JUNAGADH	जूनागढ़	જુનાગઢ	t
4134	24	448	4134	KESHOD	केशोद	કેશોદ	t
4135	24	675	4135	KODINAR	कोडिनार	કોડીનાર	t
4136	24	448	4136	MALIA	मालिया	માળીયા	t
4137	24	448	4137	MANAVADAR	मनावदर	માણાવદર	t
4138	24	448	4138	MANGROL	मंगरोल	માંગરોળ	t
4139	24	448	4139	MENDARDA	मेन्डार्डा	મેંદરડા	t
4140	24	675	4140	PATAN VERAVAL	पाटन वेरावल	વેરાવળ	t
4141	24	675	4141	SUTRAPADA	सूत्रपाद	સુત્રાપાડા	t
4142	24	675	4142	TALALA	तलाल्ला	તલાલા	t
4143	24	675	4143	UNA	ऊना	ઉના	t
4144	24	448	4144	VANTHALI	वंथली	વંથલી	t
4145	24	448	4145	VISAVADAR	विसावदर	વીસાવદર	t
4146	24	449	4146	ABDASA	अब्दसा	અબડાસા	t
4147	24	449	4147	ANJAR	अंजार	અંજાર	t
4148	24	449	4148	BHACHAU	भचाऊ	ભચાઉ	t
4149	24	449	4149	BHUJ	भुज	ભુજ	t
4150	24	449	4150	GANDHIDHAM	गांधीधाम	ગાંધીધામ	t
4151	24	449	4151	LAKHPAT	लखपत	લખપત	t
4152	24	449	4152	MANDVI	मांडवी	માંડવી	t
4153	24	449	4153	MUNDRA	मुंद्रा	મુંદ્રા	t
4154	24	449	4154	NAKHATRANA	नखत्राणा	નખત્રાણા	t
4155	24	449	4155	RAPAR	रपार	રાપર	t
4156	24	669	4156	BALASINOR	बालासिनोर	બાલાસિનોર	t
4157	24	450	4157	KAPADVANJ	Kapadvanj	કપડવંજ	t
4158	24	450	4158	KATHLAL	कठलाल	કઠલાલ	t
4159	24	450	4159	KHEDA	खेड़ा	ખેડા	t
4160	24	450	4160	MAHUDHA	महुधा	મહુધા	t
4161	24	450	4161	MATAR	मटर	માતર	t
4162	24	450	4162	MEHMEDABAD	महेदाबाद	મહેમદાબાદ	t
4163	24	450	4163	NADIAD	नाडियाड	નડીઆદ	t
4164	24	450	4164	THASRA	थसरा	ઠાસરા	t
4165	24	669	4165	VIRPUR	वीरपुर	વીરપુર	t
4166	24	451	4166	BECHRAJI	बेचराजी	બેચરાજી	t
4167	24	451	4167	KADI	कादी	કડી	t
4168	24	451	4168	KHERALU	खेरालू	ખેરાલુ	t
4169	24	451	4169	MAHESANA	महेसाणा	મહેસાણા	t
4170	24	451	4170	SATLASNA	सतलासना	સતલાસણા	t
4171	24	451	4171	UNJHA	उंझा	ઉંઝા	t
4172	24	451	4172	VADNAGAR	वडनगर	વડનગર	t
4173	24	451	4173	VIJAPUR	विजापुर	વિજાપુર	t
4174	24	451	4174	VISNAGAR	विसनगर	વિસનગર	t
4175	24	452	4175	DEDIYAPADA	देदियापाड़ा	ડેડીયાપાડા	t
4176	24	452	4176	NANDOD	Nandos	નાંદોદ	t
4177	24	452	4177	SAGBARA	सगबरा	સાગરબારા	t
4178	24	452	4178	TILAKWADA	तिलकवाड़ा	તીલકવાડા	t
4179	24	453	4179	CHIKHALI	चिखली	ચીખલી	t
4180	24	453	4180	GANDEVI	गणदेवी	ગણદેવી	t
4181	24	453	4181	JALALPORE	जलालपुर	જલાલપોર	t
4182	24	453	4182	NAVSARI	नवसारी	નવસારી	t
4183	24	453	4183	VANSDA	वंसदा	વાંસદા	t
4184	24	454	4184	GHOGHAMBA	घोघम्बा	ઘોઘંબા	t
4185	24	454	4185	GODHRA	गोधरा	ગોધરા	t
4186	24	454	4186	HALOL	हलोल	હાલોલ	t
4187	24	454	4187	JAMBUGHODA	JAMBUGHODA	જાંબુઘોડા	t
4188	24	669	4188	KADANA	कडाणा	કડાણા	t
4189	24	454	4189	KALOL	कलोल	કાલોલ	t
4190	24	669	4190	KHANPUR	खानपुर	ખાનપુર	t
4191	24	669	4191	LUNAWADA	Lunawada	લુણાવાડા	t
4192	24	454	4192	MORVAHADAF	मोरवाहदाफ	મોરવા હડફ	t
4193	24	669	4193	SANTRAMPUR	संतरामपुर	સંતરામપુર	t
4194	24	454	4194	SHEHERA	शेहेरा	શહેરા	t
4195	24	455	4195	CHANASMA	चनास्मा	ચાણસ્મા	t
4196	24	455	4196	HARIJ	हारिज	હારીજ	t
4197	24	455	4197	PATAN	पाटन	પાટણ	t
4198	24	455	4198	RADHANPUR	राधनपुर	રાધનપુર	t
4199	24	455	4199	SAMI	सामी	સમી	t
4200	24	455	4200	SANTALPUR	संतलपुर	સાંતલપુર	t
4201	24	455	4201	SIDHPUR	सिद्धपुर	સિધ્ધપુર	t
4202	24	456	4202	KUTIYANA	कुतियाना	કુતિયાણા	t
4203	24	456	4203	PORBANDAR	पोरबंदर	પોરબંદર	t
4204	24	456	4204	RANAVAV	राणावाव	રાણાવાવ	t
4205	24	457	4205	DHORAJI	धोराजी	ધોરાજી	t
4206	24	457	4206	GONDAL	गोंडल	ગોંડલ	t
4207	24	457	4207	JAMKANDORNA	जामकंडोर्ना	જામકંડોરણા	t
4208	24	457	4208	JASDAN	जसदान	જસદણ	t
4209	24	457	4209	JETPUR	जेतपुर	જેતપુર	t
4210	24	457	4210	KOTDA SANGANI	कोटडा सांगाणी	કોટડા સાંગાણી	t
4211	24	457	4211	LODHIKA	लोधीका	લોધીકા	t
4212	24	673	4212	MALIYA	मालिया	માળીયા	t
4213	24	673	4213	MORVI	मोरवी	મોરબી	t
4214	24	457	4214	PADDHARI	पद्धरी	પડધરી	t
4215	24	457	4215	RAJKOT	राजकोट	રાજકોટ	t
4216	24	673	4216	TANKARA	टंकारा	ટંકારા	t
4217	24	457	4217	UPLETA	UPLETA	ઉપલેટા	t
4218	24	673	4218	WANKANER	वांकानेर	વાંકાનેર	t
4219	24	672	4219	BAYAD	बयाद	બાયડ	t
4220	24	672	4220	BHILODA	भिलोडा	ભીલોડા	t
4221	24	672	4221	DHANSURA	धनसूरा	ધનસુરા	t
4222	24	458	4222	HIMATNAGAR	हिम्मतनगर	હિંમતનગર	t
4223	24	458	4223	IDAR	आईडीएआर	ઈડર	t
4224	24	458	4224	KHEDBRAHMA	खेडब्रह्मा	ખેડબ્રહ્મા	t
4225	24	672	4225	MALPUR	मालपुर	માલપુર	t
4226	24	672	4226	MEGHRAJ	मेघराज	મેઘરજ	t
4227	24	672	4227	MODASA	मोडासा	મોડાસા	t
4228	24	458	4228	PRANTIJ	Prantij	પ્રાંતિજ	t
4229	24	458	4229	TALOD	तालोद	તલોદ	t
4230	24	458	4230	VADALI	वडाली	વડાલી	t
4231	24	458	4231	VIJAYNAGAR	विजयनगर	વિજયનગર	t
4232	24	459	4232	BARDOLI	बारडोली	બારડોલી	t
4233	24	459	4233	CHORASI	चोरासी	ચોર્યાસી	t
4234	24	459	4234	KAMREJ	कामरेज	કામરેજ	t
4235	24	459	4235	MAHUVA	महुवा	મહુવા	t
4236	24	459	4236	MANDVI	मांडवी	માંડવી	t
4237	24	459	4237	MANGROL	मंगरोल	માંગરોળ	t
4238	24	641	4238	NIZAR	निज़ार	નીઝર	t
4239	24	459	4239	OLPAD	OLPAD	ઓલપાડ	t
4240	24	459	4240	PALSANA	पलसाना	પલસાણા	t
4241	24	641	4241	SONGADH	सोनगढ़	સોનગઢ	t
4242	24	459	4242	SURATCITY	सुरतासिटी	સુરત સીટી	t
4243	24	641	4243	UCHCHHAL	उच्छल	ઉચ્છલ	t
4244	24	459	4244	UMARPADA	उमरपाड़ा	ઉમરપાડા	t
4245	24	641	4245	VALOD	वालोड	વાલોડ	t
4246	24	641	4246	VYARA	व्यारा	વ્યારા	t
4247	24	460	4247	CHOTILA	चोटिला	ચોટીલા	t
4248	24	460	4248	CHUDA	चुडा	ચુડા	t
4249	24	460	4249	DASADA	दासदा	દસાડા	t
4250	24	460	4250	DHRANGADHRA	ध्रांगधरा	ધાંગધ્રા	t
4251	24	673	4251	HALVAD	हलवद	હળવદ	t
4252	24	460	4252	LAKHTAR	लखतर	લખતર	t
4253	24	460	4253	LIMBDI	लिम्बडी	લીમડી	t
4254	24	460	4254	MULI	मुली	મુળી	t
4255	24	460	4255	SAYLA	सायला	સાયલા	t
4256	24	460	4256	WADHWAN	वधावन	વઢવાણ	t
4257	24	668	4257	CHHOTA UDEPUR	छोटा उदयपुर	છોટાઉદેપુર	t
4258	24	461	4258	DABHOI	दाभोई	ડભોઇ	t
4259	24	668	4259	JETPUR PAVI	जेतपुर प्रावि	જેતપુર પાવી	t
4260	24	461	4260	KARJAN	कर्जन	કરજણ	t
4261	24	668	4261	KAWANT	कवंत	કવાંટ	t
4262	24	668	4262	NASWADI	नसवाडी	નસવાડી	t
4263	24	461	4263	PADRA	पड़रा	પાદરા	t
4264	24	668	4264	SANKHEDA	सांखेडा	સંખેડા	t
4265	24	461	4265	SAVLI	सावली	સાવલી	t
4266	24	461	4266	SHINOR	शिनोर	શીનોર	t
4267	24	461	4267	VADODARA(CITY AND RURAL)	वडोदरा (शहर और ग्रामीण)	વડોદરા (સીટી અને રૂરલ)	t
4268	24	461	4268	WAGHODIA	waghodia	વાઘોડીયા	t
4269	24	462	4269	DHARAMPUR	धर्मपुर	ધરમપુર	t
4270	24	462	4270	KAPRADA	कपराडा	કપરાડા	t
4271	24	462	4271	PARDI	पारदी	પારડી	t
4272	24	462	4272	UMBERGAON	Umbergaon	ઉમરગામ	t
4273	24	462	4273	VALSAD	वलसाड	વલસાડ	t
4274	38	463	4274	DAMAN	दमन	\N	t
4275	38	464	4275	DIU	दीव	\N	t
4371	27	475	4371	AHERI	अहेरी	\N	t
4276	38	465	4276	Dadra Nagar Haveli	दादरा नगर हवेली	\N	t
4277	27	466	4277	AKOLE	अकोले	\N	t
4278	27	466	4278	JAMKHED	जामखेड	\N	t
4279	27	466	4279	KARJAT	कर्जत	\N	t
4280	27	466	4280	KOPARGAON	कोपरगांव	\N	t
4281	27	466	4281	NAGAR	नगर	\N	t
4282	27	466	4282	NEVASA	नेवासा	\N	t
4283	27	466	4283	PARNER	पारनर	\N	t
4284	27	466	4284	PATHARDI	पाथर्डी	\N	t
4285	27	466	4285	RAHATA	राहाता	\N	t
4286	27	466	4286	RAHURI	राहुरी	\N	t
4287	27	466	4287	SANGAMNER	संगमनेर	\N	t
4288	27	466	4288	SHEVGAON	शेवगांव	\N	t
4289	27	466	4289	SHRIGONDA	श्रीगोंदा	\N	t
4290	27	466	4290	SHRIRAMPUR	श्रीरामपुर	\N	t
4291	27	467	4291	AKOLA	अकोला	\N	t
4292	27	467	4292	AKOT	अकोट	\N	t
4293	27	467	4293	BALAPUR	बालापुर	\N	t
4294	27	467	4294	BARSHITAKLI	बरशिताकली	\N	t
4295	27	467	4295	MURTIJAPUR	मुर्तिजापुर	\N	t
4296	27	467	4296	PATUR	पातुर	\N	t
4297	27	467	4297	TELHARA	तेलहारा	\N	t
4298	27	468	4298	ACHALPUR	अचलपुर	\N	t
4299	27	468	4299	AMRAVATI	अमरावती	\N	t
4300	27	468	4300	ANJANGAON S	अंजनगांव एस	\N	t
4301	27	468	4301	BHATKULI	भाटकुली	\N	t
4302	27	468	4302	CHANDUR RIL	चंदुर आरआईएल	\N	t
4303	27	468	4303	CHANDUR BZ	चांदूर बी.जे	\N	t
4304	27	468	4304	CHIKHALDARA	Chikhaldara	\N	t
4305	27	468	4305	DARYAPUR	दर्यापुर	\N	t
4306	27	468	4306	DHAMANGAON RIL	धामनगांव आरआईएल	\N	t
4307	27	468	4307	DHARNI	धरनी	\N	t
4308	27	468	4308	MORSHI	मोर्शी	\N	t
4309	27	468	4309	NANDGAON KH	नंदगांव ख	\N	t
4310	27	468	4310	TIWSA	TIWSA	\N	t
4311	27	468	4311	WARUD	वारुद	\N	t
4312	27	469	4312	AURANGABAD	औरंगाबाद	\N	t
4313	27	469	4313	GANGAPUR	गंगापुर	\N	t
4314	27	469	4314	KANAND	कानांद	kanadgaon(kannad)	t
4315	27	469	4315	KHULTABAD	खुलताबाद	\N	t
4316	27	469	4316	PAITHAN	पैठण	\N	t
4317	27	469	4317	PHULAMBRI	फुलम्बरी	\N	t
4318	27	469	4318	SILLOD	सिल्लोड	\N	t
4319	27	469	4319	SOEGAON	सोइगांव	\N	t
4320	27	469	4320	VAIJAPUR	वैजापुर	\N	t
4321	27	470	4321	AMBAJOGAI	अंबाजोगाई	\N	t
4322	27	470	4322	ASHTI	आष्टी	\N	t
4323	27	470	4323	BEED	बीड	\N	t
4324	27	470	4324	DHARUR	धारुर	\N	t
4325	27	470	4325	GEORAI	जिओराई	\N	t
4326	27	470	4326	KAIJ	काइज	\N	t
4327	27	470	4327	MAJALGAON	माजलगांव	\N	t
4328	27	470	4328	PARALI V .	पराली वी.	\N	t
4329	27	470	4329	PATODA	पाटोदा	\N	t
4330	27	470	4330	SHIRUR ( KA )	शिरूर (का)	\N	t
4331	27	470	4331	WADWANI	वाडवानी	\N	t
4332	27	471	4332	BHANDARA	भंडारा	\N	t
4333	27	471	4333	LAKHANDUR	लाखनदूर	\N	t
4334	27	471	4334	LAKHANI	लाखानी	\N	t
4335	27	471	4335	MOHADI	मोहादी	\N	t
4336	27	471	4336	PAUNI	पौनी	\N	t
4337	27	471	4337	SAKOLI	साकोली	\N	t
4338	27	471	4338	TUMSAR	तुमसर	\N	t
4339	27	472	4339	BULDANA	बुलढाणा	\N	t
4340	27	472	4340	CHIKHLI	चिखली	\N	t
4341	27	472	4341	D. RAJA	डी. राजा	\N	t
4342	27	472	4342	JALGAONJAMOD	जलगांवजामोड़	\N	t
4343	27	472	4343	KHAMGAON	खामगांव	\N	t
4344	27	472	4344	LONAR	लोनार	\N	t
4345	27	472	4345	MALKAPUR	मल्कापुर	\N	t
4346	27	472	4346	MEHKAR	Mehkar	\N	t
4347	27	472	4347	MOTALA	मोटाला	\N	t
4348	27	472	4348	NANDURA	नंदूरा	\N	t
4349	27	472	4349	SANGRAMPUR	संग्रामपुर	\N	t
4350	27	472	4350	SHEGAON	शेगाव	\N	t
4351	27	472	4351	SINDKHEDRAJA	सिंदखेडराजा	\N	t
4352	27	473	4352	BALLARPUR	बल्लारपुर	बल्लारपूर	t
4353	27	473	4353	BHADRAWATI	भद्रावती	भद्रावती	t
4354	27	473	4354	BRAHMAPURI	ब्रह्मपुरी	ब्रह्मपुरी	t
4355	27	473	4355	CHANDRAPUR	चंद्रपुर	चंद्रपूर	t
4356	27	473	4356	CHIMUR	चिमुर	चिमूर	t
4357	27	473	4357	GONDPIPRI	गोंदपिपरी	गोंडपिपरी	t
4358	27	473	4358	JIWATI	जिवाती	जिवती	t
4359	27	473	4359	KORPANA	कोर्पना	कोरपना	t
4360	27	473	4360	MUL	एमयूएल	मुल	t
4361	27	473	4361	NAGBHID	नागभीड	नागभीड	t
4362	27	473	4362	POMBHURNA	पोंभुरना	पोम्भूर्णा	t
4363	27	473	4363	RAJURA	राजुरा	राजुरा	t
4364	27	473	4364	SAOLI	साओली	सावली	t
4365	27	473	4365	SINDEWAHI	सिंदेवाही	सिंदेवाही	t
4366	27	473	4366	WARORA	वरोरा	वरोरा	t
4367	27	474	4367	DHULE	धुले	\N	t
4368	27	474	4368	SAKRI	सकरी	\N	t
4369	27	474	4369	SHINDKHEDE	शिन्दखेडे	\N	t
4370	27	474	4370	SHIRPUR	एगी	\N	t
4372	27	475	4372	ARMORI	आर्मोरी	\N	t
4373	27	475	4373	BHAMARAGAD	भामरागढ़	\N	t
4374	27	475	4374	CHAMORSHI	चामोर्शी	\N	t
4375	27	475	4375	DESAIGANJ (WADSA)	देसाईगंज (वाडसा)	\N	t
4376	27	475	4376	DHANORA	धनौरा	\N	t
4377	27	475	4377	ETAPALLI	इटापल्ली	\N	t
4378	27	475	4378	GADCHIROLI	गडचिरोली	\N	t
4379	27	475	4379	KORCHI	कोरची	\N	t
4380	27	475	4380	KURKHEDA	कुरखेड़ा	\N	t
4381	27	475	4381	MULCHERA	मुलचेरा	\N	t
4382	27	475	4382	SIRONCHA	सिरोंचा	\N	t
4383	27	476	4383	AMGAON	आमगांव	\N	t
4384	27	476	4384	ARJUNI MORGAON	अर्जुनी मॉर्गन	\N	t
4385	27	476	4385	DEORI	देवरी	\N	t
4386	27	476	4386	GONDIA	गोंदिया	\N	t
4387	27	476	4387	GOREGAON	गोरेगांव	\N	t
4388	27	476	4388	SADAK ARJUNI	सदक अर्जुनी	\N	t
4389	27	476	4389	SALEKASA	सालेकसा	\N	t
4390	27	476	4390	TIRORA	तिरोरा	\N	t
4391	27	477	4391	AUNDHA NAGNATH	औंधा नागनाथ	\N	t
4392	27	477	4392	BASMAT	बासमात	\N	t
4393	27	477	4393	HINGOLI	हिंगोली	\N	t
4394	27	477	4394	KALAMNURI	कलमनुरी	\N	t
4395	27	477	4395	SENGAON	सेनगांव	\N	t
4396	27	478	4396	AMALNER	अमलनेर	\N	t
4397	27	478	4397	BHADGAON	भड़गांव	\N	t
4398	27	478	4398	BHUSAWAL	भुसावल	\N	t
4399	27	478	4399	BODWAD	बोडवाड	\N	t
4400	27	478	4400	CHALISGAON	चालीसगांव	\N	t
4401	27	478	4401	CHOPDA	चोपड़ा	\N	t
4402	27	478	4402	DHARANGAON	धरणगांव	\N	t
4403	27	478	4403	ERANDOL	एरंडोल	\N	t
4404	27	478	4404	JALGAON	जलगांव	\N	t
4405	27	478	4405	JAMNER	जामनेर	\N	t
4406	27	478	4406	MUKTAINAGAR	मुक्ताईनगर	\N	t
4407	27	478	4407	PACHORA	पचोरा	पाचोरा	t
4408	27	478	4408	PAROLA	परोला	\N	t
4409	27	478	4409	RAVER	रावेर	\N	t
4410	27	478	4410	YAWAL	यावल	\N	t
4411	27	479	4411	AMBAD	अम्बाद	\N	t
4412	27	479	4412	BADNAPUR	बदनापुर	\N	t
4413	27	479	4413	BHOKARDAN	भोकरदन	\N	t
4414	27	479	4414	GHANSAWANGI	घनसावंगी	\N	t
4415	27	479	4415	JAFRABAD	जफराबाद	\N	t
4416	27	479	4416	JALNA	जलना	\N	t
4417	27	479	4417	MANTHA	मंथा	\N	t
4418	27	479	4418	PARTUR	पार्टूर	\N	t
4419	27	480	4419	AJARA	अजारा	\N	t
4420	27	480	4420	GAGAN BAVADA	गगन बावड़ा	\N	t
4421	27	480	4421	BHUDARGAD	भूदरगढ़	\N	t
4422	27	480	4422	CHANDGAD	चांदगढ़	\N	t
4423	27	480	4423	GADHINGLAJ	गढ़िंग्लज	\N	t
4424	27	480	4424	HATKANANGALE	हटकनंगले	\N	t
4425	27	480	4425	KAGAL	कागल	\N	t
4426	27	480	4426	KARVEER	करवीर	\N	t
4427	27	480	4427	PANHALA	पन्हाला	\N	t
4428	27	480	4428	RADHANAGARI	राधानगरी	\N	t
4429	27	480	4429	SHAHUWADI	साहूवाड़ी	\N	t
4430	27	480	4430	SHIROL	शिरोल	\N	t
4431	27	481	4431	AHEMADPUR	अहमदपुर	\N	t
4432	27	481	4432	AUSA	औसा	\N	t
4433	27	481	4433	CHAKUR	चाकुर	\N	t
4434	27	481	4434	DEONI	देवनी	\N	t
4435	27	481	4435	JALKOT	जलकोट	\N	t
4436	27	481	4436	LATUR	लातूर	\N	t
4437	27	481	4437	NILANGA	निलंगा	\N	t
4438	27	481	4438	RENAPUR	रेनापुर	\N	t
4439	27	481	4439	SHIRUR ANANTPAL	शिरूर अनंतपाल	\N	t
4440	27	481	4440	UDGIR	उदगीर	\N	t
4444	27	484	4444	BHIVAPUR	भिवापुर	\N	t
4445	27	484	4445	HINGNA	हिंगना	\N	t
4446	27	484	4446	KALMESHWAR	कलमेश्वर	\N	t
4447	27	484	4447	KAMPTEE	कैम्पटी	\N	t
4448	27	484	4448	KATOL	काटोल	\N	t
4449	27	484	4449	KUHI	कुही	\N	t
4450	27	484	4450	MOUDA	मौदा	\N	t
4451	27	484	4451	NAGPUR	नागपुर	\N	t
4452	27	484	4452	NARKHED	नरखेड	\N	t
4453	27	484	4453	PARSEONI	पारसिवनी	\N	t
4454	27	484	4454	RAMTEK	रामटेक	\N	t
4455	27	484	4455	SAONER	सावनेर	\N	t
4456	27	484	4456	UMRED	उमरेड	\N	t
4457	27	485	4457	ARDHAPUR	अर्धपुर	\N	t
4458	27	485	4458	BHOKAR	भोकर	\N	t
4459	27	485	4459	BILOLI	बिलौली	\N	t
4460	27	485	4460	DEGLUR	DEGLUR	\N	t
4461	27	485	4461	DHARMABAD	धर्माबाद	\N	t
4462	27	485	4462	HADGAON	हदगांव	\N	t
4463	27	485	4463	HIMAYATNAGAR	हिमायतनगर	\N	t
4464	27	485	4464	KANDHAR	कंधार	\N	t
4465	27	485	4465	KINWAT	किंवत	\N	t
4466	27	485	4466	LOHA	लोहा	\N	t
4467	27	485	4467	MAHUR	महुर	\N	t
4468	27	485	4468	MODKHED	मोदखेड	\N	t
4469	27	485	4469	MOKHED	मोखेड	\N	t
4470	27	485	4470	NAIGAON (KH)	नायगांव (KH)	\N	t
4471	27	485	4471	NANDED	नांदेड़	\N	t
4472	27	485	4472	UMRI	उमरी	\N	t
4473	27	486	4473	AKKALKUWA	अक्कलकुवा	\N	t
4474	27	486	4474	AKARANI	अकरानी	\N	t
4475	27	486	4475	NANDURBAR	नंदुरबार	\N	t
4476	27	486	4476	NAVAPUR	नवापुर	\N	t
4477	27	486	4477	SHAHADA	शहादा	\N	t
4478	27	486	4478	TALODA	तालोदा	\N	t
4479	27	487	4479	BAGLAN	बगलान	\N	t
4480	27	487	4480	CHANDWAD	चंदवाड	\N	t
4481	27	487	4481	DEOLA	देवला	\N	t
4482	27	487	4482	DINDORI	डिंडोरी	\N	t
4483	27	487	4483	IGATPURI	इगतपुरी	\N	t
4484	27	487	4484	KALWAN	कालवान	\N	t
4485	27	487	4485	MALEGAON	मालेगांव	\N	t
4486	27	487	4486	NANDGAON	नंदगांव	\N	t
4487	27	487	4487	NASHIK	नासिक	\N	t
4488	27	487	4488	NIPHAD	निफाड	\N	t
4489	27	487	4489	PETH	पेठ	\N	t
4490	27	487	4490	SINNAR	सिन्नर	\N	t
4491	27	487	4491	SURGANA	सुरगना	\N	t
4492	27	487	4492	TRIMBAK	त्रिम्बक	\N	t
4493	27	487	4493	YEOLA	येवला	\N	t
4494	27	488	4494	BHOOM	भौम	\N	t
4495	27	488	4495	KALAMB	कलंब	\N	t
4496	27	488	4496	LOHARA	लोहारा	\N	t
4497	27	488	4497	OMERGA	ओमेगा	\N	t
4498	27	488	4498	OSMANABAD	उस्मानाबाद	\N	t
4499	27	488	4499	PARANDA	परंदा	\N	t
4500	27	488	4500	TULJAPUR	तुलजापुर	\N	t
4501	27	488	4501	WASHI	वॉशी	\N	t
4502	27	489	4502	GANGAKHED	गंगाखेड़	\N	t
4503	27	489	4503	JINTUR	जिंतुर	\N	t
4504	27	489	4504	MANWAT	मनवाट	\N	t
4505	27	489	4505	PALAM	पालम	\N	t
4506	27	489	4506	PARBHANI	परभनी	\N	t
4507	27	489	4507	PATHRI	पथरी	\N	t
4508	27	489	4508	PURNA	पूर्णा	\N	t
4509	27	489	4509	SAILU	सैलु	\N	t
4510	27	489	4510	SONPETH	सोनपेठ	\N	t
4511	27	490	4511	AMBEGAON	अम्बेगांव	\N	t
4512	27	490	4512	BARAMATI	बारामती	\N	t
4513	27	490	4513	BHOR	भोर	\N	t
4514	27	490	4514	DAUND	दौंड	\N	t
4515	27	490	4515	HAVELI	हवेली	\N	t
4516	27	490	4516	INDAPUR	इंदापुर	\N	t
4517	27	490	4517	JUNNAR	जुन्नर	\N	t
4518	27	490	4518	KHED	खेड़	\N	t
4519	27	490	4519	MAVAL	मावल	\N	t
4520	27	490	4520	MULSHI	मुलशी	\N	t
4521	27	490	4521	PUNE CITY	पुणे शहर	\N	t
4522	27	490	4522	PURANDAR	पुरन्दर	\N	t
4523	27	490	4523	SHIRUR	शिरुर	\N	t
4524	27	490	4524	VELHE	वेल्हे	\N	t
4525	27	491	4525	ALIBAG	अलीबाग	\N	t
4526	27	491	4526	KARJAT	कर्जत	\N	t
4527	27	491	4527	KHALAPUR	खालापुर	\N	t
4528	27	491	4528	MAHAD	महाड	\N	t
4529	27	491	4529	MANGAON	मनगांव	\N	t
4530	27	491	4530	MHASALA	म्हासाला	\N	t
4531	27	491	4531	MURUD	मुरुद	\N	t
4532	27	491	4532	PANVEL	पनवेल	\N	t
4533	27	491	4533	PEN	कलम	\N	t
4534	27	491	4534	POLADPUR	पोलादपुर	\N	t
4535	27	491	4535	ROHA	रोहा	\N	t
4536	27	491	4536	SHRIVARDHAN	Shrivardhan	\N	t
4537	27	491	4537	SUDHAGAD	सुधागढ़	\N	t
4538	27	491	4538	TALA	ताला	\N	t
4539	27	491	4539	URAN	उरान	\N	t
4540	27	492	4540	CHIPALUN	चिपलून	\N	t
4541	27	492	4541	DAPOLI	दापोली	दापोली	t
4542	27	492	4542	GUHAGAR	गुहागर	\N	t
4543	27	492	4543	KHED	खेड़	\N	t
4544	27	492	4544	LANJA	लांजा	\N	t
4545	27	492	4545	MANDANGAD	मांडणगढ़	\N	t
4546	27	492	4546	RAJAPUR	राजापुर	\N	t
4547	27	492	4547	RATNAGIRI	रत्नागिरि	\N	t
4548	27	492	4548	SANGMESHWAR	संगमेश्वर	\N	t
4549	27	493	4549	ATPADI	Atpadi	\N	t
4550	27	493	4550	JATH	जाठ	\N	t
4551	27	493	4551	KADEGAON	कडेगांव	\N	t
4552	27	493	4552	KAVATHEMAHANKAL	कवथेमहांकल	\N	t
4553	27	493	4553	KHANAPUR-VITA	खानपुर-वीटा	\N	t
4554	27	493	4554	MIRAJ	मिराज	\N	t
4555	27	493	4555	PALUS	पलस	\N	t
4556	27	493	4556	SHIRALA	शिराला	\N	t
4557	27	493	4557	TASGAON	tasgaon	\N	t
4558	27	493	4558	VALVA-ISLAMPUR	वल्वा-इस्लामपुर	\N	t
4559	27	494	4559	JAWALI	जवाली	\N	t
4560	27	494	4560	KARAD	कराड	\N	t
4561	27	494	4561	KHANDALA	खंडाला	\N	t
4562	27	494	4562	KHATAV	खटाव	\N	t
4563	27	494	4563	KOREGAON	कोरेगांव	\N	t
4564	27	494	4564	MAHABALESHWAR	महाबलेश्वर	\N	t
4565	27	494	4565	MAN	आदमी	\N	t
4566	27	494	4566	PATAN	पाटन	\N	t
4567	27	494	4567	PHALTAN	फलटन	\N	t
4568	27	494	4568	SATARA	सतारा	\N	t
4569	27	494	4569	WAI	WAI	\N	t
4570	27	495	4570	DEOGAD	देवगढ़	\N	t
4571	27	495	4571	DODAMARG	डोडामार्ग	\N	t
4572	27	495	4572	KANKAVALI	कणकवली	\N	t
4573	27	495	4573	KUDAL	कुदाल	\N	t
4574	27	495	4574	MALVAN	मालवन	\N	t
4575	27	495	4575	SAWANTWADI	सावंतवाडी	\N	t
4576	27	495	4576	VAIBHAVAWADI	वैभववाडी	\N	t
4577	27	495	4577	VENGURLA	वेंगुर्ला	\N	t
4578	27	496	4578	AKKALKOT	अक्कलकोट	\N	t
4579	27	496	4579	BARSHI	बरसी	\N	t
4580	27	496	4580	KARMALA	करमाला	\N	t
4581	27	496	4581	MADHA	माढा	\N	t
4582	27	496	4582	MALSHIRAS	मालशिरस	\N	t
4583	27	496	4583	MANGALVEDHE	मंगलवेधे	\N	t
4584	27	496	4584	MOHOL	मोहोल	\N	t
4585	27	496	4585	PANDHARPUR	पंढरपुर	\N	t
4586	27	496	4586	SANGOLA	सांगोला	\N	t
4587	27	496	4587	SOLAPUR NORTH	सोलापुर उत्तर	\N	t
4588	27	496	4588	SOUTH SOLAPUR	दक्षिण सोलापुर	\N	t
4589	27	497	4589	AMBERNATH	अम्बरनाथ	\N	t
4590	27	497	4590	BHIWANDI	भिवंडी	\N	t
4591	27	665	4591	DAHANU	दहानु	\N	t
4592	27	665	4592	JAWHAR	जवाहर	\N	t
4593	27	497	4593	KALYAN	कल्याण	\N	t
4594	27	665	4594	MOKHADA	मोखाडा	\N	t
4595	27	497	4595	MURBAD	मुरबाड	\N	t
4596	27	665	4596	PALGHAR	Palghar	\N	t
4597	27	497	4597	SHAHAPUR	शाहपुर	\N	t
4598	27	665	4598	TALASARI	तलासरी	\N	t
4601	27	665	4601	VASAI	वसई	\N	t
4602	27	665	4602	VIKRAMGAD	विक्रमगढ़	\N	t
4603	27	665	4603	WADA	वडा	\N	t
4604	27	498	4604	ARVI	अरवी	\N	t
4605	27	498	4605	ASHTI	आष्टी	\N	t
4606	27	498	4606	DEOLI	देवली	\N	t
4607	27	498	4607	HINGANGHAT	हिंगणघाट	\N	t
4608	27	498	4608	KARANJA	करंजा	\N	t
4609	27	498	4609	SAMUDRAPUR	समुद्रपुर	\N	t
4610	27	498	4610	SELOO	सेलो	\N	t
4611	27	498	4611	WARDHA	वर्धा	\N	t
4612	27	499	4612	KARANJA	करंजा	\N	t
4613	27	499	4613	MALEGAON	मालेगांव	\N	t
4614	27	499	4614	MANGRULPIR	मंगरुलपीर	\N	t
4615	27	499	4615	MANORA	मनोरा	\N	t
4616	27	499	4616	RISOD	रिसोड	\N	t
4617	27	499	4617	WASHIM	वाशिम	\N	t
4618	27	500	4618	ARNI	अर्नी	\N	t
4619	27	500	4619	BABHULGAON	बाबूलगांव	\N	t
4620	27	500	4620	DARWHA	दारव्हा	\N	t
4621	27	500	4621	DIGRAS	दिग्रस	\N	t
4622	27	500	4622	GHATANJI	घाटंजी	\N	t
4623	27	500	4623	KALAMB	कलंब	\N	t
4624	27	500	4624	KELAPUR	केलापुर	\N	t
4625	27	500	4625	MAHAGAON	महगांव	\N	t
4626	27	500	4626	MAREGAON	मारेगांव	\N	t
4627	27	500	4627	NER	नेर	\N	t
4628	27	500	4628	PUSAD	पुसाद	\N	t
4629	27	500	4629	RALEGAON	रालेगांव	\N	t
4630	27	500	4630	UMARKHED	उमरखेड	\N	t
4631	27	500	4631	WANI	वानी	\N	t
4632	27	500	4632	YAVATMAL	यवतमाल	\N	t
4633	27	500	4633	ZARI JAMNI	जरी जमनी	\N	t
4634	36	501	4634	ADILABAD URBAN	आदिलाबाद शहरी	ఆదిలాబాద్ అర్బన్	t
4635	36	699	4635	ASIFABAD	आसिफाबाद	ఆసిఫాబాద్	t
4636	36	501	4636	BAZARHATNOOR	बाज़ारहाटनूर	బజార్హత్నూర్	t
4637	36	699	4637	BEJJUR	बेजूर	బెజ్జూర్	t
4638	36	501	4638	BELA	बेला	బేలా	t
4639	36	684	4639	BELLAMPALLY	बेल्लमपल्ली	బెల్లంపల్లి	t
4640	36	680	4640	BHAINSA	भैंसा	భైంసా	t
4641	36	684	4641	BHEEMINI	भीमिनी	భీమిని	t
4642	36	501	4642	BOATH	नाव	బోత్	t
4643	36	684	4643	CHENNUR	चेन्नूर	చెన్నూర్	t
4644	36	699	4644	DAHEGAON	दहेगांव	దహెగాం	t
4645	36	684	4645	DANDEPALLY	दांडेपल्ली	దండెపల్లి	t
4646	36	680	4646	DILAWARPUR	दिलावरपुर	దిలావర్ పూర్	t
4647	36	501	4647	GUDIHATNUR	गुड़ीहाटनूर	గుడిహత్నూర్	t
4648	36	501	4648	ICHODA	ICHODA	ఇచ్చోడ	t
4649	36	501	4649	INDERVELLY	इनडरवेली	ఇందర్ వెల్లి	t
4650	36	501	4650	JAINATH	जयनाथ	జైనథ్	t
4651	36	699	4651	JAINOOR	जैनूर	జైనూర్	t
4652	36	684	4652	JAIPUR	जयपुर	జైపూర్	t
4653	36	684	4653	JANNARAM	जन्नाराम	జన్నారం	t
4654	36	680	4654	KADDAM (PEDDUR)	कदमम (पेद्दूर)	కడం పెద్దూర్	t
4655	36	699	4655	KAGAZNAGAR	कागजनगर	కాగజ్ నగర్	t
4656	36	684	4656	KASIPET	कासिपेट	కాసిపేట్	t
4657	36	699	4657	KERAMERI	केरामेरी	కెరమెరి	t
4658	36	680	4658	KHANAPUR	खानपुर	ఖానాపూర్	t
4659	36	684	4659	KOTAPALLY	कोटापल्ली	కోటపల్లి	t
4660	36	699	4660	KOUTHALA	कौथला	కౌటాల	t
4661	36	680	4661	KUBEER	कुबेर	కుబీర్	t
4662	36	680	4662	KUNTALA	कुंतला	కుంటాల	t
4663	36	680	4663	LAXMANCHANDA	लक्ष्मणचंदा	లక్ష్మణ్ చాంద	t
4664	36	680	4664	LOKESWARAM	लोकेश्वरम	లోకేశ్వరం	t
4665	36	684	4665	LUXETTIPET	लक्सेटिपेट	లక్సెట్టిపేట్	t
4666	36	680	4666	MAMDA	माँ	మామడ	t
4667	36	684	4667	MANCHERIAL	Mancherial	మంచిర్యాల్	t
4668	36	684	4668	MANDAMARRI	मंदामरि	మందమర్రి	t
4669	36	680	4669	MUDHOLE	मुधोले	ముధోల్	t
4670	36	501	4670	NARNOOR	नारनूर	నార్నూర్	t
4671	36	684	4671	NENNEL	नेनेल	నెన్నెల్	t
4672	36	501	4672	NERADIGONDA	नेराडिगोंडा	నేరడిగొండ	t
4673	36	680	4673	NIRMAL	निर्मल	నిర్మల్	t
4674	36	699	4674	REBBENA	रेबेना	రెబ్బెన	t
4675	36	680	4675	SARANGAPUR	सारंगापुर	సారంగపూర్	t
4676	36	699	4676	SIRPUR (T)	सिरपुर (टी)	సిర్పూర్ (టి)	t
4677	36	699	4677	SIRPUR (U)	सिरपुर (यू)	సిర్పూర్ ( యు )	t
4678	36	501	4678	TALAMADUGU	तलमदुगु	తలమడుగు	t
4679	36	501	4679	TAMSI	तामसी	తాంసి	t
4680	36	684	4680	TANDUR	तंदूर	తాండూర్	t
4681	36	680	4681	TANUR	तनूर	తానూర్	t
4682	36	699	4682	TIRYANI	तिरयानी	తిర్యాని	t
4683	36	501	4683	UTNOOR	उटनूर	ఉట్నూర్	t
4684	36	684	4684	VEMANPALLY	वेमनपल्ली	వేమన్ పల్లి	t
4685	36	699	4685	WANKIDI	वांकिडी	వాంకిడి	t
4686	28	754	4686	AGALI	अगाली	\N	t
4687	28	754	4687	AMADAGUR	अमादगुर	\N	t
4688	28	754	4688	AMARAPURAM	अमरापुरम	\N	t
4689	28	502	4689	ANANTAPUR	अनंतपुर	\N	t
4690	28	502	4690	ATMAKUR	आत्माकुर	\N	t
4691	28	754	4691	BATHALAPALLE	बाथलापल्ले	\N	t
4692	28	502	4692	BELUGUPPA	बेलुगुप्पा	\N	t
4693	28	502	4693	BOMMANAHAL	बोम्मनहाल	\N	t
4694	28	502	4694	BRAHMASAMUDRAM	ब्रह्मसमुद्रम	\N	t
4695	28	754	4695	BUKKAPATNAM	बुक्कापट्टनम	\N	t
4696	28	502	4696	BUKKARAYASAMUDRAM	बुक्करायसमुद्रम	\N	t
4697	28	754	4697	CHENNEKOTHAPALLE	चेन्नेकोथापल्ले	\N	t
4698	28	754	4698	CHILAMATHUR	चिलमथुर	\N	t
4699	28	502	4699	D.HIREHAL	डी.हिरेहल	\N	t
4700	28	754	4700	DHARMAVARAM	धर्मावरम	\N	t
4701	28	754	4701	GANDLAPENTA	गंडलापेंटा	\N	t
4702	28	502	4702	GARLADINNE	गारलाडिन	\N	t
4703	28	502	4703	GOOTY	गूटी	\N	t
4704	28	754	4704	GORANTLA	गोरंटला	\N	t
4705	28	754	4705	GUDIBANDA	गुड़ीबांदा	\N	t
4706	28	502	4706	GUMMAGATTA	गुम्मागट्टा	\N	t
4707	28	502	4707	GUNTAKAL	गुंतकल	\N	t
4708	28	754	4708	HINDUPUR	हिन्दुपुर	\N	t
4709	28	754	4709	KADIRI	कादिरी	\N	t
4710	28	502	4710	KALYANDRUG	कल्याणद्रुग	\N	t
4711	28	502	4711	KAMBADUR	कंबदुर	\N	t
4712	28	754	4712	KANAGANAPALLE	कनागनापल्ले	\N	t
4713	28	502	4713	KANEKAL	कानेकल	\N	t
4714	28	754	4714	KOTHACHERUVU	कोथाचेरुवु	\N	t
4715	28	502	4715	KUDAIR	कुदैर	\N	t
4716	28	502	4716	KUNDURPI	कुंदुरपी	\N	t
4717	28	754	4717	LEPAKSHI	लेपाक्षी	\N	t
4718	28	754	4718	MADAKASIRA	मदाकासिरा	\N	t
4719	28	754	4719	MUDIGUBBA	मुदिगुब्बा	\N	t
4720	28	754	4720	NALLACHERUVU	नल्लाचेरुवु	\N	t
4721	28	754	4721	NALLAMADA	नल्लामाडा	\N	t
4722	28	754	4722	NAMBULAPULIKUNTA	नंबुलापुलिकुंटा	\N	t
4723	28	502	4723	NARPALA	नरपाला	\N	t
4724	28	754	4724	OBULADEVARECHERUVU	ओबुलाडेवेरेचेरुवु	\N	t
4725	28	502	4725	PAMIDI	पामिडी	\N	t
4726	28	754	4726	PARIGI	परिगी	\N	t
4727	28	502	4727	PEDDAPAPPUR	पेद्दापापुर	\N	t
4728	28	502	4728	PEDDAVADUGUR	पेद्दावदुगुर	\N	t
4729	28	754	4729	PENUKONDA	पेनुकोंडा	\N	t
4730	28	502	4730	PUTLUR	पुतलूर	\N	t
4731	28	754	4731	PUTTAPARTHI	पुट्टपर्ती	\N	t
4732	28	754	4732	RAMAGIRI	रामगिरि	\N	t
4733	28	502	4733	RAPTADU	RAPTADU	\N	t
4734	28	502	4734	RAYADURG	रायदुर्ग	\N	t
4735	28	754	4735	RODDAM	रोड्डम	\N	t
4736	28	754	4736	ROLLA	रोल्ला	\N	t
4737	28	502	4737	SETTUR	सेत्तूर	\N	t
4738	28	502	4738	SINGANAMALA	सिंगनमाला	\N	t
4739	28	754	4739	SOMANDEPALLE	सोमांडेपल्ले	\N	t
4740	28	754	4740	TADIMARRI	ताड़ीमारी	\N	t
4741	28	502	4741	TADIPATRI	ताडिपत्रि	\N	t
4742	28	754	4742	TALUPULA	तालुपुला	\N	t
4743	28	754	4743	TANAKAL	टनाकल	\N	t
4744	28	502	4744	URAVAKONDA	उरावकोंडा	\N	t
4745	28	502	4745	VAJRAKARUR	वज्रकारूर	\N	t
4746	28	502	4746	VIDAPANAKAL	विदापनाकल	\N	t
4747	28	502	4747	YADIKI	यादिकी	\N	t
4748	28	502	4748	YELLANUR	येल्लनूर	\N	t
4749	28	753	4749	B.KOTHAKOTA	बी.कोठाकोटा	\N	t
4750	28	503	4750	BAIREDDIPALLE	बैरेड्डीपल्ले	\N	t
4751	28	503	4751	BANGARUPALEM	बंगारुपलेम	\N	t
4752	28	752	4752	BUCHINADIDU KHANDRIGA	बुचिनादिदु खंड्रिगा	\N	t
4753	28	752	4753	CHANDRAGIRI	चंद्रगिरी	\N	t
4754	28	752	4754	CHINNAGOTTIGALLU	चिन्नागोट्टिगल्लू	\N	t
4755	28	503	4755	CHITTOOR	चित्तूर	\N	t
4756	28	503	4756	CHOWDEPALLE	चौडेपल्ले	\N	t
4757	28	503	4757	GANGADHARA NELLORE	गंगाधर नेल्लोर	\N	t
4758	28	503	4758	GANGAVARAM	गंगावरम	\N	t
4759	28	503	4759	GUDIPALA	गुडीपाला	\N	t
4760	28	503	4760	GUDUPALLE	गुडुपल्ले	\N	t
4761	28	753	4761	GURRAMKONDA	गुर्रमकोंडा	\N	t
4762	28	503	4762	IRALA	IRALA	\N	t
4763	28	752	4763	K.V.B.PURAM	के.वी.बी.पुरम	\N	t
4764	28	753	4764	KALAKADA	कालाकाडा	\N	t
4765	28	753	4765	KALIKIRI	कलिकिरि	\N	t
4766	28	753	4766	KAMBHAMVARIPALLE	कंभमवारीपल्ले	\N	t
4767	28	503	4767	KARVETINAGAR	कार्वेटिनगर	\N	t
4768	28	503	4768	KUPPAM	कुप्पम	\N	t
4769	28	753	4769	KURABALAKOTA	कुराबलाकोटा	\N	t
4770	28	753	4770	MADANAPALLE	मदनपल्ली	\N	t
4771	28	753	4771	MULAKALACHERUVU	मुलकालचेरुवु	\N	t
4772	28	752	4772	NAGALAPURAM	नागालपुरम	\N	t
4773	28	503	4773	NAGARI	नगरी	\N	t
4774	28	752	4774	NARAYANAVANAM	नारायणवनम	\N	t
4775	28	753	4775	NIMMANAPALLE	निम्मानपल्ले	\N	t
4776	28	503	4776	NINDRA	निन्द्रा	\N	t
4777	28	752	4777	PAKALA	पकाला	\N	t
4778	28	503	4778	PALAMANER	पालमनेर	\N	t
4779	28	503	4779	PALASAMUDRAM	पलासमुद्रम	\N	t
4780	28	753	4780	PEDDAMANDYAM	पेद्दामण्ड्यम	\N	t
4781	28	503	4781	PEDDAPANJANI	पेद्दापंजनी	\N	t
4782	28	753	4782	PEDDATHIPPASAMUDRAM	पेद्दाथिप्पासमुद्रम	\N	t
4783	28	503	4783	PENUMURU	पेनुमुरु	\N	t
4784	28	753	4784	PILER	पाइलर	\N	t
4785	28	752	4785	PITCHATUR	पिचचतुर	\N	t
4786	28	503	4786	PULICHERLA H/O REDDIVARIPALLE	पुलिचेरला एच/ओ रेड्डीवारिपल्ले	\N	t
4787	28	503	4787	PUNGANUR	पुंगनूर	\N	t
4788	28	503	4788	PUTHALAPATTU	पुथलापट्टू	\N	t
4789	28	752	4789	PUTTUR	पुत्तूर	\N	t
4790	28	752	4790	RAMACHANDRAPURAM	रामचन्द्रपुरम	\N	t
4791	28	503	4791	RAMAKUPPAM	रामकुप्पम	\N	t
4792	28	753	4792	RAMASAMUDRAM	रामसमुद्रम	\N	t
4793	28	752	4793	RENIGUNTA	रेनिगुंटा	\N	t
4794	28	503	4794	ROMPICHERLA	रोम्पिचेर्ला	\N	t
4795	28	503	4795	SANTHIPURAM HO ARIMUTHANAPALLE	शांतिपुरम हो अरिमुथनपल्ले	\N	t
4796	28	752	4796	SATYAVEDU	सत्यवेदु	\N	t
4797	28	503	4797	SODAM	सोडाम	\N	t
4798	28	503	4798	SOMALA	सोमाला	\N	t
4799	28	752	4799	SRIKALAHASTI	श्रीकालाहस्ती	\N	t
4800	28	503	4800	SRIRANGARAJAPURAM	श्रीरंगराजपुरम	\N	t
4801	28	753	4801	THAMBALLAPALLE	थम्बालापल्ले	\N	t
4802	28	503	4802	THAVANAMPALLE	थावनमपल्ले	\N	t
4803	28	752	4803	THOTTAMBEDU	थोट्टाम्बेदु	\N	t
4804	28	752	4804	TIRUPATI (RURAL)	तिरुपति (ग्रामीण)	\N	t
4806	28	752	4806	VADAMALAPETA	वडामालापेटा	\N	t
4807	28	753	4807	VALMIKIPURAM	वाल्मिकीपुरम	\N	t
4808	28	752	4808	VARADAIAHPALEM	Varadaiahpalem	\N	t
4809	28	503	4809	VEDURUKUPPAM	वेदुरुकुप्पम	\N	t
4810	28	503	4810	VENKATAGIRIKOTA	वेंकटगिरिकोटा	\N	t
4811	28	503	4811	VIJAYAPURAM	विजयपुरम	\N	t
4812	28	503	4812	YADAMARI	यादामारी	\N	t
4813	28	752	4813	YERPEDU	YERPEDU	\N	t
4814	28	752	4814	YERRAVARIPALEM	येर्रावरिपलेम	\N	t
4815	28	504	4815	ATLUR	अटलूर	\N	t
4816	28	504	4816	B.KODUR	बी.कोदुर	\N	t
4817	28	504	4817	BADVEL	बडवेल	\N	t
4818	28	504	4818	BRAHMAMGARIMATHAM.	ब्रह्ममगरीमथम।	\N	t
4819	28	504	4819	CHAKRAYAPET	चक्रायपेट	\N	t
4820	28	504	4820	CHAPADU	चपड़ू	\N	t
4821	28	504	4821	CHENNUR	चेन्नूर	\N	t
4822	28	753	4822	CHINNAMANDEM	चिन्नामंदेम	\N	t
4823	28	504	4823	CHINTAKOMMA DINNE	चिंताकोम्मा दिन्ने	\N	t
4824	28	753	4824	CHITVEL	चितवेल	\N	t
4825	28	504	4825	DUVVUR	दुव्वुर	\N	t
4826	28	753	4826	GALIVEEDU	गैलिविडु	\N	t
4827	28	504	4827	GOPAVARAM	गोपावरम	\N	t
4828	28	504	4828	JAMMALAMADUGU	जम्मालमदुगु	\N	t
4829	28	504	4829	KALASAPADU	कालसापाडु	\N	t
4830	28	504	4830	KAMALAPURAM	कमलापुरम	\N	t
4831	28	504	4831	KHAJIPET	खाजीपेट	\N	t
4832	28	753	4832	KODUR	कोदुर	\N	t
4833	28	504	4833	KONDAPURAM	कोंडापुरम	\N	t
4834	28	753	4834	LAKKIREDDIPALLE	लक्किरेड्डीपल्ले	\N	t
4835	28	504	4835	LINGALA	लिंगाला	\N	t
4836	28	504	4836	MUDDANUR	मुद्दनूर	\N	t
4837	28	504	4837	MYDUKUR	मैदुकूरु	\N	t
4838	28	504	4838	MYLAVARAM	माइलावरम	\N	t
4839	28	753	4839	NANDALUR	नंदलूर	\N	t
4840	28	753	4840	OBULAVARIPALLE	ओबुलावरिपल्ले	\N	t
4841	28	504	4841	PEDDAMUDIUM	पेद्दाम्यूडियम	\N	t
4842	28	753	4842	PENAGALUR	पेनागलूर	\N	t
4843	28	504	4843	PENDLIMARRI	Pendlimarri	\N	t
4844	28	504	4844	PORUMAMILLA	पोरुमामिला	\N	t
4845	28	504	4845	PRODDATUR	प्रोद्दातुर	\N	t
4846	28	504	4846	PULIVENDLA	पुलिवेन्दुला	\N	t
4847	28	753	4847	PULLAMPETA	पुल्लमपेटा	\N	t
4848	28	753	4848	RAJAMPET	राजमपेट	\N	t
4849	28	504	4849	RAJUPALEM	राजुपालेम	\N	t
4850	28	753	4850	RAMAPURAM	रामपुरम	\N	t
4851	28	753	4851	RAYACHOTY	रायचोटी	\N	t
4852	28	753	4852	SAMBEPALLE	संबेपल्ले	\N	t
4853	28	504	4853	SIDHOUT	सिधौट	\N	t
4854	28	504	4854	SIMHADRIPURAM	सिम्हाद्रिपुरम	\N	t
4855	28	504	4855	SRI AVADUTHA KASINAYANA	श्री अवदुथ कासिनायण	\N	t
4856	28	753	4856	T.SUNDUPALLE	टी.सुन्दुपल्ले	\N	t
4857	28	504	4857	THONDUR	थोंडुर	\N	t
4858	28	504	4858	VALLUR	वल्लूर	\N	t
4859	28	753	4859	VEERABALLI	वीरबली	\N	t
4860	28	504	4860	VEERAPANAYANI PALLE	वीरपनायनि पल्ले	\N	t
4861	28	504	4861	VEMPALLE	वेम्पल्ले	\N	t
4862	28	504	4862	VEMULA	वेमुला	\N	t
4863	28	504	4863	VONTIMITTA	वोंटिमिट्टा	\N	t
4864	28	504	4864	YERRAGUNTLA	येरागुंटला	\N	t
4865	28	745	4865	ADDATEEGALA	Addateegala	\N	t
4866	28	747	4866	AINAVILLI	ऐनाविल्ली	\N	t
4867	28	747	4867	ALAMURU	आलमुरु	\N	t
4868	28	747	4868	ALLAVARAM	अल्लवरम्	\N	t
4869	28	747	4869	AMALAPURAM	अमलापुरम	\N	t
4870	28	747	4870	AMBAJIPETA	अम्बाजीपेटा	\N	t
4871	28	505	4871	ANAPARTHY	अनापर्थी	\N	t
4872	28	747	4872	ATREYAPURAM	Atreyapuram	\N	t
4873	28	505	4873	BICCAVOLU	बिक्कावोलू	\N	t
4874	28	745	4874	DEVIPATNAM	देवीपट्नम	\N	t
4875	28	746	4875	GANDEPALLE	गांडेपाले	\N	t
4876	28	745	4876	GANGAVARAM	गंगावरम	\N	t
4877	28	505	4877	GOKAVARAM	गोकवरम	\N	t
4878	28	746	4878	GOLLAPROLU	गोलाप्रोलू	\N	t
4879	28	747	4879	I. POLAVARAM	I. पोलावरम	\N	t
4880	28	746	4880	JAGGAMPETA	जग्गम्पेता	\N	t
4881	28	505	4881	KADIAM	कदियाम	\N	t
4882	28	746	4882	KAJULURU	काजुलुरु	\N	t
4883	28	746	4883	KAKINADA RURAL	काकीनाडा ग्रामीण	\N	t
4884	28	747	4884	KAPILESWARAPURAM	कपिलेश्वरपुरम	\N	t
4885	28	746	4885	KARAPA	करापा	\N	t
4886	28	747	4886	KATRENIKONA	कैटरेनिकोना	\N	t
4887	28	746	4887	KIRLAMPUDI	किरलमपुडी	\N	t
4888	28	505	4888	KORUKONDA	कोरुकोंडा	\N	t
4889	28	746	4889	KOTANANDURU	कोटानंदुरु	\N	t
4890	28	746	4890	U.KOTHAPALLE	यू.कोठापल्ले	\N	t
4891	28	747	4891	KOTHAPETA	कोठापेटा	\N	t
4892	28	747	4892	MALIKIPURAM	मलिकीपुरम	\N	t
4893	28	747	4893	MAMIDIKUDURU	मामिडिकुडुरू	\N	t
4894	28	747	4894	MANDAPETA	मंडपेटा	\N	t
4895	28	745	4895	MAREDUMILLI	मारेडुमिली	\N	t
4896	28	747	4896	MUMMIDIVARAM	मम्मीडिवरम	\N	t
4897	28	747	4897	P.GANNAVARAM	पी.गन्नावरम	\N	t
4898	28	747	4898	PAMARRU	पमारू	\N	t
4899	28	746	4899	PEDAPUDI	पेडापुडी	\N	t
4900	28	746	4900	PEDDAPURAM	पेद्दापुरम	\N	t
4901	28	746	4901	PITHAPURAM	पीथापुरम	\N	t
4902	28	746	4902	PRATHIPADU	Prathipadu	\N	t
4903	28	505	4903	RAJAHMUNDRY RURAL	राजमुंदरी ग्रामीण	\N	t
4904	28	505	4904	RAJANAGARAM	राजनगरम	\N	t
4905	28	745	4905	RAJAVOMMANGI	Rajavommangi	\N	t
4906	28	747	4906	RAMACHANDRAPURAM	रामचन्द्रपुरम	\N	t
4907	28	745	4907	RAMPACHODAVARAM	रामपचोदावरम	\N	t
4908	28	505	4908	RANGAMPETA	रंगमपेटा	\N	t
4909	28	747	4909	RAVULAPALEM	रावुलापालेम	\N	t
4910	28	747	4910	RAYAVARAM	रायवरम	\N	t
4911	28	747	4911	RAZOLE	राजोलु	\N	t
4912	28	747	4912	SAKHINETIPALLE	सखीनेटिपल्ले	\N	t
4913	28	746	4913	SAMALKOTA	सामलकोटा	\N	t
4914	28	746	4914	SANKHAVARAM	संखावरम	\N	t
4915	28	505	4915	SEETHANAGARAM	सीतानगरम	\N	t
4916	28	746	4916	THALLAREVU	थल्लारेवु	\N	t
4917	28	746	4917	THONDANGI	थोंडांगी	\N	t
4918	28	746	4918	TUNI	तुनि	\N	t
4919	28	747	4919	UPPALAGUPTAM	उप्पलगुप्तम	\N	t
4920	28	745	4920	Y. RAMAVARAM	वाई. रामावरम	\N	t
4921	28	746	4921	YELESWARAM	येलेश्वरम	\N	t
4923	28	751	4923	AMARAVATHI	अमरावती	\N	t
4924	28	750	4924	AMRUTHALUR	अमृतलूर	\N	t
4925	28	751	4925	ATCHEMPET	एचेम्पेट	\N	t
4926	28	750	4926	BAPATLA	बापतला	\N	t
4927	28	751	4927	BELLAMKONDA	बेलमकोंडा	\N	t
4928	28	750	4928	BHATTIPROLU	भट्टीप्रोलु	\N	t
4929	28	751	4929	BOLLAPALLE	बोलापल्ले	\N	t
4930	28	506	4930	CHEBROLE	चेब्रोल	\N	t
4931	28	750	4931	CHERUKUPALLE	चेरुकुपल्ले	\N	t
4932	28	751	4932	CHILAKALURIPET	Chilakaluripet	\N	t
4933	28	751	4933	DACHEPALLE	दाचेपल्ले	\N	t
4934	28	506	4934	DUGGIRALA	दुग्गीराला	\N	t
4935	28	751	4935	DURGI	दुर्गी	\N	t
4936	28	751	4936	EDLAPADU	Edlapadu	\N	t
4937	28	506	4937	GUNTUR	गुंटूर	\N	t
4938	28	751	4938	GURAZALA	गुरज़ाला	\N	t
4939	28	751	4939	IPUR	IPUR	\N	t
4940	28	506	4940	KAKUMANU	काकुमनु	\N	t
4941	28	751	4941	KAREMPUDI	करेमपुडी	\N	t
4942	28	750	4942	KARLAPALEM	कार्लापालम	\N	t
4943	28	506	4943	KOLLIPARA	कोलिपारा	\N	t
4944	28	750	4944	KOLLUR	कोल्लूर	\N	t
4945	28	751	4945	KROSURU	क्रोसुरू	\N	t
4946	28	751	4946	MACHAVARAM	माचावरम	\N	t
4947	28	751	4947	MACHERLA	माचेरला	\N	t
4948	28	506	4948	MANGALAGIRI	मंगलगिरी	\N	t
4949	28	506	4949	MEDIKONDURU	मेडिकोंडुरु	\N	t
4950	28	751	4950	MUPPALLA	मुप्पल्ला	\N	t
4951	28	751	4951	NADENDLA	नाडेंडला	\N	t
4952	28	750	4952	NAGARAM	नाग अ राम	\N	t
4953	28	751	4953	NARASARAOPETA	नारासरावपेता	\N	t
4954	28	751	4954	NEKARIKALLU	नेकारिकल्लु	\N	t
4955	28	750	4955	NIZAMPATNAM	निज़ामपट्नम	\N	t
4956	28	751	4956	NUZENDLA	नुजेंडला	\N	t
4957	28	506	4957	PEDAKAKANI	पेदकाकानी	\N	t
4958	28	751	4958	PEDAKURAPADU	Pedakurapadu	\N	t
4959	28	506	4959	PEDANANDIPADU	पेडनंदिपाडु	\N	t
4960	28	506	4960	PHIRANGIPURAM	फिरंगीपुरम	\N	t
4961	28	751	4961	PIDUGURALLA	पिडुगुराला	\N	t
4962	28	750	4962	PITTALAVANIPALEM	पित्तलवनिपालेम	\N	t
4963	28	506	4963	PONNUR	पोन्नूर	\N	t
4964	28	506	4964	PRATHIPADU	Prathipadu	\N	t
4965	28	751	4965	RAJUPALEM	राजुपालेम	\N	t
4966	28	751	4966	RENTACHINTALA	रेंटाचिन्ताला	\N	t
4967	28	750	4967	REPALLE	रेपल्ले	\N	t
4968	28	751	4968	ROMPICHERLA	रोम्पिचेर्ला	\N	t
4969	28	751	4969	SATTENAPALLE	सत्तेनापल्ली	\N	t
4970	28	751	4970	SAVALYAPURAM	सावल्यापुरम	\N	t
4971	28	506	4971	TADEPALLE	ताडेपल्ले	\N	t
4972	28	506	4972	TADIKONDA	ताड़ीकोंडा	\N	t
4973	28	506	4973	TENALI	तेनाली	\N	t
4974	28	506	4974	THULLUR	थुल्लूर	\N	t
4975	28	750	4975	TSUNDUR	TSUNDUR	\N	t
4976	28	506	4976	VATTICHERUKURU	वट्टिचेरुकुरु	\N	t
4977	28	751	4977	VELDURTHY	वेल्डुर्थी	\N	t
4978	28	750	4978	VEMURU	वेमुरू	\N	t
4979	28	751	4979	VINUKONDA	विनुकोंडा	\N	t
4980	36	507	4980	AMBERPET	एम्बरपेट	అంబర్ పేట్	t
4981	36	507	4981	AMEERPET	अमीरपेट	అమీర్ పేట్	t
4982	36	507	4982	ASIFNAGAR	आसिफनगर	ఆసీఫ్ నగర్	t
4983	36	507	4983	BAHADURPURA	bahadurpura	బహదూర్ పుర	t
4984	36	507	4984	BANDLAGUDA	बंडलगुडा	బండ్లగూడ	t
4985	36	507	4985	CHARMINAR	चारमीनार	చార్మినార్	t
4986	36	507	4986	GOLCONDA	गोलकुंडा	గోల్కొండ	t
4987	36	507	4987	HIMAYATHNAGAR	हिमायतनगर	హిమాయత్ నగర్	t
4988	36	507	4988	KHAIRTHABAD	खैरथाबाद	ఖైరతాబాద్	t
4989	36	507	4989	MARREDPALLY	Marredpally	మారెడ్డిపల్లి	t
4990	36	507	4990	MUSHEERABAD	मुशीराबाद	ముషీరాబాద్	t
4991	36	507	4991	NAMPALLY	नामपल्ली	నాంపల్లి	t
4992	36	507	4992	SAIDABAD	सैदाबाद	సైదాబాద్	t
4993	36	507	4993	SECUNDERABAD	सिकंदराबाद	సికింద్రాబాద్	t
4994	36	507	4994	SHAIKPET	शेखपेट	షైక్ పేట్	t
4995	36	507	4995	TIRUMALAGIRY	तिरुमलागिरी	తిరుమలగిరి	t
4996	36	692	4996	BEJJANKI	बेजजानकी	బెజ్జంకి	t
4997	36	686	4997	BHEEMADEVARAPALLI	भीमादेवरापल्ली	భీందేవరపల్లి	t
4998	36	683	4998	BOINPALLI	बोइनपल्ली	బోయినపల్లి	t
4999	36	683	4999	CHANDURTHI	चंदुरथी	చందుర్తి	t
5000	36	508	5000	CHIGURUMAMIDI	चिगुरुमामिडी	చిగురుమామిడి	t
5001	36	508	5001	CHOPPADANDI	चोपडांडी	చొప్పదండి	t
5002	36	681	5002	DHARMAPURI	धर्मपुरी	ధర్మ పూరీ	t
5003	36	682	5003	DHARMARAM	धर्मारम	ధర్మారం	t
5004	36	682	5004	ELIGAID	एलिगाएड	ఎలిగేడు	t
5005	36	686	5005	ELKATHURTHI	एल्काथुर्थी	ఎల్కతుర్తి	t
5006	36	683	5006	ELLANTHAKUNTA	एलांथाकुंटा	ఇల్లంతకుంట	t
5007	36	683	5007	GAMBHIRAOPET	गंभीररावपेट	గంభీరావు పేట	t
5008	36	508	5008	GANGADHARA	गंगाधर	గంగాధర	t
5009	36	681	5009	GOLLAPALLI	गोलापल्ली	గొల్లపల్లి	t
5010	36	692	5010	HUSNABAD	हुस्नाबाद	హుస్నాబాద్	t
5011	36	508	5011	HUZURABAD	हुजूराबाद	హుజురాబాద్	t
5012	36	681	5012	IBRAHIMPATNAM	इब्राहिमपत्तनम	ఇబ్రహీంపట్నం	t
5013	36	681	5013	JAGTIAL	Jagtial	జగిత్యాల	t
5014	36	508	5014	JAMMIKUNTA	जम्मीकुंटा	జమ్మికుంట	t
5015	36	682	5015	JULAPALLI	जुलापल्ली	జూలపల్లి	t
5016	36	686	5016	KAMALAPUR	कमलापुर	కమలాపూర్	t
5017	36	682	5017	KAMANPUR	कमानपुर	కమాన్ పూర్	t
5018	36	508	5018	KARIMNAGAR RURAL	करीमनगर ग्रामीण	కరీంనగర్ రూరల్	t
5019	36	687	5019	KATARAM	कटाराम	కాటారం	t
5020	36	681	5020	KATHALAPUR	कटहलपुर	కథలాపూర్	t
5021	36	681	5021	KODIMIAL	कोडिमियल	కొడిమ్యాల్	t
5022	36	692	5022	KOHEDA	कोहेड़ा	కోహెడ	t
5023	36	683	5023	KONARAOPET	कोनारावपेट	కోనరావు పేట	t
5024	36	681	5024	KORUTLA	कोरुतला	కొరుట్ల	t
5025	36	687	5025	MAHADEVPUR	महादेवपुर	మహదేవ్	t
5026	36	687	5026	MALHAR RAO	मल्हार राव	మల్హార్ రావు	t
5027	36	681	5027	MALLAPUR	मल्लापुर	మల్లాపూర్	t
5028	36	681	5028	MALLIAL	मलियाल	మల్యాల్	t
5029	36	508	5029	MANAKONDUR	माणकोंदुर	మానకొండూర్	t
5030	36	682	5030	MANTHANI	मंथनी	మంథని	t
5031	36	681	5031	MEDIPALLI	मेडिपल्ली	మెడిపల్లి	t
5032	36	681	5032	METPALLI	मेटापल्ली	మెట్ పల్లి	t
5033	36	683	5033	MUSTABAD	मुस्ताबाद	ముస్తాబాద్	t
5034	36	687	5034	MUTHARAM (MAHADEVPUR)	मुथारम (महादेवपुर)	ముత్తారం (మహదేవ్	t
5035	36	682	5035	MUTHARAM (MANTHANI)	मुथारम (मंथनी)	ముత్తారం(మంథని)	t
5036	36	682	5036	ODELA	ओडेला	ఓదెల	t
5037	36	682	5037	PEDDAPALLI	पेद्दापल्ली	పెద్దపల్లి	t
5038	36	681	5038	PEGADAPALLI	पेगाडापल्ली	పెగడపల్లి	t
5039	36	681	5039	RAIKAL	रायकाल	రాయికల్	t
5040	36	508	5040	RAMADUGU	रामाडुगु	రామడుగు	t
5041	36	682	5041	RAMAGUNDAM	रामगुंडम	రామగుండం	t
5042	36	508	5042	V. SAIDAPUR	वि. सैदापुर	వి.సైదాపూర్	t
5043	36	681	5043	SARANGAPUR	सारंगापुर	సారంగపూర్	t
5044	36	508	5044	SHANKARAPATNAM	शंकरपट्टनम	శంకరపట్నం	t
5045	36	683	5045	SIRCILLA	sircilla	సిరిసిల్ల	t
5046	36	682	5046	SRIRAMPUR	श्रीरामपुर	శ్రీ రాంపూర్	t
5047	36	682	5047	SULTHANABAD	सुलतानाबाद	సుల్తానాబాద్	t
5048	36	508	5048	THIMMAPUR (L.M.D.)	थिम्मापुर (एल.एम.डी.)	తిమ్మాపూర్(L.M.D)	t
5049	36	508	5049	VEENAVANKA	वीणावंका	వీణవంక	t
5050	36	681	5050	VELGATOOR	वेलगेटूर	వెల్గటూర్	t
5051	36	683	5051	VEMULAWADA	वेमुलावाड़ा	వేములవాడ	t
5052	36	683	5052	YELLAREDDIPET	YELLAREDDIPET	యెల్లరెడ్డి పేట్	t
5053	36	690	5053	ASWAPURAM	Aswapuram	అశ్వపురం	t
5054	36	690	5054	ASWARAOPETA	अश्वरावपेटा	అశ్వరావుపేట	t
5055	36	688	5055	BAYYARAM	बय्याराम	బయ్యారం	t
5056	36	690	5056	BHADRACHALAM	भद्राचलम	భద్రాచలం	t
5057	36	509	5057	BONAKAL	बोनकल	బోనకల్	t
5058	36	690	5058	BURGAMPAHAD	बर्गमपहाड़	బూర్గం పహాడ్	t
5059	36	690	5059	CHANDRUGONDA	चंद्रगोंडा	చంద్రుగోండ	t
5060	36	690	5060	CHERLA	चेर्ला	చెర్లా	t
5061	36	509	5061	CHINTHAKANI	चिंताकानि	చింతకాని	t
5062	28	745	5062	CHINTOOR	चिंतूर	\N	t
5063	36	690	5063	DAMMAPETA	दम्मापेटा	దమ్మపేట	t
5064	36	690	5064	DUMMUGUDEM	डुम्मुगुडेम	దుమ్ముగుడెం	t
5065	36	509	5065	ENKOOR	एनकूर	ఏనుకూరు	t
5066	36	688	5066	GARLA	गरला	గార్ల	t
5067	36	690	5067	GUNDALA	गुंडाला	గుండాల	t
5068	36	690	5068	JULURUPADU	जुलुरुपाडु	జూలూరుపాడు	t
5069	36	509	5069	KALLUR	कल्लूर	కల్లూరు	t
5070	36	509	5070	KAMEPALLY	कामपल्ली	కామేపల్లి	t
5071	36	509	5071	KHAMMAM (RURAL)	खम्मम (ग्रामीण)	ఖమ్మం రూరల్	t
5072	36	509	5072	KHAMMAM (URBAN)	खम्मम (शहरी)	ఖమ్మం అర్బన్	t
5073	36	509	5073	KONIJERLA	कोनिजेरला	కొణిజర్ల	t
5074	36	690	5074	KOTHAGUDEM	कोठागुडम	కొత్తగూడెం	t
5075	28	748	5075	KUKKUNUR	कुक्कुन्नूर	\N	t
5076	28	745	5076	KUNAVARAM	कुनावरम	\N	t
5077	36	509	5077	KUSUMANCHI	कुसुमंची	కూసుమంచి	t
5078	36	509	5078	MADHIRA	माधिरा	మధిర	t
5079	36	690	5079	MANUGUR	मनुगुर	మణుగూరు	t
5080	36	509	5080	MUDIGONDA	मुदिगोंडा	ముదిగొండ	t
5081	36	690	5081	MULAKALAPALLY	मुलकलापल्ली	ముల్కలపల్లి	t
5082	36	509	5082	NELAKONDAPALLY	नेलाकोंडापल्ली	నేలకొండపల్లి	t
5083	36	690	5083	PALWANCHA	पलवांचा	పాల్వంచ	t
5084	36	509	5084	PENUBALLY	पेनुबली	పెనుబల్లి	t
5085	36	690	5085	PINAPAKA	पिनापाका	పినపాక	t
5086	36	509	5086	SATHUPALLY	सैथुपल्ली	సత్తుపల్లి	t
5087	36	509	5087	SINGARENI	सिंगरेनी	సింగరేణి	t
5088	36	690	5088	TEKULAPALLY	तेकुलापल्ली	టేకులపల్లి	t
5089	36	509	5089	THALLADA	थल्लाडा	తల్లాడ	t
5090	36	509	5090	THIRUMALAYAPALEM	तिरुमलयपालेम	తిరుమలాయపాలెం	t
5091	28	745	5091	VARARAMACHANDRAPURAM	वररामचंद्रपुरम	\N	t
5092	28	748	5092	VELAIRPAD	वेलाइरपाद	\N	t
5093	36	509	5093	VEMSOOR	वेमसूर	వేంసూరు	t
5094	36	720	5094	VENKATAPURAM	Venkatapuram	వెంకటాపురం	t
5095	36	720	5095	WAZEED	वज़ीद	వాజేడు	t
5096	36	509	5096	WYRA	WYRA	వైరా	t
5097	36	690	5097	YELLANDU	YELLANDU	యెల్లందు	t
5098	36	509	5098	YERRUPALEM	येरुपालेम	ఎర్రుపాలెం	t
5099	28	749	5099	A.KONDURU	ए.कोंडुरु	\N	t
5100	28	748	5100	AGIRIPALLI	अगिरिपल्ली	\N	t
5101	28	510	5101	AVANIGADDA	अवनिगड्डा	\N	t
5102	28	510	5102	BANTUMILLI	बंटुमिली	\N	t
5103	28	510	5103	BAPULAPADU	बापुलापाडु	\N	t
5104	28	510	5104	CHALLAPALLI	चल्लापल्ली	\N	t
5105	28	749	5105	CHANDARLAPADU	चंद्रलापाडु	\N	t
5106	28	748	5106	CHATRAI	छत्राई	\N	t
5107	28	749	5107	G.KONDURU	जी.कोंडुरु	\N	t
5108	28	749	5108	GAMPALAGUDEM	गमपालगुडेम	\N	t
5109	28	510	5109	GANNAVARAM	Gannavaram	\N	t
5110	28	510	5110	GHANTASALA	घंतसाला	\N	t
5111	28	510	5111	GUDIVADA	गुड़ीवाड़ा	\N	t
5112	28	510	5112	GUDLAVALLERU	गुद्लावेल्लेरू	\N	t
5113	28	510	5113	GUDURU	गुडुरु	\N	t
5114	28	749	5114	IBRAHIMPATNAM	इब्राहिमपत्तनम	\N	t
5115	28	749	5115	JAGGAYYAPETA	जग्गय्यापेटा	\N	t
5116	28	748	5116	KAIKALUR	कैकलूर	\N	t
5117	28	748	5117	KALIDINDI	कालीदिंडी	\N	t
5118	28	749	5118	KANCHIKACHERLA	Kanchikacherla	\N	t
5119	28	510	5119	KANKIPADU	कनकीपदु	\N	t
5120	28	510	5120	KODURU	कोडुरू	\N	t
5121	28	510	5121	KRUTTIVENNU	कृतिवेणु	\N	t
5122	28	510	5122	MACHILIPATNAM	मछलीपट्टनम	\N	t
5123	28	748	5123	MANDAVALLI	मंडावली	\N	t
5124	28	510	5124	MOPIDEVI	मोपिडेवी	\N	t
5125	28	510	5125	MOVVA	MOVVA	\N	t
5126	28	748	5126	MUDINEPALLE	मुदिनेपल्ले	\N	t
5127	28	748	5127	MUSUNURU	मुसुनुरु	\N	t
5128	28	749	5128	MYLAVARAM	माइलावरम	\N	t
5129	28	510	5129	NAGAYALANKA	नागयालंका	\N	t
5130	28	749	5130	NANDIGAMA	नंदीगाम	\N	t
5131	28	510	5131	NANDIVADA	नंदीवाड़ा	\N	t
5132	28	748	5132	NUZVID	नुज्विद	\N	t
5133	28	510	5133	PAMARRU	पमारू	\N	t
5134	28	510	5134	PAMIDIMUKKALA	पमिडीमुक्काला	\N	t
5135	28	510	5135	PEDANA	पेडाना	\N	t
5136	28	510	5136	PEDAPARUPUDI	पेदापरुपुदी	\N	t
5137	28	510	5137	PENAMALURU	पेनामालुरू	\N	t
5138	28	749	5138	PENUGANCHIPROLU	पेनुगन्चिप्रोलू	\N	t
5139	28	749	5139	REDDIGUDEM	रेडीगुडेम	\N	t
5140	28	510	5140	THOTLAVALLURU	थोट्लावल्लुरु	\N	t
5141	28	749	5141	TIRUVURU	तिरुवुरु	\N	t
5142	28	510	5142	UNGUTURU	उंगुटुरू	\N	t
5143	28	749	5143	VATSAVAI	वत्सवई	\N	t
5144	28	749	5144	VEERULLAPADU	वीरुल्लापाडु	\N	t
5145	28	749	5145	VIJAYAWADA RURAL	विजयवाड़ा ग्रामीण	\N	t
5146	28	749	5146	VIJAYAWADA URBAN	विजयवाड़ा शहरी	\N	t
5147	28	749	5147	VISSANNAPET	विसन्नापेट	\N	t
5148	28	510	5148	VUYYURU	वुय्युरु	\N	t
5149	28	511	5149	ADONI	अदोनी	\N	t
5150	28	755	5150	ALLAGADDA	अल्लागड्डा	\N	t
5151	28	511	5151	ALUR	ALUR	\N	t
5152	28	511	5152	ASPARI	ASPARI	\N	t
5153	28	755	5153	ATMAKUR	आत्माकुर	\N	t
5154	28	755	5154	BANAGANAPALLE	बनगानपल्ले	\N	t
5155	28	755	5155	BANDI ATMAKUR	बंदी आत्माकुर	\N	t
5156	28	755	5156	BETHAMCHERLA	बेथमचेरला	\N	t
5157	28	511	5157	C.BELAGAL	सी.बेलागल	\N	t
5158	28	755	5158	CHAGALAMARRI	चागलामारि	\N	t
5159	28	511	5159	CHIPPAGIRI	छिपागिरी	\N	t
5160	28	511	5160	DEVANAKONDA	देवनकोंडा	\N	t
5161	28	755	5161	DHONE ALIAS DRONACHALAM	धोने उर्फ	\N	t
5162	28	755	5162	DORNIPADU	दोर्निपाडु	\N	t
5163	28	755	5163	GADIVEMULA	गदिवेमुला	\N	t
5164	28	511	5164	GONEGANDLA	गोनेगंडला	\N	t
5165	28	755	5165	GOSPADU	गोस्पाडु	\N	t
5166	28	511	5166	GUDUR	गुडूर	\N	t
5167	28	511	5167	HALAHARVI	हलाहरवी	\N	t
5168	28	511	5168	HOLAGUNDA	होलागुंडा	\N	t
5169	28	755	5169	JUPADU BUNGALOW	जुपाडू बंगला	\N	t
5170	28	511	5170	KALLUR	कल्लूर	\N	t
5171	28	511	5171	KODUMUR	कोडुमुर	\N	t
5172	28	755	5172	KOILAKUNTLA	कोइलाकुंटला	\N	t
5173	28	755	5173	KOLIMIGUNDLA	कोलिमीगुंडला	\N	t
5174	28	511	5174	KOSIGI	कोसिगी	\N	t
5175	28	755	5175	KOTHAPALLE	कोठापल्ले	\N	t
5176	28	511	5176	KOWTHALAM	कोथलम	\N	t
5177	28	511	5177	KRISHNAGIRI	कृष्णागिरी	\N	t
5178	28	511	5178	KURNOOL	कुरनूल	\N	t
5179	28	511	5179	MADDIKERA (EAST)	मद्दिकेरा (पूर्व)	\N	t
5180	28	755	5180	MAHANANDI	महानंदी	\N	t
5181	28	511	5181	MANTRALAYAM	Mantralayam	\N	t
5182	28	755	5182	MIDTHUR	मिडथुर	\N	t
5183	28	511	5183	NANDAVARAM	नंदवरम	\N	t
5184	28	755	5184	NANDIKOTKUR	नंदीकोटकुर	\N	t
5185	28	755	5185	NANDYAL	नांदयाल	\N	t
5186	28	511	5186	ORVAKAL	ओर्वाकल	\N	t
5187	28	755	5187	OWK	ठीक है	\N	t
5188	28	755	5188	PAGIDYALA	पगिडयाला	\N	t
5189	28	755	5189	PAMULAPADU	पामुलापाडु	\N	t
5190	28	755	5190	PANYAM	पन्यम	\N	t
5191	28	511	5191	PATTIKONDA	पट्टीकोंडा	\N	t
5192	28	755	5192	PEAPULLY	पीपली	\N	t
5193	28	511	5193	PEDDAKADABUR	पेद्दाकदाबुर	\N	t
5194	28	755	5194	RUDRAVARAM	रुद्रावरम	\N	t
5195	28	755	5195	SANJAMALA	संजमाला	\N	t
5196	28	755	5196	SIRIVEL	सिरिवेल	\N	t
5197	28	755	5197	SRISAILAM	श्रीशैलम	\N	t
5198	28	511	5198	TUGGALI	तुग्गली	\N	t
5199	28	755	5199	UYYALAWADA	उय्यलावाडा	\N	t
5200	28	511	5200	VELDURTHI	वेल्डुर्थी	\N	t
5201	28	755	5201	VELUGODU	वेलुगोडु	\N	t
5202	28	511	5202	YEMMIGANUR	येम्मिगनूर	\N	t
5203	36	694	5203	ACHAMPETA	अचम्पेटा	అచ్చం పేట	t
5204	36	512	5204	ADDAKAL	Addakal	అడ్డాకల్	t
5205	36	695	5205	IEEJA	IEEJA	ఐజ	t
5206	36	695	5206	ALAMPUR	आलमपुर	అలంపూర్	t
5207	36	518	5207	AMANGAL	अमंगल	అమంగల్	t
5208	36	694	5208	AMRABAD	अम्राबाद	అమ్రాబాద్	t
5209	36	693	5209	ATMAKUR	आत्माकुर	ఆత్మకూర్	t
5210	36	512	5210	BALANAGAR	बालानगर	బాలానగర్	t
5211	36	694	5211	BALMOOR	बालमूर	బల్మూర్	t
5212	36	512	5212	BHOOTHPUR	भूतपुर	బూత్పూర్	t
5213	36	694	5213	BIJINAPALLE	बिजिनापल्ले	బిజినేపల్లి	t
5214	36	698	5214	BOMRASPETA	बोमरसपेटा	బోంరాస్ పేట్	t
5215	36	512	5215	CHINNACHINTAKUNTA	चिन्नाचिंतकुंटा	చిన్నచింతకుంట	t
5216	36	721	5216	DAMARAGIDDA	दमरागिड्डा	దామర్ గిద్ద	t
5217	36	512	5217	DEVARAKADARA	देवराकादरा	దేవరకద్ర	t
5218	36	721	5218	DHANWADA	धनवाड़ा	దన్వాడ	t
5219	36	695	5219	DHARUR	धारुर	ధరూర్	t
5220	36	698	5220	DOULATABAD	दौलताबाद	దౌలతాబాద్	t
5221	36	518	5221	FAROOQNAGAR	शादनगर	ఫరూఖ్ నగర్	t
5222	36	695	5222	GADWAL	गढ़वाल	గద్వాల్	t
5223	36	693	5223	GHANPUR	घनपुर	ఘనపూర్	t
5224	36	695	5224	GHATTU	घट्टू	గట్టు	t
5225	36	693	5225	GOPALPETA	गोपालपेटा	గోపాల్ పేట	t
5226	36	512	5226	HANWADA	हानवाडा	హన్వాడ	t
5227	36	695	5227	ITIKYAL	इतिक्याल	ఇటిక్యాల	t
5228	36	512	5228	JADCHERLA	Jadcherla	జడ్చర్ల	t
5229	36	694	5229	KALWAKURTHY	कलवाकुरति	కల్వకుర్తి	t
5230	36	518	5230	KESHAMPETA	केशमपेटा	కేశంపేట	t
5231	36	694	5231	KODAIR	कोडेयर	కోడేరు	t
5232	36	698	5232	KODANGAL	कोडंगल	కోడంగల్	t
5233	36	512	5233	KOILKONDA	कोइलकोंडा	కోయిల్ కోండ	t
5234	36	694	5234	KOLLAPUR	कोल्लापूर	కొల్లాపూర్	t
5235	36	518	5235	KONDURG	कोंडुर्ग	కోందుర్గు	t
5236	36	721	5236	KOSGI	कोस्गी	కోస్గి	t
5237	36	693	5237	KOTHAKOTA	कोठाकोटा	కోత్తకోట	t
5238	36	518	5238	KOTHUR	कोथुर	కోత్తూర్	t
5239	36	694	5239	LINGAL	लिंगल	లింగాల్	t
5240	36	721	5240	MADDUR	मद्दूर	మద్దూర్	t
5241	36	518	5241	MADGUL	मैडगुल	మాడ్గుల	t
5242	36	721	5242	MAGANOOR	मगनूर	మాగనూరు	t
5243	36	512	5243	MAHBUBNAGAR RURAL	महबुबनगर ग्रामीण	మహబూబ్ నగర్ (రూరల్)	t
5244	36	721	5244	MAKTHAL	मकथल	మఖ్తల్	t
5245	36	695	5245	MALDAKAL	मालदाकल	మల్దాకల్	t
5246	36	695	5246	MANOPADU	मनोपाडु	మానోపాడు	t
5247	36	512	5247	MIDJIL	मिडजिल	మిడ్జిల్	t
5248	36	694	5248	NAGARKURNOOL	नगरकुरनूल	నాగర్ కర్నూల్	t
5249	36	721	5249	NARAYANPET	नारायणपेट	నారయణ పేట్	t
5250	36	721	5250	NARVA	नार्वा	నర్వ	t
5251	36	512	5251	NAWABPET	नवाबपेट	నవాబ్ పేట	t
5252	36	693	5252	PANGAL	पांगल	పన్ గల్	t
5253	36	693	5253	PEBBAIR	पेबैर	పెబ్బెర్	t
5254	36	694	5254	PEDDAKOTHAPALLE	पेद्दाकोथपल्ले	పెద్దకొత్తపల్లి	t
5255	36	693	5255	PEDDAMANDADI	पेद्दामंदाडी	పెద్ద మందడి	t
5256	36	694	5256	TADOOR	तदूर	తాడూరు	t
5257	36	518	5257	TALAKONDAPALLE	तालकोंडापल्ले	తలకోండపల్లి	t
5258	36	694	5258	TELKAPALLE	तेलकापल्ले	తెల్కపల్లి	t
5259	36	694	5259	THIMMAJIPETA	थिम्माजिपेटा	తిమ్మాజీపేట్	t
5260	36	694	5260	UPPUNUNTHALA	उप्पुनथला	ఉప్పునూతల	t
5261	36	721	5261	UTKOOR	उटकूर	ఉట్కురు	t
5262	36	694	5262	VANGOOR	वंगूर	వంగూరు	t
5263	36	693	5263	WEEPANGANDLA	Weepangandla	వీపన్ గండ్ల	t
5264	36	694	5264	VELDANDA	वेलडांडा	వేల్దండ	t
5265	36	695	5265	WADDEPALLE	वाडेपल्ले	వడ్డెపల్లి	t
5266	36	693	5266	WANAPARTHY	वानापर्थी	వనపర్తి	t
5267	36	513	5267	ALLADURG	अल्लादुर्ग	అల్లాదుర్గ్	t
5268	36	691	5268	ANDOLE	एन्डोल	ఆందోల్	t
5269	36	513	5269	CHEGUNTA	चेगुंटा	చేగుంట	t
5270	36	692	5270	CHINNAKODUR	चिन्नकोदुर	చిన్నకోడూర్	t
5271	36	692	5271	DOULTABAD	दौलताबाद	దౌల్తాబాద్	t
5272	36	692	5272	DUBBAK	डबक	దుబ్బాక	t
5273	36	692	5273	GAJWEL	गजवेल	గజ్వెల్	t
5274	36	691	5274	HATHNOORA	हथनूरा	హత్నూర	t
5275	36	692	5275	JAGDEVPUR	जगदेवपुर	జగదేవ్ పూర్	t
5276	36	691	5276	JHARASANGAM	झारसंगम	ఝరాసంఘం	t
5277	36	691	5277	JINNARAM	जिन्नाराम	జిన్నారం	t
5278	36	691	5278	KALHER	काल्हेर	కల్హేర్	t
5279	36	691	5279	KANGTI	कांगती	కంగ్టి	t
5280	36	691	5280	KOHIR	कोहिर	కోహిర్	t
5281	36	692	5281	KONDAPAK	कोंडापाक	కొండపాక	t
5282	36	691	5282	KONDAPUR	कोंडापुर	కొండాపూర్	t
5283	36	513	5283	KOWDIPALLI	कौडिपल्ली	కౌడిపల్లి	t
5284	36	513	5284	KULCHARAM	कुलचरम	కుల్చారం	t
5285	36	691	5285	MANOOR	मनूर	మనూర్	t
5286	36	513	5286	MEDAK	मेडक	మెదక్	t
5287	36	692	5287	MIRDODDI	मिरदोड्डी	మిర్ దొడ్డి	t
5288	36	692	5288	MULUG	मुलुग	ములుగు	t
5289	36	691	5289	MUNIPALLY	मुनिपल्ली	మునిపల్లి	t
5290	36	692	5290	NANGANOOR	नांगनूर	నంగునూరు	t
5291	36	691	5291	NARAYANKHED	नारायणखेड	నారాయణఖేడ్	t
5292	36	513	5292	NARSAPUR	नरसापुर	నర్సాపూర్	t
5293	36	691	5293	NYALKAL	न्यालकाल	న్యాల్ కల్	t
5294	36	513	5294	PAPANNAPET	पापन्नापेट	పాపన్నపేట్	t
5295	36	691	5295	PATANCHERU	Patancheru	పటాన్ చెరు	t
5296	36	691	5296	PULKAL	पुलकल	పుల్కల్	t
5297	36	691	5297	RAIKODE	रायकोड	రాయకోడ్	t
5298	36	513	5298	RAMAYAMPET	रामायमपेट	రామాయంపేట	t
5299	36	691	5299	RAMCHANDRAPURAM	रामचन्द्रपुरम	రామచంద్రాపురం	t
5300	36	513	5300	REGODE	REGODE	రేగోడు	t
5301	36	691	5301	SADASIVPET	Sadasivpet	సదాశివపేట్	t
5302	36	691	5302	SANGAREDDY	संगारेड्डी	సంగారెడ్డి	t
5303	36	513	5303	SHANKARAMPET[A]	शंकरमपेट[ए]	శంకరంపేట్ (ఎ)	t
5304	36	513	5304	SHANKARAMPET[R]	शंकरमपेट[आर]	శంకరంపేట(ఆర్)	t
5305	36	513	5305	SHIVAMPET	शिवमपेट	శివంపేట్	t
5306	36	692	5306	SIDDIPET RURAL	सिद्दीपेट ग्रामीण	సిద్దిపేట (రూరల్)	t
5307	36	513	5307	TEKMAL	टेकमल	టేక్మాల్	t
5308	36	692	5308	THOGUTA	थोगुटा	తొగుట	t
5309	36	513	5309	TUPRAN	टुप्रान	తూప్రాన్	t
5310	36	692	5310	WARGAL	वारगल	వర్గల్	t
5311	36	513	5311	YELDURTHY	येल्दुरथी	ఎల్దుర్తి	t
5312	36	691	5312	ZAHIRABAD	जहीराबाद	జహీరాబాద్	t
5313	36	697	5313	ALAIR	अलायर	ఆలేరు	t
5314	36	514	5314	ANUMULA	अनुमुला	అనుముల	t
5315	36	697	5315	ATMAKUR(M)	अत्माकुर(एम)	ఆత్మకూరు (M)	t
5316	36	696	5316	ATMAKUR(S)	अत्माकुर(एस)	ఆత్మకూరు (S)	t
5317	36	697	5317	Bhongir	भोंगीर	భువనగిరి	t
5318	36	697	5318	BIBINAGAR	बीबीनगर	బీబినగర్	t
5319	36	697	5319	BOMMALA RAMARAM	बोम्मला रामाराम	బొమ్మలరామారం	t
5320	36	514	5320	CHANDAMPET	चांदमपेट	చందంపేట	t
5321	36	514	5321	CHANDUR	चांदूर	చందూర్	t
5322	36	696	5322	CHILKUR	चिलकुर	చిలుకూరు	t
5397	28	515	5397	MARRIPADU	मर्रिपाडु	\N	t
5323	36	514	5323	CHINTHA PALLY	चिंता पल्ली	చింతపల్లి	t
5324	36	514	5324	CHITYALA	चिटियाला	చిట్యాల	t
5325	36	696	5325	CHIVVEMLA	चिव्वेमला	చివ్వేంల	t
5326	36	697	5326	CHOUTUPPAL	चौटुप्पल	చౌట్టుప్పల్	t
5327	36	514	5327	DAMERACHERLA	डेमरेचेरला	దామెరచర్ల	t
5328	36	514	5328	DEVARAKONDA	देवरकोंडा	దేవరకొండ	t
5329	36	696	5329	GARIDE PALLY	गरिदे पल्ली	గరిడేపల్లి	t
5330	36	697	5330	GUNDALA	गुंडाला	గుండాల	t
5331	36	514	5331	GUNDLAPALLY (DINDI)	गुंडलापल्ली (दिंडी)	గుండ్లపల్లి	t
5332	36	514	5332	GURRAMPODE	गुर्रमपोडे	గుర్రంపూడ్	t
5333	36	696	5333	HUZURNAGAR	हुजूरनगर	హుజుర్ నగర్	t
5334	36	696	5334	JAJI REDDI GUDEM (ARVAPALLY)	जजी रेड्डी गुडेम (अरवापल्ली)	జాజిరెడ్డిగూడెం	t
5335	36	514	5335	KANAGAL	कनागल	కనగల్	t
5336	36	514	5336	KATTANGOOR	कट्टनगूर	కట్టంగూర్	t
5337	36	514	5337	KETHE PALLY	केथे पल्ली	కేతేపల్లి	t
5338	36	696	5338	KODAD	कोडाद	కోదాడ్	t
5339	36	697	5339	THURKAPALLY	थुरकापल्ली	తుర్కపల్లి	t
5340	36	514	5340	MARRIGUDA	मैरीगुडा	మర్రిగూడ	t
5341	36	696	5341	MATTAM PALLY	मैटम पल्ली	మట్టంపల్లి	t
5342	36	696	5342	MELLA CHERVU	मेला चेरवु	మేళ్ళచెరువు	t
5343	36	514	5343	MIRYALAGUDA	मिर्यालागुदा	మిర్యాలగూడ	t
5344	36	696	5344	MOTHEY	मोथी	మోతె	t
5345	36	697	5345	MOTHKUR	मोथकुर	మోతుకూరు	t
5346	36	696	5346	MUNAGALA	मुनागला	మునగాల	t
5347	36	514	5347	MUNUGODE	मुनुगोडे	మునుగోడు	t
5348	36	696	5348	NADIGUDEM	नादिगुडेम	నడిగూడెం	t
5349	36	514	5349	NAKREKAL	नकरेकल	నకిరేకల్	t
5350	36	514	5350	NALGONDA	नलगोंडा	నల్లగొండ	t
5351	36	514	5351	NAMPALLY	नामपल्ली	నాంపల్లి	t
5352	36	697	5352	NARAYANAPUR	नारायणपुर	నారాయణపూర్	t
5353	36	514	5353	NARKETPALLY	नरकटपल्ली	నార్కెట్ పల్లి	t
5354	36	696	5354	NEREDUCHERLA	नेरेडुचेरला	నేరేడ్ చర్ల	t
5355	36	514	5355	NIDAMANOOR	निदामनूर	నిడమనూరు	t
5356	36	696	5356	NUTHANKAL	नथांकल	నూతనకల్లు	t
5357	36	514	5357	PEDDA ADISERLAPALLY	पेद्दा अदिसरलापल्ली	పెద్ద అడిశర్లపల్లి	t
5358	36	514	5358	PEDDAVOORA	पेद्दावूरा	పెద్దవూర	t
5359	36	696	5359	PENPAHAD	पेनपहाड़	పెన్ పహాడ్	t
5360	36	697	5360	B.POCHAMPALLY	बी.पोचमपल्ली	బి.పోచంపల్లి	t
5361	36	697	5361	RAJAPET	राजापेट	రాజాపేట	t
5362	36	697	5362	RAMANNAPETA	रमन्नापेटा	రామన్నపేట	t
5363	36	514	5363	SHALI GOURARAM	शाली गौराराम	శాలిగౌరారం	t
5364	36	696	5364	SURYAPET	सूर्यापेट	సూర్యాపేట	t
5365	36	514	5365	THIPPARTHI	थिप्पार्थी	తిప్పర్తి	t
5366	36	696	5366	THIRUMALAGIRI	तिरुमलागिरि	తిరుమలగిరి	t
5367	36	514	5367	TRIPURARAM	त्रिपुराम्	త్రిపురారం	t
5368	36	696	5368	THUNGATHURTHI	थुंगथुर्थी	తుంగతుర్తి	t
5369	36	697	5369	VALIGONDA	वैलीगोंडा	వలిగొండ	t
5370	36	514	5370	VEMULA PALLY	वेमुला पल्ली	వేములపల్లి	t
5371	36	697	5371	YADAGIRIGUTTA	यादगिरिगुट्टा	యాదగిరి గుట్ట	t
5372	28	515	5372	ALLUR	ALLUR	\N	t
5373	28	515	5373	ANANTHASAGARAM	अनंतसागरम	\N	t
5374	28	515	5374	ANUMASAMUDRAMPETA	अनुमासमुद्रमपेटा	\N	t
5375	28	515	5375	ATMAKUR	आत्माकुर	\N	t
5376	28	752	5376	BALAYAPALLE	बलायपल्ले	\N	t
5377	28	515	5377	BOGOLE	बोगोल	\N	t
5378	28	515	5378	BUTCHIREDDIPALEM	कसाईरेड्डीपालेम	\N	t
5379	28	515	5379	CHEJERLA	चेजेर्ला	\N	t
5380	28	752	5380	CHILLAKUR	चिल्लाकुर	\N	t
5381	28	752	5381	CHITTAMUR	चित्तूर	\N	t
5382	28	515	5382	DAGADARTHI	दगादरथी	\N	t
5383	28	752	5383	DAKKILI	दक्किली	\N	t
5384	28	752	5384	DORAVARISATRAM	दोरावरिसत्रम	\N	t
5385	28	515	5385	DUTTALUR	दत्तलूर	\N	t
5386	28	752	5386	GUDUR	गुडूर	\N	t
5387	28	515	5387	INDUKURPET	इंदुकुरपेट	\N	t
5388	28	515	5388	JALADANKI	जलाडंकी	\N	t
5389	28	515	5389	KALIGIRI	कालीगिरी	\N	t
5390	28	515	5390	KALUVOYA	कलुवोया	\N	t
5391	28	515	5391	KAVALI	कवाली	\N	t
5392	28	515	5392	KODAVALUR	कोडावलूर	\N	t
5393	28	515	5393	KONDAPURAM	कोंडापुरम	\N	t
5394	28	752	5394	KOTA	कोटा	\N	t
5395	28	515	5395	KOVUR	कोवूर	\N	t
5396	28	515	5396	MANUBOLU	मनुबोलू	\N	t
5398	28	515	5398	MUTHUKUR	मुथुकुर	\N	t
5399	28	752	5399	NAIDUPETA	नायडूपेटा	\N	t
5400	28	515	5400	NELLORE RURAL	नेल्लोर ग्रामीण	\N	t
5401	28	752	5401	OZILI	ओज़िली	\N	t
5402	28	752	5402	PELLAKUR	पेल्लाकुर	\N	t
5403	28	515	5403	PODALAKUR	पोडालाकुर	\N	t
5404	28	515	5404	RAPUR	RAPUR	\N	t
5405	28	515	5405	SANGAM	संगम	\N	t
5406	28	515	5406	SEETHARAMAPURAM	सीतरामपुरम	\N	t
5407	28	752	5407	SULLURPETA	सुल्लुरपेटा	\N	t
5408	28	515	5408	SYDAPURAM	सैयदापुरम	\N	t
5409	28	752	5409	TADA	टाडा	\N	t
5410	28	515	5410	THOTAPALLIGUDUR	Thotapalligudur	\N	t
5411	28	515	5411	UDAYAGIRI	उदयगिरि	\N	t
5412	28	752	5412	VAKADU	वकादु	\N	t
5413	28	515	5413	VARIKUNTAPADU	वारिकुंटापाडु	\N	t
5414	28	515	5414	VENKATACHALAM	वेंकटचलम	\N	t
5415	28	752	5415	VENKATAGIRI	वेंकटगिरी	\N	t
5416	28	515	5416	VIDAVALUR	विदावलूर	\N	t
5417	28	515	5417	VINJAMUR	विंजमुर	\N	t
5418	36	516	5418	ARMUR	कवच	ఆర్మూర్	t
5419	36	516	5419	BALKONDA	बालकोंडा	బాల్కోండ	t
5420	36	685	5420	BANSWADA	बांसवाड़ा	బాన్సువాడ	t
5421	36	516	5421	BHEEMGAL	भीमगल	భీంగల్	t
5422	36	685	5422	BHIKNUR	भिकनूर	బిక్నూర్	t
5423	36	685	5423	BICHKUNDA	बिछकुंडा	బిచ్కుంద	t
5424	36	685	5424	BIRKOOR	बिरकूर	బీర్కూర్	t
5425	36	516	5425	BODHAN	बोधन	బోధన్	t
5426	36	516	5426	DHARPALLE	धारपल्ली	ధర్ పల్లి	t
5427	36	516	5427	DICHPALLE	डिचपैले	డిచ్ పల్లి	t
5428	36	685	5428	DOMAKONDA	डोमकोंडा	దోమకొండ	t
5429	36	685	5429	GANDHARI	गांधारी	గాందారి	t
5430	36	516	5430	JAKRANPALLE	जक्रानपल्ले	జక్రాన్ పల్లి	t
5431	36	685	5431	JUKKAL	जुक्कल	జుక్కల్	t
5432	36	685	5432	KAMAREDDY	कामारेड्डी	కామారెడ్డి	t
5433	36	516	5433	KAMMARAPALLE	कम्मारापल्ली	కమ్మర్ పల్లి	t
5434	36	516	5434	KOTGIRI	कोटगिरि	కోటగిరి	t
5435	36	685	5435	LINGAMPET	लिंगमपेट	లింగంపేట్	t
5436	36	685	5436	MACHAREDDY	मैकरेड्डी	మాచారెడ్డి	t
5437	36	685	5437	MADNUR	मदनूर	మద్నూర్	t
5438	36	516	5438	MAKLOOR	मकलूर	మక్లూర్	t
5439	36	516	5439	MORTAD	मोर्ताड	మోర్తాడ్	t
5440	36	685	5440	NAGIREDDYPET	नागिरेड्डीपेट	నాగిరెడ్డిపెట్	t
5441	36	516	5441	NANDIPET	नंदीपेट	నందిపేట్	t
5442	36	516	5442	NAVIPET	नाविपेट	నవీపేట్	t
5443	36	516	5443	NIZAMABAD RURAL	निज़ामाबाद ग्रामीण	నిజామాబాదు రూరల్	t
5444	36	685	5444	NIZAMSAGAR	निज़ामसागर	నిజాంసాగర్	t
5445	36	685	5445	PITLAM	पीतलम	పిట్లం	t
5446	36	516	5446	RENJAL	रेन्जाल	రేంజల్	t
5447	36	685	5447	SADASIVANAGAR	सदाशिवनगर	సదాశివ్ నగర్	t
5448	36	516	5448	SIRKONDA	सिरकोंडा	సిరికోండ	t
5449	36	685	5449	TADWAI	ताड़वई	తాడ్వాయి	t
5450	36	516	5450	VARNI	वर्णी	వర్ని	t
5451	36	516	5451	VELPUR	वेलपुर	వేల్పూర్	t
5452	36	516	5452	YEDAPALLE	येडापल्ले	ఎడపల్లి	t
5453	36	685	5453	YELLAREDDY	येल्लारेड्डी	ఎల్లారెడ్డి	t
5454	28	750	5454	ADDANKI	Addanki	\N	t
5455	28	517	5455	ARDHAVEEDU	अर्धविदु	\N	t
5456	28	750	5456	BALLIKURAVA	बल्लीकुरवा	\N	t
5457	28	517	5457	BESTAVARIPETA	बेस्टवेरिपेटा	\N	t
5458	28	517	5458	CHANDRA SEKHARA PURAM	चन्द्र शेखर पुरम	\N	t
5459	28	517	5459	CHIMAKURTHI	चिमाकुर्थी	\N	t
5460	28	750	5460	CHINAGANJAM	चिनगंजम	\N	t
5461	28	750	5461	CHIRALA	चिराला	\N	t
5462	28	517	5462	CUMBUM	कम्बम	\N	t
5463	28	517	5463	DARSI	दरसी	\N	t
5464	28	517	5464	DONAKONDA	डोनाकोंडा	\N	t
5465	28	517	5465	DORNALA	डोरनाला	\N	t
5466	28	517	5466	GIDDALURU	गिद्दलुरू	\N	t
5467	28	515	5467	GUDLURU	गुडलुरू	\N	t
5468	28	517	5468	HANUMANTHUNI PADU	हनुमंथुनि पाडु	\N	t
5469	28	750	5469	INKOLLU	इंकोलू	\N	t
5470	28	750	5470	JANAKAVARAM PONGULURU	जनकवरम पोंगुलुरु	\N	t
5471	28	515	5471	KANDUKUR	कन्दुकुर	\N	t
5472	28	517	5472	KANIGIRI	कनिगिरि	\N	t
5473	28	750	5473	KARAMCHEDU	कारम्चेडू	\N	t
5474	28	517	5474	KOMAROLU	कोमारोलू	\N	t
5475	28	517	5475	KONAKANAMITTLA	कोनकानामित्तला	\N	t
5476	28	517	5476	KONDAPI	कोंडापी	\N	t
5477	28	750	5477	KORISAPADU	कोरीसापाडु	\N	t
5478	28	517	5478	KOTHA PATNAM	कोठापट्नम	\N	t
5479	28	517	5479	KURICHEDU	कुरिचेदु	\N	t
5480	28	515	5480	LINGASAMUDRAM	लिंगसमुद्रम	\N	t
5481	28	517	5481	MADDIPADU	मद्दीपाडु	\N	t
5482	28	517	5482	MARKAPUR	मरकापुर	\N	t
5483	28	517	5483	MARRIPUDI	मर्रिपुडी	\N	t
5484	28	750	5484	MARTUR	मार्टुर	\N	t
5485	28	517	5485	MUNDLAMURU	मुंडलामुरु	\N	t
5486	28	517	5486	NAGULUPPALA PADU	नागुलुप्पला पाडु	\N	t
5487	28	517	5487	ONGOLE	ओंगोल	\N	t
5488	28	517	5488	PAMUR	पामूर	\N	t
5489	28	750	5489	PARCHUR	परचुर	\N	t
5490	28	517	5490	PEDA ARAVEEDU	पेडा अरविदु	\N	t
5491	28	517	5491	PEDACHERLO PALLE	पेडाचेरलो पाले	\N	t
5492	28	517	5492	PODILI	पोडिली	\N	t
5493	28	517	5493	PONNALURU	पोन्नलुरू	\N	t
5494	28	517	5494	PULLALACHERUVU	पुलालाचेरुवु	\N	t
5495	28	517	5495	RACHERLA	राचेरला	\N	t
5496	28	750	5496	SANTHAMAGULURU	संथामागुलुरु	\N	t
5497	28	517	5497	SANTHANUTHALA PADU	संथनुथला पाडु	\N	t
5498	28	517	5498	SINGARAYAKONDA	सिंगरायकोंडा	\N	t
5499	28	517	5499	TANGUTUR	तंगुतुर	\N	t
5500	28	517	5500	TARLUPADU	तारलुपाडु	\N	t
5501	28	517	5501	TALLUR	तल्लूर	\N	t
5502	28	517	5502	TRIPURANTHAKAM	त्रिपुरान्थम	\N	t
5503	28	515	5503	ULAVAPADU	उलवापाडु	\N	t
5504	28	517	5504	VELIGANDLA	वेलिगंडला	\N	t
5505	28	750	5505	VETAPALEM	वेतापलेम	\N	t
5506	28	515	5506	VOLETIVARI PALEM	वोलेटिवारी पालेम	\N	t
5507	28	750	5507	YDDANA PUDI	यद्दना पुडी	\N	t
5508	28	517	5508	YERRAGONDAPALEM	येरागोंडापलेम	\N	t
5509	28	517	5509	ZARUGUMILLI	ज़रुगुमिली	\N	t
5510	36	698	5510	BANTWARAM	बंटवाराम	బంట్వారం	t
5511	36	698	5511	BASHEERABAD	बशीराबाद	బషీరాబాద్	t
5512	36	518	5512	CHEVELLA	शेवेल्ला	చేవెళ్ళ	t
5513	36	698	5513	DHARUR	धारुर	ధరూర్	t
5514	36	698	5514	DOMA	डोमा	దోమ	t
5515	36	512	5515	GANDEED	गांडीड	గండీడ్	t
5516	36	700	5516	GHATKESAR	Ghatkesar	ఘట్కేసర్	t
5517	36	518	5517	HAYATHNAGAR	हयातनगर	హయత్ నగర్	t
5518	36	518	5518	IBRAHIMPATNAM	इब्राहिमपत्तनम	ఇబ్రహీంపట్నం	t
5519	36	518	5519	KANDUKUR	कन्दुकुर	కందుకూరు	t
5520	36	700	5520	KEESARA	कीसरा	కీసర	t
5521	36	698	5521	KULKACHARLA	कुलकचर्ला	కుల్కచర్ల	t
5522	36	518	5522	MAHESHWARAM	महेश्वरम	మహేశ్వరం	t
5523	36	518	5523	MANCHAL	मनचल	మంచాల్	t
5524	36	698	5524	MARPALLY	मार्पल्ली	మర్పల్లి	t
5525	36	700	5525	MEDCHAL	मेडचाल	మేడ్చల్	t
5526	36	518	5526	MOINABAD	मोइनाबाद	మోయినా బాద్	t
5527	36	698	5527	MOMINPET	मोमिनपेट	మోమిన్ పేట్	t
5528	36	698	5528	NAWABPET	नवाबपेट	నవాబ్ పేట్	t
5529	36	698	5529	PARGI	पारगी	పరిగి	t
5530	36	698	5530	PEDDEMUL	पेडेमुल	పెద్దముల్	t
5531	36	698	5531	PUDUR	पुदुर	పూడూర్	t
5532	36	700	5532	QUTHBULLAPUR	कुथबुल्लापुर	ఖుతుబుల్లాపూర్	t
5533	36	518	5533	RAJENDRANAGAR	राजेंद्रनगर	రాజేంద్ర నగర్	t
5534	36	518	5534	SAROORNAGAR	सरूरनगर	సరూర్ నగర్	t
5535	36	518	5535	SHABAD	शबद	షాబాద్	t
5536	36	700	5536	SHAMIRPET	शमिर्पेट	షామీర్ పేట్	t
5537	36	518	5537	SHAMSHABAD	शमशाबाद	శంషాబాద్	t
5538	36	518	5538	SHANKARPALLY	शंकरपल्ली	శంకర్ పల్లి	t
5539	36	698	5539	TANDUR	तंदूर	తాండూర్	t
5540	36	698	5540	VIKARABAD	विकाराबाद	వికారాబాద్	t
5541	36	518	5541	YACHARAM	याचाराम	యాచారం	t
5542	36	698	5542	YALAL	यालाल	యాలాల్	t
5543	28	519	5543	AMADALAVALASA	अमुदलवलासा	\N	t
5544	28	743	5544	BHAMINI	भामिनी	\N	t
5545	28	519	5545	BURJA	बुर्जा	\N	t
5546	28	519	5546	ETCHERLA	ETCHERLA	\N	t
5547	28	519	5547	GANGUVARISIGADAM	गंगुवारिसिगदम	\N	t
5548	28	519	5548	GARA	गारा	\N	t
5549	28	519	5549	HIRAMANDALAM	हीरमंडलम	\N	t
5550	28	519	5550	ICHAPURAM	इच्छापुरम	\N	t
5551	28	519	5551	JALUMURU	जालुमुरू	\N	t
5552	28	519	5552	KANCHILI	कांचिली	\N	t
5553	28	519	5553	KAVITI	कविता	\N	t
5554	28	519	5554	KOTABOMMILI	कोटाबोम्मिली	\N	t
5555	28	519	5555	KOTTURU	कोट्टूरू	\N	t
5556	28	519	5556	L.N PETA	एल.एन पेटा	\N	t
5557	28	519	5557	LAVERU	लावेरू	\N	t
5558	28	519	5558	MANDASA	मंदासा	\N	t
5559	28	519	5559	MELIAPUTTI	मेलियापुट्टी	\N	t
5560	28	519	5560	NANDIGAM	नंदीगाम	\N	t
5561	28	519	5561	NARASANNAPETA	नरसन्नापेटा	\N	t
5562	28	743	5562	PALAKONDA	पालकोंडा	\N	t
5563	28	519	5563	PALASA	पलासा	\N	t
5564	28	519	5564	PATHAPATNAM	Pathapatnam	\N	t
5565	28	519	5565	POLAKI	पोलाकी	\N	t
5566	28	519	5566	PONDURU	पांडुरु	\N	t
5567	28	521	5567	RAJAM	राजम	\N	t
5568	28	519	5568	RANASTALAM	रणस्तलम	\N	t
5569	28	521	5569	REGIDI AMADALAVALASA	रेजीडी अमादलवलासा	\N	t
5570	28	519	5570	SANTHABOMMALI	संथाबोम्मली	\N	t
5571	28	521	5571	SANTHAKAVATI	सांथाकवटी	\N	t
5572	28	519	5572	SARAVAKOTA	सारावाकोटा	\N	t
5573	28	519	5573	SARUBUJJILI	सरुबुज्जिली	\N	t
5574	28	743	5574	SEETHAMPETA	सीथमपेटा	\N	t
5575	28	519	5575	SOMPETA	सोम्पेता	\N	t
5576	28	519	5576	SRIKAKULAM	श्रीकाकुलम	\N	t
5577	28	519	5577	TEKKALI	तेक्कली	\N	t
5578	28	519	5578	VAJRAPUKOTTURU	वज्रपुकोटुरु	\N	t
5579	28	521	5579	VANGARA	वंगारा	\N	t
5580	28	743	5580	VEERAGHATTAM	वीरघट्टम	\N	t
5581	28	744	5581	ACHUTAPURAM	Atchutapuram	\N	t
5582	28	744	5582	ANAKAPALLE	अनकापल्ली	\N	t
5583	28	520	5583	ANANDAPURAM	Anandapuram	\N	t
5584	28	745	5584	ANANTHAGIRI	Ananthagiri	\N	t
5585	28	745	5585	ARAKU VALLEY	अराकू घाटी	\N	t
5586	28	520	5586	BHEEMUNIPATNAM	भीमुनिपट्नम	\N	t
5587	28	744	5587	BUTCHAYYAPETA	बुचय्यापेटा	\N	t
5588	28	744	5588	CHEEDIKADA	चीडिकाडा	\N	t
5589	28	745	5589	CHINTAPALLE	चिंतापल्ले	\N	t
5590	28	744	5590	CHODAVARAM	चोदावरम	\N	t
5591	28	744	5591	DEVARAPALLE	देवरापल्ली	\N	t
5592	28	745	5592	DUMBRIGUDA	डुम्ब्रीगुडा	\N	t
5593	28	745	5593	G.MADUGULA	जी.मदुगुला	\N	t
5594	28	520	5594	GAJUWAKA	गजुवाका	\N	t
5595	28	744	5595	GOLUGONDA	गोलुगोंडा	\N	t
5596	28	745	5596	GUDEM KOTHA VEEDHI	गुडेम कोठा विधि	\N	t
5597	28	745	5597	HUKUMPETA	हुकुमपेटा	\N	t
5598	28	744	5598	K.KOTAPADU	के.कोटपाडु	\N	t
5599	28	744	5599	KASIMKOTA	कासिमकोटा	\N	t
5600	28	744	5600	KOTAURATLA	कोटौराटला	\N	t
5601	28	745	5601	KOYYURU	कोय्युरू	\N	t
5602	28	744	5602	MADUGULA	मदुगुला	\N	t
5603	28	744	5603	MAKAVARAPALEM	मकावरपालेम	\N	t
5604	28	744	5604	MUNAGAPAKA	मुनागापाका	\N	t
5605	28	745	5605	MUNCHINGI PUTTU	मुन्चिंगी पुट्टू	\N	t
5606	28	744	5606	NAKKAPALLE	नक्कापल्ले	\N	t
5607	28	744	5607	NARSIPATNAM	Narsipatnam	\N	t
5608	28	744	5608	NATHAVARAM	नाथावरम	\N	t
5609	28	745	5609	PADERU	पडेरू	\N	t
5610	28	520	5610	PADMANABHAM	Padmanabham	\N	t
5611	28	744	5611	PARAVADA	परावदा	\N	t
5612	28	744	5612	PAYAKARAOPETA	Payakaraopeta	\N	t
5613	28	745	5613	PEDA BAYALU	पेडा बयालू	\N	t
5614	28	520	5614	PEDAGANTYADA	पेदागन्त्यदा	\N	t
5615	28	520	5615	PENDURTHI	पेंडुर्थी	\N	t
5616	28	744	5616	RAMBILLI	रामबिल्ली	\N	t
5617	28	744	5617	RAVIKAMATHAM	रविकमथम	\N	t
5618	28	744	5618	ROLUGUNTA	रोलुगुंटा	\N	t
5619	28	744	5619	S.RAYAVARAM	एस.रायवरम	\N	t
5620	28	744	5620	SABBAVARAM	सब्बावरम	\N	t
5621	28	520	5621	VISAKHAPATNAM(RURAL)	विशाखापत्तनम (ग्रामीण)	\N	t
5622	28	744	5622	YELAMANCHILI	येलमंचिली	\N	t
5623	28	521	5623	BADANGI	बदंगी	\N	t
5624	28	743	5624	BALIJIPETA	बालिजिपेटा	\N	t
5625	28	521	5625	BHOGHAPURAM	भोगापुरम	\N	t
5626	28	521	5626	BOBBILI	बोब्बिली	\N	t
5627	28	521	5627	BONDAPALLE	बॉन्डापल्ले	\N	t
5628	28	521	5628	CHEEPURUPALLE	चीपुरपल्ले	\N	t
5629	28	521	5629	DATTIRAJERU	दत्तिरजेरू	\N	t
5630	28	521	5630	DENKADA	डेनकाडा	\N	t
5631	28	521	5631	GAJAPATHINAGARAM	गजपतिनगरम	\N	t
5632	28	521	5632	GANTYADA	गंटयाडा	\N	t
5633	28	521	5633	GARIVIDI	गरिविदि	\N	t
5634	28	743	5634	GARUGUBILLI	गरुगुबिली	\N	t
5635	28	743	5635	GUMMALAKSHMIPURAM	गुम्मालक्ष्मीपुरम	\N	t
5636	28	521	5636	GURLA	गुरला	\N	t
5637	28	521	5637	JAMI	जामी	\N	t
5638	28	743	5638	JIYYAMMAVALASA	जियाम्मावलासा	\N	t
5639	28	743	5639	KOMARADA	कोमरदा	\N	t
5640	28	521	5640	KOTHAVALASA	कोठावलसा	\N	t
5641	28	743	5641	KURUPAM	कुरुपम	\N	t
5642	28	521	5642	LAKKAVARAPUKOTA	लक्कवारापुकोटा	\N	t
5643	28	743	5643	MAKKUVA	मक्कुवा	\N	t
5644	28	521	5644	MENTADA	मेंटाडा	\N	t
5645	28	521	5645	MERAKAMUDIDAM	मेराकामुदिदाम	\N	t
5646	28	521	5646	NELLIMARLA	नेल्लीमर्ला	\N	t
5647	28	743	5647	PACHIPENTA	पचीपेंटा	\N	t
5648	28	743	5648	PARVATHIPURAM	पार्वतीपुरम	\N	t
5649	28	521	5649	PUSAPATIREGA	पुसापतिरेगा	\N	t
5650	28	521	5650	RAMABHADRAPURAM	रामभद्रपुरम	\N	t
5651	28	743	5651	SALUR	सलूर	\N	t
7437	8	97	7437	BASWA	बसवा	\N	t
5652	28	743	5652	SEETHANAGARAM	सीतानगरम	\N	t
5653	28	521	5653	SRUNGAVARAPUKOTA	श्रुंगावरपुकोटा	\N	t
5654	28	521	5654	THERLAM	थेरलम	\N	t
5655	28	521	5655	VEPADA	वेपाडा	\N	t
5656	28	521	5656	VIZIANAGARAM	विजयनगरम	\N	t
5657	36	686	5657	ATMAKUR	आत्माकुर	ఆత్మాకూర్	t
5658	36	689	5658	BACHANNAPETA	बचन्नापेटा	బచ్చన్న పేట	t
5659	36	687	5659	BHUPALPALLE	भूपालपल्ली	భూపాల పల్లి	t
5660	36	522	5660	CHENNARAOPET	चेन्नराओपेट	చెన్నారావుపేట	t
5661	36	692	5661	CHERIYAL	चेरियाल	చేర్యాల	t
5662	36	687	5662	CHITYAL	चित्याल	చిట్యాల	t
5663	36	689	5663	DEVARUPPULA	देवरुप्पुला	దేవరుప్పుల	t
5664	36	686	5664	DHARMASAGAR	धर्मसागर	ధర్మసాగర్	t
5665	36	688	5665	DORNAKAL	दोर्नाकल	డోర్నకల్	t
5666	36	522	5666	DUGGONDI	डुगगोंडी	దుగ్గొండి	t
5667	36	720	5667	ETURNAGARAM	इटुनगरम	ఏటూర్ నాగారం	t
5668	36	522	5668	GEESUGONDA	गीसुगोंडा	గీసుగొండ	t
5669	36	687	5669	GHANAPUR (MULUG)	घनापुर (मुलुग)	ఘనపూర్ (ములుగు)	t
5670	36	689	5670	GHANPUR(STATION)	घनपुर(स्टेशन)	ఘన్ పూర్ (స్టేషన్)	t
5671	36	720	5671	GOVINDARAOPET	गोविंदरावपेट	గోవిందరావుపేట	t
5672	36	688	5672	GUDUR	गुडूर	గూడూర్	t
5673	36	686	5673	HANAMKONDA	Hanamkonda	హన్మకొండ	t
5674	36	686	5674	HASANPARTHY	हसनपर्थी	హసన్ పర్తి	t
5675	36	689	5675	JANGAON	जनगांव	జనగాం	t
5676	36	688	5676	KESAMUDRAM	केसमुद्रम	కేసముద్రం	t
5677	36	522	5677	KHANAPUR	खानपुर	ఖానాపూర్	t
5678	36	689	5678	KODAKANDLA	कोड़ाकांडला	కోడకండ్ల	t
5679	36	688	5679	KOTHAGUDEM	कोठागुडम	కొత్తగూడ	t
5680	36	688	5680	KURAVI	कुरावी	కురవి	t
5681	36	689	5681	LINGALAGHANPUR	लिंगलाघनपुर	లింగాల ఘనపూర్	t
5682	36	692	5682	MADDUR	मद्दूर	మద్దూరు	t
5683	36	688	5683	MAHBUBABAD	महबुबाबाद	మహబూబాబాద్	t
5684	36	720	5684	MANGAPET	मंगपेट	మంగపేట	t
5685	36	688	5685	MARIPEDA	मारिपेडा	మరిపెడ	t
5686	36	687	5686	MOGULLAPALLE	मोगुल्लापल्ले	మొగుళ్ళ పల్లి	t
5687	36	720	5687	MULUG	मुलुग	ములుగు	t
5688	36	522	5688	NALLA BELLI	नल्ला बेली	నల్లబెల్లి	t
5689	36	688	5689	NALLIKUDUR	नल्लीकुदुर	నెల్లికుదురు	t
5690	36	689	5690	NARMETTA	नरमेटा	నర్మెట్ట	t
5691	36	522	5691	NARSAMPET	Narsampet	నర్సంపేట	t
5692	36	688	5692	NARSIMHULAPET	नरसिम्हुलापेट	నర్సింహులపేట	t
5693	36	522	5693	NEKKONDA	नेक्कोंडा	నెక్కొండ	t
5694	36	689	5694	PALAKURTHI	पालकुर्थी	పాలకుర్తి	t
5695	36	686	5695	PARKAL	पार्कल	పర్కాల	t
5696	36	522	5696	PARVATHAGIRI	पर्वतगिरि	పర్వతగిరి	t
5697	36	689	5697	RAGHUNATHPALLE	राघुनाथपल्ले	రఘునాథ పల్లి	t
5698	36	522	5698	RAIPARTHY	रायपर्थी	రాయపర్తి	t
5699	36	687	5699	REGONDA	रेगोंडा	రేగొండ	t
5700	36	522	5700	SANGEM	संगेम	సంగెం	t
5701	36	686	5701	Shayampet	श्यामपेट	శాయంపేట్	t
5702	36	720	5702	TADVAI	ताड़वई	తాడ్వాయి (సమ్మక్క సారక్క)	t
5703	36	688	5703	THORRUR	थोरूर	తొర్రూర్	t
5704	36	720	5704	VENKATAPUR	वेंकटपुर	వెంకటాపూర్	t
5705	36	522	5705	WARDHANNA PET	वर्धन्ना पीईटी	వర్దన్నపేట	t
5706	36	689	5706	ZAFFERGADH	जफरगढ़	జాఫర్	t
5707	28	523	5707	ACHANTA	अचंता	\N	t
5708	28	523	5708	AKIVIDU	अकिविडु	\N	t
5709	28	523	5709	ATTILI	अत्तिली	\N	t
5710	28	748	5710	BHIMADOLE	भीमाडोल	\N	t
5711	28	523	5711	BHIMAVARAM	भीमावरम	\N	t
5712	28	748	5712	BUTTAYAGUDEM	बुट्टयागुडेम	\N	t
5713	28	505	5713	CHAGALLU	चागल्लु	\N	t
5714	28	748	5714	CHINTALAPUDI	चिंतालापुडी	\N	t
5715	28	748	5715	DENDULURU	डेंडुलुरु	\N	t
5716	28	505	5716	DEVARAPALLE	देवरापल्ली	\N	t
5717	28	748	5717	DWARAKATIRUMALA	द्वारकातिरुमाला	\N	t
5718	28	523	5718	ELAMANCHILI	एलामंचिली	\N	t
5719	28	748	5719	ELURU	एलुरु	\N	t
5720	28	748	5720	GANAPAVARAM	गनापवरम	\N	t
5721	28	505	5721	GOPALAPURAM	गोपालपुरम	\N	t
5722	28	523	5722	IRAGAVARAM	इरगावरम	\N	t
5723	28	748	5723	JANGAREDDIGUDEM	जंगारेड्डीगुडेम	\N	t
5724	28	748	5724	JEELUGUMILLI	जीलुगुमिलि	\N	t
5725	28	523	5725	KALLA	कल्ला	\N	t
5726	28	748	5726	KAMAVARAPUKOTA	कामवरपुकोटा	\N	t
5727	28	505	5727	KOVVUR	कोव्वुर	\N	t
5728	28	748	5728	KOYYALAGUDEM	कोय्यलागुडेम	\N	t
5729	28	748	5729	LINGAPALEM	लिंगपालेम	\N	t
5730	28	523	5730	MOGALTHUR	मोगलथुर	\N	t
5731	28	505	5731	NALLAJERLA	नल्लाजेरला	\N	t
5732	28	523	5732	NARSAPUR	नरसापुर	\N	t
5733	28	505	5733	NIDADAVOLE	निदादावोले	\N	t
5734	28	748	5734	NIDAMARRU	निदामारू	\N	t
5735	28	523	5735	PALACOLE	पलाकोले	\N	t
5736	28	523	5736	PALAKODERU	पलाकोडेरू	\N	t
5737	28	748	5737	PEDAPADU	पेडापाडु	\N	t
5738	28	748	5738	PEDAVEGI	पेडावेगी	\N	t
5739	28	523	5739	PENTAPADU	पेंटापाडु	\N	t
5740	28	523	5740	PENUGONDA	पेनुगोंडा	\N	t
5741	28	523	5741	PENUMANTRA	पेनुमन्त्र	\N	t
5742	28	505	5742	PERAVALI	पेरावली	\N	t
5743	28	523	5743	PODURU	पोडुरू	\N	t
5744	28	748	5744	POLAVARAM	पोलावरम	\N	t
5745	28	748	5745	T.NARASAPURAM	टी.नरसापुरम	\N	t
5746	28	523	5746	TADEPALLIGUDEM	ताडेपल्लीगुडेम	\N	t
5747	28	523	5747	TANUKU	टनुकु	\N	t
5748	28	505	5748	THALLAPUDI	थल्लापुडी	\N	t
5749	28	523	5749	UNDI	UNDI	\N	t
5750	28	505	5750	UNDRAJAVARAM	उंद्रजवरम	\N	t
5751	28	748	5751	UNGUTURU	उंगुटुरू	\N	t
5752	28	523	5752	VEERAVASARAM	वीरवसराम	\N	t
5753	29	524	5753	BADAMI	बादामी	\N	t
5754	29	524	5754	BAGALKOT	बागलकोट	\N	t
5755	29	524	5755	BILAGI	बिलागी	\N	t
5756	29	524	5756	HUNGUND	हुनगुंड	\N	t
5757	29	524	5757	JAMKHANDI	जामखंडी	\N	t
5758	29	524	5758	MUDHOL	मुधोल	\N	t
5759	29	525	5759	ANEKAL	अनेकाल	\N	t
5760	29	525	5760	BENGALURU EAST	बेंगलुरु पूर्व	\N	t
5761	29	525	5761	BENGALURU NORTH	बेंगलुरु उत्तर	\N	t
5762	29	525	5762	BENGALURU SOUTH	बेंगलुरु दक्षिण	\N	t
5763	29	631	5763	CHANNAPATNA	चन्नापटना	\N	t
5764	29	526	5764	DEVANHALLI	देवनहल्ली	\N	t
5765	29	526	5765	DODBALLAPUR	डोडबल्लापुर	\N	t
5766	29	526	5766	HOSKOTE	होसकोटे	\N	t
5767	29	631	5767	KANAKAPURA	कनकपुरा	\N	t
5768	29	631	5768	MAGADI	मगदी	\N	t
5769	29	526	5769	NELAMANGALA	नेलमंगला	\N	t
5770	29	631	5770	RAMANAGARA	रामनगर	\N	t
5771	29	527	5771	ATHNI	अथनी	\N	t
5772	29	527	5772	BELAGAVI	बेलगावी	\N	t
5773	29	527	5773	BYLAHONGAL	ब्यालाहोंगल	\N	t
5774	29	527	5774	CHIKODI	चिकोडी	\N	t
5775	29	527	5775	GOKAK	गोकक	\N	t
5776	29	527	5776	HUKERI	हुकेरी	\N	t
5777	29	527	5777	KHANAPUR	खानपुर	\N	t
5778	29	527	5778	SAVADATHI	सवदाथी	SAVADATHI	t
5779	29	527	5779	RAMDURG	रामदुर्ग	\N	t
5780	29	527	5780	RAYBAG	रायबाग	\N	t
5781	29	528	5781	BALLARI	बल्लारी	BALLARI	t
5782	29	738	5782	HADAGALLI	हदगल्ली	\N	t
5783	29	738	5783	HAGARIBOMMANAHALLI	हगारिबोम्मनहल्ली	\N	t
5784	29	738	5784	HOSAPETE	होसपेटे	\N	t
5785	29	738	5785	KUDLIGI	कुडलिगी	\N	t
5786	29	528	5786	SANDUR	संदूर	\N	t
5787	29	528	5787	SIRUGUPPA	Siruguppa	\N	t
5788	29	529	5788	AURAD	औराद	\N	t
5789	29	529	5789	BASAVAKALYAN	बसवकल्याण	\N	t
5790	29	529	5790	BHALKI	भालकी	\N	t
5791	29	529	5791	BIDAR	बीदर	\N	t
5792	29	529	5792	HUMNABAD	Humnabad	\N	t
5793	29	530	5793	BASAVANA BAGEWADI	बसवना बागवाड़ी	\N	t
5794	29	530	5794	VIJAYAPURA	विजयपुरा	\N	t
5795	29	530	5795	INDI	भारतीयों	\N	t
5796	29	530	5796	MUDDEBIHAL	मुड़ेबिहाल	\N	t
5797	29	530	5797	SINDAGI	सिंदगी	\N	t
5798	29	531	5798	CHAMARAJANAGAR	चामराजनगर	\N	t
5799	29	531	5799	GUNDLUPET	गुंदलुपेट	\N	t
5800	29	531	5800	KOLLEGALA	कोल्लेगला	\N	t
5801	29	531	5801	YELANDUR	येलंडूर	\N	t
5802	29	532	5802	CHIKKAMAGALURU	चिक्कामगलुरु	\N	t
5803	29	532	5803	KADUR	कडुर	\N	t
5804	29	532	5804	KOPPA	कोप्पा	\N	t
5805	29	532	5805	MUDIGERE	मुदिगेरे	\N	t
5806	29	532	5806	NARASIMHARAJAPURA	नरसिम्हराजपुरा	\N	t
5807	29	532	5807	SRINGERI	श्रृंगेरी	\N	t
5808	29	532	5808	TARIKERE	तरिकेर	\N	t
5809	29	533	5809	CHALLAKERE	छल्लाकेरे	\N	t
5810	29	533	5810	CHITRADURGA	चित्रदुर्ग	\N	t
5811	29	533	5811	HIRIYUR	हिरियुर	\N	t
5812	29	533	5812	HOLALKERE	होलकेरे	\N	t
5813	29	533	5813	HOSDURGA	होसदुर्गा	\N	t
5814	29	533	5814	MOLAKALMURU	मोलकालमुरु	\N	t
5815	29	534	5815	BANTVAL	बंटवाल	\N	t
5816	29	534	5816	BELTANGADI	बेल्तांगढी	\N	t
5817	29	534	5817	MANGALURU	मंगलुरु	\N	t
5818	29	534	5818	PUTTUR	पुत्तूर	\N	t
5819	29	534	5819	SULYA	सुलिया	\N	t
5820	29	535	5820	CHANNAGIRI	चन्नागिरी	\N	t
5821	29	535	5821	DAVANAGERE	दावनगेरे	\N	t
5822	29	738	5822	HARAPPANAHALLI	हड़प्पनहल्ली	\N	t
5823	29	535	5823	HARIHARA	हरिहर	\N	t
5824	29	535	5824	HONNALI	होन्नाली	\N	t
5825	29	535	5825	JAGALUR	जगलूर	\N	t
5826	29	536	5826	DHARWAD	धारवाड़	\N	t
5827	29	536	5827	HUBBALLI	हुबली	\N	t
5828	29	536	5828	KALGHATGI	कलघाटगी	\N	t
5829	29	536	5829	KUNDGOL	कुंडगोल	\N	t
5830	29	536	5830	NAVALGUND	नवलगुंड	\N	t
5831	29	537	5831	GADAG	गदग	\N	t
5832	29	537	5832	MUNDARAGI	मुंडारागी	\N	t
5833	29	537	5833	NARAGUND	नारगुंड	\N	t
5834	29	537	5834	RON	रॉन	\N	t
5835	29	537	5835	SHIRAHATTI	शिराहट्टी	\N	t
5836	29	538	5836	AFZALPUR	अफजलपुर	\N	t
5837	29	538	5837	ALAND	भूमि	\N	t
5838	29	538	5838	CHINCHOLI	चिंचोली	\N	t
5839	29	538	5839	CHITAPUR	चितपुर	\N	t
5840	29	538	5840	KALABURAGI	कलबुर्गी	\N	t
5841	29	538	5841	JEVARGI	जेवर्गी	\N	t
5842	29	538	5842	SEDAM	सेदम	\N	t
5843	29	635	5843	SHAHAPUR	शाहपुर	\N	t
5844	29	635	5844	SHORAPUR	शोरापुर	\N	t
5845	29	635	5845	YADGIR	यादगीर	\N	t
5846	29	539	5846	ALUR	ALUR	\N	t
5847	29	539	5847	ARKALGUD	अरकलागुद	\N	t
5848	29	539	5848	ARSIKERE	अर्सिकेरे	\N	t
5849	29	539	5849	BELUR	बेलूर	\N	t
5850	29	539	5850	CHANNARAYAPATNA	चन्नारायपत्ना	\N	t
5851	29	539	5851	HASSAN	हसन	\N	t
5852	29	539	5852	HOLENARSIPUR	होलेनार्सिपुर	\N	t
5853	29	539	5853	SAKALESHPUR	सक्लेश्पुर	\N	t
5854	29	540	5854	BYADGI	Byadgi	\N	t
5855	29	540	5855	HANAGAL	हनागल	\N	t
5856	29	540	5856	HAVERI	हावेरी	\N	t
5857	29	540	5857	HIREKERUR	हिरेकेरूर	\N	t
5858	29	540	5858	RANEBENNUR	रानीबेन्नूर	\N	t
5859	29	540	5859	SAVANUR	सवनूर	\N	t
5860	29	540	5860	SHIGGAON	शिगांव	\N	t
5861	29	541	5861	MADIKERI	Madikeri	\N	t
5862	29	541	5862	SOMVARPET	सोमवरपेट	\N	t
5863	29	541	5863	VIRAJPET	विराजपेट	\N	t
5864	29	630	5864	BAGEPALLI	बागेपल्ली	\N	t
5865	29	542	5865	BANGARAPET	बंगारपेट	\N	t
5866	29	630	5866	CHIKBALLAPUR	चिकबल्लपुर	\N	t
5867	29	630	5867	CHINTAMANI	चिंतामणि	\N	t
5868	29	630	5868	GAURIBIDANUR	गौरीबिदानुर	\N	t
5869	29	630	5869	GUDIBANDA	गुड़ीबांदा	\N	t
5870	29	542	5870	KOLAR	कोलार	\N	t
5871	29	542	5871	MALUR	मालूर	\N	t
5872	29	542	5872	MULBAGAL	मुल्बगल	\N	t
5873	29	630	5873	SIDLAGHATTA	सिदलघट्टा	\N	t
5874	29	542	5874	SRINIVASPUR	Srinivaspur	\N	t
5875	29	543	5875	GANGAVATHI	गंगावती	\N	t
5876	29	543	5876	KOPPAL	कोप्पल	\N	t
5877	29	543	5877	KUSHTAGI	कुश्तगी	\N	t
5878	29	543	5878	YELBURGA	येलबुर्गा	\N	t
5879	29	544	5879	KRISHNARAJPET	कृष्णराजपेट	\N	t
5880	29	544	5880	MADDUR	मद्दूर	\N	t
5881	29	544	5881	MALVALLI	मालवल्ली	\N	t
5882	29	544	5882	MANDYA	मंड्या	\N	t
5883	29	544	5883	NAGAMANGALA	नागमंगला	\N	t
5884	29	544	5884	PANDAVAPURA	पांडवपुरा	\N	t
5885	29	544	5885	SHRIRANGAPATTANA	श्रीरंगपट्टण	\N	t
5886	29	545	5886	HEGGADADEVANKOTE	हेग्गाडादेवनकोटे	\N	t
5887	29	545	5887	HUNSUR	हुन्सुर	\N	t
5888	29	545	5888	KRISHNARAJANAGARA	कृष्णाराजनगर	\N	t
5889	29	545	5889	MYSURU	मैसूर	\N	t
5890	29	545	5890	NANJANGUD	नंजनगुड	\N	t
5891	29	545	5891	PIRIYAPATNA	पिरियापटना	\N	t
5892	29	545	5892	TIRUMAKUDAL-NARSIPUR	तिरुमकुडल-नरसीपुर	\N	t
5893	29	546	5893	DEVADURGA	देवदुर्गा	\N	t
5894	29	546	5894	LINGSUGUR	लिंगसुगुर	\N	t
5895	29	546	5895	MANVI	मानवी	\N	t
5896	29	546	5896	RAICHUR	रायचुर	\N	t
5897	29	546	5897	SINDHANUR	Sindhanur	\N	t
5898	29	547	5898	BHADRAVATI	भद्रावती	\N	t
5899	29	547	5899	HOSANAGARA	होसानगर	\N	t
5900	29	547	5900	SAGAR	सागर	\N	t
5901	29	547	5901	SHIKARPUR	शिकारपुर	\N	t
5902	29	547	5902	SHIVAMOGGA	शिवमोगा	\N	t
5903	29	547	5903	SORAB	सोराब	\N	t
5904	29	547	5904	TIRTHAHALLI	तीर्थहल्ली	\N	t
5905	29	548	5905	CHIKNAYAKANHALLI	चिक्कानायाकनाहल्ली	\N	t
5906	29	548	5906	GUBBI	गुब्बी	\N	t
5907	29	548	5907	KORATAGERE	कोराटागेरे	\N	t
5908	29	548	5908	KUNIGAL	कुनिगल	\N	t
5909	29	548	5909	MADHUGIRI	मधुगिरी	\N	t
5910	29	548	5910	PAVAGADA	पवागडा	\N	t
5911	29	548	5911	SIRA	सिरा	\N	t
5912	29	548	5912	TIPTUR	तिप्तूर	\N	t
5913	29	548	5913	TUMAKURU	तुमकुरु	\N	t
5914	29	548	5914	TURUVEKERE	तुरुवेकेरे	\N	t
5915	29	549	5915	KARKAL	कर्कल	\N	t
5916	29	549	5916	KUNDAPURA	कुन्दपुरा	\N	t
5917	29	549	5917	UDUPI	उडुपी	\N	t
5918	29	550	5918	ANKOLA	अंकोला	\N	t
5919	29	550	5919	BHATKAL	भटकल	\N	t
5920	29	550	5920	HALIYAL	हलियाल	\N	t
5921	29	550	5921	HONAVAR	होनावर	\N	t
5922	29	550	5922	KARWAR	कारवार	\N	t
5923	29	550	5923	KUMTA	कुमटा	\N	t
5924	29	550	5924	MUNDGOD	मुंडगोड	\N	t
5925	29	550	5925	SIDDAPUR	सिद्दपुर	\N	t
5926	29	550	5926	SIRSI	सिरसी	\N	t
5927	29	550	5927	SUPA	सुपा	\N	t
5928	29	550	5928	YELLAPUR	Yellapur	\N	t
5929	30	551	5929	BARDEZ	बर्देज़	\N	t
5930	30	551	5930	BICHOLIM	बिचोलिम	\N	t
5931	30	551	5931	PERNEM	पेरनेम	\N	t
5932	30	552	5932	PONDA	पोंडा	\N	t
5933	30	551	5933	SATARI	सतारी	\N	t
5934	30	551	5934	TISWADI	तिस्वाड़ी	\N	t
5935	30	552	5935	CANACONA	कानाकोना	\N	t
5936	30	552	5936	MORMUGAO	मोरमुगाओ	\N	t
5937	30	552	5937	QUEPEM	क्यूपेम	\N	t
5938	30	552	5938	SALCETE	साष्टी	\N	t
5939	30	552	5939	SANGUEM	संगुएम	\N	t
5940	31	553	5940	AGATTI	अगाती	AGATTI	t
5941	31	553	5941	AMINI	अमीनी	AMINI	t
5942	31	553	5942	ANDROTT	एंड्रोट	ANDROTT	t
5943	31	553	5943	CHETLAT	चेटलाट	CHETLAT	t
5944	31	553	5944	KADMAT	कदमत	KADMAT	t
5945	31	553	5945	KALPENI	कलपेनी	KALPENI	t
5946	31	553	5946	KAVARATTI	कावारत्ती	KAVARATTI	t
5947	31	553	5947	KILTAN	किल्टान	KILTAN	t
5948	31	553	5948	MINICOY	मिनीकॉय	MINICOY	t
5949	32	554	5949	AMBALAPPUZHA	अम्बालप्पुज़्हा	\N	t
5950	32	554	5950	ARYAD	आर्यद	\N	t
5951	32	554	5951	BHARANICAVU	भरणिकावु	\N	t
5952	32	554	5952	CHAMPAKULAM	चंपाकुलम	\N	t
5953	32	554	5953	CHENGANNUR	Chengannur	\N	t
5954	32	554	5954	HARIPPAD	हरीपाद	\N	t
5955	32	554	5955	KANJIKKUZHY	कंजिक्कुझी	\N	t
5956	32	554	5956	MAVELIKKARA	मवेलिक्कारा	\N	t
5957	32	554	5957	MUTHUKULAM	मुथुकुलम	\N	t
5958	32	554	5958	PATTANAKKAD	पट्टनक्कड	\N	t
5959	32	554	5959	THYCATTUSSERY	Thycattussery	\N	t
5960	32	554	5960	VELIYANAD	वेलियानाड	\N	t
5961	32	555	5961	ALANGAD	अलंगड़	\N	t
5962	32	555	5962	ANGAMALI	अंगमाली	\N	t
5963	32	555	5963	EDAPPALLY	Edappally	\N	t
5964	32	555	5964	KOOVAPPADY	कूवप्पाडी	\N	t
5965	32	555	5965	KOTHAMANGALAM	कोठामंगलम	\N	t
5966	32	555	5966	MULANTHURUTHY	Mulanthuruthy	\N	t
5967	32	555	5967	MUVATTUPUZHA	मुवात्तुपूजा	\N	t
5968	32	555	5968	PALLURUTHY	पल्लुरुथी	\N	t
5969	32	555	5969	PAMPAKUDA	पंपाकुड़ा	\N	t
5970	32	555	5970	PARAKKADAV	परक्कडव	\N	t
5971	32	555	5971	PARAVUR	पारावुर	\N	t
5972	32	555	5972	VADAVUCODE	वडावुकोडे	\N	t
5973	32	555	5973	VAZHAKKULAM	वज़हक्कुलम	\N	t
5974	32	555	5974	VYPEEN	वाइपीन	\N	t
5976	32	556	5976	ADIMALY	आदिमालिया	\N	t
5977	32	556	5977	AZHUTHA	अज़ुथा	\N	t
5978	32	556	5978	DEVIKULAM	देवीकुलम	\N	t
5979	32	556	5979	ELEMDESAM	एलेमेडेसम	\N	t
5980	32	556	5980	IDUKKI	इडुक्की	\N	t
5981	32	556	5981	KATTAPPANA	कट्टाप्पना	\N	t
5982	32	556	5982	NEDUMKANDOM	NEDUMKANDOM	\N	t
5983	32	556	5983	THODUPUZHA	Thodupuzha	\N	t
5984	32	557	5984	EDAKKAD	एडक्कड	\N	t
5985	32	557	5985	IRIKKUR	इरिक्कुर	\N	t
5986	32	557	5986	IRITTY	चिड़चिड़ापन	\N	t
5987	32	557	5987	KANNUR	कन्नूर	\N	t
5988	32	557	5988	KUTHUPARAMBA	कुथुपरम्बा	\N	t
5989	32	557	5989	PAYYANNUR	पय्यान्नूर	\N	t
5990	32	557	5990	PERAVOOR	पेरावूर	\N	t
5991	32	557	5991	TALIPARAMBA	Taliparamba	\N	t
5992	32	557	5992	THALASSERY	थालास्सेरी	\N	t
5993	32	558	5993	KANHANGAD	कन्हानगढ़	\N	t
5994	32	558	5994	KASARGOD	कासरगोड	\N	t
5995	32	558	5995	MANJESHWAR	मंजेश्वर	\N	t
5996	32	558	5996	NILESHWAR	नीलेश्वर	\N	t
5997	32	559	5997	ANCHAL	आँचल	അഞ്ചല്	t
5999	32	559	5999	CHADAYAMANGALAM	चदयामंगलम	ചടയമംഗലം	t
6000	32	559	6000	CHAVARA	चावरा	ചവറ	t
6001	32	559	6001	CHITTUMALA	चित्तुमला	ചിറ്റുമല	t
6002	32	559	6002	ITHIKKARA	इथिक्करा	ഇത്തിക്കര	t
6004	32	559	6004	KOTTARAKKARA	कोट्टाराक्कारा	കൊട്ടാരക്കര	t
6005	32	559	6005	MUKHATHALA	मुखथला	മുഖത്തല	t
6006	32	559	6006	OACHIRA	ओचिरा	ഓച്ചിറ	t
6007	32	559	6007	PATHANAPURAM	पथनापुरम	പത്തനാപുരം	t
6008	32	559	6008	SASTHAMCOTTAH	सस्थमकोट्टा	ശാസ്താംകോട്ട	t
6009	32	559	6009	VETTIKKAVALA	वेट्टिक्कवला	വെട്ടിക്കവല	t
6010	32	560	6010	ERATTUPETTA	Erattupetta	\N	t
6011	32	560	6011	ETTUMANOOR	एट्टुमानूर	\N	t
6012	32	560	6012	KADUTHURUTHY	Kaduthuruthy	\N	t
6013	32	560	6013	KANJIRAPPALLY	कन्जिराप्पल्ली	\N	t
6014	32	560	6014	LALAM	ललाम	\N	t
6015	32	560	6015	MADAPPALLY	Madappally	\N	t
6016	32	560	6016	PALLOM	पल्लोम	\N	t
6017	32	560	6017	PAMPADY	पंपडी	\N	t
6018	32	560	6018	UZHAVOOR	उझावूर	\N	t
6019	32	560	6019	VAIKOM	वाईकॉम	\N	t
6020	32	560	6020	VAZHOOR	वलूर	\N	t
6021	32	561	6021	BALUSSERI	बालूसेरी	\N	t
6022	32	561	6022	CHELANNUR	चेलन्नूर	\N	t
6023	32	561	6023	KODUVALLY	कोडुवल्ली	\N	t
6024	32	561	6024	KOZHIKODE	कोझिकोड	\N	t
6025	32	561	6025	KUNNAMANGALAM	कुन्नामंगलम	\N	t
6026	32	561	6026	KUNNUMMAL	कुन्नुम्मल	\N	t
6027	32	561	6027	MELDAY	मेल्डे	\N	t
6028	32	561	6028	PANTHALAYANI	पंथालयानी	\N	t
6029	32	561	6029	PERAMBRA	पेरम्बरा	\N	t
6030	32	561	6030	THODANNUR	थोडनूर	\N	t
6031	32	561	6031	THUNERI	थुनेरी	\N	t
6032	32	561	6032	VADAKARA	vadakara	\N	t
6033	32	562	6033	AREAKODE	एरियाकोडे	\N	t
6034	32	562	6034	KONDOTTY	कोंडोटी	\N	t
6035	32	562	6035	KUTTIPPURAM	कुट्टीपुरम	\N	t
6036	32	562	6036	MALAPPURAM	मलप्पुरम	\N	t
6037	32	562	6037	MANKADA	मनकडा	\N	t
6038	32	562	6038	NILAMBUR	निलाम्बुर	\N	t
6039	32	562	6039	PERINTHALMANNA	पेरिन्तल्मन्न	\N	t
6040	32	562	6040	PERUMPADAPPU	पेरुमपाडाप्पु	\N	t
6041	32	562	6041	PONNANI	पोन्नानी	\N	t
6042	32	562	6042	TANUR	तनूर	\N	t
6043	32	562	6043	TIRUR	तिरूर	\N	t
6044	32	562	6044	TIRURANGADI	तिरुरंगडी	\N	t
6045	32	562	6045	VENGARA	वेंगारा	\N	t
6046	32	562	6046	WANDOOR	वंदूर	\N	t
6047	32	563	6047	ALATHUR	अलाथुर	\N	t
6048	32	563	6048	ATTAPPADI	अट्टापडी	\N	t
6049	32	563	6049	CHITTUR	चित्तूर	\N	t
6050	32	563	6050	KOLLENGODE	कोलेंगोड़े	\N	t
6051	32	563	6051	KUZHALMANNAM	कुझलमन्नम	\N	t
6052	32	563	6052	MALAMPUZHA	मलमपुझा	\N	t
6053	32	563	6053	MANNARKAD	मन्नारकाड	\N	t
6054	32	563	6054	NEMMARA	नेम्मारा	\N	t
6055	32	563	6055	OTTAPPALAM	ओट्टाप्पलम	\N	t
6056	32	563	6056	PALAKKAD	पलक्कड़	\N	t
6057	32	563	6057	PATTAMBI	पट्टाम्बि	\N	t
6058	32	563	6058	SREEKRISHNAPURAM	श्रीकृष्णपुरम	\N	t
6059	32	563	6059	TRITHALA	त्रिथला	\N	t
6060	32	564	6060	ELANTHOOR	एलेन्थूर	\N	t
6061	32	564	6061	KOIPURAM	कोइपुरम	\N	t
6062	32	564	6062	KONNI	कोनी	\N	t
6064	32	564	6064	MALLAPPALLY	मल्लापल्ली	\N	t
6065	32	564	6065	PANDLAM	पंडलम	\N	t
6066	32	564	6066	PARAKODE	परकोडे	\N	t
6067	32	564	6067	PULIKEEZHU	पुलिकेझु	\N	t
6068	32	564	6068	RANNI	रानी	\N	t
6069	32	565	6069	ATHIYANNOOR	अथियानूर	\N	t
6070	32	565	6070	CHIRAYINKEEZHU	चिरायिनकीझु	\N	t
6071	32	565	6071	POTHENCODE	पोथेनकोड	\N	t
6072	32	565	6072	KILIMANOOR	किळिमानूर	\N	t
6073	32	565	6073	NEDUMANGAD	नेदुमनगड	\N	t
6074	32	565	6074	NEMOM	निमोम	\N	t
6075	32	565	6075	PARASSALA	परस्सला	\N	t
6076	32	565	6076	PERUMKADAVILA	पेरुमकदाविला	\N	t
6078	32	565	6078	VAMANAPURAM	वामनपुरम	\N	t
6079	32	565	6079	VARKALA	वर्कला	\N	t
6080	32	565	6080	VELLANAD	वेल्लानाड	\N	t
6081	32	566	6081	ANTHIKKAD	एन्थिक्कड	\N	t
6082	32	566	6082	CHALAKKUDY	चलाकुडी	\N	t
6083	32	566	6083	CHAVAKKAD	चवक्कड़	\N	t
6084	32	566	6084	CHERPU	चेरपु	\N	t
6085	32	566	6085	CHOWANNUR	चौवन्नूर	\N	t
6086	32	566	6086	IRINJALAKKUDA	Irinjalakuda	\N	t
6087	32	566	6087	KODAKARA	कोडकारा	\N	t
6089	32	566	6089	MALA	माला	\N	t
6090	32	566	6090	MATHILAKAM	मथिलाक्कम	\N	t
6091	32	566	6091	MULLASSERY	मुल्लासेरी	\N	t
6092	32	566	6092	OLLUKKARA	ओलुक्कारा	\N	t
6093	32	566	6093	PAZHAYANNUR	पझायन्नूर	\N	t
6094	32	566	6094	PUZHAKKAL	पुझक्कल	\N	t
6095	32	566	6095	THALIKKULAM	थालिकुलम	\N	t
6096	32	566	6096	VELLANGALLUR	वेल्लांगल्लूर	\N	t
6097	32	566	6097	WADAKKANCHERY	वडक्कान्चेरी	\N	t
6098	32	567	6098	KALPETTA	कलपेट्टा	\N	t
6099	32	567	6099	MANANTHAVADY	Mananthavady	\N	t
6100	32	567	6100	SULTHAN BATHERY	सुल्तान बाथेरी	\N	t
6101	33	569	6101	ANAMALAI	अन्नामलाई	\N	t
6102	33	569	6102	ANNUR	अन्नूर	\N	t
6103	33	634	6103	AVANASHI	अवनाशी	\N	t
6104	33	634	6104	GUDIMANGALAM	गुडिमंगलम	\N	t
6105	33	569	6105	KARAMADAI	करामदाई	\N	t
6106	33	569	6106	KINATHUKADAVU	किनाथुकदावु	\N	t
6107	33	634	6107	MADATHUKULAM	मदाथुकुलम	\N	t
6108	33	569	6108	MADUKKARAI	मदुक्कराई	\N	t
6109	33	634	6109	PALLADAM	पल्लादम	\N	t
6110	33	569	6110	PERIYANAYAKKANPALAYAM	पेरियानायकनपालयम	\N	t
6111	33	569	6111	POLLACHI NORTH	पोलाची उत्तर	\N	t
6112	33	569	6112	POLLACHI SOUTH	पोलाची दक्षिण	\N	t
6113	33	634	6113	PONGALUR	पोंगालूर	\N	t
6114	33	569	6114	SARCARSAMAKULAM	सरकारसामकुलम	\N	t
6115	33	569	6115	SULTANPET	सुल्तानपेट	\N	t
6116	33	569	6116	SULUR	सुलुर	\N	t
6117	33	569	6117	THONDAMUTHUR	थोंडामुथुर	\N	t
6118	33	634	6118	TIRUPPUR	तिरुपूर	\N	t
6119	33	634	6119	UDUMALPET	उदुमलपेट	\N	t
6120	33	570	6120	ANNAGRAMAM	अन्नाग्रामम्	\N	t
6121	33	570	6121	CUDDALORE	कुड्डालोर	\N	t
6122	33	570	6122	KAMMAPURAM	कम्मापुरम	\N	t
6123	33	570	6123	KATTUMANNARKOIL	Kattumannarkoil	\N	t
6124	33	570	6124	KEERAPALAYAM	कीरापालयम	\N	t
6125	33	570	6125	KOMARATCHI	कोमाराची	\N	t
6126	33	570	6126	KURINJIPADI	कुरिन्जिपदी	\N	t
6127	33	570	6127	MANGALUR	मंगलुरु	\N	t
6128	33	570	6128	MELBHUVANAGIRI	मेलभुवनगिरि	\N	t
6129	33	570	6129	NALLUR	नल्लूर	\N	t
6130	33	570	6130	PANRUTI	Panruti	\N	t
6131	33	570	6131	PARANGIPETTAI	Parangipettai	\N	t
6132	33	570	6132	VRIDDHACHALAM	वृद्धाचलम	\N	t
6133	33	571	6133	DHARMAPURI	धर्मपुरी	\N	t
6134	33	571	6134	HARUR	हरूर	\N	t
6135	33	571	6135	KARIMANGALAM	करीमंगलम	\N	t
6136	33	571	6136	MORAPPUR	मोरप्पुर	\N	t
6137	33	571	6137	NALLAMPALLI	नल्लमपल्ली	\N	t
6138	33	571	6138	PALAKKODU	पलककोडु	\N	t
6139	33	571	6139	PAPPIREDDIPATTY	पप्पिरेड्डीपट्टी	\N	t
6140	33	571	6140	PENNAGARAM	पेन्नाग्राम	\N	t
6141	33	572	6141	ATHOOR	अथूर	\N	t
6142	33	572	6142	DINDIGUL	डिंडीगुल	\N	t
6143	33	572	6143	GUZILIAMPARAI	गुज़िलियमपराई	\N	t
6144	33	572	6144	KODAIKANAL	कोडईकनाल	\N	t
6145	33	572	6145	NATTAM	नट्टम	\N	t
6146	33	572	6146	NILAKOTTAI	नीलाकोट्टई	\N	t
6147	33	572	6147	ODDANCHATRAM	Oddanchatram	\N	t
6148	33	572	6148	PALANI	पलानी	\N	t
6149	33	572	6149	REDDIYARCHATIRAM	रेड्डीयारचतिराम	\N	t
6150	33	572	6150	SHANARPATTI	शनारपट्टी	\N	t
6151	33	572	6151	THOPPAMPATTI	थोप्पमपट्टी	\N	t
6152	33	572	6152	VADAMADURAI	वडामदुरै	\N	t
6153	33	572	6153	VATTALKUNDU	वट्टलकुंडु	\N	t
6154	33	572	6154	VEDASANDUR	वेदसंदूर	\N	t
6155	33	573	6155	AMMAPET	अम्मापेट	\N	t
6156	33	573	6156	ANDIYUR	अंडियूर	\N	t
6157	33	573	6157	BHAVANI	भवानी	\N	t
6158	33	573	6158	BHAVANISAGAR	भवानीसागर	\N	t
6159	33	573	6159	CHENNIMALAI	Chennimalai	\N	t
6160	33	634	6160	DHARAPURAM	धारापुरम	\N	t
6161	33	573	6161	ERODE	इरोड	\N	t
6162	33	573	6162	GOPICHETTIPALAIYAM	गोपीचेट्टीपलायम	\N	t
6163	33	634	6163	KANGAYAM	कंगायम	\N	t
6164	33	573	6164	KODUMUDI	कोडुमुडी	\N	t
6165	33	634	6165	KUNDADAM	कुंडदाम	\N	t
6166	33	573	6166	MODAKURICHI	मोदाकुरिची	\N	t
6167	33	634	6167	MULANUR	मुलानुर	\N	t
6168	33	573	6168	NAMBIYUR	नांबियुर	\N	t
6169	33	573	6169	PERUNDURAI	पेरुंदुरई	\N	t
6170	33	573	6170	SATYAMANGALAM	सत्यमंगलम	\N	t
6171	33	573	6171	TALAVADI	तलावडी	\N	t
6172	33	573	6172	THOOCKANAICKENPALAIYAM	थुक्कानैक्कनपालयम	\N	t
6173	33	634	6173	UTTUKKULI	उत्तुक्कुली	\N	t
6174	33	634	6174	VELLAKOIL	वेल्लाकोइल	\N	t
6175	33	730	6175	ACHARAPAKKAM	अचरपक्कम	\N	t
6176	33	730	6176	CHITHAMUR	चिथामुर	\N	t
6177	33	574	6177	KANCHIPURAM	कांचीपुरम	\N	t
6178	33	730	6178	KATTANKOLATHUR	कट्टनकोलाथुर	\N	t
6179	33	574	6179	KUNNATTUR	कुन्नत्तूर	\N	t
6180	33	730	6180	LATHUR	लातूर	\N	t
6181	33	730	6181	MADURANTAKAM	मदुरन्थकम	\N	t
6182	33	574	6182	SRIPERUMBUDUR	श्रीपेरुमबुदुर	\N	t
6183	33	730	6183	ST.THOMAS MOUNT	सेंट थॉमस माउंट	\N	t
6184	33	730	6184	THIRUPORUR	Thiruporur	\N	t
6185	33	730	6185	TIRUKKALUKUNRAM	तिरुक्कलकुन्राम	\N	t
6186	33	574	6186	UTTIRAMERUR	उत्तरामेरूर	\N	t
6187	33	574	6187	WALAJABAD	वालाजाबाद	\N	t
6188	33	575	6188	AGASTISWARAM	अगस्तिस्वरम	\N	t
6189	33	575	6189	KILLIYOOR	किल्लियूर	\N	t
6190	33	575	6190	KURUNTHANCODE	कुरुन्थनकोडे	\N	t
6191	33	575	6191	MELPURAM	मेलपुरम	\N	t
6192	33	575	6192	MUNCHIRA	मुन्चिरा	\N	t
6193	33	575	6193	RAJAKKAMANGALAM	राजक्कमंगलम	\N	t
6194	33	575	6194	THACKALAI	थाकलाई	\N	t
6195	33	575	6195	THIRUVATTAR	थिरुवत्तार	\N	t
6196	33	575	6196	THOVALA	थोवला	\N	t
6197	33	576	6197	ARAVAKURICHI	अरवाकुरिची	\N	t
6198	33	576	6198	K.PARAMATHY	के.परमथी	\N	t
6199	33	576	6199	KADAVUR	कदावूर	\N	t
6200	33	576	6200	KARUR	करूर	\N	t
6201	33	576	6201	KRISHNARAYAPURAM	कृष्णारायपुरम	\N	t
6202	33	576	6202	KULITTALAI	कुलित्टलाई	\N	t
6203	33	576	6203	THANTHONI	थन्थोनी	\N	t
6204	33	576	6204	THOGAIMALAI	थोगैमलै	\N	t
6205	33	577	6205	BARGUR	बरगुर	\N	t
6206	33	577	6206	HOSUR	होसुर	\N	t
6207	33	577	6207	KAVERIPATTINAM	Kaveripattinam	\N	t
6208	33	577	6208	KELAMANGALAM	केलमंगलम	\N	t
6209	33	577	6209	KRISHNAGIRI	कृष्णागिरी	\N	t
6210	33	577	6210	MATHUR	माथुर	\N	t
6211	33	577	6211	SHOOLAGIRI	शूलागिरी	\N	t
6212	33	577	6212	THALLY	थल्ली	\N	t
6213	33	577	6213	UTHANGARAI	उथंगराई	\N	t
6214	33	577	6214	VEPPANAPALLI	वेप्पनपल्ली	\N	t
6215	33	578	6215	ALANGANALLUR	अलंगनाल्लूर	\N	t
6216	33	578	6216	CHELLAMPATTI	चेल्लमपट्टी	\N	t
6217	33	578	6217	KALLIKUDI	कल्लिकुडी	\N	t
6218	33	578	6218	KOTTAMPATTI	कोट्टमपट्टी	\N	t
6219	33	578	6219	MADURAI EAST	मदुरै पूर्व	\N	t
6220	33	578	6220	MADURAI WEST	मदुरै पश्चिम	\N	t
6221	33	578	6221	MELUR	मेलुर	\N	t
6222	33	578	6222	SEDAPATTI	सेदापट्टी	\N	t
6223	33	578	6223	T.KALLUPATTI	टी.कल्लुपट्टी	\N	t
6224	33	578	6224	TIRUMANGALAM	तिरुमंगलम	\N	t
6225	33	578	6225	TIRUPPARANGUNRAM	तिरुप्परंगुन्राम	\N	t
6226	33	578	6226	USILAMPATTI	Usilampatti	\N	t
6227	33	578	6227	VADIPATTI	वाडीपट्टी	\N	t
6228	33	579	6228	KEELAIYUR	कीलैयुर	\N	t
6229	33	579	6229	KILVELUR	किलवेलूर	\N	t
6230	33	735	6230	KOLLIDAM	कोलिदम	\N	t
6231	33	735	6231	KUTTALAM	कुट्टलम	\N	t
6232	33	735	6232	MAYILADUTHURAI	माइलादुत्रयी	\N	t
6233	33	579	6233	NAGAPPATTINAM	नागपट्टिनम	\N	t
6234	33	735	6234	SEMBANAR KOIL	सेम्बनार कोइल	\N	t
6235	33	735	6235	SIRKAZHI	सिरकाज़ी	\N	t
6236	33	579	6236	THALANAYAR	थलनयार	\N	t
6237	33	579	6237	THIRUMARUGAL	तिरुमरुगल	\N	t
6238	33	579	6238	VEDARANYAM	Vedaranyam	\N	t
6239	33	580	6239	ELACIPALAYAM	एलासीपालयम	\N	t
6240	33	580	6240	ERUMAPATTY	एरुमापट्टी	\N	t
6241	33	580	6241	KABILAMALAI	कबिलामलाई	\N	t
6242	33	580	6242	KOLLI HILLS	कोल्ली हिल्स	\N	t
6243	33	580	6243	MALLASAMUDRAM	मल्लासमुद्रम	\N	t
6244	33	580	6244	MOHANUR	मोहनूर	\N	t
6245	33	580	6245	NAMAGIRIPET	नामगिरिपेट	\N	t
6246	33	580	6246	NAMAKKAL	नमक्कल	\N	t
6247	33	580	6247	PALLIPALAYAM	पल्लीपलायम	\N	t
6248	33	580	6248	PARAMATHY	परमथी	\N	t
6249	33	580	6249	PUDUCHATRAM	पुडुचत्रम	\N	t
6250	33	580	6250	RASIPURAM	रासीपुरम	\N	t
6251	33	580	6251	SENDAMANGALAM	सेंदमंगलम	\N	t
6252	33	580	6252	TIRUCHENGODU	तिरुचेंगोडु	\N	t
6253	33	580	6253	VENNANDUR	वेन्नंदुर	\N	t
6254	33	581	6254	ALATHUR	अलाथुर	\N	t
6255	33	610	6255	ANDIMADAM	अंदिमादम	\N	t
6256	33	610	6256	ARIYALUR	अरियालूर	\N	t
6257	33	610	6257	JAYAMKONDAM	जयमकोंडम	\N	t
6258	33	581	6258	PERAMBALUR	पेरम्बलुर	\N	t
6259	33	610	6259	SENDURAI	सेंदुरई	\N	t
6260	33	610	6260	T. PALUR	टी. पालुर	\N	t
6261	33	610	6261	THIRUMANUR	तिरुमनूर	\N	t
6262	33	581	6262	VEPPANTHATTAI	वेप्पनथट्टई	\N	t
6263	33	581	6263	VEPPUR	VEPPUR	\N	t
6264	33	582	6264	ANNAVASAL	अनावासल	\N	t
6265	33	582	6265	ARANTANGI	Aranthangi	\N	t
6266	33	582	6266	ARIMALAM	अरिमलम	\N	t
6267	33	582	6267	AVADAIYARKOVIL	अवडैयारकोविल	\N	t
6268	33	582	6268	GANDARAVAKOTTAI	गंडारावकोट्टई	\N	t
6269	33	582	6269	KARAMBAKUDI	करमबाकुडी	\N	t
6270	33	582	6270	KUNNANDARKOIL	कुन्नंदरकोइल	\N	t
6271	33	582	6271	MANALMELKUDI	मनालमेलकुडी	\N	t
6272	33	582	6272	PONNAMARAVATI	पोन्नमरावती	\N	t
6273	33	582	6273	PUDUKKOTTAI	पुदुक्कोट्टई	\N	t
6274	33	582	6274	THIRUVARANKULAM	तिरुवरनकुलम	\N	t
6275	33	582	6275	TIRUMAYAM	तिरुमायम	\N	t
6276	33	582	6276	VIRALIMALAI	Viralimalai	\N	t
6277	33	583	6277	BOGALUR	बोगलूर	\N	t
6278	33	583	6278	KADALADI	कडालाडी	\N	t
6279	33	583	6279	KAMUDI	कामुडी	\N	t
6280	33	583	6280	MANDAPAM	मंडपम	\N	t
6281	33	583	6281	MUDUKULATHUR	मुदुकुलथुर	\N	t
6282	33	583	6282	NAINARKOIL	नैनारकोइल	\N	t
6283	33	583	6283	PARAMAKKUDI	परमाकुदी	\N	t
6284	33	583	6284	RAJASINGAMANGALAM	राजसिंगमंगलम	\N	t
6285	33	583	6285	RAMANATHAPURAM	रामनाथपुरम	\N	t
6286	33	583	6286	TIRUPPULLANI	तिरुप्पुल्लनी	\N	t
6287	33	583	6287	TIRUVADANAI	तिरुवदनई	\N	t
6288	33	584	6288	ATTUR	अत्तूर	\N	t
6289	33	584	6289	AYODHIYAPATTINAM	अयोध्यापट्टिनम	\N	t
6290	33	584	6290	GANGAVALLI	गंगावल्ली	\N	t
6291	33	584	6291	IDAPPADI	इदप्पाडी	\N	t
6292	33	584	6292	KADAIYAMPATTY	कडैयामपट्टी	\N	t
6293	33	584	6293	KOLATHUR	Kolathur	\N	t
6294	33	584	6294	KONGANAPURAM	कोंगनापुरम	\N	t
6295	33	584	6295	MACDONALDS CHOULTRY	मैक्डोनाल्ड्स कुक्ट्री	\N	t
6296	33	584	6296	MECHERI	मेचेरी	\N	t
6297	33	584	6297	NANGAVALLI	नंगावल्ली	\N	t
6298	33	584	6298	OMALUR	ओमलुर	\N	t
6299	33	584	6299	PANAMARATHUPATTI	पनामाराथुपट्टी	\N	t
6300	33	584	6300	PEDDANAICKENPALAYAM	पेद्दानाइकनपालयम	\N	t
6301	33	584	6301	SALEM	सलेम	\N	t
6302	33	584	6302	SANKARI	सांकरी	\N	t
6303	33	584	6303	TALAVASAL	तलावासल	\N	t
6304	33	584	6304	TARAMANGALAM	तारामंगलम	\N	t
6305	33	584	6305	VALAPADY	वलापडी	\N	t
6306	33	584	6306	VEERAPANDI	वीरापांडी	\N	t
6307	33	584	6307	YERCAUD	Yercaud	\N	t
6308	33	585	6308	DEVAKOTTAI	देवाकोत्तई	\N	t
6309	33	585	6309	ILAYANKUDI	इलयानकुडी	\N	t
6310	33	585	6310	KALAIYARKOIL	कलैयारकोइल	\N	t
6311	33	585	6311	KALLAL	कल्लाल	\N	t
6312	33	585	6312	KANNANKUDI	कन्ननकुडी	\N	t
6313	33	585	6313	MANAMADURAI	मनमदुरै	\N	t
6314	33	585	6314	S. PUDUR	एस पुदुर	\N	t
6315	33	585	6315	SAKKOTTAI	सक्कोट्टई	\N	t
6316	33	585	6316	SINGAMPUNARI	सिंगम पुनारी	\N	t
6317	33	585	6317	SIVAGANGA	शिवगंगा	\N	t
6318	33	585	6318	TIRUPPATHUR	तिरुप्पत्तूर	\N	t
6319	33	585	6319	TIRUPPUVANAM	तिरुप्पुवनम	\N	t
6320	33	586	6320	AMMAPETTAI	अम्मापेट्टई	\N	t
6321	33	586	6321	BUDALUR	बुदलूर	\N	t
6322	33	586	6322	KUMBAKONAM	कुंभकोणम	\N	t
6323	33	586	6323	MADUKKUR	मदुक्कुर	\N	t
6324	33	586	6324	ORATTANADU	ओरट्टनाडु	\N	t
6325	33	586	6325	PAPANASAM	पापनासम	\N	t
6326	33	586	6326	PATTUKKOTTAI	पत्तुकोत्तई	\N	t
6327	33	586	6327	PERAVURANI	पेरावुरानी	\N	t
6328	33	586	6328	SETHUBHAVACHATRAM	सेतुभवचत्रम्	\N	t
6329	33	586	6329	THANJAVUR	तंजावुर	\N	t
6330	33	586	6330	THIRUPPANANDAL	Thiruppanandal	\N	t
6331	33	586	6331	THIRUVAIYARU	थिरुवैयारु	\N	t
6332	33	586	6332	THIRUVONAM	तिरुवोनम	\N	t
6333	33	586	6333	TIRUVIDAIMARUDUR	तिरुविदाईमरुदुर	\N	t
6334	33	587	6334	COONOOR	कुन्नूर	\N	t
6335	33	587	6335	GUDALUR	गुडलूर	\N	t
6336	33	587	6336	KOTAGIRI	कोटागिरी	\N	t
6337	33	587	6337	UDHAGAMANDALAM	उधगमंडलम	\N	t
6338	33	588	6338	ANDIPATTI	अंडीपट्टी	\N	t
6339	33	588	6339	BODINAYAKKANUR	बोडिनायक्कनूर	\N	t
6340	33	588	6340	CHINNAMANUR	चिन्नामनूर	\N	t
6341	33	588	6341	KADAMALAIKUNDRU MYLADUMPARAI	कदमलाईकुंदरू मायलादुमपराई	\N	t
6342	33	588	6342	KAMBAM	कम्बम	\N	t
6343	33	588	6343	PERIYAKULAM	पेरियाकुलम	\N	t
6344	33	588	6344	THENI	तब मैं	\N	t
6345	33	588	6345	UTTAMAPALAIYAM	उत्तमपालयम	\N	t
6346	33	589	6346	ELLAPURAM	एलापुरम	\N	t
6347	33	589	6347	GUMMIDIPUNDI	गुम्मिडिपुंडी	\N	t
6348	33	589	6348	KADAMBATHUR	कदम्बथुर	\N	t
6349	33	589	6349	MINJUR	मिंजूर	\N	t
6350	33	589	6350	PALLIPATTU	पल्लीपट्टू	\N	t
6351	33	589	6351	POONAMALLEE	Poonamallee	\N	t
6352	33	589	6352	POONDI	पूंडी	\N	t
6353	33	589	6353	PUZHAL	पुझल	\N	t
6354	33	589	6354	R.K.PET	आर.के.पीईटी	\N	t
6355	33	589	6355	SHOLAVARAM	शोलावरम	\N	t
6356	33	589	6356	TIRUTTANI	तिरुत्तानी	\N	t
6357	33	589	6357	TIRUVALLUR	तिरुवल्लुर	\N	t
6358	33	589	6358	TIRUVELANGADU	तिरुवेलंगाडु	\N	t
6359	33	589	6359	VILLIVAKKAM	Villivakkam	\N	t
6360	33	590	6360	KODAVASAL	कोडवासल	\N	t
6361	33	590	6361	KORADACHERRY	कोराडाचेरी	\N	t
6362	33	590	6362	KOTTUR	कोत्तूर	\N	t
6363	33	590	6363	MANNARGUDI	मन्नारगुडी	\N	t
6364	33	590	6364	MUTHUPETTAI	मुथुपेट्टई	\N	t
6365	33	590	6365	NANNILAM	नन्निलम	\N	t
6366	33	590	6366	NIDAMANGALAM	निदामंगलम	\N	t
6367	33	590	6367	THIRUVARUR	थिरुवरुर	\N	t
6368	33	590	6368	TIRUTTURAIPPUNDI	तिरुत्तुराइपुंडी	\N	t
6369	33	590	6369	VALANGAIMAN	वलंगइमन	\N	t
6370	33	591	6370	ANDANALLUR	अंडानल्लूर	\N	t
6371	33	591	6371	LALGUDI	लालगुडी	\N	t
6372	33	591	6372	MANACHANELLUR	मनचनेल्लूर	\N	t
6373	33	591	6373	MANAPPARAI	मन्नापरई	\N	t
6374	33	591	6374	MANIKANDAM	मणिकंदम	\N	t
6375	33	591	6375	MARUNGAPURI	मारुंगापुरी	\N	t
6376	33	591	6376	MUSIRI	मुसिरी	\N	t
6377	33	591	6377	PULLAMBADI	पुल्लमबाड़ी	\N	t
6378	33	591	6378	TATTAYYANGARPETTAI	ताट्टयंगारपेट्टई	\N	t
6379	33	591	6379	THIRUVERAMBUR	तिरुवेरम्बुर	\N	t
6380	33	591	6380	THOTTIAM	थोट्टियम	\N	t
6381	33	591	6381	TURAIYUR	तुरैयुर	\N	t
6382	33	591	6382	UPPILIAPURAM	उप्पिलियापुरम	\N	t
6383	33	591	6383	VAIYAMPATTI	वैयामपट्टी	\N	t
6384	33	733	6384	ALANGULAM	आलंगुलम	\N	t
6385	33	592	6385	AMBASAMUDRAM	अम्बसमुद्रम	\N	t
6386	33	592	6386	CHERANMAHADEVI	चेरणमहादेवी	\N	t
6387	33	733	6387	KADAIYANALLUR	कडैयानल्लूर	\N	t
6388	33	733	6388	KADAYAM	कदयम	\N	t
6389	33	592	6389	KALAKADU	कालकाडु	\N	t
6390	33	733	6390	KEELAPAVOOR	कीलापावूर	\N	t
6391	33	733	6391	KURUVIKULAM	कुरुविकुलम	\N	t
6392	33	592	6392	MANUR	मनूर	\N	t
6393	33	733	6393	MELANEELITHANALLUR	मेलानीलिथानल्लूर	\N	t
6394	33	592	6394	NANGUNERI	नांगुनेरी	\N	t
6395	33	592	6395	PALAYAMKOTTAI	Palayamkottai	\N	t
6396	33	592	6396	PAPPAKUDI	पप्पाकुडी	\N	t
6397	33	592	6397	RADHAPURAM	राधापुरम	\N	t
6398	33	733	6398	SANKARANKOVIL	शंकरनकोविल	\N	t
6399	33	733	6399	SHENCOTTAH	शेनकोट्टा	\N	t
6400	33	733	6400	TENKASI	तेनकासी	\N	t
6401	33	592	6401	VALLIYOOR	वल्लियूर	\N	t
6402	33	733	6402	VASUDEVANALLUR	वासुदेवानल्लुर	\N	t
6403	33	593	6403	ANAKKAVUR	अनक्कावुर	\N	t
6404	33	593	6404	ARANI	अरणि	\N	t
6405	33	593	6405	CHENGAM	चंगम	\N	t
6406	33	593	6406	CHETPUT	चेटपुट	\N	t
6407	33	593	6407	CHEYYAR	चेय्यार	\N	t
6408	33	593	6408	JAWATHU HILLS	जवाथु पहाड़ियाँ	\N	t
6409	33	593	6409	KALASAPAKKAM	कलासपाक्कम	\N	t
6410	33	593	6410	KEELPENNATHUR	कीलपेन्नाथुर	\N	t
6411	33	593	6411	PERNAMALLUR	पेरनामल्लूर	\N	t
6412	33	593	6412	POLUR	पोलूर	\N	t
6413	33	593	6413	PUDUPALAYAM	पुडुपलयम	\N	t
6414	33	593	6414	THANDRAMPET	थंडरमपेट	\N	t
6415	33	593	6415	THELLAR	थेल्लर	\N	t
6416	33	593	6416	THURINJAPURAM	थुरिंजापुरम	\N	t
6417	33	593	6417	TIRUVANNAMALAI	तिरुवन्नामलाई	\N	t
6418	33	593	6418	VANDAVASI	वंदावासी	\N	t
6419	33	593	6419	VEMBAKKAM	वेम्बक्कम	\N	t
6420	33	593	6420	WEST ARANI	पश्चिम अरनी	\N	t
6421	33	594	6421	ALWARTHIRUNAGARI	अलवरथिरुनगरी	\N	t
6422	33	594	6422	KARUNGULAM	करुंगुलम	\N	t
6423	33	594	6423	KAYATHAR	कायथर	\N	t
6424	33	594	6424	KOVILPATTI	कोविलपट्टी	\N	t
6425	33	594	6425	OTTAPIDARAM	ओट्टापीडारम	\N	t
6426	33	594	6426	PUDUR	पुदुर	\N	t
6427	33	594	6427	SATTANKULAM	सत्तनकुलम	\N	t
6428	33	594	6428	SRIVAIKUNDAM	श्रीवैकुंठम	\N	t
6429	33	594	6429	THOOTHUKKUDI	Thoothukudi	\N	t
6430	33	594	6430	TIRUCHENDUR	तिरुचेन्डुर	\N	t
6431	33	594	6431	UDANGUDI	Udangudi	\N	t
6432	33	594	6432	VILATHIKULAM	विलाथिकुलम	\N	t
6433	33	732	6433	ALANGAYAN	अलंगयान	\N	t
6434	33	595	6434	ANAICUT	एनीकट	\N	t
6435	33	731	6435	ARAKKONAM	अराकोणम	\N	t
6436	33	731	6436	ARCOT	अर्काट	\N	t
6437	33	595	6437	GUDIYATTAM	गुडियाट्टम	\N	t
6438	33	732	6438	JOLARPET	जोलारपेट	\N	t
6439	33	595	6439	K.V.KUPPAM	के.वी.कुप्पम	\N	t
6440	33	732	6440	KANDILI	कांदिली	\N	t
6441	33	595	6441	KANIYAMBADI	कनियाम्बडी	\N	t
6442	33	595	6442	KATPADI	कट्पडी	\N	t
6443	33	731	6443	KAVERIPAKKAM	कावेरीपक्कम	\N	t
6444	33	732	6444	MADHANUR	मदनूर	\N	t
6445	33	732	6445	NATRAMPALLI	नटरामपल्ली	\N	t
6446	33	731	6446	NEMILI	नेमिली	\N	t
6447	33	595	6447	PERANAMBATTU	पेरनामबट्टू	\N	t
6448	33	731	6448	SHOLINGHUR	शोलिंघुर	\N	t
6449	33	731	6449	TIMIRI	तिमिरि	\N	t
6450	33	732	6450	TIRUPPATTUR	तिरुप्पत्तूर	\N	t
6451	33	595	6451	VELLORE	वेल्लोर	\N	t
6452	33	731	6452	WALAJAPET	वालाजापेट	\N	t
6453	33	729	6453	CHINNASALEM	चिन्नासलेम	\N	t
6454	33	596	6454	GINGEE	गिंगी	\N	t
6455	33	729	6455	KALLAKKURICHI	कल्लाकुरिची	\N	t
6456	33	729	6456	KALRAYANHILLS	कालरायनहिल्स	\N	t
6457	33	596	6457	KANAI	कनाई	\N	t
6458	33	596	6458	KANDAMANGALAM	कंडमंगलम	\N	t
6459	33	596	6459	KOLIYANUR	कोलियानूर	\N	t
6460	33	596	6460	MAILAM	मैलम	\N	t
6461	33	596	6461	MARAKKANAM	मरक्कनम	\N	t
6462	33	596	6462	MELMALAYANUR	मेलमलयनूर	\N	t
6463	33	596	6463	MUGAIYUR	मुगैयुर	\N	t
6464	33	596	6464	OLAKKUR	ओलक्कुर	\N	t
6465	33	729	6465	RISHIVANDIAM	ऋषिवन्दियम	\N	t
6466	33	729	6466	SANKARAPURAM	शंकरपुरम	\N	t
6467	33	729	6467	THIAGADURGAM	त्यागदुर्गम	\N	t
6468	33	596	6468	THIRUVENNAINALLUR	तिरुवेन्नैनल्लूर	\N	t
6469	33	729	6469	TIRUKKOYILUR	तिरुक्कोयिलुर	\N	t
6470	33	729	6470	TIRUNAVALUR	तिरुनवलूर	\N	t
6471	33	729	6471	ULUNDURPET	उलुन्दुरपेट	\N	t
6472	33	596	6472	VALLAM	वल्लम	\N	t
6473	33	596	6473	VANUR	वनूर	\N	t
6474	33	596	6474	VIKRAVANDI	विक्रवंडी	\N	t
6475	33	597	6475	ARUPPUKOTTAI	Aruppukottai	\N	t
6476	33	597	6476	KARIAPATTI	करियापट्टी	\N	t
6477	33	597	6477	NARIKUDI	नारिकुडी	\N	t
6478	33	597	6478	RAJAPALAIYAM	राजपालयम	\N	t
6479	33	597	6479	SATTUR	सत्तूर	\N	t
6480	33	597	6480	SIVAKASI	शिवकाशी	\N	t
6481	33	597	6481	SRIVILLIPUTTUR	श्रीविल्लीपुत्तूर	\N	t
6482	33	597	6482	TIRUCHULI	तिरुचुली	\N	t
6483	33	597	6483	VEMBAKOTTAI	वेम्बाकोट्टई	\N	t
6484	33	597	6484	VIRUDHUNAGAR	विरुधुनगर	\N	t
6485	33	597	6485	WATRAP	वॉटरैप	\N	t
6486	34	598	6486	KARAIKAL	कराईकल	\N	t
6487	34	599	6487	MAHE	माहे	\N	t
6488	34	600	6488	ARIANKUPPAM	अरियानकुप्पम	\N	t
6489	34	600	6489	OZHUKARAI	ओझुकराई	\N	t
6490	34	600	6490	VILLIANUR	Villianur	\N	t
6491	34	601	6491	YANAM	यानम	\N	t
6492	35	632	6492	DIGLIPUR	दिगलिपुर	\N	t
6493	35	602	6493	FERRARGUNJ	फ़रारगंज	\N	t
6494	35	602	6494	LITTLE ANDAMAN	छोटा अंडमान	\N	t
6495	35	632	6495	MAYABUNDER	मायाबंदर	\N	t
6496	35	602	6496	PROTHRAPUR	प्रोथ्रापुर	\N	t
6497	35	632	6497	RANGAT	रंगत	\N	t
6498	35	603	6498	CAMPBELL BAY	कैम्पबेल खाड़ी	\N	t
6499	35	603	6499	CAR NICOBAR	कार निकोबार	\N	t
6500	35	603	6500	NANCOWRIE	ननकोवायर	\N	t
6501	28	746	6501	Routhulapudi	रौथुलापुडी	\N	t
6502	28	505	6502	RAJAHMUNDRY URBAN	राजमुंदरी शहरी	\N	t
6503	28	746	6503	KAKINADA URBAN	काकीनाडा शहरी	\N	t
6504	2	18	6504	DHARAMSHALA	धर्मशाला	\N	t
6505	10	611	6505	ARWAL	अरवल	अरवल	t
6506	10	611	6506	KALER	कलेर	कलेर	t
6507	10	611	6507	KAPRI	कापरी	करपी	t
6508	10	611	6508	SONBHADRA-BANSI-SURAJPUR	सोनभद्र-बांसी-सूरजपुर	सोनभद्र बंशी सुर्यापूर	t
6509	10	611	6509	KURTHA	कुर्था	कुर्था	t
6510	13	251	6510	SURUHOTO	सुरुहोतो	\N	t
6511	13	614	6511	KIPHIRE	किफायर	\N	t
6512	13	614	6512	PUNGRO	पुंगरो	\N	t
6513	13	614	6513	SITIMI	सिटीमी	\N	t
6514	13	615	6514	LONGLENG	लम्बाई	\N	t
6515	13	615	6515	TAMLU	तमलू	\N	t
6516	15	268	6516	Serchhip	सेरछिप	\N	t
6519	15	268	6519	East Lungdar	पूर्वी लुंगदार	\N	t
6520	15	262	6520	CHAMPHAI	चम्फाई	\N	t
6521	15	263	6521	BILKHAWTHLIR	बिल्खावथ्लिर	\N	t
6522	11	226	6522	Passingdang	पासिंगडांग	\N	t
6523	11	226	6523	KABI TINGDA	काबी टिंगडा	\N	t
6524	11	227	6524	TEMI	विषयों	\N	t
6525	11	227	6525	Wok	कडाई	Sikip	t
6526	11	227	6526	YANGANG	यांगंग	\N	t
6527	11	227	6527	SUMBUK	सुम्बुक	\N	t
6528	11	228	6528	YUKSOM	युकसोम	\N	t
6529	11	228	6529	DENTAM	डेंटम	\N	t
6530	11	742	6530	KALUK	कलुक	\N	t
6531	11	742	6531	DARAMDIN	DARAMDIN	\N	t
6532	11	225	6532	KHAMDONG	खामदोंग	\N	t
6533	11	741	6533	DUGA	दुगा	\N	t
6534	11	225	6534	RAKDONG TINTEK	राकडोंग टिनटेक	\N	t
6535	11	225	6535	RANKA	रांका	\N	t
6536	11	741	6536	RHENOCK	रिनाक	\N	t
6537	11	741	6537	REGHU	रघु	\N	t
6538	2	23	6538	NANKHARI	ननखड़ी	\N	t
6539	1	12	6539	THANA MANDI	थाना मंडी	\N	t
6540	37	6	6540	GM PORA (TRESPONE)	जीएम पोरा (ट्रेस्पोन)	\N	t
6541	37	6	6541	LUNGNAK	लुंगनाक	\N	t
6542	37	9	6542	Saspol	ससपोल	\N	t
6543	37	9	6543	Chuchot	चुचोट	\N	t
6544	37	9	6544	Panamic	पनामिक	\N	t
6545	1	623	6545	TULAIL	तुलैल	\N	t
6546	1	626	6546	WAKOORA	वकूरा	\N	t
6548	18	617	6548	ODALGURI	ओडालगुरी	\N	t
6549	18	617	6549	BHERGAON	भेरगांव	\N	t
6550	18	617	6550	MAZBAT	मज़बत	\N	t
6551	18	617	6551	ROWTA	रौता	\N	t
6552	18	617	6552	KALAIGAON	कलाईगांव	\N	t
6553	18	617	6553	KHOIRABARI	खोइराबारी	\N	t
6554	18	617	6554	BORSOLA	बोरसोला	\N	t
6555	18	617	6555	BECHIMARI	बेचिमारी	\N	t
6556	18	617	6556	DALGAON-SIALMARI	दलगांव-सियालमारी	\N	t
6557	18	617	6557	PUB-MANGALDAI	पब-मंगलदाई	\N	t
6558	18	617	6558	PASCHIM-MANGALDAI	पश्चिम-मंगलदै	\N	t
6559	18	285	6559	HATIDHURA	हाथीधुरा	\N	t
6560	18	618	6560	RANI (PT)	रानी (पीटी)	\N	t
6561	18	618	6561	BEZERA (PT)	बेज़ेरा (पीटी)	\N	t
6562	11	225	6562	MARTAM	मार्तम	\N	t
6563	11	227	6563	JORETHANG	जोरेथांग	\N	t
6564	11	227	6564	NAMTHANG	नामथांग	\N	t
6565	14	254	6565	Henglep	हेंगलेप	\N	t
6566	18	294	6566	Chapor-Salkocha-BTC	चपोर-सलकोचा-बीटीसी	\N	t
6567	18	294	6567	Bilashipara-BTC	बिलाशीपारा-बीटीसी	\N	t
6568	18	294	6568	Mahamaya-BTC	महामाया-बीटीसी	\N	t
6569	18	294	6569	Golakganj-BTC	गोलकगंज-बीटीसी	\N	t
6570	18	294	6570	Rupshi-BTC	रूपशी-बीटीसी	\N	t
6571	14	254	6571	Lamka	लमका	\N	t
6572	14	254	6572	Saikot	सैकोट	\N	t
6573	14	254	6573	Samulamlan	समुलामलान	\N	t
6574	14	254	6574	Sangaikot	संगाईकोट	\N	t
6575	14	254	6575	Singngat	सिंगनगाट	\N	t
6576	14	715	6576	Thanlon	थानलॉन	\N	t
6578	14	254	6578	Tuibong	तुईबोंग	\N	t
6580	14	253	6580	KHENGJOY	खेंजोय	\N	t
6581	14	714	6581	KHOUPUM	ख़ौपुम	\N	t
6595	18	294	6595	Debitola-BTC	डेबिटोला-बीटीसी	\N	t
6606	8	88	6606	CHHOTI SARWAN	छोटी सरवन	\N	t
6607	14	260	6607	LUNGCHONG MEIPHAI	लंगचोंग मेइफाई	\N	t
6608	20	343	6608	HATGAMHARIA	हाटगम्हरिया	\N	t
6609	20	343	6609	ANANDPUR	आनंदपुर	\N	t
6610	20	343	6610	GUDRI	गुदरी	\N	t
6611	20	342	6611	PAKARTANR	पकर्तन	\N	t
6612	20	342	6612	KERSAI	केरसई	\N	t
6613	20	342	6613	BANSJORE	बांसजोर	\N	t
6614	8	101	6614	PILIBANGA	पीलीबंगा	\N	t
6615	8	101	6615	SANGARIA	संगरिया	\N	t
6616	8	101	6616	TIBBI	टिब्बी	\N	t
6617	8	101	6617	RAWATSAR	रावतसर	\N	t
6620	8	117	6620	LASADIYA	लसाडिया	\N	t
6621	3	27	6621	ATTARI	अटारी	\N	t
6623	20	324	6623	SONARAITHARI	सोनारायठारी	\N	t
6624	20	324	6624	MARGOMUNDA	मार्गोमुंडा	\N	t
6625	20	331	6625	ALBERT EKKA	अल्बर्ट एक्का	\N	t
6626	20	322	6626	CHANDRAPURA	चंद्रपुर	\N	t
6627	20	328	6627	KETAR	केतार	\N	t
6628	20	328	6628	DANDA	डंडा	\N	t
6629	20	328	6629	BISHUNPURA	बिशुनपुरा	\N	t
6630	20	328	6630	BARDIHA	बरडीहा	\N	t
6631	20	328	6631	SAGMA	SAGMA	\N	t
6632	20	327	6632	BORAM	बोरम	\N	t
6633	20	327	6633	GURABANDA	गुड़ाबांदा	\N	t
6634	20	335	6634	BARIYATU	बरिअतु	\N	t
6635	20	335	6635	HERHANJ	हेरहंज	\N	t
6636	20	339	6636	NAGRI	नगरी	\N	t
6637	20	339	6637	ITKI	इटकी	\N	t
6638	20	339	6638	RAHE	रहे	\N	t
6639	20	339	6639	KHELARI	खेलारी	\N	t
6641	20	330	6641	BASANTRAY	बसंतराय	\N	t
6642	20	325	6642	PURVI TUNDI	पूर्वी टुंडी	\N	t
6643	20	329	6643	SURIYA	सुरिया	\N	t
6644	20	338	6644	MOHAMADGANJ	मोहम्मदगंज	\N	t
6645	20	338	6645	PIPRA	पिपरा	\N	t
6646	20	338	6646	NAWDIHA BAZAR	नवडीहा बाजार	\N	t
6647	20	338	6647	UNTARI ROAD	उंटारी रोड	\N	t
6648	20	338	6648	NAWA BAZAR	नावा बाजार	\N	t
6649	20	338	6649	PADWA	पड़वा	\N	t
6650	20	338	6650	TARHASI	तरहसी	\N	t
6651	20	334	6651	DOMCHANCH	डोमचांच	\N	t
6652	20	341	6652	KUKRU	कुकरू	\N	t
6653	20	333	6653	FATEHPUR	फ़तेहपुर	\N	t
6654	20	333	6654	KARMATANR VIDYASAGAR	कर्मातंर विद्यासागर	\N	t
6690	20	323	6690	KANHACHATTI	कान्हाचट्टी	\N	t
6691	20	323	6691	MAYURHAND	मयूरहंड	\N	t
6692	32	562	6692	KALIKAVU	कालिकावु	\N	t
6693	32	567	6693	PANAMARAM	पनामारम	\N	t
6694	32	557	6694	PANOOR	पनूर	\N	t
6695	32	557	6695	KALLIASSERI	कालियास्सेरी	\N	t
6696	32	558	6696	PARAPPA	परप्पा	\N	t
6697	32	558	6697	KARADKA	कराडका	\N	t
6698	20	336	6698	KAIRO	कैरो	\N	t
6699	20	336	6699	PESHRAR	पेशरार	\N	t
6701	1	12	6701	DOONGI	डोंगी	\N	t
6707	20	332	6707	DARU	दारु	\N	t
6708	20	332	6708	KATKAMDAG	कटकमदाग	\N	t
6709	20	332	6709	DADI	दादी	\N	t
6710	20	332	6710	TATIJHARIYA	टाटीझरिया	\N	t
6711	20	332	6711	CHALKUSHA	चलकुशा	\N	t
6712	1	1	6712	QAZIGUND (PARTLY)	काजीगुंड (आंशिक रूप से)	\N	t
6714	9	185	6714	KARAUDIKALA	करौदीकला	\N	t
6715	8	93	6715	KHAJUWALA	खाजूवाला	\N	t
6716	20	607	6716	CHITARPUR	चितरपुर	\N	t
6717	20	607	6717	DULMI	डुलमी	\N	t
6718	8	107	6718	BAWADI	बावड़ी	\N	t
6719	8	100	6719	GHARSANA	घड़साना	\N	t
6721	16	272	6721	Lefunga	लेफुंगा	লেফুঙ্গা	t
6723	16	271	6723	Jolaibari	जोलाइबारी	জোলাইবাড়ি	t
6725	16	654	6725	Silachari	सिलाचारी	শিলাছড়ি	t
6727	16	270	6727	Jubarajnagar	जुबराजनगर	যুবরাজনগর	t
6729	16	269	6729	Durgachowmuhani	दुर्गाचौमुहानी	দূর্গা চৌমূহনি	t
6731	6	69	6731	SIHMA	सिहमा	\N	t
6732	8	104	6732	CHITALWANA	चितलवाना	\N	t
6733	6	68	6733	ISMAILABAD	इस्माइलाबाद	\N	t
6734	6	619	6734	PRITHLA	पृथला	\N	t
6735	3	651	6735	Arniwala Shiekh Subhan	अरनीवाला शेख सुभान	ਅਰਨੀਵਾਲਾ ਸ਼ੇਖ ਸੁਭਾਨ	t
6736	3	43	6736	DIRBA	दिर्बा	ਦਿੜ੍ਹਬਾ	t
6737	13	245	6737	Sechu Zubza	सेचु ज़ुब्ज़ा	Sechu Zubza	t
6738	13	245	6738	Botsa	बोत्सा	Botsa	t
6739	13	245	6739	Chunlikha	चुनलिखा	Chunlikha	t
6740	13	246	6740	Chuchuyimlang	Chuchuyimlang	Chuchuyimlang	t
6741	13	246	6741	Tuli	तुली	Tuli	t
6742	13	246	6742	Tsurangkong	त्सुरंगकोंग	Tsurangkong	t
6743	13	250	6743	Changpang	चांगपांग	Changpang	t
6744	13	250	6744	Ralan	रालन	Ralan	t
6745	13	251	6745	Akuhaito	अकुहैतो	Akuhaito	t
6746	13	251	6746	Satoi	सतोई	Satoi	t
6747	13	615	6747	Sakshi	साक्षी	Sakshi	t
6748	13	244	6748	CHUMUKEDIMA	चुमुकेदिमा	CHUMUKEDIMA	t
6749	13	244	6749	AGHUNAQA	अघुनाका	AGHUNAQA	t
6750	13	247	6750	Aboi	अबोई	Aboi	t
6751	13	247	6751	ANGJANGYANG	आंगजंगयांग	ANGJANGYANG	t
6752	13	249	6752	PANSO	PANSO	PANSO	t
6753	13	248	6753	WEZIHO	वेज़िहो	WEZIHO	t
6754	13	248	6754	CHETHEBA	चेथेबा	CHETHEBA	t
6755	13	248	6755	CHIZAMI	चिज़ामी	CHIZAMI	t
6756	13	613	6756	ATHIBUNG	एथिबंग	ATHIBUNG	t
6757	13	614	6757	LONGMATRA	लोंगमात्रा	LONGMATRA	t
6758	13	614	6758	KHONSA	खोंसा	KHONSA	t
6776	6	69	6776	NIZAMPUR	निज़ामपुर	NIZAMPUR	t
6777	6	69	6777	SATNALI	सतनाली	\N	t
6778	6	75	6778	MURTHAL	मुरथल	\N	t
6779	3	662	6779	GHAROTA	घरोटा	\N	t
6780	16	269	6780	Raishyabari	रायश्याबारी	রইস্যাবাড়ি	t
6781	16	269	6781	Ganganagar	गंगानगर	গঙ্গানগর	t
6782	16	654	6782	Tepania	तेपनिया	টেপানিয়া	t
6783	16	270	6783	Kalacherra	कालचेर्रा	কালাছেড়া	t
6784	16	270	6784	Laljuri	लालजुरी	লালজুড়ি	t
6785	16	655	6785	Chandipur	चांदीपुर	চন্ডিপুর	t
6786	16	653	6786	Charilam	चारिलम	চড়িলাম	t
6787	16	653	6787	Mohanbhog	मोहनभोग	মোহনভোগ	t
6788	16	271	6788	Poangbari	पोंगबारी	পোআংবাড়ি	t
6789	16	271	6789	Bharat Chandra Nagar	भरत चंद्र नगर	ভারত চন্দ্র নগর	t
6790	16	272	6790	Old Agartala	पुराना अगरतला	পুরাতন আগরতলা	t
6791	16	272	6791	Bamutia	बमुटिया	বামুটিয়া	t
6792	16	272	6792	Belbari	बेलबाड़ी	বেলবাড়ি	t
6794	12	666	6794	PONGCHAU	पोंगचौ	PONGCHAU	t
6796	12	666	6796	NIAUSA	एनआईएयूएसए	NIAUSA	t
6798	12	241	6798	LIMEKING	चूना लगाना	\N	t
6799	12	241	6799	PAYENG	Payeng	\N	t
6800	12	241	6800	CHETAM	चेतम	\N	t
6801	12	241	6801	BARIRIJO	बैरिरिजो	\N	t
6802	12	718	6802	PUCHI GEKO	पुची गेको	\N	t
6803	12	241	6803	Siyum	सियुम	\N	t
6804	12	242	6804	Nafra	नफरा	\N	t
6805	12	242	6805	Singchung	सिंगचुंग	\N	t
6806	12	238	6806	KITPI	KITPI	\N	t
6807	12	238	6807	ZEMITHANG DUDUNGHAR	ज़ेमिथांग डुडुन्घर	\N	t
6808	12	238	6808	MUKTO BONGKHAR	मुक्तो बोंगखार	\N	t
6810	12	237	6810	MENGIO	मेंगियो	\N	t
6811	12	237	6811	BORUM	बोरम	\N	t
6812	12	237	6812	BALIJAN	बलियाजन	\N	t
6813	12	237	6813	KIMIN	किमिन	\N	t
6814	12	229	6814	Khimiyang	खिमियांग	\N	t
6815	12	229	6815	Manmao	मनमाओ	\N	t
6816	12	229	6816	Diyun	दियूं	Diyun	t
6817	12	229	6817	Vijoynagar	विजयनगर	\N	t
6819	8	92	6819	BIJOLIYA	बिजोलिया	BIJOLIYA	t
6820	8	102	6820	Jalsu	जालसू	Jalsu	t
6821	8	102	6821	PAOTA	पाओटा	\N	t
6822	8	88	6822	GANGAR TALAI	गांगर तलाई	GANGAR TALAI	t
6823	8	97	6823	LAWAN	लॉन	LAWAN	t
6824	8	113	6824	Chauth Ka Barwara	चौथ का बरवाड़ा	Chauth Ka Barwara	t
6825	8	90	6825	KALYANPUR	कल्याणपुर	KALYANPUR	t
6826	8	99	6826	JOTHARI	जोथारी	JHOTHARI	t
6827	8	88	6827	ARTHUNA	अर्थुना	ARTHUNA	t
6828	8	88	6828	TALWARA	तलवाड़ा	TALWARA	t
6829	28	745	6829	NELLIPAKA	नेलिपाका	NELLIPAKA	t
6830	8	90	6830	Patodi	पाटोदी	\N	t
6831	8	107	6831	SEKHALA	सेखाला	SEKHALA	t
6832	8	107	6832	DECHU	देचु	\N	t
6833	8	90	6833	SAMDARI	समदड़ी	\N	t
6834	8	90	6834	GADRA ROAD	गडरा रोड	\N	t
6835	8	99	6835	SABLA	सबला	SABLA	t
6836	8	99	6836	CHIKHALI	चिखली	CHIKHALI	t
6837	8	99	6837	GALIYAKOAT	गलियाकोट	GALIYAKOAT	t
6838	8	99	6838	DOVADA	डोवाडा	DOVADA	t
6839	8	90	6839	GIRA	गिरा	GIRA	t
6840	8	90	6840	SEDWA	सेड़वा	SEDWA	t
6841	30	552	6841	Dharbandora	धारबंदोरा	\N	t
6842	8	90	6842	GUDHAMALANI	गुढ़ामालानी	GUDHAMALANI	t
6843	8	90	6843	RAMSAR	रामसर	RAMSAR	t
6844	8	90	6844	DHANAU	धनौ	DHANAU	t
6845	8	105	6845	BHAWANI MANDI	भवानीमंडी	\N	t
6846	8	107	6846	LOHAWAT	लोहावट	\N	t
6847	8	107	6847	BAPINI	बापिनी	\N	t
6848	8	117	6848	SEMARI	सेमरी	SEMARI	t
6849	8	117	6849	SAYRA	सायरा	SAYRA	t
6850	8	117	6850	PHALASIYA	फलासिया	PHALASIYA	t
6851	8	117	6851	RISHBHDEO	ऋषभदेव	RISHBHDEO	t
6852	8	107	6852	PEEPAD SAHAR	पीपाड़शहर	\N	t
6853	8	105	6853	AKLERA	अकलेरा	\N	t
6854	8	110	6854	NAWA	नवा	NAWA	t
6855	8	107	6855	TINWARI	तिंवरी	\N	t
6856	8	114	6856	PATAN	पाटन	PATAN	t
6857	8	110	6857	KHINVSAR	खींवसर	KHINVSAR	t
6858	8	96	6858	BIDASAR	बीदासर	Bidasar	t
6859	8	110	6859	MOLASAR	मोलसर	MOLASAR	t
6860	8	86	6860	SARWAR	सरवर	SARWAR	t
6861	1	1	6861	Anantnag	अनंतनाग	Anantnag	t
6862	1	5	6862	Arnia	अरनिया	Arnia	t
6863	1	5	6863	Bhalwal Brahmana	भलवाल ब्राह्मणा	Bhalwal Brahmana	t
6864	1	5	6864	Maira Mandrian	मायरा मैंड्रियन	Maira Mandrian	t
6865	1	5	6865	Chowki Choura	चौकी चौरा	Chowki Choura	t
6866	1	5	6866	Samwan	सामवां	Samwan	t
6867	1	5	6867	Nagrota	नगरोटा	Nagrota	t
6868	1	5	6868	Mandal Phallain	मंडल फालैन	Mandal Phallain	t
6869	8	100	6869	VIJAINAGAR	विजयनगर	VIJAINAGAR	t
6871	8	98	6871	SAIPAU	सैपऊ	SAIPAU	t
6875	1	13	6875	Harwan Rural Area Dara	हरवन ग्रामीण क्षेत्र दारा	Harwan Rural Area Dara	t
6876	1	13	6876	Khanmoh	खानमोह	Khanmoh	t
6877	1	625	6877	Keller	केलर	Keller	t
6878	1	625	6878	Kanji Ullar	कांजी उल्लार	Kanji Ullar	t
6879	1	625	6879	Ramnagri	रामनगरी	Ramnagri	t
6880	1	625	6880	Imamsahib	इमामसाहब	Imamsahib	t
6881	1	625	6881	Kaprin	काप्रिन	Kaprin	t
6882	1	625	6882	Chitragam	चित्रगाम	Chitragam	t
6883	1	625	6883	Zainpora	ज़ैनपोरा	Zainpora	t
6884	1	625	6884	Harman	harman	Harman	t
6885	1	626	6885	Sherpathri	शेरपथरी	Sherpathri	t
6886	1	626	6886	Safapora	सफापोरा	Safapora	t
6887	1	626	6887	Gund	गुंड	Gund	t
6889	1	622	6889	Kund	कुंड	Kund	t
6890	1	622	6890	Manzgam	मंज़गाम	Manzgam	t
6891	1	622	6891	Frisal	फ्रिसल	Frisal	t
6892	1	622	6892	Pombay	पोम्बे	Pombay	t
6893	1	622	6893	Behibag	बेहीबाग	Behibag	t
6894	1	622	6894	D K Marg	डी के मार्ग	D K Marg	t
6895	1	11	6895	Awantipora	अवंतिपुरा	Awantipora	t
6896	1	11	6896	Newa	नया	Newa	t
6897	1	11	6897	Litter	कूड़ा	Litter	t
6898	1	11	6898	Aripal	अरिपाल	Aripal	t
6899	1	11	6899	Dadsara	ददसरा	Dadsara	t
6900	1	11	6900	Shadimarg	शादीमार्ग	Shadimarg	t
6901	1	620	6901	Palmar	हथेली का	Palmar	t
6902	1	620	6902	Trigam	त्रिगाम	Trigam	t
6903	1	620	6903	Thakraie	ठाकराई	Thakraie	t
6904	1	620	6904	Bunjwah	बंजवाह	Bunjwah	t
6905	1	620	6905	Mughalmaidan	मुगलमैदान	Mughalmaidan	t
6906	3	34	6906	MEHATPUR	मेहतपुर	MEHATPUR	t
6907	8	94	6907	BUNDI	बूंदी	BUNDI	t
6908	1	623	6908	Aloosa	आलूसा	Aloosa	t
6909	1	623	6909	Bonkoot	बोनकूट	Bonkoot	t
6910	1	623	6910	Arin	अरिन	Arin	t
6911	1	623	6911	Naidkhay	नाइदखाय	Naidkhay	t
6912	1	623	6912	Ganstan	गणस्तान	Ganstan	t
6913	1	623	6913	Nowgam	नौगाम	Nowgam	t
6914	1	623	6914	Baktoor	बक्तूर	Baktoor	t
6915	1	2	6915	Parnewa	परनेवा	Parnewa	t
6916	1	2	6916	Sukhnag Hard Panzoo	सुखनाग हार्ड पंजू	Sukhnag Hard Panzoo	t
6917	1	2	6917	Waterhail	वाटरहेल	Waterhail	t
6918	1	2	6918	Pakherpora	पखेरपोरा	Pakherpora	t
6919	1	2	6919	Charisharief	चैरीशरीफ़	Charisharief	t
6920	1	2	6920	Surasyar	सुरस्यार	Surasyar	t
6921	1	2	6921	Soibugh	सोइबुघ	Soibugh	t
6922	1	2	6922	Rathsun	रथसुन	Rathsun	t
6923	1	2	6923	S K Pora	एस के पोरा	S K Pora	t
6924	1	14	6924	Jaganoo	जगानू	Jaganoo	t
6925	1	14	6925	Khoon	खून	Khoon	t
6926	1	14	6926	Kulwanta	कुलवंता	Kulwanta	t
6927	1	14	6927	Latti	लाटी	Latti	t
6928	1	14	6928	Moungri	मौंगरी	Moungri	t
6929	1	14	6929	Narsoo	नरसू	Narsoo	t
6930	1	14	6930	Chanunta Dalsar	चनुनता दलसर	Chanunta  Dalsar	t
6931	1	14	6931	Parli Dhar	पारली धार	Parli Dhar	t
6932	1	14	6932	Sewna	सेवना	Sewna	t
6933	1	14	6933	Tikri	टिकारी	Tikri	t
6934	1	624	6934	Nud	नग्न	Nud	t
6935	1	624	6935	Sumb	सुम्ब	Sumb	t
6936	1	624	6936	Rajpura	राजपुरा	Rajpura	t
6937	1	624	6937	Ramgarh	रामगढ़	Ramgarh	t
6938	1	627	6938	Bamagh	बामाघ	Bamagh	t
6939	1	627	6939	Katra	कटरा	Katra	t
6940	1	627	6940	Panthal	पंथाल	Panthal	t
6941	1	627	6941	Thuroo	थुरू	Thuroo	t
6942	1	627	6942	Jig Bagli	जिग बागली	Jig bagli	t
6943	1	627	6943	Thakrakote	ठकराकोट	Thakrakote	t
6944	1	627	6944	Gulab Garh	गुलाब गढ़	Gulab Garh	t
6945	1	627	6945	Chassana	चौसाना	Chassana	t
6946	1	621	6946	Batote	बटोटे	Batote	t
6947	1	621	6947	Rajgarh	राजगढ़	Rajgarh	t
6948	1	621	6948	Ukhral	उखराल	Ukhral	t
6949	1	621	6949	Sangaldan	संगलदान	Sangaldan	t
6950	1	621	6950	Gundi Dharam	गुंडी धरम	Gundi Dharam	t
6951	1	621	6951	Gandhri	गांधारी	Gandhri	t
6952	1	621	6952	Khari	खारी	Khari	t
6953	1	12	6953	Budhal New	बुद्धल नया	Budhal New	t
6954	1	12	6954	Khawas	खवास	Khawas	t
6955	1	12	6955	Panjgrian	पंजग्रियां	Panjgrian	t
6956	1	12	6956	Qila Darhal	किला दरहाल	Qila Darhal	t
6957	1	12	6957	Moughla	मुग़ला	Moughla	t
6958	1	12	6958	Seri	सेरी	Seri	t
6959	1	12	6959	Dhangri	ढांगरी	Dhangri	t
6960	1	12	6960	Siot	सियोट	Siot	t
6961	1	12	6961	Lamberi	लम्बेरी	Lamberi	t
6962	1	12	6962	Planger	प्लांजर	Planger	t
6963	1	10	6963	Nangali Sahib Sain Baba	नंगाली साहिब सैन बाबा	Nangali Sahib Sain Baba	t
6964	1	10	6964	Sathra	सथरा	Sathra	t
6965	1	10	6965	Loran	लोरन	Loran	t
6966	1	10	6966	Mankote	मनकोट	Mankote	t
6967	1	10	6967	Lassana	लसाना	Lassana	t
6968	1	7	6968	Duggain	डुग्गैन	Duggain	t
6969	1	7	6969	Baggan	बग्गन	Baggan	t
6970	1	7	6970	Bhoond	भूण्ड	Bhoond	t
6971	1	7	6971	Mahanpur	महानपुर	Mahanpur	t
6972	1	7	6972	Dhar Mahanpur	धार महानपुर	Dhar Mahanpur	t
6973	1	7	6973	Mandli	मंदली	Mandli	t
6974	1	7	6974	Nagrota Gujroo	नगरोटा गुजरू	Nagrota Gujroo	t
6975	1	7	6975	Keerian Gangyal	कीरियन गंग्याल	Keerian Gangyal	t
6976	1	7	6976	Nagri	नगरी	Nagri	t
6977	1	7	6977	Dinga Amb	डिंगा अंब	Dinga Amb	t
6978	1	7	6978	Marheen	मरहीं	Marheen	t
6979	1	5	6979	Kharah Balli	खराह बल्ली	Kharah Bhalli	t
6980	1	5	6980	Pragwal	प्रगवाल	Pragwal	t
6981	1	5	6981	Mathwar	मथवार	Mathwar	t
6982	1	5	6982	Suchetgarh	सुचेतगढ़	Suchetgarh	t
6983	1	4	6983	Kastigarh	कास्तीगढ़	Kastigarh	t
6984	1	4	6984	Khellani	खेलानी	Khellani	t
6985	1	4	6985	Chiralla	चिरल्ला	Chiralla	t
6986	1	4	6986	Kahara	कहारा	Kahara	t
6987	1	4	6987	Bhalla	भल्ला	Bhalla	t
6988	1	4	6988	Dali Udhyanpur	डाली उधयनपुर	Dali Udhyanpur	t
6989	1	4	6989	Changa	चांगा	Changa	t
6990	1	4	6990	Jakyas	जक्यास	Jakyas	t
6991	1	4	6991	Chilli Pingal	मिर्च पिंगल	Chilli Pingal	t
6992	1	8	6992	Keran	केरन	Keran	t
6993	1	8	6993	Meliyal	मेलियाल	Meliyal	t
6994	1	8	6994	Reddi Chowkibal	रेड्डी चौकीबल	Reddi Chowkibal	t
6995	1	8	6995	Qadirabad	कादिराबाद	Qadirabad	t
6996	1	8	6996	Drugmulla	द्रुगमुल्ला	Drugmulla	t
6997	1	8	6997	Nutnoosa	नटनोसा	Nutnoosa	t
6998	1	8	6998	Hayhama	हाहामा	Hayhama	t
6999	1	8	6999	Machil	माचिल	Machil	t
7000	1	8	7000	Tarathpora	ताराथपोरा	Tarathpora	t
7001	1	8	7001	Magam	मागम	Magam	t
7002	1	8	7002	Handwara	हंदवाड़ा	Handwara	t
7003	1	8	7003	Mawar Kalamabad	मावर कलामाबाद	Mawar Kalamabad	t
7004	1	8	7004	Qaziabad SUPERNAGAMA	क़ाज़ियाबाद सुपरनगामा	Qaziabad SUPERNAGAMA	t
7006	1	3	7006	Bijhama	बिझामा	Bijhama	t
7007	1	3	7007	Chandil Wangam	चांडिल वांगम	Chandil Wangam	t
7008	1	3	7008	Hardaboora	हरदाबूरा	Hardaboora	t
7009	1	3	7009	Kandi Rafiabad	कंडी रफियाबाद	Kandi Rafiabad	t
7010	1	3	7010	Khaipora	खाईपोरा	Khaipora	t
7011	1	3	7011	Lalpora	लालपोरा	Lalpora	t
7012	1	3	7012	Nadihal	नदिहाल	Nadihal	t
7013	1	3	7013	Narwah	नरवा	Narwah	t
7014	1	3	7014	Noorkah	नूरका	Noorkah	t
7015	1	3	7015	Paranpeela	परनपीला	Paranpeela	t
7016	1	3	7016	Sangrama	संग्राम	Sangrama	t
7017	1	3	7017	Sherabad Khore	शेराबाद खोर	Sherabad Khore	t
7018	1	3	7018	Tujjar Sharief	तुज्जर शरीफ	Tujjar Sharief	t
7019	1	3	7019	Wailoo	वेलू	Wailoo	t
7020	1	1	7020	Bijibehara	बिजिबहरा	Bijibehara	t
7021	1	1	7021	Chathergul	चैथरगुल	Chathergul	t
7022	1	1	7022	Hiller Shahabad	हिलेर शाहाबाद	Hiller Shahabad	t
7023	6	71	7023	SANAULI KHURD	सनौली खुर्द	SANAULI KHURD	t
7024	8	91	7024	PAHARI	पहाड़ी	PAHARI	t
7025	12	678	7025	LEKANG	लेकांग	\N	t
7027	12	230	7027	Anelih Arzu	एनेलिह आरज़ू	Anelih Arzu	t
7028	12	230	7028	ETALIN MALINYE	एतालिन मालिनी	ETALIN MALINYE	t
7029	12	666	7029	KANUBARI	कनुबारी	\N	t
7030	12	666	7030	WAKKA	वक्का	\N	t
7031	1	1	7031	Quimoh Anantnag District Part	क्विमोह अनंतनाग जिला भाग	Quimoh Anantnag District Part	t
7032	1	1	7032	Vessu	वेसु	Vessu	t
7033	1	1	7033	Verinag	वेरीनाग	Verinag	t
7034	1	1	7034	Pahalgam	पहलगाम	Pahalgam	t
7035	1	1	7035	Larnoo	लारनू	Larnoo	t
7036	1	1	7036	Sagam	सगम	Sagam	t
7037	1	5	7037	Miran Sahib	मीरां साहिब	Miran Sahib	t
7038	37	6	7038	Soudh	सौंध	Soudh	t
7039	37	6	7039	Bhimbat	भीमबट	Bhimbat	t
7040	37	6	7040	Pashkum	पशकुम	Pashkum	t
7041	37	6	7041	Lotsum	लोट्सम	Lotsum	t
7042	37	6	7042	Barsoo	बरसू	Barsoo	t
7043	37	6	7043	Karsha	करशा	Karsha	t
7044	37	9	7044	Thiksay	थिकसे	Thiksay	t
7045	37	9	7045	Nimoo	निम्मो	Nimoo	t
7046	37	9	7046	Rong	रोंग	Rong	t
7047	37	9	7047	Rupsho	रूपशो	Rupsho	t
7048	37	9	7048	Turtuk	तुरतुक	Turtuk	t
7049	37	9	7049	Sukerbachan	सुकरबचन	Sukerbachan	t
7050	37	9	7050	Singay Lalok WANLA	सिंगे ललोक वानला	Singay Lalok Wanla	t
7051	1	624	7051	Bari Brahmana	बाड़ी ब्राह्मणा	Bari Brahmana	t
7052	12	235	7052	DAMBUK	दमबुक	DAMBUK	t
7053	12	232	7053	Pasighat	पासीघाट	\N	t
7054	12	232	7054	Ruksin	रुक्सिन	\N	t
7055	12	679	7055	Riga	रीगा	\N	t
7056	12	719	7056	Ramle Bango	रामले बांगो	\N	t
7058	12	243	7058	Along East	पूर्व के साथ	\N	t
7059	12	725	7059	Manigoan	मनिगांव	\N	t
7060	12	719	7060	Likabali	लीकाबाली	\N	t
7061	12	243	7061	Darak	दराक	\N	t
7062	12	724	7062	Daring	साहसी	\N	t
7063	8	93	7063	PANCHOO	पंचू	PANCHOO	t
7064	8	108	7064	Mandrayal	मंडरायल	Mandrayal	t
7066	12	240	7066	GEKU	गेकु	\N	t
7067	12	240	7067	SINGA GELLING	सिंगा गेलिंग	\N	t
7068	12	240	7068	JENGGING	जेंगिंग	\N	t
7069	12	628	7069	CHAGLAGAM	चागलागम	\N	t
7070	12	628	7070	MANCHAL	मनचल	\N	t
7071	12	231	7071	Bana	बाना	\N	t
7072	12	231	7072	Pipu	पीपू	\N	t
7073	12	231	7073	Khenewa	खेनेवा	\N	t
7074	12	723	7074	Seijosa	सीजोसा	\N	t
7075	12	236	7075	PISTANA	पिस्ताना	PISTANA	t
7076	12	239	7076	Namsang	नामसांग	\N	t
7077	12	239	7077	Khonsa	खोंसा	\N	t
7078	12	239	7078	Lazu	लाज़ू	\N	t
7079	12	233	7079	SANGRAM	संग्राम	\N	t
7080	12	233	7080	SARLI	सरली	\N	t
7081	12	677	7081	PIPSORANG	पिप्सोरंग	\N	t
7082	12	233	7082	PARSIPARLO	पार्सिपार्लो	\N	t
7083	12	677	7083	YANGTE	यांग्ते	\N	t
7084	12	677	7084	GANGTE	गंगटे	\N	t
7085	3	36	7085	Maloud	मलौद	\N	t
7086	1	13	7086	EIDGAH	ईदगाह	EIDGAH	t
7087	1	13	7087	Qamarwari	क़मरवारी	Qamarwari	t
7088	1	11	7088	ICHEGOZA	इचेगोज़ा	\N	t
7089	2	15	7089	Shree Naina Devi	श्री नैना देवी	\N	t
7090	12	724	7090	TIRBIN	तिरबिन	TIRBIN	t
7091	3	29	7091	Jaitu	जैतू	ਜੈਤੋ	t
7092	6	701	7092	CHARKHI DADRI	चरखी दादरी	\N	t
7093	6	60	7093	TIGAON	तिगांव	\N	t
7094	6	61	7094	NAGPUR	नागपुर	\N	t
7095	6	64	7095	BADLI	बादली	\N	t
7096	6	65	7096	UJHANA	उझाना	\N	t
7097	6	66	7097	DHAND	ढांड	\N	t
7098	6	67	7098	MUNAK	मुनक	\N	t
7099	6	67	7099	KUNJPURA	कुंजपुरा	\N	t
7100	6	68	7100	PIPLI	पिपली	\N	t
7101	6	604	7101	INDRI	इंद्री	\N	t
7102	6	604	7102	PINGWAN	पिनगवां	\N	t
7103	6	619	7103	BADOLI	बड़ौली	\N	t
7104	6	72	7104	DAHINA	दाहिना	\N	t
7105	6	76	7105	PARTAP NAGAR	प्रताप नगर	\N	t
7106	6	701	7106	BAUND	बाउंड	\N	t
7107	6	701	7107	JHOJHU	झोझू	\N	t
7108	24	444	7108	Waghai	वाघई	વધઈ	t
7109	24	444	7109	Subir	सुबीर	સુબીર	t
7110	9	160	7110	KUBERNATH	कुबेरनाथ	KUBERNATH	t
7111	20	325	7111	KALIASOL	कलियासोल	\N	t
7112	20	325	7112	Egarkund	एगरकुंड	\N	t
7113	8	117	7113	JHALLARA	झल्लारा	झालरा	t
7114	8	117	7114	KURABAD	कुराबड़	\N	t
7115	19	320	7115	KALYANI	कल्याणी	KALYANI	t
7116	24	453	7116	KHERGAM	खेरगाम	ખેરગામ	t
7117	24	443	7117	JESAR	जेसर	જેસર	t
7118	24	451	7118	JOTANA	जोताना	જોટાણા	t
7119	24	441	7119	LAKHANI	लाखानी	લાખણી	t
7120	24	455	7120	SANKHESHWAR	शंखेश्वर	શંખેશ્વર	t
7121	24	455	7121	SARASWATI	सरस्वती	સરસ્વતી	t
7123	24	462	7123	VAPI	वापी	વાપી	t
7124	24	445	7124	SINGVAD	सिंगवाड	સીંગવડ	t
7126	24	461	7126	DESAR	देसर	ડેસર	t
7127	24	641	7127	DOLVAN	डोल्वन	ડોલવણ	t
7128	24	450	7128	GALTESHWAR	गलतेश्वर	ગલતેશ્વર	t
7129	24	452	7129	GARUDESHWAR	गरुड़ेश्वर	ગરૂડેશ્વર	t
7130	24	641	7130	KUKARMUNDA	कुकरमुंडा	કુકરમુંડા	t
7131	24	450	7131	VASO	वासो	વસો	t
7132	24	445	7132	SANJELI	संजेली	સંજેલી	t
7133	24	457	7133	VINCHHIYA	विंछिया	વીંછીયા	t
7134	24	458	7134	POSHINA	पॉशिना	પોશીના	t
7135	24	441	7135	SUIGAM	सुइगाम	સુઇગામ	t
7136	24	460	7136	THANGADH	थानगढ़	થાનગઢ	t
7137	11	741	7137	PARKHA	पारखा	PARKHA	t
7138	11	228	7138	ARITHANG CHONGRANG	अरिथांग चोंगरंग	ARITHANG CHONGRANG	t
7139	11	228	7139	HEE MARTAM	हाय मार्टम	HEE MARTAM	t
7140	11	742	7140	CHUMBONG CHAKUNG	चुम्बोंग चाकुंग	CHUMBONG CHAKUNG	t
7141	11	742	7141	MANGALBAREY	मंगलाबरी	MANGALBAREY	t
7142	36	501	7142	ADILABAD RURAL	आदिलाबाद ग्रामीण	ఆదిలాబాద్ రూరల్	t
7143	36	501	7143	MAVALA	मावला	మావల	t
7144	22	384	7144	BAIKUNTHPUR	बैकुंठपुर	बैकुंठपुर	t
7145	12	239	7145	DADAM	दादा	DADAM	t
7146	12	239	7146	BORDURIA	बोर्डुरिया	BORDURIA	t
7149	12	678	7149	NAMSAI	नामसाई	NAMSAI	t
7150	12	678	7150	CHOWKHAM	चौखम	CHOWKHAM	t
7151	18	612	7151	MANIKPUR PART	मानिकपुर भाग	\N	t
7152	14	256	7152	PATSOI	पटसोई	PATSOI	t
7153	14	256	7153	HIYANGTHANg	हियांगथांग	HIYANGTHANG	t
7154	14	252	7154	Nambol	नम्बोल	Nambol	t
7155	24	438	7155	Dholera	धोलेरा	ધોલેરા	t
7156	24	668	7156	Bodeli	बोडेली	બોડેલી	t
7157	24	442	7157	Netrang	नेत्रंग	નેત્રંગ	t
7158	24	675	7158	GirGadhda	गिरगढ़ड़ा	ગીર ગઢડા	t
7159	14	259	7159	LILONG CD BLOCK	लिलॉन्ग सीडी ब्लॉक	\N	t
7160	14	259	7160	WANGJING CD BLOCK	वांगजिंग सीडी ब्लॉक	\N	t
7161	14	255	7161	KSHETRIGAO CD BLOCK	क्षेत्रिगाओ सीडी ब्लॉक	\N	t
7162	14	255	7162	KEIRAO CD BLOCK	केइराओ सीडी ब्लॉक	\N	t
7164	14	713	7164	BOROBEKRA CD BLOCK	बोरोबेक्रा सीडी ब्लॉक	\N	t
7178	14	711	7178	LANGMEIDONG	लैंगमीडोंग	\N	t
7179	12	229	7179	YATDAM	यतदाम	YATDAM	t
7180	17	663	7180	RERAPARA	रेरापारा	RERAPARA	t
7181	17	278	7181	DEMDEMA	डेमडेमा	DEMDEMA	t
7182	17	276	7182	BHOIRYMBONG	भोइरीम्बोंग	BHOIRYMBONG	t
7183	17	274	7183	SOHIONG	सोहियोंग	SOHIONG	t
7184	17	656	7184	BAJENGDOBA	बजेंगडोबा	BAJENGDOBA	t
7185	17	274	7185	MAWLAI	मावली	MAWLAI	t
7186	17	274	7186	MAWPAT	मावपाट	MAWPAT	t
7187	14	255	7187	Heingang CD Block	हिंगांग सीडी ब्लॉक	\N	t
7188	14	255	7188	Sawombung CD Block	सावोमबुंग सीडी ब्लॉक	\N	t
7189	36	501	7189	Bheempur	भीमपुर	భీంపూర్	t
7190	36	501	7190	Sirikonda	सिरिकोंडा	సిరికొండ	t
7191	36	501	7191	Gadiguda	गादीगुड़ा	గడిగూడ	t
7192	36	684	7192	Bheemaram	भीमाराम	భీమారం	t
7193	36	684	7193	Naspur	नासपुर	నస్పూరు	t
7194	36	684	7194	Hajipur	हाजीपुर	హజిపూర్	t
7195	36	684	7195	Kannepally	कन्नेपल्ली	కన్నేపల్లి	t
7196	36	680	7196	Soan	सोन	సోన్	t
7197	36	680	7197	Narsapur G	नरसापुर जी	నర్సాపూర్ (జి)	t
7198	36	680	7198	Dasturabad	दस्तूराबाद	దస్తూరబాద్	t
7199	36	680	7199	Pembi	पेम्बी	పెంబి	t
7200	36	680	7200	Basar	बसर	బాసర	t
7201	36	699	7201	Lingapur	लिंगपुर	లింగాపూర్	t
7202	36	699	7202	Penchicalpet	पेंचिकलपेट	పెంచికల్ పేట్	t
7203	36	699	7203	Chintalamanepally	चिंतालमनेपल्ली	చింతాల మానెపల్లి	t
7204	36	508	7204	Kothapally	कोथापल्ली	కొత్తపల్లి	t
7205	36	508	7205	Ganneruvaram	गन्नेरुवरम	గన్నేరువరం	t
7206	36	508	7206	Ellandakunta	एल्लांडाकुंटा	ఇల్లంతకుంట	t
7207	36	681	7207	Beerpur	बीरपुर	బీర్ పూర్	t
7208	36	681	7208	Jagitial Rural	जगितियाल ग्रामीण	జగిత్యాల రూరల్	t
7209	36	681	7209	Buggaram	बुग्गाराम	బుగ్గారం	t
7210	36	687	7210	Palimela	पालीमेला	పలిమెల	t
7211	36	695	7211	Rajoli	रजौली	రాజోలి	t
7212	36	685	7212	Bibipet	बिबिपेट	బీబీపేట్	t
7438	8	98	7438	SARMATHURA	सरमथुरा	\N	t
7213	36	685	7213	Nasurullabad	नसरुल्लाबाद	నసురుల్లాబాద్	t
7214	36	685	7214	Rajampet	राजमपेट	రాజంపేట	t
7215	36	508	7215	Karimnagar Rural I	करीमनगर ग्रामीण I	కరీంనగర్ రూరల్-I	t
7216	36	688	7216	Gangaram	गंगाराम	గంగారం	t
7217	36	688	7217	Peddavangara	पेद्दावंगारा	పెద్దవంగర	t
7218	36	721	7218	Krishna	कृष्णा	కృష్ణ	t
7219	36	512	7219	Moosapet	मूसापेट	మూసాపేట్	t
7220	36	700	7220	Dundigal Gandimaisamma	डंडीगल गांडीमैसम्मा	దుండిగల్ గండిమైసమ్మ	t
7221	36	700	7221	Medipally	मेडिपल्ली	మేడిపల్లి	t
7222	36	514	7222	Madugulapally	मदुगुलापल्ली	మడుగులపల్లి	t
7223	36	514	7223	Tirumalagiri Sagar	तिरुमलागिरि सागर	తిరుమలగిరి సాగర్	t
7224	36	516	7224	Mugpal	मुगपाल	ముగ్పాల్	t
7225	36	518	7225	Kadthal	कड़थल	కడ్తాల్	t
7226	36	696	7226	Ananthagiri	Ananthagiri	అనంతగిరి	t
7228	36	693	7228	Srirangapur	श्रीरंगपुर	శ్రీరంగాపూర్	t
7229	36	686	7229	Khazipet	खाजीपेट	ఖాజీపేట్	t
7230	36	522	7230	Khila Warangal	खिला वारंगल	ఖిలా వరంగల్	t
7231	36	522	7231	Warangal	वारंगल	వరంగల్	t
7232	36	690	7232	Chunchupalli	चुंचुपल्ली	చుంచుపల్లి	t
7233	36	690	7233	Laxmidevipalli	लक्ष्मीदेवीपल्ली	లక్ష్మిదేవిపల్లి	t
7234	36	690	7234	Sujathanagar	सुजातानगर	సుజాతనగర్	t
7235	36	682	7235	Anthergaon	अंथेरगांव	అంతర్ గాం	t
7236	36	682	7236	Palakurthy	पालकुर्थी	పాలకుర్తి	t
7237	36	682	7237	Ramagiri	रामगिरी	రామగిరి	t
7238	36	683	7238	Thangallapalli	थंगल्लापल्ली	తంగళ్ల పల్లి	t
7239	36	683	7239	Vemulawada Rural	वेमुलावाड़ा ग्रामीण	వేములవాడ రూరల్	t
7240	36	683	7240	Rudrangi	रुद्रांगी	రుద్రంగి	t
7241	36	683	7241	Veernapalli	वीरनापल्ली	వీర్న పల్లి	t
7242	36	516	7242	Nizamabad North	निज़ामाबाद उत्तर	నిజామాబాదు నార్త్	t
7243	36	516	7243	Indalwai	इंदलवाई	ఇందల్ వాయి	t
7244	36	516	7244	Mendora	मेंडोरा	మెండొర	t
7245	36	516	7245	Mupkal	मुपकल	ముప్ కాల్	t
7246	36	516	7246	Yergatla	Yergatla	ఎర్ గట్ల	t
7247	36	516	7247	Rudrur	रुद्रुर	రుద్రూర్	t
7248	36	685	7248	Ramareddy	रामारेड्डी	రామారెడ్డి	t
7249	36	685	7249	Pedda Kodapgal	पेद्दा कोडापगल	పెద్ద కోడపగల్	t
7250	36	686	7250	Velair	वेलेयर	వేలేరు	t
7251	36	686	7251	Inavole	इनवोल	ఐనవోలు	t
7252	36	687	7252	Tekumatla	तेकुमातला	టేకుమట్ల	t
7253	36	720	7253	Kannaigudem	कन्नैगुडेम	కన్నాయిగూడెం	t
7254	36	689	7254	Tharigoppula	थारिगोप्पुला	తరిగొప్పుల	t
7255	36	689	7255	Chilpur	चीलपुर	చిల్పూర్	t
7256	36	688	7256	Chinnagudur	चिन्नागुडुर	చిన్నగూడూర్	t
7257	36	688	7257	Danthalapalle	दंथलापल्ले	దంతాలపల్లి	t
7258	36	509	7258	Raghunadhapalem	रघुनाधपालेम	రఘునాథపాలెం	t
7259	36	690	7259	Allapalli	अल्लापल्ली	అల్లపల్లి	t
7260	36	690	7260	Annapureddypalli	अन्नपुरेड्डीपल्ली	అన్నపురెడ్డిపల్లి	t
7261	36	690	7261	Karakagudem	कराकागुडेम	కర్కగూడెం	t
7262	36	513	7262	Havelighanapur	हवेलीघनापुर	హవెలి ఘనాపూర్	t
7263	36	513	7263	Nizampet	निज़ामपेट	నిజాంపేట్	t
7264	36	513	7264	Narsingi	Narsingi	నర్సింగి	t
7265	36	513	7265	Manoharabad	मनोहराबाद	మనోహరాబాద్	t
7266	36	513	7266	Chilpched	चिल्प्चेड	చిలపు చెడు	t
7267	36	691	7267	Kandi	कंडी	కంది	t
7268	36	691	7268	Ameenpur	अमीनपुर	అమిన్ పూర్	t
7269	36	691	7269	Gummadidala	गुम्मडिडाला	గుమ్మడిదల	t
7270	36	691	7270	Mogudampally	मोगुदमपल्ली	మొగుడంపల్లి	t
7271	36	691	7271	Sirgapoor	सिरगापुर	సిర్గాపూర్	t
7272	36	691	7272	Nagalgidda	नागलगिड्डा	నాగల్ గిద్ద	t
7273	36	692	7273	Komuravelli	कोमुरावेल्ली	కొమురవెల్లి	t
7274	36	692	7274	Markook	मार्कूक	మర్కుక్	t
7275	36	692	7275	Raipole	रायपोल	రాయపోల్	t
7276	36	512	7276	Rajapur	राजापुर	రాజాపూర్	t
7277	36	721	7277	Marikal	मैरिकल	మరికల్	t
7278	36	693	7278	Revally	वास्तव में	రేవల్లి	t
7279	36	693	7279	Chinnambavi	चिन्नामबवि	చిన్నంబావి	t
7280	36	693	7280	Madanapur	मदनापुर	మదనాపురం	t
7281	36	693	7281	Amarachintha	अमरचिंता	అమరచింత	t
7282	36	694	7282	Pentlavelli	पेंटलवेल्ली	పెంట్లవెల్లి	t
7283	36	694	7283	Charakonda	चरकोंडा	చారకోండ	t
7284	36	694	7284	Padara	पड़रा	పదర	t
7285	36	695	7285	Undavelly	Undavelly	ఉండవెల్లి	t
7286	36	695	7286	Kaloor Thimmandoddi	कलूर थिम्मंडोड्डी	కలూర్ తిమ్మనదొడ్డి	t
7287	36	514	7287	Adavidevulapalli	अदाविदेवुलापल्ली	అడవిదేవులపల్లి	t
7288	36	514	7288	Konda Mallepally	कोंडा मल्लेपल्ली	కౌండమల్లెపల్లి	t
7289	36	514	7289	Neredugommu	नेरेदुगोम्मु	నేరెడుగొమ్ము	t
7290	36	696	7290	Nagaram	नाग अ राम	నాగారం	t
7291	36	696	7291	Maddirala	मद्दीराला	మద్దిరాల	t
7292	36	696	7292	Palakeedu	पालकीदु	పాలకీడు	t
7293	36	696	7293	Chinthalapalem Mallareddygudem	चिंथलापलेम मल्लारेड्डीगुडेम	చింతలపాలెం (మల్లారెడ్డి గూడెం)	t
7294	36	697	7294	Motakonduru	मोटाकोंडुरू	మూటకొండూరు	t
7295	36	697	7295	Addaguduru	Addaguduru	అడ్డగూడూరు	t
7296	36	698	7296	Kotepally	कोटेपल्ली	కోటెపల్లి	t
7297	36	700	7297	Kapra	कपरा	కాప్రా	t
7298	36	700	7298	Bachupally	Bachupally	బాచుపల్లి	t
7299	36	518	7299	Abdullapurmet	अब्दुल्लापुरमेट	అబ్దుల్లాపూర్మెట్	t
7300	36	518	7300	Gandipet	गांडीपेट	గండిపెట్	t
7301	36	518	7301	Nandigama	नंदीगाम	నందిగామ	t
7302	36	518	7302	Serilingampally	Serilingampally	శేరిలింగంపల్లి	t
7303	36	694	7303	Urkonda	उरकोंडा	ఊర్కొండ	t
7304	36	691	7304	Vatpally	वटपल्ली	వట్ పల్లి	t
7305	36	518	7305	Balapur	बालापुर	బాలాపూర్	t
7306	14	260	7306	JESSAMI TD	जेसामी टीडी	\N	t
7307	14	713	7307	JIRIBAM C D BLOCK	जिरिबाम सी डी ब्लॉक	\N	t
7308	14	717	7308	SAHAMPHUNG TD BLOCK	साहमफुंग टीडी ब्लॉक	\N	t
7309	14	714	7309	Longmai	लोंगमाई	Noney	t
7310	14	716	7310	MOREH	मोरेह	MOREH	t
7311	14	714	7311	Haochong	हाओचोंग	Haochong	t
7312	14	254	7312	KANGVAI	कांगवई	\N	t
7313	14	254	7313	SUANGDOH	सुंगदोह	\N	t
7314	14	254	7314	MUALNUAM	मुलनुअम	\N	t
7315	14	254	7315	LANVA	LANVA	\N	t
7316	14	254	7316	LAMKA SOUTH	लम्का साउथ	\N	t
7317	14	253	7317	Khangbarol	खंगबरोल	\N	t
7318	14	712	7318	BUNGTE CHIRU	बंगटे चिरु	\N	t
7319	14	712	7319	KANGCHUP GELJANG	कंगचुप गेलजंग	\N	t
7320	14	712	7320	CHAMPHAI	चम्फाई	\N	t
7321	14	712	7321	LHUNGTIN	लुंगटिन	\N	t
7322	14	712	7322	ISLAND	द्वीप	\N	t
7323	14	712	7323	T VAICHONG	टी वाइचोंग	\N	t
7324	14	257	7324	WILLONG	विलॉन्ग	\N	t
7325	14	257	7325	SONG SONG	गीत गाना	\N	t
7326	14	715	7326	TIPAIMUKH	तिपाईमुख	\N	t
7327	14	715	7327	VANGAI RANGE	वंगई रेंज	\N	t
7328	14	257	7328	PHAIBUNG KHULLEN	फाईबुंग खुल्लेन	\N	t
7329	36	512	7329	Mahabubnagar Urban	महबूबनगर शहरी	మహబూబ్ నగర్ (అర్బన్)	t
7330	36	516	7330	Nizamabad South	निज़ामाबाद दक्षिण	నిజామాబాదు సౌత్	t
7331	36	692	7331	Siddipet urban	सिद्दीपेट शहरी	సిద్దిపేట (అర్బన్)	t
7332	36	692	7332	Akkannapet	अक्कन्नापेट	అక్కన్నపేట	t
7333	3	28	7333	GONIANA	गोनियाना	ਗੋਨਿਆਣਾ	t
7334	36	686	7334	Damera	दमेरा	దామెర	t
7335	36	518	7335	Jilled Chowdergudem	जिल्ड चौडरगुडेम	జిల్లెడ్ చౌదెర్గూడెం	t
7336	36	680	7336	Nirmal Rural	निर्मल ग्रामीण	నిర్మల్ రూరల్	t
7337	3	41	7337	Shambu Kalan	शंभू कलां	\N	t
7338	36	700	7338	Alwal	अलवाल	అల్వాల్	t
7339	36	700	7339	Balanagar	बालानगर	బాలానగర్	t
7340	36	700	7340	Malkajgiri	मल्काजगिरि लोक सभा निर्वाचन क्षेत्र	మల్కాజగిరి	t
7341	36	700	7341	Kukatpally	कुकटपल्ली	కూకట్ పల్లి	t
7342	36	700	7342	Uppal	उप्पल	ఉప్పల్	t
7343	36	686	7343	Nadikuda	नदीकुड़ा	నడికుడ	t
7344	28	504	7344	Kadapa	कडपा	Kadapa	t
7345	12	231	7345	Sawa	सावा	Sawa	t
7346	12	679	7346	Rebo Parging	रेबो पार्गिंग	Rebo Parging	t
7347	12	679	7347	Boleng	बोलेंग	Boleng	t
7348	2	23	7348	KUPVI	कुपवी	\N	t
7349	2	22	7349	BALI CHOWKI	बाली चौकी	\N	t
7350	36	516	7350	Mosara	मोसरा	మోస్రా	t
7351	36	516	7351	Chandur	चांदूर	చందూర్	t
7352	36	692	7352	Narayanaraopet	नारायणरावपेट	నారాయణరావు పేట్	t
7439	8	97	7439	SIKANDARA	सिकन्दरा	\N	t
7353	36	700	7353	Muduchinthalapally	मुदुचिंथलापल्ली	ముడుచింతలపల్లి	t
7355	19	702	7355	Pedong	पेडोंग	\N	t
7356	31	553	7356	BITRA	बिटरा	BITRA	t
7357	6	64	7357	MACHHRAULI	माछरौली	\N	t
7358	6	72	7358	DHARUHERA	धारूहेड़ा	\N	t
7359	9	120	7359	BHAGWATPUR	भागवतपुर	\N	t
7360	9	120	7360	SAHSON	सहसों	\N	t
7361	9	120	7361	SRINGVERPUR DHAM	श्रृंगवेरपुर धाम	\N	t
7363	29	542	7363	K G F	के जी एफ	\N	t
7364	29	527	7364	KITTUR	कित्तूर	ಕಿತ್ತೂರು	t
7365	20	335	7365	saryu	सरयू	सरयू	t
7366	20	328	7366	BARGAD	बरगद	\N	t
7367	20	338	7367	RAMGARH	रामगढ़	\N	t
7368	29	524	7368	GULEDAGUDDA	गुलेदागुड्डा	ಗುಳೇದಗುಡ್ಡ	t
7369	29	524	7369	ILKAL	इलकल	ಇಲಕಲ್	t
7370	29	524	7370	RABAKAVI BANAHATTI	रबाकवि बनहट्टी	ರಬಕವಿ-ಬನಹಟ್ಟಿ	t
7371	29	525	7371	YELAHANKA	येलाहंका	ಯಲಹಂಕ	t
7372	29	527	7372	KAGAWADA	कागवाड़ा	ಕಾಗವಾಡ	t
7373	29	527	7373	MUDALAGI	मुदालगी	ಮೂಡಲಗಿ	t
7374	29	527	7374	NIPPANI	निप्पनी	ನಿಪ್ಪಾಣಿ	t
7375	29	528	7375	KAMPLI	काम्पली	ಕಂಪ್ಲಿ	t
7376	29	738	7376	KOTTUR	कोत्तूर	ಕೊಟ್ಟೂರು	t
7377	29	528	7377	KURUGODU	कुरुगोडु	ಕುರುಗೋಡು	t
7378	29	531	7378	Hanuru	हनुरू	ಹನೂರು	t
7379	29	532	7379	AJJAMPURA	अजमपुरा	ಅಜ್ಜಂಪುರ	t
7380	9	184	7380	KONE	कोने	KONE	t
7381	9	184	7381	KARMA	कर्म	KARMA	t
7382	8	86	7382	Ajmer Rural	अजमेर ग्रामीण	\N	t
7383	8	110	7383	BHERUNDA	भेरूण्डा	\N	t
7384	8	86	7384	SAWAR	सावर	\N	t
7385	8	117	7385	JAISAMAND	जयसमंद	\N	t
7386	8	117	7386	NAYAGAON	नयागांव	\N	t
7387	8	117	7387	VALLABHNAGAR	वल्लभनगर	\N	t
7388	29	635	7388	GURUMITKAL	गुरुमित्कल	ಗುರುಮಿಟ್ಕಲ್	t
7389	29	635	7389	WADAGERA	वडगेरा	ವಡಗೇರಾ	t
7390	29	635	7390	HUNASAGI	हुनासागी	ಹುಣಸಗಿ	t
7391	8	87	7391	MALKHEDA	मान्यखेट	\N	t
7392	29	530	7392	BABALESHWAR	बबलेश्वर	ಬಬಲೇಶ್ವರ	t
7393	29	530	7393	CHADACHAN	चडचन	ಚಡಚಣ	t
7394	29	530	7394	DEVARA HIPPARAGI	देवरा हिप्पारागी	ದೇವರಹಿಪ್ಪರಗಿ	t
7395	29	530	7395	KOLHAR	कोल्हार	ಕೊಲ್ಹಾರ್	t
7396	29	530	7396	NIDAGUNDI	निदागुंडी	ನಿಡಗುಂದಿ	t
7397	8	87	7397	GOVINDGARH	गोविन्दगढ़	\N	t
7398	29	530	7398	THALIKOTI	थलीकोटी	ತಾಳಿಕೋಟಿ	t
7399	29	530	7399	THIKOTA	थिकोटा	ತಿಕೋಟ	t
7400	29	550	7400	DANDELI	डंडेली	ದಾಂಡೇಲಿ	t
7401	8	89	7401	MANGROL	मंगरोल	\N	t
7402	8	91	7402	UCHAIN	उच्चैन	\N	t
7403	8	108	7403	Masalpur	मासलपुर	\N	t
7404	8	91	7404	BHUSAWAR	भुसावर	\N	t
7405	8	108	7405	SRI MAHAVEER JI	श्री महावीर जी	\N	t
7406	29	538	7406	KALAGI	कलगी	ಕಾಳಗಿ	t
7407	29	538	7407	KAMALAPUR	कमलापुर	ಕಮಲಾಪುರ	t
7408	29	538	7408	SHABAD	शबद	ಶಹಬಾದ್	t
7409	29	538	7409	YADRAMI	यादरामि	ಯಾಡ್ರಮಿ	t
7410	29	543	7410	KANAKAGIRI	कनकगिरि	ಕನಕಗಿರಿ	t
7411	29	543	7411	KARATAGI	कराटागी	ಕಾರಟಗಿ	t
7412	29	543	7412	KUKUNOOR	कुकुनूर	ಕುಕನೂರು	t
7413	29	545	7413	SARAGURU	सारगुरू	ಸರಗೂರು	t
7414	29	546	7414	MASKI	मस्की	ಮಸ್ಕಿ	t
7415	29	546	7415	SIRAWARA	सिरवारा	ಸಿರವಾರ	t
7416	29	549	7416	BRAHMAVARA	ब्रह्मवर	ಬ್ರಹ್ಮಾವರ	t
7417	29	549	7417	BAINDURU	बैंदुरु	ಬೈಂದೂರು	t
7418	8	92	7418	KAREDA	करेड़ा	KAREDA	t
7419	8	92	7419	BADNOR	बदनोर	BADNOR	t
7420	29	540	7420	RATTIHALLI	रत्तीहल्ली	ರಟ್ಟಿಹಳ್ಳಿ	t
7421	29	537	7421	GAJENDRAGAD	गजेन्द्रगढ़	ಗಜೇಂದ್ರಗಡ	t
7422	29	537	7422	LAXMESHWAR	लक्ष्मेश्वर	ಲಕ್ಷ್ಮೇಶ್ವರ	t
7423	29	536	7423	ALNAVAR	अलनावर	\N	t
7424	8	93	7424	BAJJU KHALSA	बज्जू खालसा	\N	t
7425	29	536	7425	ANNIGERI	अन्निगेरी	ಅಣ್ಣಿಗೇರಿ	t
7426	29	535	7426	NYAMATHI	न्यामथी	ನ್ಯಾಮತಿ	t
7427	29	534	7427	KADABA	कदबा	ಕಡಬ	t
7428	29	534	7428	MUDUBIDARE	मुदुबिदारे	ಮೂಡುಬಿದರೆ	t
7429	8	113	7429	Malarna Doongar	मलारना डूंगर	\N	t
7430	29	529	7430	CHITTAGUPPA	चटगुप्पा	ಚಿಟ್ಟಗುಪ್ಪ	t
7431	29	529	7431	HULASURU	हुलासुरु	ಹುಲಸೂರು	t
7432	29	529	7432	KAMALANAGARA	कमलानगर	ಕಮಲನಗರ	t
7433	29	549	7433	HEBRI	हेबरी	ಹೆಬ್ರಿ	t
7434	29	549	7434	KAPU	कापू	ಕಾಪು	t
7435	8	93	7435	POOGAL	पूगल	\N	t
7436	8	97	7436	BAIJUPADA	बैजूपाड़ा	\N	t
7441	8	97	7441	NANGAL RAJAWATAN	नांगल राजावतान	\N	t
7442	8	102	7442	JOBNER	जोबनेर	\N	t
7443	8	102	7443	MAUZAMABAD	मौजमाबाद	\N	t
7444	8	97	7444	RAMGARH PACHWARA	रामगढ पचवारा	\N	t
7445	8	102	7445	KOTKHAWDA	कोटखावदा	\N	t
7446	8	102	7446	TUNGA	तुंगा	\N	t
7447	8	102	7447	MADHORAJPURA	माधोराजपुरा	\N	t
7448	8	102	7448	KISHANGARH RENWAL	किशनगढ़ रेनवाल	\N	t
7449	8	103	7449	BHANIYANA	भणियाणा	\N	t
7450	8	103	7450	FATEHGARH	फ़तेहगढ़	\N	t
7451	8	103	7451	MOHANGARH	मोहनगढ़	\N	t
7452	8	103	7452	NACHANA	नाचना	\N	t
7453	8	104	7453	BAGODA	बागोड़ा	\N	t
7454	8	104	7454	SARNAU	सरनाऊ	\N	t
7455	8	106	7455	MANDAWA	मंडावा	MANDAWA	t
7456	8	106	7456	PILANI	पिलानी	\N	t
7457	8	106	7457	SINGHANA	सिंघाना	\N	t
7458	8	107	7458	AAU	एएयू	\N	t
7459	8	107	7459	CHAMU	चामू	\N	t
7460	8	107	7460	DHAWA	धावा	\N	t
7461	8	107	7461	GHANTIYALI	घंटियाली	\N	t
7462	8	107	7462	KERU	केरू	KERU	t
7463	8	112	7463	DELWADA	देलवाड़ा	DELWARA	t
7464	8	116	7464	PEEPLU	पीपलू	PEEPLU	t
7465	29	536	7465	HUBALI URBAN	हुबली शहरी	\N	t
7466	8	629	7466	DALOT	दलोट	\N	t
7467	8	629	7467	DHAMOTAR	धमोतर	DHAMOTAR	t
7468	8	629	7468	SUHAGPURA	सुहागपुरा	\N	t
7469	8	114	7469	AJEETGARH	अजीतगढ़	\N	t
7470	8	114	7470	NECHWA	नेछवा	\N	t
7471	8	114	7471	PALSANA	पलसाना	\N	t
7472	8	90	7472	PANYLA KLA	पन्याला कला	\N	t
7473	8	90	7473	FAGLIYA	फागलिया	\N	t
7474	8	90	7474	AADEL	आडेल	\N	t
7475	8	90	7475	BARMER RURAL	बाड़मेर ग्रामीण	\N	t
7476	33	570	7476	SRIMUSHNAM	श्रीमुश्नाम	\N	t
7477	33	571	7477	ERIYUR	एरियुर	\N	t
7478	33	571	7478	KADATHUR	कदाथुर	\N	t
7479	3	41	7479	PATIALA RURAL	पटियाला ग्रामीण	\N	t
7480	9	148	7480	BHAROHIYA	भरोहिया	\N	t
7481	2	23	7481	TOTU	TOTU	\N	t
7482	18	707	7482	SOUTH SALMARA PART	दक्षिण सलमारा भाग	SOUTH SALMARA PART	t
7483	19	314	7483	BANARHAT	बानरहाट	BANARHAT	t
7484	19	314	7484	KRANTI	क्रांति	KRANTI	t
7485	29	530	7485	ALMEL	अलमेल	\N	t
7486	3	608	7486	MOHALI	मोहाली	\N	t
7487	3	737	7487	Ahmedgarh	अहमदगढ़	\N	t
7488	29	541	7488	KUSHALANAGAR	कुशलनगर	KUSHALANAGAR	t
7489	29	541	7489	PONNAMPET	पोन्नमपेट	PONNAMPET	t
7490	2	22	7490	Dhanotu	धनोटू	\N	t
7491	2	22	7491	Nihri	निहरी	\N	t
7492	2	23	7492	Kotkhai	कोटखाई	\N	t
7493	2	24	7493	Tilordhar	तिलोरधार	\N	t
7494	2	22	7494	CHURAG	चुराग	\N	t
7495	6	67	7495	CHIRAO	चिरौ	CHIRAO	t
7496	2	18	7496	BADOH	बडोह	\N	t
7497	29	532	7497	KALASA	कलसा	ಕಳಸ	t
7498	29	534	7498	MULKI	मुल्की	ಮುಲ್ಕಿ	t
7499	29	534	7499	ULLALA	उल्लाला	ಉಳ್ಳಾಲ	t
7500	29	545	7500	SALIGRAMA	शालिग्राम	ಸಾಲಿಗ್ರಾಮ	t
7501	11	742	7501	Baiguney	बैगुनी	Baiguney	t
7502	36	691	7502	Chowtakur	चौटाकुर	\N	t
7503	36	692	7503	Dhoolmitta	धूलमिट्टा	\N	t
7504	36	513	7504	Masaipet	मसाईपेट	\N	t
7505	36	512	7505	Mohammadabad	मोहम्मदाबाद	\N	t
7506	36	698	7506	Chowdapur	चौड़ापुर	\N	t
7507	2	20	7507	Bhunter	भुंतर	\N	t
7508	2	18	7508	KHUNDIYA	खुंडिया	\N	t
7509	2	21	7509	UDAIPUR	उदयपुर	\N	t
7510	2	25	7510	PATTA	पत्ता	\N	t
7511	2	18	7511	DADASIBA	दादासिबा	\N	t
7512	8	111	7512	BAGARI	बागरी	\N	t
7513	22	760	3676	KHADGAWANA	खड़गवां	खडगवां	t
1	1	1	1	ACHABAL	अचबल	\N	t
2	1	1	2	BRENG	ब्रेंग	\N	t
3	1	1	3	DACHNIPORA	दछनीपोरा	\N	t
4	1	622	4	DEVSAR	देवसर	\N	t
5	1	622	5	D.H. PORA	डी.एच. पोरा	\N	t
6	1	1	6	KHOVERIPORA	खोवेरीपोरा	\N	t
7	1	622	7	KULGAM	कुलगाम	\N	t
8	1	622	8	PAHLOO	पहलु	\N	t
9	1	622	9	QAIMOH	QAIMOH	\N	t
11	1	1	11	SHAHABAD	शाहाबाद	\N	t
12	1	1	12	SHANGUS	शंगस	\N	t
13	1	2	13	B.K.PORA	बी.के.पोरा	\N	t
14	1	2	14	BADGAM	बड़गाम	\N	t
15	1	2	15	BEERWAH	बीरवाह	\N	t
16	1	2	16	CHADOORA	चदूरा	\N	t
17	1	2	17	KHAG	खग	\N	t
18	1	2	18	KHAN-SAHIB	खान-साहब	\N	t
19	1	2	19	NAGAM	नागम	\N	t
20	1	2	20	NARBAL	नारबल	\N	t
21	1	623	21	BANDIPORA	बांदीपुरा	\N	t
22	1	3	22	BARAMULLA	बारामूला	\N	t
23	1	3	23	BONIYAR	बोनियार	\N	t
24	1	623	24	GUREZ	गुरेज	\N	t
25	1	623	25	HAJIN	हाजिन	\N	t
26	1	3	26	KUNZER	कुंजेर	\N	t
27	1	3	27	PATTAN	पट्टन	\N	t
28	1	3	28	RAFIABAD	रफियाबाद	\N	t
29	1	3	29	ROHAMA	रोहामा	\N	t
30	1	3	30	SINGHPORA	सिंहपुरा	\N	t
31	1	3	31	SOPORE	सोपोर	\N	t
32	1	623	32	SUMBAL	सुम्बल	\N	t
33	1	3	33	TANGMARAG	तंगमराग	\N	t
34	1	3	34	URI	यूआरआई	\N	t
35	1	3	35	WAGOORA	वागूरा	\N	t
36	1	3	36	ZAINGEER	ज़ैनगीर	\N	t
37	1	4	37	ASSAR	अस्सर	\N	t
38	1	621	38	BANIHAL	बनिहाल	BANIHAL	t
39	1	4	39	BHADERWAH	भद्रवाह	\N	t
40	1	4	40	BHAGWAH	भगवा	\N	t
41	1	4	41	BHALESSA(GANDOH)	भलेसा(गंदोह)	\N	t
42	1	620	42	DACHHAN	दच्छन	\N	t
43	1	4	43	DODA	डोडा	\N	t
44	1	620	44	DRABSHALLA	द्राबशाला	\N	t
45	1	4	45	GUNDANA	गुंदना	\N	t
46	1	620	46	INDERWAL	इंदरवाल	\N	t
47	1	620	47	KISHTWAR	किश्तवाड़	\N	t
48	1	4	48	MARMAT	मार्मैट	\N	t
49	1	620	49	MARWAH	मारवाह	\N	t
50	1	620	50	NAGSENI	नागसेनी	\N	t
51	1	620	51	PADDER	पैडर	\N	t
52	1	621	52	RAMBAN	रामबन	RAMBAN	t
53	1	621	53	RAMSOO	रामसू	RAMSOO	t
54	1	4	54	THATHRI	ठठरी	\N	t
55	1	620	55	WARWAN	वारवान	\N	t
56	1	5	56	AKHNOOR	अखनूर	\N	t
57	1	5	57	BHALWAL	भलवाल	\N	t
58	1	5	58	BISHNAH	बिश्नाह	\N	t
59	1	5	59	DANSAL	डंसल	\N	t
60	1	5	60	KHOUR	खौर	\N	t
61	1	5	61	MARH	मार्च	\N	t
62	1	624	62	PURMANDAL	पुरमंडल	\N	t
63	1	5	63	R.S.PURA	आर.एस.पुरा	\N	t
64	1	624	64	SAMBA	सांबा	\N	t
65	1	5	65	SATWARI	सतवारी	\N	t
66	1	624	66	VIJAYPUR	विजयपुर	\N	t
67	37	6	67	DRASS	द्रास	\N	t
68	37	6	68	KARGIL	कारगिल	\N	t
69	37	6	69	SANKOO	सांकू	\N	t
70	37	6	70	SHAKER CHAKTAN	शेकर चकतन	\N	t
71	37	6	71	SHARGOL	शारगोल	\N	t
72	37	6	72	TAISURU	तैसुरु	\N	t
73	37	6	73	ZANSKER	ज़ांस्कर	\N	t
74	1	7	74	BANI	बानी	\N	t
75	1	7	75	BARNOTI	बरनोटी	\N	t
76	1	7	76	BASOHLI	बसोहली	\N	t
77	1	7	77	BILLAWAR	बिलावर	\N	t
78	1	7	78	DUGGAN	दुग्गन	\N	t
79	1	624	79	GHAGWAL	घगवाल	\N	t
80	1	7	80	HIRANAGAR	हीरानगर	\N	t
81	1	7	81	KATHUA	कठुआ	\N	t
82	1	7	82	LOHAI-MALHAR	Lohai-मल्हार	\N	t
83	1	8	83	KALAROOCH	कलारूच	\N	t
84	1	8	84	KRALPORA	क्रालपोरा	\N	t
85	1	8	85	KUPWARA	कुपवाड़ा	\N	t
86	1	8	86	LANGATE	लैंगेट	\N	t
87	1	8	87	RAJWAR	रजवार	\N	t
88	1	8	88	RAMHAL	रामहाल	\N	t
89	1	8	89	SOGAM	SOGAM	\N	t
90	1	8	90	TANGDAR	तंगदार	\N	t
91	1	8	91	TEETWAL	टीटवाल	\N	t
92	1	8	92	trehgam	trehgam	Trehgam	t
93	1	8	93	WAVOORA	ववूरा	\N	t
94	37	9	94	DURBUK	डर्बुक	\N	t
95	37	9	95	KHALTSI	खलत्सी	\N	t
96	37	9	96	KHARU	खरू	\N	t
97	37	9	97	LEH	लेह	\N	t
98	37	9	98	Deskit	डेस्किट	Deskit	t
99	37	9	99	NYOMA	न्योमा	\N	t
100	1	10	100	BALAKOTE	बालाकोट	\N	t
101	1	10	101	BUFLIAZ	बुफलियाज़	\N	t
102	1	10	102	MANDI	मंडी	\N	t
103	1	10	103	MENDHAR	मेंढर	\N	t
700	8	104	700	AHORE	आहोर	\N	t
104	1	10	104	POONCH	पूंछ	\N	t
105	1	10	105	SURANKOTE	सूरनकोट	\N	t
106	1	11	106	KAKAPORA	काकापोरा	\N	t
108	1	11	108	PAMPORE	पंपोर	\N	t
109	1	11	109	PULWAMA	पुलवामा	\N	t
110	1	625	110	SHOPIAN	शोपियां	Shupiyan	t
111	1	11	111	TRAL	त्राल	\N	t
112	1	12	112	BUDHAL	बुधाल	\N	t
113	1	12	113	DARHAL	दरहाल	\N	t
114	1	12	114	KALAKOTE	कालाकोट	\N	t
115	1	12	115	MANJAKOTE	मंजाकोट	\N	t
116	1	12	116	NOWSHERA	नौशेरा	\N	t
117	1	12	117	RAJOURI	राजौरी	\N	t
118	1	12	118	SUNDERBANI	सुंदरबनी	\N	t
119	1	626	119	GANDERBAL	गांदरबल	\N	t
120	1	626	120	KANGAN	कंगन	\N	t
121	1	626	121	LAR	लार	\N	t
122	1	13	122	SRINAGAR	श्रीनगर	\N	t
123	1	627	123	ARNAS	अरनास	\N	t
124	1	14	124	CHENANI	चिनैनी	\N	t
125	1	14	125	DUDU	डूडू	\N	t
126	1	14	126	GHORDI	घोरडी	\N	t
127	1	621	127	GOOL	गूल	GOOL	t
128	1	627	128	MAHORE	महोर	\N	t
129	1	14	129	MAJALTA	मजाल्टा	\N	t
130	1	14	130	PANCHARI	पंचारी	\N	t
131	1	627	131	POUNI	पौनी	\N	t
132	1	14	132	RAMNAGAR	रामनगर	\N	t
133	1	627	133	REASI	रियासी	\N	t
134	1	14	134	UDHAMPUR	उधमपुर	\N	t
135	2	15	135	BILASPUR SADAR	बिलासपुर सदर	\N	t
136	2	15	136	JHANDUTTA	झंडूता	\N	t
137	2	15	137	GHUMARWIN	घुमारवीं	\N	t
138	2	16	138	BHATTIYAT	भटियात	\N	t
139	2	16	139	BHARMOUR	भरमौर	\N	t
140	2	16	140	CHAMBA	चंबा	\N	t
141	2	16	141	MEHLA	मैहला	\N	t
142	2	16	142	PANGI	पांगी	\N	t
143	2	16	143	SALUNI	सलूणी	\N	t
144	2	16	144	TISA	टीआईएसए	\N	t
145	2	17	145	BAMSON	बामसन	\N	t
146	2	17	146	BHORANJ	भोरंज	\N	t
147	2	17	147	BIJHRI	बिझरी	\N	t
148	2	17	148	HAMIRPUR	हमीरपुर	\N	t
149	2	17	149	NADAUN	नादौन	\N	t
150	2	17	150	TIRA SUJANPUR	टीरा सुजानपुर	\N	t
151	2	18	151	BAIJNATH	बैजनाथ	\N	t
152	2	18	152	BHAWARNA	भवारना	\N	t
153	2	18	153	DEHRA GOPIPUR	देहरा गोपीपुर	\N	t
154	2	18	154	FATEHPUR	फ़तेहपुर	\N	t
155	2	18	155	INDORA	इंदौरा	\N	t
156	2	18	156	KANGRA	कांगड़ा	\N	t
157	2	18	157	LAMBAGAON	लंबगांव	\N	t
158	2	18	158	NAGROTA BAGWAN	नगरोटा बगवां	\N	t
159	2	18	159	NAGROTA SURIAN	नगरोटा सूरियां	\N	t
160	2	18	160	NURPUR	नूरपुर	\N	t
161	2	18	161	PANCHRUKHI	पंचरुखी	\N	t
162	2	18	162	PRAGPUR	परागपुर	\N	t
163	2	18	163	RAIT	भिगना	\N	t
164	2	18	164	SULAH	सुलह	\N	t
165	2	19	165	KALPA	कल्प	\N	t
166	2	19	166	NICHAR	निचार	\N	t
167	2	19	167	POOH	पूह	\N	t
168	2	20	168	ANNI	एएनआई	\N	t
169	2	20	169	BANJAR	बंजर	\N	t
170	2	20	170	KULLU	कुल्लू	\N	t
171	2	20	171	NAGGAR	नग्गर	\N	t
172	2	20	172	NIRMAND	निरमंड	\N	t
173	2	21	173	LAHUL	लाहौल	\N	t
174	2	21	174	SPITI	स्पिति	\N	t
175	2	22	175	BALH	बल्ह	\N	t
176	2	22	176	GOHAR	गौहर	\N	t
177	2	22	177	CHAUNTRA	चौंतड़ा	\N	t
178	2	22	178	DHARMPUR	धर्मपुर	\N	t
179	2	22	179	DRANG	द्रांग	\N	t
180	2	22	180	GOPALPUR	गोपालपुर	\N	t
181	2	22	181	KARSOG	करसोग	\N	t
182	2	22	182	MANDI SADAR	मंडी सदर	\N	t
183	2	22	183	SERAJ	सेराज	\N	t
184	2	22	184	SUNDARNAGAR	सुंदरनगर	\N	t
185	2	23	185	BASANTPUR	बसंतपुर	\N	t
186	2	23	186	CHAUHARA	चौहारा	\N	t
187	2	23	187	CHAUPAL	चौपाल	\N	t
188	2	23	188	JUBBAL	जुब्बल	\N	t
189	2	23	189	MASHOBRA	मशोबरा	\N	t
190	2	23	190	NARKANDA	नारकंडा	\N	t
191	2	23	191	RAMPUR	रामपुर	\N	t
192	2	23	192	ROHRU	रोहड़ू	\N	t
193	2	23	193	THEOG	ठियोग	\N	t
194	2	24	194	NAHAN	नाहन	\N	t
195	2	24	195	PACHHAD	पच्छाद	\N	t
196	2	24	196	PAONTA SAHIB	पांवटा साहिब	\N	t
197	2	24	197	RAJGARH	राजगढ़	\N	t
198	2	24	198	SANGRAH	संगड़ाह	\N	t
199	2	24	199	SHILLAI	शिलाई	\N	t
200	2	25	200	DHARAMPUR	धर्मपुर	\N	t
201	2	25	201	KANDAGHAT	कंडाघाट	\N	t
202	2	25	202	KUNIHAR	कुनिहार	\N	t
203	2	25	203	NALAGARH	नालागढ़	\N	t
204	2	25	204	SOLAN	एक प्रकार का हंस	\N	t
205	2	26	205	AMB	एएमबी	\N	t
206	2	26	206	BANGANA	बंगाणा	\N	t
207	2	26	207	GAGRET	गगरेट	\N	t
208	2	26	208	HAROLI	हरोली	\N	t
209	2	26	209	UNA	ऊना	\N	t
210	3	27	210	AJNALA	अजनाला	\N	t
211	3	609	211	BHIKHI WIND-13	भीखी पवन-13	\N	t
212	3	27	212	CHOGAWAN	चोगावां	\N	t
213	3	609	213	CHOHLA SAHIB-8	चोहला साहिब-8	\N	t
214	3	609	214	GANDIWIND-9	गांडीविंड-9	\N	t
215	3	27	215	HARSHE CHHINA	हर्षे छीना	\N	t
216	3	27	216	JANDIALA GURU	जंडियाला गुरु	\N	t
217	3	609	217	KHADUR-SAHIB-10	खडूर-साहिब-10	\N	t
218	3	27	218	MAJITHA	मजीठा	\N	t
219	3	609	219	NAUSHEHRA PANNUAN-11	नौशहरा पन्नूआं-11	\N	t
220	3	609	220	PATTI-14	पट्टी-14	\N	t
221	3	27	221	RAYYA	रय्या	\N	t
222	3	609	222	TARN TARAN-12	तरनतारन-12	\N	t
223	3	27	223	TARSIKKA	तरसिका	\N	t
224	3	609	224	VALTOHA-15	वल्टोहा-15	\N	t
225	3	27	225	VERKA	वेरका	\N	t
226	3	28	226	BATHINDA	बठिंडा	\N	t
227	3	28	227	BHAGTA BHAIKA	भगत भाईका	\N	t
228	3	28	228	MAUR	मौर	\N	t
229	3	28	229	NATHANA	नथाना	\N	t
230	3	28	230	PHUL	फूल	\N	t
231	3	28	231	RAMPURA	रामपुरा	\N	t
232	3	28	232	SANGAT	संगत	\N	t
233	3	28	233	TALWANDI SABO	तलवंडी साबो	\N	t
234	3	29	234	FARIDKOT	फरीदकोट	\N	t
235	3	29	235	KOT KAPURA	कोट कपूरा	\N	t
236	3	30	236	AMLOH	अमलोह	\N	t
237	3	30	237	BASSI PATHANA	बस्सी पठाना	\N	t
238	3	30	238	KHAMANO	खमाणो	\N	t
239	3	30	239	KHERA	खेड़ा	\N	t
240	3	30	240	SIRHIND	सरहिंद	\N	t
241	3	651	241	ABOHAR	अबोहर	ਅਬੋਹਰ	t
242	3	651	242	FAZILKA	फाजिल्का	ਫਾਜਿਲਕਾ	t
243	3	31	243	FIROZPUR	फिरोजपुर	\N	t
244	3	31	244	GHALL KHURD	ग़ाल ख़ुर्द	\N	t
245	3	31	245	GURU HAR SAHAI	गुरु हर सहाय	\N	t
246	3	651	246	JALALABAD	जलालाबाद	ਜਲਾਲਾਬਾਦ	t
247	3	651	247	KHUIAN SARWAR	खुइयां सरवर	ਖੂਹੀਆ ਸਰਵਰ	t
248	3	31	248	MAKHU	मक्खू	\N	t
249	3	31	249	MAMDOT	मैमडॉट	\N	t
250	3	31	250	ZIRA	ज़ीरा	\N	t
251	3	662	251	BAMIAL	बामियाल	\N	t
252	3	32	252	BATALA	बटाला	\N	t
253	3	32	253	DERA BABA NANAK	डेरा बाबा नानक	\N	t
254	3	32	254	DHARIWAL	धारीवाल	\N	t
255	3	662	255	DHARKALAN	धारकलां	\N	t
256	3	32	256	DINANAGAR	दीनानगर	\N	t
257	3	32	257	DORANGLA	दोरांगला	\N	t
258	3	32	258	FATEHGARH CHURIAN	फतेहगढ़ चूड़ियां	\N	t
259	3	32	259	GURDASPUR	गुरदासपुर	\N	t
260	3	32	260	KAHNUWAN	काहनूवान	\N	t
261	3	32	261	KALANAUR	कालानौर	\N	t
262	3	662	262	NAROT JAIMAL SINGH	नरोट जयमल सिंह	\N	t
263	3	662	263	PATHANKOT	पठानकोट	\N	t
264	3	32	264	QADIAN	क़दियन	\N	t
265	3	32	265	SRI HARGOBINDPUR	श्री हरगोबिंदपुर	\N	t
266	3	662	266	SUJANPUR	सुजानपुर	\N	t
267	3	33	267	BHUNGA	भूंगा	\N	t
268	3	33	268	DASUYA	दसुया	\N	t
269	3	33	269	GARHSHANKAR	Garhshankar	\N	t
270	3	33	270	HAJIPUR	हाजीपुर	\N	t
271	3	33	271	HOSHIARPUR-I	होशियारपुर-I	\N	t
272	3	33	272	HOSHIARPUR-II	होशियारपुर-II	\N	t
273	3	33	273	MAHILPUR	माहिलपुर	\N	t
274	3	33	274	MUKERIAN	मुकेरियां	\N	t
275	3	33	275	TALWARA	तलवाड़ा	\N	t
276	3	33	276	TANDA	टांडा	\N	t
277	3	34	277	ADAMPUR	आदमपुर	\N	t
278	3	34	278	BHOGPUR	भोगपुर	\N	t
279	3	34	279	JALANDHAR - WEST	जालंधर - पश्चिम	\N	t
280	3	34	280	JALANDHAR-EAST	जालंधर-ईस्ट	\N	t
281	3	34	281	LOHIAN	लोहियां	\N	t
282	3	34	282	NAKODAR	नकोदर	\N	t
283	3	34	283	NURMAHAL	नूरमहल	\N	t
284	3	34	284	PHILLAUR	फिल्लौर	\N	t
285	3	34	285	RURKA KALAN	रुरका कलां	\N	t
286	3	34	286	SHAHKOT	शाहकोट	\N	t
287	3	35	287	DHILWAN	ढिलवां	\N	t
288	3	35	288	KAPURTHALA	कपूरथला	\N	t
289	3	35	289	NADALA	नडाला	\N	t
290	3	35	290	PHAGWARA	फगवाड़ा	\N	t
291	3	35	291	SULTANPUR LODHI	सुल्तानपुर लोधी	\N	t
292	3	36	292	DEHLON	डेहलों	\N	t
293	3	36	293	DORAHA	दोराहा	\N	t
294	3	36	294	JAGRAON	जगराओं	\N	t
295	3	36	295	KHANNA	खन्ना	\N	t
296	3	36	296	LUDHIANA-1	लुधियाना-1	\N	t
297	3	36	297	LUDHIANA-2	लुधियाना-2	\N	t
298	3	36	298	MACHHIWARA	Machhiwara	\N	t
299	3	36	299	PAKHOWAL	पक्खोवाल	\N	t
300	3	36	300	RAIKOT	रायकोट	\N	t
301	3	36	301	SAMRALA	समराला	\N	t
302	3	36	302	SIDHWAN BET	सिधवां बेट	\N	t
303	3	36	303	SUDHAR	सुधार	\N	t
304	3	37	304	BHIKHI	भीखी	\N	t
305	3	37	305	BUDHLADA	बुढलाडा	\N	t
306	3	37	306	JHUNIR	झुनीर	\N	t
307	3	37	307	MANSA	मानसा	\N	t
308	3	37	308	SARDULGARH	सरदूलगढ़	\N	t
309	3	38	309	BAGHAPURANA	बाघपुराना	\N	t
310	3	38	310	KOT-ISE-KHAN	KOT-आईएसई-KHAN	\N	t
311	3	38	311	MOGA-I	मोगा-I	\N	t
312	3	38	312	MOGA-II	MOGA-II	\N	t
313	3	38	313	NIHAL SINGH WALA	निहाल सिंह वाला	\N	t
314	3	39	314	GIDDERBAHA	गिद्दड़बाहा	\N	t
315	3	39	315	LAMBI	लैम्बी	\N	t
316	3	39	316	MALOUT	मलोट	\N	t
317	3	39	317	MUKTSAR	मुक्तसर	\N	t
318	3	40	318	AUR	मैं और	\N	t
319	3	40	319	BALACHAUR	बलाचौर	\N	t
320	3	40	320	BANGA	बंगा	\N	t
321	3	40	321	NAWANSHAHR	नवांशहर	\N	t
322	3	40	322	SAROYA	सरोया	\N	t
323	3	41	323	BHUNER HERI	भुनेर हेरी	\N	t
324	3	608	324	DERA BASSI	डेरा बस्सी	\N	t
325	3	41	325	GHANAUR	घनौर	\N	t
326	3	41	326	NABHA	नाभा	\N	t
327	3	41	327	PATIALA	पटियाला	\N	t
328	3	41	328	PATRAN	पाट्रान	\N	t
329	3	41	329	RAJPURA	राजपुरा	\N	t
330	3	41	330	SAMANA	समाना	\N	t
331	3	41	331	SANOUR	सनौर	\N	t
332	3	42	332	ANANDPUR SAHIB	आनंदपुर साहिब	ਅਨੰਦਪੁਰ ਸਾਹਿਬ	t
333	3	42	333	CHAMKAUR SAHIB	चमकौर साहिब	ਚਮਕੌਰ ਸਾਹਿਬ	t
334	3	608	334	KHARAR	खरड़	\N	t
335	3	608	335	MAJRI	माजरी	\N	t
336	3	42	336	MORINDA	मोरिंडा	ਮੋਰਿੰਡਾ	t
337	3	42	337	NURPUR BEDI	नूरपुर बेदी	ਨੂਰਪੁਰਬੇਦੀ	t
338	3	42	338	RUPNAGAR	रूपनगर	ਰੂਪਨਗਰ	t
339	3	737	339	Malerkotla H	मालेरकोटला एच	\N	t
340	3	43	340	ANDANA	अंडना	\N	t
341	3	605	341	BARNALA	बरनाला	\N	t
342	3	43	342	BHAWANI GARH	भवानी गढ़	\N	t
343	3	43	343	DHURI	धुरी	\N	t
344	3	43	344	LEHRAGAGA	लहरागागा	\N	t
345	3	737	345	Amargarh	अमरगढ़	\N	t
346	3	605	346	MEHAL KALAN	मेहल कलां	\N	t
347	3	43	347	SANGRUR	Sangrur	\N	t
348	3	605	348	SEHNA	सेहना	\N	t
349	3	43	349	SHERPUR	शेरपुर	\N	t
350	3	43	350	SUNAM	सुनाम	\N	t
351	4	44	351	CHANDIGARH	चंडीगढ़	\N	t
352	5	45	352	BHAISIYA CHHANA	भैसिया छाना	\N	t
353	5	45	353	BHIKIYASAIN	भिकियासैंण	\N	t
354	5	45	354	CHAUKHUTIYA	चौखुटिया	\N	t
355	5	45	355	DHAULADEVI	धौलादेवी	\N	t
356	5	45	356	DWARAHAT	द्वारहाट	\N	t
357	5	45	357	HAWALBAG	हवालबाग	\N	t
358	5	45	358	LAMGARA	लमगड़ा	\N	t
359	5	45	359	SULT	SULT	\N	t
360	5	45	360	SYALDEY	स्याल्दे	\N	t
361	5	45	361	TAKULA	ताकुला	\N	t
362	5	45	362	TARIKHET	ताड़ीखेत	\N	t
363	5	46	363	BAGESHWAR	बागेश्वर	\N	t
364	5	46	364	GARUR	गरूर	\N	t
365	5	46	365	KAPKOTE	कपकोट	\N	t
366	5	47	366	DASHOLI	दशोली	\N	t
367	5	47	367	DEWAL	देवल	\N	t
368	5	47	368	GAIRSAIN	गैरसैण	\N	t
369	5	47	369	GHAT	घाट	\N	t
370	5	47	370	JOSHIMATH	जोशीमठ	\N	t
371	5	47	371	KARNAPRAYAG	कर्णप्रयाग	\N	t
372	5	47	372	NARAYANBAGAR	नारायणबगड़	\N	t
373	5	47	373	POKHARI	पोखरी	\N	t
374	5	47	374	THARALI	थराली	\N	t
375	5	48	375	BARAKOT	बाराकोट	\N	t
376	5	48	376	CHAMPAWAT	चम्पावत	\N	t
377	5	48	377	LOHAGHAT	लोहाघाट	\N	t
378	5	48	378	PATI	पति	\N	t
379	5	49	379	CHAKRATA	चकराता	\N	t
380	5	49	380	DOIWALA	डोईवाला	\N	t
381	5	49	381	KALSI	कलसी	\N	t
382	5	49	382	RAIPUR	रायपुर	\N	t
383	5	49	383	SAHASPUR	सहसपुर	\N	t
384	5	49	384	VIKASNAGAR	विकासनगर	\N	t
385	5	50	385	BAHADRABAD	बहादराबाद	\N	t
386	5	50	386	BHAGWANPUR	भगवानपुर	\N	t
387	5	50	387	KHANPUR	खानपुर	\N	t
388	5	50	388	LAKSAR	लक्सर	\N	t
389	5	50	389	NARSAN	नारसन	\N	t
390	5	50	390	ROORKEE	रुड़की	\N	t
391	5	51	391	BETALGHAT	बेतालघाट	\N	t
392	5	51	392	BHIMTAL	भीमताल	\N	t
393	5	51	393	DHARI	धरी	\N	t
394	5	51	394	HALDWANI	Haldwani	\N	t
395	5	51	395	KOTABAG	कोटाबाग	\N	t
396	5	51	396	OKHALKANDA	ओखलकांडा	\N	t
397	5	51	397	RAMGARH	रामगढ़	\N	t
398	5	51	398	RAMNAGAR	रामनगर	\N	t
399	5	52	399	BIRONKHAL	बीरोंखाल	\N	t
400	5	52	400	DUGGADA	दुगड्डा	\N	t
401	5	52	401	DWARIKHAL	द्वारीखाल	\N	t
402	5	52	402	EKESHWAR	एकेश्वर	\N	t
403	5	52	403	KALJIKHAL	कल्जीखाल	\N	t
404	5	52	404	KHIRSU	खिर्सू	\N	t
405	5	52	405	KOT	कोट	\N	t
406	5	52	406	NAINIDANDA	नैनीडांडा	\N	t
407	5	52	407	PABAU	पाबौ	\N	t
408	5	52	408	PAURI	पौडी	\N	t
409	5	52	409	POKHRA	पोखरा	\N	t
410	5	52	410	RIKHNIKHAL	रिखणीखाल	\N	t
411	5	52	411	THALISAIN	थलीसैंण	\N	t
412	5	52	412	YAMKESHWAR	यमकेश्वर	\N	t
413	5	52	413	ZAHRIKHAL	जहरीखाल	\N	t
414	5	53	414	BERINAG	बेरीनाग	\N	t
415	5	53	415	DHARCHULA	धारचूला	\N	t
416	5	53	416	DIDIHAT	डीडीहाट	\N	t
417	5	53	417	GANGOLIHAT	गंगोलीहाट	\N	t
418	5	53	418	KANALICHINA	कनालीछीना	\N	t
419	5	53	419	MUNAKOT	मूनाकोट	\N	t
420	5	53	420	MUNSYARI	मुनस्यारी	\N	t
421	5	53	421	PITHORAGARH	पिथोरागढ़	\N	t
422	5	54	422	AUGUSTMUNI	ऑगस्टमुनि	\N	t
423	5	54	423	JAKHOLI	जखोली	\N	t
424	5	54	424	UKHIMATH	उखीमठ	\N	t
425	5	55	425	BHILANGNA	भिलंगना	\N	t
426	5	55	426	CHAMBA	चंबा	\N	t
427	5	55	427	DEOPRAYAG	देवप्रयाग	\N	t
428	5	55	428	JAKHNIDHAR	जाखणीधार	\N	t
429	5	55	429	JAUNPUR	जौनपुर	\N	t
430	5	55	430	KIRTINAGAR	कीर्तिनगर	\N	t
431	5	55	431	NARENDRA NAGAR	नरेंद्र नगर	\N	t
432	5	55	432	PRATAPNAGAR	प्रतापनगर	\N	t
433	5	55	433	THAULDHAR	थौलधार	\N	t
434	5	56	434	BAJPUR	बाजपुर	\N	t
435	5	56	435	GADARPUR	गदरपुर	\N	t
436	5	56	436	JASPUR	जसपुर	\N	t
437	5	56	437	KASHIPUR	काशीपुर	\N	t
438	5	56	438	KHATIMA	खटीमा	\N	t
439	5	56	439	RUDRAPUR	रुद्रपुर	\N	t
440	5	56	440	SITARGANJ	सितारगंज	\N	t
441	5	57	441	BHATWARI	भटवारी	\N	t
442	5	57	442	CHINYALISAUR	चिन्यालीसौड़	\N	t
443	5	57	443	DUNDA	डुंडा	\N	t
444	5	57	444	MORI	मोरी	\N	t
445	5	57	445	NAUGAON	नौगांव	\N	t
446	5	57	446	PUROLA	पुरोला	\N	t
447	6	58	447	AMBALA-I	अम्बाला-I	\N	t
448	6	58	448	AMBALA-II	अम्बाला-II	\N	t
449	6	58	449	BARARA	बराड़ा	\N	t
450	6	58	450	NARAINGARH	नारायणगढ़	\N	t
451	6	58	451	SAHA	साहा	\N	t
452	6	58	452	SHAHZADPUR	शहजादपुर	\N	t
453	6	701	453	BADHRA	बाढड़ा	\N	t
454	6	59	454	BAWANI KHERA	बवानी खेड़ा	\N	t
455	6	59	455	BEHAL	बहल	\N	t
456	6	59	456	BHIWANI	भिवानी	\N	t
459	6	59	459	KAIRU	कैरू	\N	t
460	6	59	460	LOHARU	लोहारू	\N	t
461	6	59	461	SIWANI	सिवानी	\N	t
462	6	59	462	TOSHAM	तोशाम	\N	t
463	6	60	463	BALLABGARH	बल्लभगढ़	\N	t
464	6	60	464	FARIDABAD	फरीदाबाद	\N	t
465	6	619	465	HASSANPUR	हसनपुर	\N	t
466	6	619	466	HATHIN	हथीन	\N	t
467	6	619	467	HODAL	होडल	\N	t
468	6	619	468	PALWAL	पलवल	\N	t
469	6	61	469	BHATTU KALAN	भट्टूकलां	\N	t
470	6	61	470	BHUNA	भूना	\N	t
471	6	61	471	FATEHABAD	फ़तेहाबाद	\N	t
472	6	61	472	JAKHAL	जाखल	\N	t
473	6	61	473	RATIA	रतिया	\N	t
474	6	61	474	TOHANA	टोहाना	\N	t
475	6	62	475	FARRUKH NAGAR	फर्रुखनगर	\N	t
476	6	604	476	FEROZEPUR JHIRKA	फिरोजपुर झिरका	\N	t
477	6	62	477	GURGAON	गुडगाँव	\N	t
478	6	604	478	NAGINA	नगीना	\N	t
479	6	604	479	NUH	नूह	\N	t
480	6	62	480	PATAUDI	पटौदी	\N	t
481	6	604	481	PUNAHANA	पुनहाना	\N	t
482	6	62	482	SOHNA	सोहना	\N	t
483	6	604	483	TAORU	तावडू	\N	t
484	6	63	484	ADAMPUR	आदमपुर	\N	t
485	6	63	485	AGROHA	अग्रोहा	\N	t
486	6	63	486	BARWALA	बरवाला	\N	t
487	6	63	487	HANSI-I	हांसी-I	\N	t
488	6	63	488	HANSI-II	हांसी-II	\N	t
489	6	63	489	HISAR-I	HISAR-I	\N	t
490	6	63	490	HISAR-II	HISAR-II	\N	t
491	6	63	491	NARNAUND	नारनौंद	\N	t
492	6	63	492	UKLANA	उकलाना	\N	t
493	6	64	493	BAHADURGARH	बहादुरगढ़	\N	t
494	6	64	494	BERI	बेरी	\N	t
495	6	64	495	JHAJJAR	झज्जर	\N	t
496	6	64	496	MATANNAIL	मटैनेल	\N	t
497	6	64	497	SALHAWAS	साल्हावास	\N	t
498	6	65	498	ALEWA	अलेवा	\N	t
499	6	65	499	JIND	जींद	\N	t
500	6	65	500	JULANA	जुलाना	\N	t
501	6	65	501	NARWANA	नरवाना	\N	t
502	6	65	502	PILLUKHERA	पिल्लूखेड़ा	\N	t
503	6	65	503	SAFIDON	सफीदों	\N	t
504	6	65	504	UCHANA	उचाना	\N	t
505	6	66	505	GUHLA	गुहला	\N	t
506	6	66	506	KAITHAL	कैथल	\N	t
507	6	66	507	KALAYAT	कलायत	\N	t
508	6	66	508	PUNDRI	पूंडरी	\N	t
509	6	66	509	RAJOUND	राजौंद	\N	t
510	6	66	510	SIWAN	सिवान	\N	t
511	6	67	511	ASSANDH	असंध	\N	t
512	6	67	512	GHARAUNDA (PART)	घरौंडा (भाग)	\N	t
513	6	67	513	INDRI	इंद्री	\N	t
514	6	67	514	KARNAL	करनाल	\N	t
515	6	67	515	NILOKHERI	नीलोखेड़ी	\N	t
516	6	67	516	NISSING	निसिंग	\N	t
517	6	68	517	BABAIN	बाबैन	\N	t
518	6	68	518	LADWA	लाडवा	\N	t
519	6	68	519	PEHOWA	पेहोवा	\N	t
520	6	68	520	SHAHBAD	शाहबाद	\N	t
521	6	68	521	THANESAR	थानेसर	\N	t
522	6	69	522	ATELI NANGAL	अटेली नांगल	\N	t
523	6	69	523	KANINA	कनीना	\N	t
524	6	69	524	MAHENDRAGARH	महेंद्रगढ़	\N	t
525	6	69	525	NANGAL CHAUDHRY	नांगल चौधरी	\N	t
526	6	69	526	NARNAUL	नारनौल	\N	t
527	6	70	527	BARWALA	बरवाला	\N	t
528	6	70	528	MORNI	मोरनी	\N	t
529	6	70	529	PINJORE	पिंजौर	\N	t
530	6	70	530	RAIPUR RANI	रायपुररानी	\N	t
531	6	71	531	BAPOLI	बापौली	\N	t
532	6	71	532	ISRANA	इसराना	\N	t
533	6	71	533	MADLAUDA	मदलौदा	\N	t
534	6	71	534	PANIPAT	पानीपत	\N	t
535	6	71	535	SAMALKHA	समालखा	\N	t
536	6	72	536	BAWAL	बावल	\N	t
537	6	72	537	JATUSANA	जाटूसाना	\N	t
538	6	72	538	KHOL AT REWARI	रेवाडी में खोलो	\N	t
539	6	72	539	NAHAR	नाहर	\N	t
540	6	72	540	REWARI	रेवाड़ी	\N	t
541	6	73	541	KALANAUR	कालानौर	\N	t
542	6	73	542	LAKHAN MAJRA	लाखन माजरा	\N	t
543	6	73	543	MAHAM	महम	\N	t
544	6	73	544	ROHTAK	रोहतक	\N	t
545	6	73	545	SAMPLA	सांपला	\N	t
546	6	74	546	BARAGUDHA	बड़ागुढ़ा	\N	t
547	6	74	547	DABWALI	डबवाली	\N	t
548	6	74	548	ELLENABAD	ऐलनाबाद	\N	t
549	6	74	549	NATHUSARI CHOPTA	नाथूसरी चोपटा	\N	t
550	6	74	550	ODHAN	ओढ़न	\N	t
551	6	74	551	RANIA	रनिया	\N	t
552	6	74	552	SIRSA	सिरसा	\N	t
553	6	75	553	GANAUR	गनौर	\N	t
554	6	75	554	GOHANA	गोहाना	\N	t
555	6	75	555	KATHURA	कथूरा	\N	t
556	6	75	556	KHARKHODA	खरखोदा	\N	t
557	6	75	557	MUNDLANA	मुंडलाना	\N	t
558	6	75	558	RAI	राय	\N	t
559	6	75	559	SONIPAT	सोनीपत	\N	t
560	6	76	560	BILASPUR	बिलासपुर	\N	t
561	6	76	561	CHHACHHRAULI	Chhachhrauli	\N	t
562	6	76	562	JAGADHRI	जगाधरी	\N	t
563	6	76	563	SARASWATI NAGAR	सरस्वती नगर	\N	t
564	6	76	564	RADAUR	रादौर	\N	t
565	6	76	565	SADAURA (PART)	साढौरा (भाग)	\N	t
566	8	86	566	ARAIN	अरेन	\N	t
567	8	86	567	BHINAY	भिनाय	\N	t
568	8	86	568	JAWAJA	जवाजा	\N	t
569	8	86	569	KEKRI	केकड़ी	\N	t
570	8	86	570	Kishangarh SILORA	किशनगढ़ सिलोरा	\N	t
571	8	86	571	MASOODA	मसूदा	\N	t
572	8	86	572	PISANGAN	पीसांगन	\N	t
573	8	86	573	SRINAGAR	श्रीनगर	\N	t
574	8	87	574	BANSUR	बानसूर	\N	t
575	8	87	575	BEHROR	बहरोड़	\N	t
576	8	87	576	KATHUMAR	कठूमर	\N	t
577	8	87	577	KISHANGARH BAS	किशनगढ़ बास	\N	t
578	8	87	578	KOTKASIM	कोट कासिम	\N	t
579	8	87	579	LAXMANGARH	लक्ष्मणगढ़	\N	t
580	8	87	580	MANDAWAR	मण्डावर	\N	t
581	8	87	581	NEEMRANA	नीमराना	\N	t
582	8	87	582	RAJGARH	राजगढ़	\N	t
583	8	87	583	RAMGARH	रामगढ़	\N	t
584	8	87	584	RENI	रेनी	\N	t
585	8	87	585	THANAGAZI	थानागाजी	\N	t
586	8	87	586	TIJARA	तिजारा	\N	t
587	8	87	587	UMREN	उमरेन	\N	t
588	8	88	588	ANANDPURI	आनंदपुरी	\N	t
589	8	88	589	BAGIDORA	बागीदौरा	\N	t
590	8	88	590	BANSWARA	बांसवाड़ा	\N	t
591	8	88	591	GARHI	गढ़ी	\N	t
592	8	88	592	GHATOL	घाटोल	\N	t
593	8	88	593	KUSHALGARH	कुशलगढ़	\N	t
594	8	629	594	PEEPAL KHOONT	पीपल खूंट	\N	t
595	8	88	595	SAJJANGARH	सज्जनगढ़	\N	t
596	8	89	596	ANTA	अंता	\N	t
597	8	89	597	ATRU	एटीआरयू	\N	t
598	8	89	598	BARAN (FULL)	बारां (पूर्ण)	\N	t
599	8	89	599	CHHABRA	छाबड़ा	\N	t
600	8	89	600	CHHIPABAROD	छीपाबड़ौद	\N	t
601	8	89	601	KISHANGANJ	किशनगंज	\N	t
602	8	89	602	SHAHBAD	शाहबाद	\N	t
603	8	90	603	BALTORA	बलतोरा	\N	t
604	8	90	604	BARMER	बाड़मेर	\N	t
605	8	90	605	BAYTOO	बायतू	\N	t
606	8	90	606	CHOHTAN	चौहटन	\N	t
607	8	90	607	DHORIMANNA	धोरीमन्ना	\N	t
608	8	90	608	SHEO	शीओ	\N	t
609	8	90	609	SINDHARI	सिणधरी	\N	t
610	8	90	610	SIWANA	सिवाना	\N	t
611	8	91	611	BAYANA	बयाना	\N	t
612	8	91	612	DEEG	डीग	\N	t
613	8	91	613	KAMAN	कमान	\N	t
614	8	91	614	KUMHER	कुम्हेर	\N	t
615	8	91	615	NADBAI	नदबई	\N	t
616	8	91	616	NAGAR PAHARI	नगर पहाड़ी	\N	t
617	8	91	617	RUPBAS	रूपबास	\N	t
618	8	91	618	SEWAR	SEWAR	\N	t
619	8	91	619	WEIR	मेड़	\N	t
620	8	92	620	ASIND	आसीन्द	\N	t
621	8	92	621	BANERA	बनेड़ा	\N	t
622	8	92	622	HURDA	हुर्दा	\N	t
623	8	92	623	JAHAZPUR	जहाजपुर	\N	t
624	8	92	624	KOTRI	कोटड़ी	\N	t
625	8	92	625	MANDAL	मंडल	\N	t
626	8	92	626	MANDALGARH	मांडलगढ़	\N	t
627	8	92	627	RAIPUR	रायपुर	\N	t
628	8	92	628	SAHARA	सहारा	\N	t
629	8	92	629	SHAHPURA	शाहपुरा	\N	t
630	8	92	630	SUWANA	सुवाणा	\N	t
631	8	93	631	BIKANER	बीकानेर	\N	t
632	8	93	632	KOLAYAT	कोलायत	\N	t
633	8	93	633	LUNKARANSAR	लूणकरणसर	\N	t
634	8	93	634	NOKHA	नोखा	\N	t
635	8	93	635	SRI DUNGARGARH	श्री डूंगरगढ़	\N	t
636	8	94	636	HINDOLI	हिण्डोली	\N	t
637	8	94	637	KESHORAIPATAN	केशवरायपाटन	\N	t
638	8	94	638	NAINWA	Nainwa	\N	t
639	8	94	639	TALERA	तलेरा	\N	t
640	8	629	640	ARNOD	अरनोद	\N	t
641	8	95	641	BARI SADRI	बड़ी सादड़ी	\N	t
642	8	95	642	BEGUN	शुरू कर दिया	\N	t
643	8	95	643	BHADESAR	भदेसर	\N	t
644	8	95	644	BHAINSRORGARH	भैंसरोडगढ़	\N	t
645	8	95	645	BHOPALSAGAR	भोपालसागर	\N	t
646	8	629	646	CHHOTI SADRI	छोटी सादड़ी	\N	t
647	8	95	647	CHITTORGARH	चित्तौड़गढ़	CHITTAURGARH	t
648	8	95	648	DUNGLA	डूंगला	\N	t
649	8	95	649	GANGRAR	गंगरार	\N	t
650	8	95	650	KAPASAN	कपासन	\N	t
651	8	95	651	NIMBAHERA	निंबाहेङा	\N	t
652	8	629	652	PRATAPGARH	प्रतापगढ़	\N	t
653	8	95	653	RASHMI	रश्मि	\N	t
654	8	96	654	CHURU	चुरू	\N	t
655	8	96	655	RAJGARH	राजगढ़	\N	t
656	8	96	656	RATANGARH	रतनगढ़	\N	t
657	8	96	657	SARDARSHAHAR	सरदार शहर	\N	t
658	8	96	658	SUJANGARH	सुजानगढ़	\N	t
659	8	96	659	TARANAGAR	तारानगर	\N	t
660	8	97	660	BANDIKUI	बांदीकुई	\N	t
661	8	97	661	DAUSA	दौसा	\N	t
662	8	97	662	LALSOT	लालसोट	\N	t
663	8	97	663	MAHWA	Manhwa	\N	t
664	8	97	664	SIKRAI	सिकराय	\N	t
665	8	98	665	BARI	बारी	\N	t
666	8	98	666	BASERI	बासेड़ी	\N	t
667	8	98	667	DHAULPUR	धौलपुर	\N	t
668	8	98	668	RAJAKHERA	राजाखेड़ा	\N	t
669	8	99	669	ASPUR	आसपुर	\N	t
670	8	99	670	BICHIWARA	बिछीवाड़ा	\N	t
671	8	99	671	DUNGARPUR	डूंगरपुर	\N	t
672	8	99	672	SAGWARA	सागवाड़ा	\N	t
673	8	99	673	SIMALWARA	सीमलवाड़ा	\N	t
674	8	100	674	ANUPGARH	अनुपगढ़	\N	t
675	8	100	675	GANGANAGAR	गंगानगर	\N	t
676	8	100	676	KARANPUR	करणपुर	\N	t
677	8	100	677	PADAMPUR	पदमपुर	\N	t
678	8	100	678	RAISINGHNAGAR	रायसिंह नगर	\N	t
679	8	100	679	SADULSHAHAR	Sadulshahar	\N	t
680	8	100	680	SURATGARH	सूरतगढ़	\N	t
681	8	101	681	BHADRA	भद्र	\N	t
682	8	101	682	HANUMANGARH	हनुमानगढ़	\N	t
683	8	101	683	NOHAR	नोहर	\N	t
684	8	102	684	AMBER	एम्बर	\N	t
685	8	102	685	BASSI	बस्सी	\N	t
686	8	102	686	CHAKSU	चाकसू	\N	t
687	8	102	687	DUDU	डूडू	\N	t
688	8	102	688	GOVINDGARH	गोविन्दगढ़	\N	t
689	8	102	689	JAMWA RAMGARH	जमवा रामगढ़	\N	t
690	8	102	690	JHOTWARA	झोटवाड़ा	\N	t
691	8	102	691	KOTPUTLI	कोटपुतली	\N	t
692	8	102	692	PHAGI	फागी	\N	t
693	8	102	693	SAMBHAR	सांभर	\N	t
694	8	102	694	SANGANER	सांगानेर	\N	t
695	8	102	695	SHAHPURA	शाहपुरा	\N	t
696	8	102	696	VIRATNAGAR	विराटनगर	\N	t
697	8	103	697	JAISALMER	जैसलमेर	\N	t
698	8	103	698	SAM	सैम	\N	t
699	8	103	699	SANKRA	सांकरा	\N	t
701	8	104	701	BHINMAL	भीनमाल	\N	t
702	8	104	702	JALORE	जालौर	\N	t
703	8	104	703	JASWANTPURA	जसवन्तपुरा	\N	t
704	8	104	704	RANIWARA	रानीवाड़ा	\N	t
705	8	104	705	SANCHORE	सांचोर	\N	t
706	8	104	706	SAYLA	सायला	\N	t
707	8	105	707	BAKANI	बकानी	\N	t
708	8	105	708	DAG	बड़ा तमंचा	\N	t
709	8	105	709	JHALRAPATAN	झालरापाटन	\N	t
710	8	105	710	KHANPUR	खानपुर	\N	t
711	8	105	711	MANOHARTHANA	मनोहरथाना	\N	t
712	8	105	712	PIRAWA (SUNEL)	पिरावा (सुनेल)	\N	t
713	8	106	713	ALSISAR	अलसीसर	\N	t
714	8	106	714	BUHANA	बुहाना	\N	t
715	8	106	715	CHIRAWA	चिड़ावा	\N	t
716	8	106	716	JHUNJHUNU	झुंझुनूं	\N	t
717	8	106	717	KHETRI	खेतड़ी	\N	t
718	8	106	718	NAWALGARH	नवलगढ़	\N	t
719	8	106	719	SURAJGARH	सूरजगढ़	\N	t
720	8	106	720	UDAIPURWATI	उदयपुरवाटी	\N	t
721	8	107	721	BALESAR	बालेसर	\N	t
722	8	107	722	BAP	बपतिस्मा	\N	t
723	8	107	723	BHOPALGARH	भोपालगढ़	\N	t
724	8	107	724	BILARA	बिलाड़ा	\N	t
725	8	107	725	LUNI	लूनी	\N	t
726	8	107	726	MANDOR	मंडोर	\N	t
727	8	107	727	OSIAN	ओसियान	\N	t
728	8	107	728	PHALODI	फलौदी	\N	t
729	8	107	729	SHERGARH	शेरगढ़	\N	t
730	8	108	730	HINDAUN	हिण्डौन	\N	t
731	8	108	731	KARAULI	करौली	\N	t
732	8	108	732	NADAUTI	नादौती	\N	t
733	8	108	733	SAPOTRA	सपोटरा	\N	t
734	8	108	734	TODABHIM	टोडाभीम	\N	t
735	8	109	735	ITAWA	इटावा	\N	t
736	8	109	736	KHAIRABAD	खैराबाद	\N	t
737	8	109	737	LADPURA	लाडपुरा	\N	t
738	8	109	738	SANGOD	सांगोद	\N	t
739	8	109	739	SULTANPUR	सुल्तानपुर	\N	t
740	8	110	740	DEGANA	डेगाना	\N	t
741	8	110	741	DIDWANA	डीडवाना	\N	t
742	8	110	742	JAYAL	जायल	\N	t
743	8	110	743	KUCHAMAN	कुचामन	\N	t
744	8	110	744	LADNU	लाडनूं	\N	t
745	8	110	745	MAKRANA	मकराना	\N	t
746	8	110	746	MERTA	मेर्टा	\N	t
747	8	110	747	MUNDWA	मूंडवा	\N	t
748	8	110	748	NAGAUR	नागौर	\N	t
749	8	110	749	PARBATSAR	परबतसर	\N	t
750	8	110	750	RIYAN BADI	रियान बड़ी	\N	t
751	8	111	751	BALI	बाली	\N	t
752	8	111	752	DESURI	देसूरी	\N	t
753	8	111	753	JAITARAN	जैतारण	\N	t
754	8	111	754	KHARCHI(MAR.JUN)	खरची(मार्च जून)	\N	t
755	8	111	755	PALI	पाली	\N	t
756	8	111	756	RAIPUR	रायपुर	\N	t
757	8	111	757	RANI STATION	रानी स्टेशन	\N	t
758	8	111	758	ROHAT	रोहत	\N	t
759	8	111	759	SOJAT	सोजत	\N	t
760	8	111	760	SUMERPUR	सुमेरपुर	\N	t
761	8	112	761	AMET	अमेट	\N	t
762	8	112	762	BHIM	भीम	\N	t
763	8	112	763	DEOGARH	देवगढ़	\N	t
764	8	112	764	KHAMNOR	खमनोर	\N	t
765	8	112	765	KUMBHALGARH	कुम्भलगढ़	\N	t
766	8	112	766	RAILMAGRA	रेलमगरा	\N	t
767	8	112	767	RAJSAMAND	राजसमंद	\N	t
768	8	113	768	BAMANWAS	बामनवास	\N	t
769	8	113	769	BONLI	बोनली	\N	t
770	8	113	770	GANGAPUR CITY	गंगापुर सिटी	\N	t
771	8	113	771	KHANDAR	खण्डार	\N	t
772	8	113	772	SAWAI MADHOPUR	सवाई माधोपुर	\N	t
773	8	114	773	DANTA RAMGARH	दांतारामगढ़	\N	t
774	8	114	774	DHOD	धोद	\N	t
775	8	114	775	FATEHPUR	फ़तेहपुर	\N	t
776	8	114	776	KHANDELA	खंडेला	\N	t
777	8	114	777	LACHHMANGARH	लछमनगर	\N	t
778	8	114	778	NEEM KA THANA	नीम का थाना	\N	t
779	8	114	779	PIPRALI	पिपराली	\N	t
780	8	114	780	SRI MADHOPUR	श्रीमाधोपुर	\N	t
781	8	115	781	ABU ROAD	आबू रोड	\N	t
782	8	115	782	PINDWARA	पिंडवाड़ा	\N	t
783	8	115	783	REODAR	रेओदर	\N	t
784	8	115	784	SHEOGANJ	श्योगंज	\N	t
785	8	115	785	SIROHI	सिरोही	\N	t
786	8	116	786	DEOLI	देवली	\N	t
787	8	116	787	MALPURA	मालपुरा	\N	t
788	8	116	788	NEWAI	निवाई	\N	t
789	8	116	789	TODARAISINGH	टोडारायसिंह	\N	t
790	8	116	790	TONK	टोंक	\N	t
791	8	116	791	UNIARA	उनियारा	\N	t
792	8	117	792	BARGAON	बड़ागांव	\N	t
793	8	117	793	BHINDER	भींडर	\N	t
794	8	629	794	DHARIAWAD	धरियावद	\N	t
795	8	117	795	GIRWA	गिरवा	\N	t
796	8	117	796	GOGUNDA	गोगुंदा	\N	t
797	8	117	797	JHADOL	झाड़ोल	\N	t
798	8	117	798	KHERWARA	खेरवाड़ा	\N	t
799	8	117	799	KOTRA	कोट्रा	\N	t
1095	9	140	1095	TARUN	तरूण	\N	t
800	8	117	800	MAVLI	मावली	\N	t
801	8	117	801	SALUMBAR	सलूम्बर	\N	t
802	8	117	802	SARADA	शारदा	\N	t
803	9	118	803	ACHHNERA	अछनेरा	\N	t
804	9	118	804	AKOLA	अकोला	\N	t
805	9	118	805	BAH	बाह	\N	t
806	9	118	806	BARAULI AHIR	बरौली अहीर	\N	t
807	9	118	807	BICHPURI	बिचपुरी	\N	t
808	9	118	808	ETMADPUR	एतमादपुर	\N	t
809	9	118	809	FATEHABAD	फ़तेहाबाद	\N	t
810	9	118	810	FATEHPUR SIKRI	फ़तेहपुर सीकरी	\N	t
811	9	118	811	JAGNER	जगनेर	\N	t
812	9	118	812	JAITPUR KALAN	जैतपुर कलां	\N	t
813	9	118	813	KHANDAULI	खंदौली	\N	t
814	9	118	814	KHERAGARH	खेरागढ़	\N	t
815	9	118	815	PINAHAT	पिनाहट	\N	t
816	9	118	816	SAIYAN	सैयान	\N	t
817	9	118	817	SHAMSABAD	शमसाबाद	\N	t
818	9	119	818	AKRABAD	अकराबाद	\N	t
819	9	119	819	ATRAULI	अतरौली	\N	t
820	9	119	820	BIJAULI	बिजौली	\N	t
821	9	119	821	CHANDAUS	चंडौस	\N	t
822	9	119	822	DHANIPUR	धनीपुर	\N	t
823	9	119	823	GANGIRI	गंगीरी	\N	t
824	9	119	824	GONDA	गोंडा	\N	t
825	9	119	825	IGLAS	इगलास	\N	t
826	9	119	826	JAWAN SIKANDERPUR	जवान सिकंदरपुर	\N	t
827	9	119	827	KHAIR	खैर	\N	t
828	9	119	828	LODHA	लोढ़ा	\N	t
829	9	119	829	TAPPAL	टप्पल	\N	t
830	9	120	830	BAHADURPUR	बहादुरपुर	\N	t
831	9	120	831	BAHRIA	बहरिया	\N	t
832	9	120	832	CHAKA	चाका	\N	t
833	9	120	833	DHANUPUR	धनुपुर	\N	t
834	9	120	834	HANDIA	हंडिया	\N	t
835	9	120	835	HOLAGARH	होलागढ़	\N	t
836	9	120	836	JASRA	जसरा	\N	t
837	9	120	837	KARCHHANA	करछना	\N	t
838	9	120	838	KAUDHIYARA	कौधियारा	\N	t
839	9	120	839	KAURIHAR	कौड़िहार	\N	t
840	9	120	840	KORAON	कोरॉव	\N	t
841	9	120	841	MANDA	मांडा	\N	t
842	9	120	842	MAUAIMA	मऊआइमा	\N	t
843	9	120	843	MEJA	मेजा	\N	t
844	9	120	844	PHULPUR	फूलपुर	\N	t
845	9	120	845	PRATAPPUR	प्रतापपुर	\N	t
846	9	120	846	SAIDABAD	सैदाबाद	\N	t
847	9	120	847	SHANKARGARH	शंकरगढ़	\N	t
848	9	120	848	SORAON	सोरांव	\N	t
849	9	120	849	URUWAN	उरुवां	\N	t
850	9	121	850	AKBARPUR	अकबरपुर	\N	t
851	9	121	851	BASKHARI	बसखारी	\N	t
852	9	121	852	BHITI	भीटी	\N	t
853	9	121	853	BHIYAWAN	भियावां	\N	t
854	9	121	854	JAHANGIR GANJ	जहांगीरगंज	\N	t
855	9	121	855	JALAL PUR	जलालपुर	\N	t
856	9	121	856	KATEHARI	कटेहरी	\N	t
857	9	121	857	RAM NAGAR	राम नगर	\N	t
858	9	121	858	TANDA	टांडा	\N	t
859	9	122	859	ACHCHALDA	अछल्दा	\N	t
860	9	122	860	AJITMAL	अजीतमल	\N	t
861	9	122	861	AURAIYA	औरैया	\N	t
862	9	122	862	BHAGYANAGAR	भाग्यनगर	\N	t
863	9	122	863	BIDHUNA	बिधूना	\N	t
864	9	122	864	ERWA KATRA	इरवा कटरा	\N	t
865	9	122	865	SAHAR	सहार	\N	t
866	9	123	866	AHIRAULA	अहिरौला	\N	t
867	9	123	867	ATRAULIA	अतरौलिया	\N	t
868	9	123	868	AZMATGARH	अजमतगढ़	\N	t
869	9	123	869	BILARIYAGANJ	बिलरियागंज	\N	t
870	9	123	870	HARAIYA	हरैया	\N	t
871	9	123	871	JAHANAGANJ	जहानागंज	\N	t
872	9	123	872	KOILSA	कोइलसा	\N	t
873	9	123	873	LALGANJ	लालगंज	\N	t
874	9	123	874	MAHRAJGANJ	महराजगंज	\N	t
875	9	123	875	MARTINGANJ	मार्टीनगंज	\N	t
876	9	123	876	MEHNAGAR	मेंहनगर	\N	t
877	9	123	877	MIRZAPUR	मिर्जापुर	\N	t
878	9	123	878	MOHAMMADPUR	मोहम्मदपुर	\N	t
879	9	123	879	PALHANA	पल्हना	\N	t
880	9	123	880	PALHANI	पल्हनी	\N	t
881	9	123	881	PAWAI	पवई	\N	t
882	9	123	882	PHULPUR	फूलपुर	\N	t
883	9	123	883	RANI KI SARAI	रानी की सराय	\N	t
884	9	123	884	SATHIYAON	सठियांव	\N	t
885	9	123	885	TAHBARPUR	तहबरपुर	\N	t
886	9	123	886	TARWA	तरवा	\N	t
887	9	123	887	THEKMA	ठेकमा	\N	t
888	9	124	888	BAGHPAT	बागपत	\N	t
889	9	124	889	BARAUT	बड़ौत	\N	t
890	9	124	890	BINAULI	बिनौली	\N	t
891	9	124	891	CHHAPRAULI	Chhaprauli	\N	t
892	9	124	892	KHEKRA	खेकड़ा	\N	t
893	9	124	893	PILANA	पिलाना	\N	t
894	9	125	894	BALAHA	बलाहा	\N	t
895	9	125	895	CHITAURA	चितौरा	\N	t
896	9	125	896	HUZOORPUR	हुजूरपुर	\N	t
897	9	125	897	JARWAL	जरवल	\N	t
898	9	125	898	KAISARGANJ	कैसरगंज लोक सभा निर्वाचन क्षेत्र	\N	t
899	9	125	899	MAHASI	महसी	\N	t
900	9	125	900	MIHINPURWA	Mihinpurwa	\N	t
901	9	125	901	NAWABGANJ	नवाबगंज	\N	t
902	9	125	902	PHAKHARPUR	फखरपुर	\N	t
903	9	125	903	PAYAGPUR	पयागपुर	PAYAGPUR	t
904	9	125	904	RISIA	रिसिया	\N	t
905	9	125	905	SHIVPUR	शिवपुर	\N	t
906	9	125	906	TEJWAPUR	तेजवापुर	TEJWAPUR	t
907	9	125	907	VISHESHWARGANJ	विशेश्वरगंज	\N	t
908	9	126	908	BAIRIA	बैरिया	\N	t
909	9	126	909	BANSDIH	बांसडीह	\N	t
910	9	126	910	BELHARI	बेलहरी	\N	t
911	9	126	911	BERUARBARI	बेरुआरबारी	\N	t
912	9	126	912	CHILKAHAR	चिलकहर	\N	t
913	9	126	913	DUBHAR	दुबहर	\N	t
914	9	126	914	GARWAR	गरवार	\N	t
915	9	126	915	HANUMANGANJ	हनुमानगंज	\N	t
916	9	126	916	MANIAR	मनियार	\N	t
917	9	126	917	MURLICHHAPRA	मुरलीछपरा	\N	t
918	9	126	918	NAGRA	नगरा	\N	t
919	9	126	919	NAVANAGAR	नवानगर	\N	t
920	9	126	920	PANDAH	पांडा	\N	t
921	9	126	921	RASRA	रसड़ा	\N	t
922	9	126	922	REOTI	रेवती	\N	t
923	9	126	923	SIAR	सायर	\N	t
924	9	126	924	SOHANV	सोहांव	\N	t
925	9	127	925	BALRAMPUR	बलरामपुर	\N	t
926	9	127	926	GAINDAS BUJURG	गैंदास बुजुर्ग	\N	t
927	9	127	927	GAISRI	GAISRI	\N	t
928	9	127	928	HARRIYA SATGHARWA	हररिया सतघरवा	\N	t
929	9	127	929	PACHPEDWA	पचपेड़वा	\N	t
930	9	127	930	REHERA BAZAAR	रेहेरा बाजार	\N	t
931	9	127	931	SHRIDUTTGANJ	श्रीदत्तगंज	\N	t
932	9	127	932	TULSIPUR	तुलसीपुर	\N	t
933	9	127	933	UTRAULA	उतरौला	\N	t
934	9	128	934	BABERU	बबेरू	\N	t
935	9	128	935	BADOKHAR KHURD	बड़ोखरखुर्द	\N	t
936	9	128	936	BISANDA	बिसंडा	\N	t
937	9	128	937	JASPURA	जसपुरा	\N	t
938	9	128	938	KAMASIN	कमासिन	\N	t
939	9	128	939	MAHUVA	महुवा	\N	t
940	9	128	940	NARAINI	नरैनी	\N	t
941	9	128	941	TINDWARI	तिंदवारी	\N	t
942	9	129	942	BANI KODAR	बनीकोडर	\N	t
943	9	129	943	BANKI	बांकी	\N	t
944	9	129	944	DARIYABAD	दरियाबाद	\N	t
945	9	129	945	DEWA	देव	\N	t
946	9	129	946	FATEHPUR	फ़तेहपुर	\N	t
947	9	129	947	HAIDARGARH	हैदरगढ़	\N	t
948	9	129	948	HARAKH	हरख	\N	t
949	9	129	949	MASAULI	मसौली	\N	t
951	9	129	951	NINDAURA	निन्दौरा	\N	t
952	9	129	952	PUREDALAI	पूरेदलाई	\N	t
953	9	129	953	RAMNAGAR	रामनगर	\N	t
954	9	140	954	RUDAULI	रुदौली	\N	t
955	9	129	955	SIDHAUR	सिद्धौर	\N	t
956	9	129	956	SIRAULI GAUSPUR	सिरौलीगौसपुर	\N	t
957	9	129	957	SURATGANJ	सूरतगंज	\N	t
958	9	129	958	TRIVEDIGANJ	त्रिवेदीगंज	\N	t
959	9	130	959	AALAMPUR JAFARABAD	आलमपुर जाफराबाद	\N	t
960	9	130	960	BAHERI	बहेरी	\N	t
961	9	130	961	BHADPURA	भदपुरा	\N	t
962	9	130	962	BHOJIPURA	भोजीपुरा	\N	t
963	9	130	963	BHUTA	भूत	\N	t
964	9	130	964	BITHIRI CHAINPUR	बिथरी चैनपुर	\N	t
965	9	130	965	DAMKHAUDA	दमखौदा	\N	t
966	9	130	966	FARIDPUR	फरीदपुर	\N	t
967	9	130	967	FATEHGANJ WEST	फतेहगंज पश्चिमी	\N	t
968	9	130	968	KYARA	क्यारा	\N	t
969	9	130	969	MAJHGAWAN	मझगवां	\N	t
970	9	130	970	MIRGANJ	मीरगंज	\N	t
971	9	130	971	NAWABGANJ	नवाबगंज	\N	t
972	9	130	972	RAMNAGAR	रामनगर	\N	t
973	9	130	973	SHERGARH	शेरगढ़	\N	t
974	9	131	974	BAHADURPUR	बहादुरपुर	\N	t
975	9	131	975	BANKATI	बनकटी	\N	t
976	9	131	976	BASTI	बस्ती	\N	t
977	9	131	977	DUBAULIYA	दुबौलिया	\N	t
978	9	131	978	GAUR	गौर	\N	t
979	9	131	979	HARRAIYA	हर्रैया	\N	t
980	9	131	980	KAPTANGANJ	कप्तानगंज	\N	t
981	9	131	981	KUDARAHA	कुदरहा	\N	t
982	9	131	982	PARAS RAMPUR	पारस रामपुर	\N	t
983	9	131	983	RAMNAGAR	रामनगर	\N	t
984	9	131	984	RUDAULI	रुदौली	\N	t
985	9	131	985	SALTAUA GOPAL PUR	सल्टौआ गोपाल पुर	\N	t
986	9	131	986	SAU GHAT	साऊ घाट	\N	t
987	9	131	987	VIKRAM JOT	विक्रम जोत	\N	t
988	9	132	988	AFZALGARH	अफजलगढ़	\N	t
989	9	132	989	BUDHANPUR SEOHARA	बुढ़ानपुर स्योहारा	\N	t
990	9	132	990	DHAMPUR	धामपुर	\N	t
991	9	132	991	HALDAUR(KHARI JHALU)	हल्दौर(खरी झालू)	\N	t
992	9	132	992	JALILPUR	जलीलपुर	\N	t
993	9	132	993	KIRATPUR	किरतपुर	\N	t
994	9	132	994	KOTWALI	कोतवाली	\N	t
995	9	132	995	MOHAMMEDPUR DEOMAL	मोहम्मदपुर देवमल	\N	t
996	9	132	996	NAJIBABAD	नजीबाबाद	\N	t
997	9	132	997	NEHTAUR	नहटौर	\N	t
998	9	132	998	NOORPUR	नूरपुर	\N	t
999	9	133	999	AMBIAPUR	अंबियापुर	\N	t
1000	9	133	1000	ASAFPUR	आसफपुर	\N	t
1001	9	133	1001	BISAULI	बिसौली	\N	t
1002	9	133	1002	DAHGAVAN	दहगवां	\N	t
1003	9	133	1003	DATAGANJ	दातागंज	\N	t
1004	9	659	1004	GUNNAUR	गुन्नौर	\N	t
1005	9	133	1005	ISLAMNAGAR	इस्लामनगर	\N	t
1006	9	133	1006	JAGAT	जगत	\N	t
1007	9	659	1007	JUNAWAI	जुनावई	\N	t
1008	9	133	1008	MION	MION	\N	t
1009	9	133	1009	QADAR CHOWK	क़दर चौक	\N	t
1010	9	659	1010	RAJPURA	राजपुरा	\N	t
1011	9	133	1011	SAHASWAN	सहसवान	\N	t
1012	9	133	1012	SALARPUR	सलारपुर	\N	t
1013	9	133	1013	SAMRER	समरेर	\N	t
1014	9	133	1014	UJHANI	उझानी	\N	t
1015	9	133	1015	USAWAN	उसावान	\N	t
1016	9	133	1016	WAZIRGANJ	Wazirganj	\N	t
1017	9	134	1017	AGAUTA	अगौता	\N	t
1217	9	151	1217	KONCH	कोंच	\N	t
1018	9	134	1018	ANUPSHAHR	अनूपशहर	\N	t
1019	9	134	1019	ARANIYA	अरनिया	\N	t
1020	9	134	1020	BHAWAN BAHADUR NAGAR	भवन बहादुर नगर	\N	t
1021	9	134	1021	BULANDSHAHR	बुलन्दशहर	\N	t
1022	9	134	1022	DANPUR	दानपुर	\N	t
1023	9	134	1023	DIBAI	डिबाई	\N	t
1024	9	134	1024	GULAOTHI	गुलौठी	\N	t
1025	9	134	1025	JAHANGIRABAD	जहांगीराबाद	\N	t
1026	9	134	1026	KHURJA	खुर्जा	\N	t
1027	9	134	1027	LAKHAOTHI	लाखाउठी	\N	t
1028	9	134	1028	PAHASU	पहासू	\N	t
1029	9	134	1029	SHIKARPUR	शिकारपुर	\N	t
1030	9	134	1030	SIKANDRABAD	सिकंदराबाद	\N	t
1031	9	134	1031	SYANA	स्याना	\N	t
1032	9	134	1032	UNCHAGAON	ऊंचागांव	\N	t
1033	9	135	1033	BERAHANI	बरहनी	\N	t
1034	9	135	1034	CHAHNIYA	चहनियाँ	\N	t
1035	9	135	1035	CHAKIYA	चकिया	\N	t
1036	9	135	1036	CHANDAULI	चंदौली	\N	t
1037	9	135	1037	DHANAPUR	धानापुर	\N	t
1038	9	135	1038	NAUGARH	नौगढ़	\N	t
1039	9	135	1039	NIYAMATABAD	नियामताबाद	\N	t
1040	9	135	1040	SAHABGANJ	साहबगंज	\N	t
1041	9	135	1041	SAKALDIHA	Sakaldiha	\N	t
1042	9	136	1042	KARWI	कर्वी	\N	t
1043	9	136	1043	MANIKPUR	मानिकपुर	\N	t
1044	9	136	1044	MAU	मऊ	\N	t
1045	9	136	1045	PAHARI	पहाड़ी	\N	t
1046	9	136	1046	RAMNAGAR	रामनगर	\N	t
1047	9	137	1047	BAITALPUR	बैतालपुर	\N	t
1048	9	137	1048	BANKATA	बनकटा	\N	t
1049	9	137	1049	BARHAJ	बरहज	\N	t
1050	9	137	1050	BHAGALPUR	भागलपुर	\N	t
1051	9	137	1051	BHALUANI	भलुअनी	\N	t
1052	9	137	1052	BHATNI	भटनी	\N	t
1053	9	137	1053	BHATPAR RANI	भाटपार रानी	\N	t
1054	9	137	1054	DEORIA SADAR	देवरिया सदर	\N	t
1055	9	137	1055	DESAI DEORIA	देसई देवरिया	\N	t
1056	9	137	1056	GAURI BAZAR	गौरीबाजार	\N	t
1057	9	137	1057	LAR	लार	\N	t
1058	9	137	1058	PATHAR DEWA	पत्थरदेवा	\N	t
1059	9	137	1059	RAMPUR KARKHANA	रामपुर कारखाना	\N	t
1060	9	137	1060	RUDRAPUR	रुद्रपुर	\N	t
1061	9	137	1061	SALEMPUR	सलेमपुर	\N	t
1062	9	137	1062	TARKALUA	तरकलुआ	\N	t
1063	9	138	1063	ALIGANJ	अलीगंज	\N	t
1064	9	633	1064	AMANPUR	अमांपुर	\N	t
1065	9	138	1065	AWAGARH	अवागढ़	\N	t
1066	9	633	1066	GANJ DUNDWARA	गंज डुंडवारा	\N	t
1067	9	138	1067	JAITHARA	जैथरा	\N	t
1068	9	138	1068	JALESAR	जलेसर	\N	t
1069	9	633	1069	KASGANJ	कासगंज	\N	t
1070	9	138	1070	MAREHRA	मारहरा	\N	t
1071	9	138	1071	NIDHAULI KALAN	निधौलीकलां	\N	t
1072	9	633	1072	PATIYALI	पटियाली	\N	t
1073	9	633	1073	SAHAWAR	सहावर	\N	t
1074	9	138	1074	SAKIT	साकित	\N	t
1075	9	138	1075	SHITALPUR	शीतलपुर	\N	t
1076	9	633	1076	SIDHPURA	सिढ़पुरा	\N	t
1077	9	633	1077	SORON	सोरों	\N	t
1078	9	139	1078	BARHPURA	बरहपुरा	\N	t
1079	9	139	1079	BASREHAR	बसरेहर	\N	t
1080	9	139	1080	BHARTHANA	भरथना	\N	t
1081	9	139	1081	CHAKARNAGAR	चकरनगर	\N	t
1082	9	139	1082	JASWANTNAGAR	जसवन्तनगर	\N	t
1083	9	139	1083	MAHEWA	महेवा	\N	t
1084	9	139	1084	SEFAI	SEFAI	\N	t
1085	9	139	1085	TAKHA	ताखा	\N	t
1086	9	140	1086	AMANIGANJ	अमानीगंज	\N	t
1087	9	140	1087	BIKAPUR	बीकापुर	\N	t
1088	9	140	1088	HARIYANGATANGANJ	हरियाणगटनगंज	\N	t
1089	9	140	1089	MASODHA	मसौधा	\N	t
1090	9	140	1090	Mawai	मवई	\N	t
1091	9	140	1091	MAYA BAZAR	माया बाजार	\N	t
1092	9	140	1092	MILKIPUR	मिल्कीपुर	\N	t
1093	9	140	1093	PURA BAZAR	पूरा बाजार	\N	t
1094	9	140	1094	SOHAWAL	सोहावल	\N	t
1096	9	141	1096	BARHPUR	बरहपुर	\N	t
1097	9	141	1097	KAIMGANJ	कायमगंज	\N	t
1098	9	141	1098	KAMALGANJ	कमालगंज	\N	t
1099	9	141	1099	MOHAMDABAD	मोहम्मदाबाद	\N	t
1100	9	141	1100	NAWABGANJ	नवाबगंज	\N	t
1101	9	141	1101	RAJEPUR	राजेपुर	\N	t
1102	9	141	1102	SHAMSABAD	शमसाबाद	\N	t
1103	9	142	1103	AIRAYAN	ऐरायण	\N	t
1104	9	142	1104	AMAULI	अमौली	\N	t
1105	9	142	1105	ASOTHAR	असोथर	\N	t
1106	9	142	1106	BAHUA	बहुआ	\N	t
1107	9	142	1107	BHITAURA	भिटौरा	\N	t
1108	9	142	1108	DEVMAI	देवमाई	\N	t
1109	9	142	1109	DHATA	धाता	\N	t
1110	9	142	1110	HASWA	हसवा	\N	t
1111	9	142	1111	HATHGAON	हथगांव	\N	t
1112	9	142	1112	KHAJUHA	खजुहा	\N	t
1113	9	142	1113	MALWAN	मालवन	\N	t
1114	9	142	1114	TELYANI	तेलयानी	\N	t
1115	9	142	1115	VIJAYIPUR	विजयपुर	\N	t
1116	9	143	1116	ARAON	अरांव	\N	t
1117	9	143	1117	EKA	इकेए	\N	t
1118	9	143	1118	FIROZABAD	फिरोजाबाद	\N	t
1119	9	143	1119	HATHWANT	हाथवंत	\N	t
1120	9	143	1120	JASRANA	जसराना	\N	t
1121	9	143	1121	MADANPUR	मदनपुर	\N	t
1122	9	143	1122	NARKHI	नारखी	\N	t
1123	9	143	1123	SHIKOHABAD	शिकोहाबाद	\N	t
1124	9	143	1124	TUNDLA	टुंडला	\N	t
1125	9	144	1125	BISRAKH	बिसरख	\N	t
1126	9	144	1126	DADRI	दादरी	\N	t
1127	9	144	1127	DANKAUR	Dankaur	\N	t
1128	9	144	1128	JEWAR	जेवर	\N	t
1129	9	145	1129	BHOJPUR	भोजपुर	\N	t
1130	9	661	1130	DHAULANA	धौलाना	\N	t
1131	9	661	1131	GARH MUKTESHWAR	गढ़ मुक्तेश्वर	\N	t
1132	9	661	1132	HAPUR	हापुड़	\N	t
1133	9	145	1133	LONI	लोनी	\N	t
1134	9	145	1134	MURADNAGAR	मुरादनगर	\N	t
1135	9	145	1135	RAJAPUR	राजापुर	\N	t
1136	9	661	1136	SIMBHAWALI	सिंभावली	\N	t
1137	9	146	1137	BHADAURA	भदौरा	\N	t
1138	9	146	1138	BHANWARKOL	भांवरकोल	\N	t
1139	9	146	1139	DEVKALI	देवकली	\N	t
1140	9	146	1140	GHAZIPUR	गाजीपुर	\N	t
1141	9	146	1141	JAKHANIA	जखनिया	\N	t
1142	9	146	1142	KARANDA	करंडा	\N	t
1143	9	146	1143	KASIMABAD	कासिमाबाद	\N	t
1144	9	146	1144	MANIHARI	मनिहारी	\N	t
1145	9	146	1145	MARDAH	मरदह	\N	t
1146	9	146	1146	MOHAMMADABAD	मोहम्मदाबाद	\N	t
1147	9	146	1147	REVATIPUR	रेवतीपुर	\N	t
1148	9	146	1148	SADAT	सादात	\N	t
1149	9	146	1149	SAIDPUR	सईदपुर	\N	t
1150	9	146	1150	VARACHAKWAR	वराचकर	\N	t
1151	9	146	1151	VIRNO	विरनो	\N	t
1152	9	146	1152	ZAMANIA	ज़मानिया	\N	t
1153	9	147	1153	BABHANJOT	बभनजोत	\N	t
1154	9	147	1154	BELSAR	बेलसर	\N	t
1155	9	147	1155	CHHAPIA	छपिया	\N	t
1156	9	147	1156	COLONELGANJ	कर्नलगंज	\N	t
1157	9	147	1157	HALDHARMAU	हलधरमऊ	\N	t
1158	9	147	1158	ITIATHOK	इटियाथोक	\N	t
1159	9	147	1159	JHANJHARI	झांझरी	\N	t
1160	9	147	1160	KATRA BAZAR	कटरा बाजार	\N	t
1161	9	147	1161	MANKAPUR	मनकापुर	\N	t
1162	9	147	1162	MUJEHANA	मुजेहना	\N	t
1163	9	147	1163	NAWABGANJ	नवाबगंज	\N	t
1164	9	147	1164	PANDRI KRIPAL	पंडरी कृपाल	\N	t
1165	9	147	1165	PARASPUR	परसपुर	\N	t
1166	9	147	1166	RUPAIDEEH	रुपईडीहा	\N	t
1167	9	147	1167	TARABGANJ	तरबगंज	\N	t
1168	9	147	1168	WAZIRGANJ	Wazirganj	\N	t
1169	9	148	1169	BANSGAON	बांसगांव	\N	t
1170	9	148	1170	BARHALGANJ	बड़हलगंज	\N	t
1171	9	148	1171	BELGHAT	बेलघाट	\N	t
1172	9	148	1172	BHATHAT	भटहट	\N	t
1173	9	148	1173	BRAHMPUR	ब्रह्मपुर	\N	t
1174	9	148	1174	CAMPIERGANJ	कैम्पियरगंज	\N	t
1175	9	148	1175	CHARGAWAN	चरगावां	\N	t
1176	9	148	1176	GAGAHA	गगहा	\N	t
1177	9	148	1177	GOLA	गोला	\N	t
1178	9	148	1178	JANGAL KAUDIA	जंगल कौड़िया	\N	t
1179	9	148	1179	KAURI RAM	कौरि राम	\N	t
1180	9	148	1180	KHAJNI	खजनी	\N	t
1181	9	148	1181	KHORABAR	खोराबार	\N	t
1182	9	148	1182	PALI	पाली	\N	t
1183	9	148	1183	PIPRAICH	पिपराइच	\N	t
1184	9	148	1184	PIPRAULI	पिपरौली	\N	t
1185	9	148	1185	SAHJANAWA	सहजनवा	\N	t
1186	9	148	1186	SARDARNAGAR	सरदारनगर	\N	t
1187	9	148	1187	URUWA	उरुवा	\N	t
1188	9	149	1188	GOHAND	गोहाण्ड	\N	t
1189	9	149	1189	KURARA	कुरारा	\N	t
1190	9	149	1190	MAUDAHA	मौदहा	\N	t
1191	9	149	1191	MUSKARA	मुस्करा	\N	t
1192	9	149	1192	RATH	रथ	\N	t
1193	9	149	1193	SARILA	सरीला	\N	t
1194	9	149	1194	SUMERPUR	सुमेरपुर	\N	t
1195	9	150	1195	AHIRORI	अहिरोरी	\N	t
1196	9	150	1196	BAWAN	बावन	\N	t
1197	9	150	1197	BEHENDAR	बेहेंडर	\N	t
1198	9	150	1198	BHARAWAN	भरावन	\N	t
1199	9	150	1199	BHARKHANI	भरखनी	\N	t
1200	9	150	1200	BILGRAM	बिलग्राम	\N	t
1201	9	150	1201	HARIYAWAN	हरियावां	\N	t
1202	9	150	1202	HARPALPUR	हरपालपुर	\N	t
1203	9	150	1203	KACHAUNA	कछौना	\N	t
1204	9	150	1204	KOTHAWAN	कोथावां	\N	t
1205	9	150	1205	MADHOGANJ	माधोगंज	\N	t
1206	9	150	1206	MALLAWAN	मल्लावां	\N	t
1207	9	150	1207	PIHANI	पिहानी	\N	t
1208	9	150	1208	SANDI	सांडी	\N	t
1209	9	150	1209	SANDILA	संडीला	\N	t
1210	9	150	1210	SHAHABAD	शाहाबाद	\N	t
1211	9	150	1211	SURSA	सुरसा	\N	t
1212	9	150	1212	TANDIYAWAN	टंडियावां	\N	t
1213	9	150	1213	TODARPUR	टोडरपुर	\N	t
1214	9	151	1214	DAKORE	डकोर	\N	t
1215	9	151	1215	JALAUN	जालौन	\N	t
1216	9	151	1216	KADAURA	कदौरा	\N	t
1218	9	151	1218	KUTHAUND	कुठौंद	\N	t
1219	9	151	1219	MADHOGARH	माधोगढ़	\N	t
1220	9	151	1220	MAHEVA	महेवा	\N	t
1221	9	151	1221	NADIGAON	नदीगांव	\N	t
1222	9	151	1222	RAMPURA	रामपुरा	\N	t
1223	9	152	1223	BADLA PUR	बदला पुर	\N	t
1224	9	152	1224	BAKSHA	बक्शा	\N	t
1225	9	152	1225	BARASATHI	बरसाती	\N	t
1226	9	152	1226	DHARMA PUR	धर्मपुर	\N	t
1227	9	152	1227	DOBHI	डोभी	\N	t
1228	9	152	1228	JALAL PUR	जलालपुर	\N	t
1229	9	152	1229	KARANJA KALA	करंजा कला	\N	t
1230	9	152	1230	KERAKAT	केराकत	\N	t
1231	9	152	1231	KHUTHAN	खुटहन	\N	t
1232	9	152	1232	MACHCHALI SHAHAR	मछलीशहर	\N	t
1233	9	152	1233	MAHARAJ GANJ	महाराजगंज	\N	t
1234	9	152	1234	MARIYAHU	मड़ियाहूं	\N	t
1235	9	152	1235	MUFTI GANJ	मुफ्तीगंज	\N	t
1236	9	152	1236	MUNGRA BADSHAH PUR	मुंगरा बादशाहपुर	\N	t
1237	9	152	1237	RAM NAGAR	राम नगर	\N	t
1238	9	152	1238	RAM PUR	राम पुर	\N	t
1239	9	152	1239	SHAH GANJ	शाहगंज	\N	t
1240	9	152	1240	SIKRARA	सिकरारा	\N	t
1241	9	152	1241	SIRKONI	सिरकोनी	\N	t
1242	9	152	1242	SUITHA KALA	सुइथा कला	\N	t
1243	9	152	1243	SUJAN GANJ	सुजानगंज	\N	t
1244	9	153	1244	BABINA	बबीना	\N	t
1245	9	153	1245	BADAGAON	बड़ागांव	\N	t
1246	9	153	1246	BAMAUR	बामौर	\N	t
1247	9	153	1247	BANGRA	बंगरा	\N	t
1248	9	153	1248	CHIRGAON	चिरगांव	\N	t
1249	9	153	1249	GURSARAI	गुरसराय	\N	t
1250	9	153	1250	MAURANIPUR	मऊरानीपुर	\N	t
1251	9	153	1251	MOTH	कीट	\N	t
1252	9	154	1252	AMROHA	अमरोहा	\N	t
1253	9	154	1253	DHANAURA	धनौरा	\N	t
1254	9	154	1254	GAJRAULA	गजरौला	\N	t
1255	9	154	1255	GANGESHWARI	गंगेश्वरी	\N	t
1256	9	154	1256	HASANPUR	हसनपुर	\N	t
1257	9	154	1257	JOYA	जोया	\N	t
1258	9	155	1258	CHHIBRAMAU	छिबरामऊ	\N	t
1259	9	155	1259	GUGHRAPUR	घुघरापुर	\N	t
1260	9	155	1260	HASERAN	हसेरन	\N	t
1261	9	155	1261	JALALABAD	जलालाबाद	\N	t
1262	9	155	1262	KANNAUJ	कन्नौज	\N	t
1263	9	155	1263	SAURIKH	सौरिख	\N	t
1264	9	155	1264	TALGRAM	तालग्राम	\N	t
1265	9	155	1265	UMARDA	उमरदा	\N	t
1266	9	156	1266	AKBARPUR	अकबरपुर	\N	t
1267	9	156	1267	AMRODHA	अमरोधा	\N	t
1268	9	156	1268	DERAPUR	डेरापुर	\N	t
1269	9	156	1269	JHINJHAK	झींझक	\N	t
1270	9	156	1270	MAITHA	मैथा	\N	t
1271	9	156	1271	MALASA	मलासा	\N	t
1272	9	156	1272	RAJPUR	राजपुर	\N	t
1273	9	156	1273	RASULABAD	रसूलाबाद	\N	t
1274	9	156	1274	SANDALPUR	संदलपुर	\N	t
1275	9	156	1275	SARBANKHERA	सरबनखेड़ा	\N	t
1276	9	157	1276	BHITARGAON	भीतरगांव	\N	t
1277	9	157	1277	BILHAUR	बिल्हौर	\N	t
1278	9	157	1278	CHAUBEYPUR	चौबेपुर	\N	t
1279	9	157	1279	GHATAMPUR	घाटमपुर	\N	t
1280	9	157	1280	KAKWAN	ककवन	\N	t
1281	9	157	1281	KALYANPUR	कल्याणपुर	\N	t
1282	9	157	1282	PATARA	पतारा	\N	t
1283	9	157	1283	SARSOL	सारसोल	\N	t
1284	9	157	1284	SHIVRAJPUR	शिवराजपुर	\N	t
1285	9	157	1285	VIDHUNU	विधुनु	\N	t
1286	9	158	1286	CHAIL	चैल	\N	t
1287	9	158	1287	KARA	काड़ा	\N	t
1288	9	158	1288	KAUSHAMBI	कौशांबी	\N	t
1289	9	158	1289	MANJHANPUR	मंझनपुर	\N	t
1290	9	158	1290	MOORATGANJ	मूरतगंज	\N	t
1291	9	158	1291	NEVADA	नेवादा	\N	t
1292	9	158	1292	SARSAWAN	सरसावां	\N	t
1293	9	158	1293	SIRATHU	सिराथू	\N	t
1294	9	159	1294	BANKEYGANJ	बांकेगंज	\N	t
1295	9	159	1295	BEHJAM	बेहजम	\N	t
1296	9	159	1296	BIJUWA	बिजुवा	\N	t
1297	9	159	1297	DHAURHARA	धौरहरा	\N	t
1298	9	159	1298	ISANAGAR	ईसानगर	\N	t
1299	9	159	1299	KUMBHIGOLA	कुंभीगोला	\N	t
1300	9	159	1300	LAKHIMPUR	लखीमपुर	\N	t
1301	9	159	1301	MITAULI	मितौली	\N	t
1302	9	159	1302	MOHAMMADI	मोहम्मदी	\N	t
1303	9	159	1303	NAKAHA	नकहा	\N	t
1304	9	159	1304	NIGHASAN	निघासन	\N	t
1305	9	159	1305	PALIA	पलिया	\N	t
1306	9	159	1306	PASGAWAN	पसगवां	\N	t
1307	9	159	1307	PHOOLBEHAR	फूलबिहार	\N	t
1308	9	159	1308	RAMIA BEHAR	रमिया बिहार	\N	t
1309	9	160	1309	DUDHAHI	दुदही	\N	t
1310	9	160	1310	FAZILNAGAR	फाजिल नगर	\N	t
1311	9	160	1311	HATA	हठ	\N	t
1312	9	160	1312	KAPTAINGANJ	कप्तानगंज	\N	t
1313	9	160	1313	KASAYA	कसया	\N	t
1314	9	160	1314	KHADDA	खड्डा	\N	t
1315	9	160	1315	MOTICHAK	मोतीचक	\N	t
2049	10	217	2049	PUSA	पूसा	\N	t
1316	9	160	1316	NEBUA NAURANGIA	नेबुआ नौरंगिया	\N	t
1317	9	160	1317	PADRAUNA	पडरौना	\N	t
1318	9	160	1318	RAMKOLA	रामकोला	\N	t
1319	9	160	1319	SEORAHI	सेवरही	\N	t
1320	9	160	1320	SUKRAULI	सुकरौली	\N	t
1321	9	160	1321	TAMKUHIRAJ	तमकुहीराज	\N	t
1322	9	160	1322	VISHUNPURA	विशुनपुरा	\N	t
1323	9	161	1323	BAR	छड़	\N	t
1324	9	161	1324	BIRDHA	बिरधा	\N	t
1325	9	161	1325	JAKHAURA	जखौरा	\N	t
1326	9	161	1326	MANDAWARA	मण्डावरा	\N	t
1327	9	161	1327	MEHRONI	महरौनी	\N	t
1328	9	161	1328	TALBEHAT	तालबेहट	\N	t
1329	9	162	1329	BAKSHI-KA-TALAB	बख्शी-का-तालाब	\N	t
1330	9	162	1330	CHINHAT	Chinhat	\N	t
1331	9	162	1331	GOSAIGANJ	गोसाईगंज	\N	t
1332	9	162	1332	KAKORI	काकोरी	\N	t
1333	9	162	1333	MAL	मल	\N	t
1334	9	162	1334	MALIHABAD	मलीहाबाद	\N	t
1335	9	162	1335	MOHANLALGANJ	मोहनलालगंज	\N	t
1336	9	162	1336	SAROJANINAGAR	सरोजनीनगर	\N	t
1337	9	163	1337	HASAYAN	हसायन	\N	t
1338	9	163	1338	HATHRAS	हाथरस	\N	t
1339	9	163	1339	MURSAN	मुरसान	\N	t
1340	9	163	1340	SADABAD	सादाबाद	\N	t
1341	9	163	1341	SASNI	सासनी	\N	t
1342	9	163	1342	SEHPAU	सहपऊ	\N	t
1343	9	163	1343	SIKANDRARAO	सिकंदराराऊ	\N	t
1344	9	164	1344	BRIDGEMANGANJ	ब्रिजमैनगंज	\N	t
1345	9	164	1345	DHANI	धानी	\N	t
1346	9	164	1346	GHUGHLI	घुघली	\N	t
1347	9	164	1347	LAKSHMIPUR	लक्ष्मीपुर	\N	t
1348	9	164	1348	MAHRAJGANJ	महराजगंज	\N	t
1349	9	164	1349	MITHAURA	मिठौरा	\N	t
1350	9	164	1350	NAUTANWA	नौतनवा	\N	t
1351	9	164	1351	NICHLAUL	निचलौल	\N	t
1352	9	164	1352	PANIYARA	पनियरा	\N	t
1353	9	164	1353	PARTAWAL	परतावल	\N	t
1354	9	164	1354	PHARENDA	फरेंदा	\N	t
1355	9	164	1355	SISWA	सिसवा	\N	t
1356	9	165	1356	CHARKHARI	चरखारी	\N	t
1357	9	165	1357	JAITPUR	जैतपुर	\N	t
1358	9	165	1358	KABRAI	कबरई	\N	t
1359	9	165	1359	PANWARI	पनवाड़ी	\N	t
1360	9	166	1360	BARNAHAL	बरनाहल	\N	t
1361	9	166	1361	BEWAR	सावधान	\N	t
1362	9	166	1362	GHIROR	घिरोर	\N	t
1363	9	166	1363	JAGEER	जागीर	\N	t
1364	9	166	1364	KARHAL	करहल	\N	t
1365	9	166	1365	KISHNI	किशनी	\N	t
1366	9	166	1366	KURAOLI	कुरावली	\N	t
1367	9	166	1367	MAINPURI	मैनपुरी	\N	t
1368	9	166	1368	SULTANGANJ	सुल्तानगंज	\N	t
1369	9	167	1369	BALDEO	बलदेव	\N	t
1370	9	167	1370	CHAUMUHA	चौमुहा	\N	t
1371	9	167	1371	CHHATA	छाता	\N	t
1372	9	167	1372	FARAH	फराह	\N	t
1373	9	167	1373	GOVARDHAN	गोवर्धन	\N	t
1374	9	167	1374	MAT	चटाई	\N	t
1375	9	167	1375	MATHURA	मथुरा	\N	t
1376	9	167	1376	NANDGAON	नंदगांव	\N	t
1377	9	167	1377	NOHJHIL	नौहझील	\N	t
1378	9	167	1378	RAYA	राया	\N	t
1379	9	168	1379	BADRAON	बदरांव	\N	t
1380	9	168	1380	DOHRI GHAT	दोहरीघाट	\N	t
1381	9	168	1381	FATEHPUR MADAUN	फ़तेहपुर मदाऊं	\N	t
1382	9	168	1382	GHOSI	घोसी	\N	t
1383	9	168	1383	KOPAGANJ	कोपागंज	\N	t
1384	9	168	1384	MOHAMMADABAD GOHANA	मोहम्मदाबाद गोहना	\N	t
1385	9	168	1385	PARDAHA	परदहा	\N	t
1386	9	168	1386	RANIPUR	रानीपुर	\N	t
1387	9	168	1387	RATANPURA	रतनपुरा	\N	t
1388	9	169	1388	DAURALA	दौराला	\N	t
1389	9	169	1389	HASTINAPUR	हस्तिनापुर	\N	t
1390	9	169	1390	JANIKHURD	जानीखुर्द	\N	t
1391	9	169	1391	KHARKHODA	खरखोदा	\N	t
1392	9	169	1392	MACHRA	माछरा	\N	t
1393	9	169	1393	MAWANA KALAN	मवाना कलां	\N	t
1394	9	169	1394	MEERUT	मेरठ	\N	t
1395	9	169	1395	PARIKSHITGARH	परीक्षितगढ़	\N	t
1396	9	169	1396	RAJPURA	राजपुरा	\N	t
1397	9	169	1397	ROHTA	रोहटा	\N	t
1398	9	169	1398	SARDHANA	सरधना	\N	t
1399	9	169	1399	SARURPUR KHURD	सरूरपुर खुर्द	\N	t
1400	9	170	1400	CHHANVEY	छानवे	\N	t
1401	9	170	1401	HALLIA	हलिया	\N	t
1402	9	170	1402	JAMALPUR	जमालपुर	\N	t
1403	9	170	1403	KON	कॉन	\N	t
1404	9	170	1404	LALGANJ	लालगंज	\N	t
1405	9	170	1405	MAJHAWA	मझौवा	\N	t
1406	9	170	1406	NAGAR (CITY)	नगर (शहर)	\N	t
1407	9	170	1407	NARAINPUR	नारायणपुर	\N	t
1408	9	170	1408	PAHARI	पहाड़ी	\N	t
1409	9	170	1409	PATEHRA	पटेहरा	\N	t
1410	9	170	1410	RAJGARH	राजगढ़	\N	t
1411	9	170	1411	SHIKHAR	शिखर	\N	t
1412	9	659	1412	ASMAULI	असमौली	\N	t
1413	9	659	1413	BAHJOI	बहज़ोई	\N	t
1414	9	659	1414	BANIYAKHERA	बनियाखेड़ा	\N	t
1415	9	171	1415	BHAGATPUR TANDA	भगतपुर टांडा	\N	t
1416	9	171	1416	BILARI	बिलारी	\N	t
1417	9	171	1417	CHHAJLET	छजलेट	\N	t
1418	9	171	1418	DILARI	डिलारी	\N	t
1419	9	171	1419	KUNDARKI	कुंदरकी	\N	t
1420	9	171	1420	MORADABAD	मुरादाबाद	\N	t
1421	9	171	1421	MUNDA PANDEY	मुंडा पांडे	\N	t
1422	9	659	1422	PANWASA	पंवासा	\N	t
1423	9	659	1423	SAMBHAL	संभल	\N	t
1424	9	171	1424	THAKURDWARA	ठाकुरद्वारा	\N	t
1425	9	172	1425	BAGHARA	बघाड़ा	\N	t
1426	9	172	1426	BUDHANA	Budhana	\N	t
1427	9	172	1427	CHARTHAWAL	चरथावल	\N	t
1428	9	172	1428	JANSATH	जानसठ	\N	t
1429	9	660	1429	KAIRANA	कैराना	\N	t
1430	9	660	1430	KANDHLA	कांधला	\N	t
1431	9	172	1431	KHATAULI	खतौली	\N	t
1432	9	172	1432	MORNA	मोरना	\N	t
1433	9	172	1433	MUZAFFARNAGAR	मुजफ्फरनगर	\N	t
1434	9	172	1434	PURKAJI	पुरकाजी	\N	t
1435	9	172	1435	SHAHPUR	शाहपुर	\N	t
1436	9	660	1436	SHAMLI	शामली	\N	t
1437	9	660	1437	THANA BHAWAN	थाना भवन	\N	t
1438	9	660	1438	UN	संयुक्त राष्ट्र	\N	t
1439	9	173	1439	AMARIYA	अमरिया	\N	t
1440	9	173	1440	BARKHERA	बरखेरा	\N	t
1441	9	173	1441	BILSANDA	बिलसंडा	\N	t
1442	9	173	1442	BISALPUR	बीसलपुर	\N	t
1443	9	173	1443	LALAURIKHERA	ललौरीखेड़ा	\N	t
1444	9	173	1444	MARORI	मरोरी	\N	t
1445	9	173	1445	PURANPUR	पूरनपुर	\N	t
1446	9	174	1446	ASPUR DEOSARA	आसपुर देवसरा	\N	t
1447	9	174	1447	BABA BELKHARNATH DHAM	बाबा बेलखरनाथ धाम	\N	t
1448	9	174	1448	BABAGANJ	बाबागंज	\N	t
1449	9	174	1449	BIHAR	बिहार	\N	t
1450	9	174	1450	GAURA	गौर	\N	t
1451	9	174	1451	KALAKANKAR	कालाकांकर	\N	t
1452	9	174	1452	KUNDA	कुंदा	\N	t
1453	9	174	1453	LAKSHAMANPUR	लक्ष्मणपुर	\N	t
1454	9	174	1454	LALGANJ	लालगंज	\N	t
1455	9	174	1455	MAGRAURA	मगरौरा	\N	t
1456	9	174	1456	MANDHATA	मंधाता	\N	t
1457	9	174	1457	PATTI	पट्टी	\N	t
1458	9	174	1458	PRATAPGARH (SADAR)	प्रतापगढ़ (सदर)	\N	t
1459	9	174	1459	RAMPUR SANRAMGARH	रामपुर संग्रामगढ़	\N	t
1460	9	174	1460	SANDWA CHANDRIKA	संडवा चन्द्रिका	\N	t
1461	9	174	1461	SANGIPUR	सांगीपुर	\N	t
1462	9	174	1462	SHIVGARH	शिवगढ़	\N	t
1463	9	175	1463	AMAWAN	अमावां	\N	t
1464	9	175	1464	BACHHARAWAN	बछरावां	\N	t
1465	9	640	1465	BAHADURPUR	बहादुरपुर	\N	t
1466	9	175	1466	CHHATOH	छतोहा	\N	t
1467	9	175	1467	DALMAU	डलमऊ	\N	t
1468	9	175	1468	DEENSHAH GAURA	दीनशाह गौरा	\N	t
1469	9	175	1469	DIH	डीआईएच	\N	t
1470	9	175	1470	HARCHANDPUR	हरचंदपुर	\N	t
1471	9	175	1471	JAGATPUR	जगतपुर	\N	t
1472	9	175	1472	KHIRON	खीरों	\N	t
1473	9	175	1473	LALGANJ	लालगंज	\N	t
1474	9	175	1474	MAHRAJGANJ	महराजगंज	\N	t
1475	9	175	1475	RAHI	राही	\N	t
1476	9	175	1476	ROHANIA	रोहनिया	\N	t
1477	9	175	1477	SALON	सैलून	\N	t
1478	9	175	1478	SARENI	सरेनी	\N	t
1479	9	175	1479	SATAON	सतांव	\N	t
1480	9	175	1480	SHIVGARH	शिवगढ़	\N	t
1481	9	640	1481	SINGHPUR	सिंहपुर	\N	t
1482	9	640	1482	TILOI	तिलोई	\N	t
1483	9	175	1483	UNCHAHAR	ऊंचाहार	\N	t
1484	9	176	1484	BILASPUR	बिलासपुर	\N	t
1485	9	176	1485	CHAMRAON	चमरौन	\N	t
1486	9	176	1486	MILAK	मिलक	\N	t
1487	9	176	1487	SAIDNAGAR	सैदनगर	\N	t
1488	9	176	1488	SHAHABAD	शाहाबाद	\N	t
1489	9	176	1489	SUAR	सुअर	\N	t
1490	9	177	1490	BALLIA KHERI	बलिया खीरी	\N	t
1491	9	177	1491	DEOBAND	देवबंद	\N	t
4026	23	638	4026	BAIDHAN	Waidhan	\N	t
1492	9	177	1492	GANGOH	गंगोह	\N	t
1493	9	177	1493	MUZAFFARABAD	मुजफ्फराबाद	\N	t
1494	9	177	1494	NAGAL	नागल	\N	t
1495	9	177	1495	NAKUR	नकुड़	\N	t
1496	9	177	1496	NANAUTA	नानौता	\N	t
1497	9	177	1497	PUWARKA	पुवारका	\N	t
1498	9	177	1498	RAMPUR MANIHARAN	रामपुर मनिहारान	\N	t
1499	9	177	1499	SADAULI QADEEM	सादौली क़दीम	\N	t
1500	9	177	1500	SARSAWAN	सरसावां	\N	t
1501	9	178	1501	BAGHAULI	बघौली	\N	t
1502	9	178	1502	BELHAR KALA	बेलहर कला	\N	t
1503	9	178	1503	HAINSAR BAZAR	हैंसर बाजार	\N	t
1504	9	178	1504	KHALILABAD	खलीलाबाद	\N	t
1505	9	178	1505	MEHDAWAL	मेहदावल	\N	t
1506	9	178	1506	NATH NAGAR	नाथनगर	\N	t
1507	9	178	1507	PAULI	पाउली	\N	t
1508	9	178	1508	SANTHA	संथा	\N	t
1509	9	178	1509	SEMARIYAWAN	सेमरियावां	\N	t
2725	19	303	2725	BAGDA	बगदा	\N	t
1510	9	179	1510	ABHAULI	अभौली	ABHAULI	t
1511	9	179	1511	AURAI	औराई	\N	t
1512	9	179	1512	BHADOHI	भदोही	\N	t
1513	9	179	1513	DEEGH	डीघ	\N	t
1514	9	179	1514	GYANPUR	ज्ञानपुर	\N	t
1515	9	179	1515	SURIYAVAN	सुरियावां	\N	t
1516	9	180	1516	BANDA	बाँदा	\N	t
1517	9	180	1517	BHAWAL KHERA	भावल खेड़ा	\N	t
1518	9	180	1518	DADROL	दादरोल	\N	t
1519	9	180	1519	JAITIPUR	जैतीपुर	\N	t
1520	9	180	1520	JALALABAD	जलालाबाद	\N	t
1521	9	180	1521	KALAN	कलाँ	\N	t
1522	9	180	1522	KANTH	कैंथ	\N	t
1523	9	180	1523	KHUDAGANJ KATRA	खुदागंज कटरा	\N	t
1524	9	180	1524	KHUTAR	खुटार	\N	t
1525	9	180	1525	MADNAPUR	मदनापुर	\N	t
1526	9	180	1526	MIRZAPUR	मिर्जापुर	\N	t
1527	9	180	1527	NIGOHI	निगोही	\N	t
1528	9	180	1528	POWAYAN	पुवायां	\N	t
1529	9	180	1529	SINDHAULI	सिंधौली	\N	t
1530	9	180	1530	TILHAR	तिलहर	\N	t
1531	9	181	1531	EKONA	एकोना	\N	t
1532	9	181	1532	GILAULA	गिलौला	\N	t
1533	9	181	1533	HARIHARPUR RANI	हरिहरपुर रानी	\N	t
1534	9	181	1534	JAMUNAHA	जमुनहा	\N	t
1535	9	181	1535	SIRSIYA	सिरसिया	\N	t
1536	9	182	1536	BANSI	बांसी	\N	t
1537	9	182	1537	BARHNI	बरहनी	\N	t
1538	9	182	1538	BHANWAPUR	भनवापुर	\N	t
1539	9	182	1539	BIRDPUR	बर्डपुर	\N	t
1540	9	182	1540	DOMARIYAGANJ	डुमरियागंज लोक सभा निर्वाचन क्षेत्र	\N	t
1541	9	182	1541	ITWA	यह वा	\N	t
1542	9	182	1542	JOGIA	जोगिया	\N	t
1543	9	182	1543	KHESRAHA	खेसरहा	\N	t
1544	9	182	1544	KHUNIYAON	खुनियांव	\N	t
1545	9	182	1545	LOTAN	लोटन	\N	t
1546	9	182	1546	MITHWAL	मिठवल	\N	t
1547	9	182	1547	NAUGARH	नौगढ़	\N	t
1548	9	182	1548	SHOHARATGARH	शोहरतगढ़	\N	t
1549	9	182	1549	USKA BAZAR	उसका बाजार	\N	t
1550	9	183	1550	AILIYA	अइलिया	\N	t
1551	9	183	1551	BEHTA	बहता	\N	t
1552	9	183	1552	BISWAN	बिसवां	\N	t
1553	9	183	1553	GONDLAMAU	गोंदलामऊ	\N	t
1554	9	183	1554	HARGAON	हरगांव	\N	t
1555	9	183	1555	KASMANDA	कसमंडा	\N	t
1556	9	183	1556	KHAIRABAD	खैराबाद	\N	t
1557	9	183	1557	LAHARPUR	लहरपुर	\N	t
1558	9	183	1558	MACHHREHTA	मछरेहटा	\N	t
1559	9	183	1559	MAHMUDABAD	महमूदाबाद	\N	t
1560	9	183	1560	MAHOLI	महोली	\N	t
1561	9	183	1561	MISRIKH	मिसरिख	\N	t
1562	9	183	1562	PAHALA	पहला	\N	t
1563	9	183	1563	PARSENDI	परसेंडी	\N	t
1564	9	183	1564	PISAWAN	पिसावां	\N	t
1565	9	183	1565	RAMPUR MATHURA	रामपुर मथुरा	\N	t
1566	9	183	1566	REUSA	REUSA	\N	t
1567	9	183	1567	SAKRAN	सकरन	\N	t
1568	9	183	1568	SIDHAULI	सिधौली	\N	t
1569	9	184	1569	BABHANI	बभनी	\N	t
1570	9	184	1570	CHATRA	चतरा	\N	t
1571	9	184	1571	CHOPAN	चोपन	\N	t
1572	9	184	1572	DUDHI	दुदही	\N	t
1573	9	184	1573	GHORAWAL	घोरावल	\N	t
1574	9	184	1574	MYORPUR	म्योरपुर	\N	t
1575	9	184	1575	NAGWA	नाग्वा	\N	t
1576	9	184	1576	ROBERTSGANJ	रोबेर्त्स्गंज	\N	t
1577	9	185	1577	AKHAND NAGAR	अखण्डनगर	\N	t
1578	9	640	1578	AMETHI	अमेठी	\N	t
1579	9	185	1579	BALDIRAI	बल्दीराय	BALDIRAI	t
1580	9	185	1580	BHADAIYA	भदैंया	\N	t
1581	9	640	1581	BHADAR	भादर	\N	t
1582	9	640	1582	BHETUA	भेटुआ	\N	t
1583	9	185	1583	DHANPATGANJ	धनपतगंज	\N	t
1584	9	185	1584	DOSTPUR	दोस्तपुर	\N	t
1585	9	185	1585	DUBEPUR	दुबेपुर	\N	t
1586	9	640	1586	GAURIGANJ	गौरीगंज	\N	t
1587	9	640	1587	JAGDISHPUR	जगदीशपुर	\N	t
1588	9	185	1588	JAISINGHPUR	जयसिंहपुर	\N	t
1589	9	640	1589	JAMO	जामो	\N	t
1590	9	185	1590	KADIPUR	कादीपुर	\N	t
1591	9	185	1591	KUREBHAR	कूरेभार	\N	t
1592	9	185	1592	KURWAR	कुरवार	\N	t
1593	9	185	1593	LAMBHUA	लम्भुआ	\N	t
1594	9	185	1594	MOTIGARPUR	मोतिगरपुर	\N	t
1595	9	640	1595	MUSAFIR KHANA	मुसाफिरखाना	\N	t
1596	9	185	1596	P.P.KAMAICHA	पी.पी.कमैचा	\N	t
1597	9	640	1597	SANGRAMPUR	संग्रामपुर	\N	t
1598	9	640	1598	SHAHGARH	शाहगढ़	\N	t
1599	9	640	1599	SHUKUL BAZAR	शुकुलबाजार	\N	t
1600	9	186	1600	ASOHA	असोहा	\N	t
1601	9	186	1601	AURAS	औरस	\N	t
1602	9	186	1602	BANGARMAU	बांगरमऊ	\N	t
1603	9	186	1603	BICHHIYA	बिछिया	\N	t
1604	9	186	1604	BIGHAPUR	बीघापुर	\N	t
1605	9	186	1605	FATEHPUR CHAURASI	फ़तेहपुर चौरासी	\N	t
1606	9	186	1606	GANJ MORADABAD	गंजमुरादाबाद	\N	t
3395	21	356	3395	BARI	बारी	\N	t
1607	9	186	1607	HASANGANJ	हसनगंज	\N	t
1608	9	186	1608	HILAULI	हिलौली	\N	t
1609	9	186	1609	MIANGANJ	मियांगंज	\N	t
1610	9	186	1610	NAWABGANJ	नवाबगंज	\N	t
1611	9	186	1611	PURWA	पूर्वा	\N	t
1612	9	186	1612	SAFIPUR	सफीपुर	\N	t
1613	9	186	1613	SIKANDARPUR KARAN	सिकंदरपुर करण	\N	t
1614	9	186	1614	SIKANDARPUR SARAUSI	सिकंदरपुर सरौसी	\N	t
1615	9	186	1615	SUMERPUR	सुमेरपुर	\N	t
1616	9	187	1616	ARAJILINE	आराजीलाइन	\N	t
1617	9	187	1617	BARAGAON	बारागॉंव	\N	t
1618	9	187	1618	CHIRAIGAON	चिरईगांव	\N	t
1619	9	187	1619	CHOLAPUR	चोलापुर	\N	t
1620	9	187	1620	HARAHUA	हरहुआ	\N	t
1621	9	187	1621	KASHI VIDYAPEETH	काशी विद्यापीठ	\N	t
1622	9	187	1622	PINDRA	पिंडरा	\N	t
1623	9	187	1623	SEVAPURI	सेवापुरी	\N	t
1624	10	188	1624	ARARIA	अररिया	\N	t
1625	10	188	1625	BHARGAMA	भरगामा	\N	t
1626	10	188	1626	FORBESGANJ	फोर्बेस्गंज	\N	t
1627	10	188	1627	JOKIHAT	जोकीहाट	\N	t
1628	10	188	1628	KURSAKANTA	कुर्साकांटा	\N	t
1629	10	188	1629	NARPATGANJ	नरपतगंज	\N	t
1630	10	188	1630	PALASI	पलासी	\N	t
1631	10	188	1631	RANIGANJ	रानीगंज	\N	t
1632	10	188	1632	SIKTY	सिकटी	\N	t
1633	10	189	1633	AURANGABAD	औरंगाबाद	औरंगाबाद	t
1634	10	189	1634	BARUN	वरुण	बारुण	t
1635	10	189	1635	DAUDNAGAR	दौडनगर	दाउदनगर	t
1636	10	189	1636	DEO	डियो	देव	t
1637	10	189	1637	GOH	गोह	गोह	t
1638	10	189	1638	HASPURA	हसपुरा	हसपुरा	t
1639	10	189	1639	KUTUMBA	कुटुम्ब	कुटुम्बा	t
1640	10	189	1640	MADANPUR	मदनपुर	मदनपुर	t
1641	10	189	1641	NABINAGAR	नबीनगर	नबीनगर	t
1642	10	189	1642	OBRA	obra	ओबरा	t
1643	10	189	1643	RAFIGANJ	रफीगंज	रफीगंज	t
1644	10	190	1644	AMARPUR	अमरपुर	\N	t
1645	10	190	1645	BANKA	बांका	\N	t
1646	10	190	1646	BARAHAT	बाराहाट	\N	t
1647	10	190	1647	BAUSI	बौंसी	\N	t
1648	10	190	1648	BELHAR	बेलहर	\N	t
1649	10	190	1649	CHANDAN	चंदन	\N	t
1650	10	190	1650	DHURAIYA	धुरैया	\N	t
1651	10	190	1651	FULLIDUMAR	फुल्लीडुमर	\N	t
1652	10	190	1652	KATORIA	कटोरिया प्रखण्ड	\N	t
1653	10	190	1653	RAJAUN	रजौन	\N	t
1654	10	190	1654	SHAMBHUGANJ	शंभुगंज	\N	t
1655	10	191	1655	BACHHWARA	बछवाड़ा	बछवाड़ा	t
1656	10	191	1656	BAKHRI	बखरी	बखरी	t
1657	10	191	1657	BALLIA	बलिया	बलिया	t
1658	10	191	1658	BARAUNI	बरौनी	बरौनी	t
1659	10	191	1659	BEGUSARAI	बेगूसराय	बेगूसराय	t
1660	10	191	1660	BHAGWANPUR	भगवानपुर	भगवानपुर	t
1661	10	191	1661	BIRPUR	बीरपुर	वीरपुर	t
1662	10	191	1662	CHERIA BARIARPUR	चेरिया बरियारपुर	चेरियाबरियारपुर	t
1663	10	191	1663	CHHAURAHI	छौराही	छौड़ाही	t
1664	10	191	1664	DANDARI	डंडारी	डंडारी	t
1665	10	191	1665	GADHPURA	गढ़पुरा	गढ़पुरा	t
1666	10	191	1666	KHODAWANDPUR	खोदावंदपुर	खोदावन्दपुर	t
1667	10	191	1667	MANSURCHAK	मंसूरचक	मंसूरचक	t
1668	10	191	1668	MATIHANI	मटिहानी	मटिहानी	t
1669	10	191	1669	NAWKOTHI	नावकोठी	नावकोठी	t
1670	10	191	1670	SAHEBPUR KAMAL	साहेबपुर कमाल	साहेबपुरकमाल	t
1671	10	191	1671	SAMHO AKHA KURHA	समहो आखा कुरहा	शाम्हो अकहा कुरहा	t
1672	10	191	1672	TEGHRA	तेघरा	तेघड़ा	t
1673	10	192	1673	BIHPUR	बिहपुर	\N	t
1674	10	192	1674	Kahalgaon	कहलगांव	Colgong	t
1675	10	192	1675	GOPALPUR	गोपालपुर	\N	t
1676	10	192	1676	GORADIH	गोराडीह	\N	t
1677	10	192	1677	ISMAILPUR	इस्माइलपुर	\N	t
1678	10	192	1678	JAGDISHPUR	जगदीशपुर	\N	t
1679	10	192	1679	KHARIK	खरीक	\N	t
1680	10	192	1680	NARAYANPUR	नारायणपुर	\N	t
1681	10	192	1681	NATHNAGAR	नाथनगर	\N	t
1682	10	192	1682	NAUGACHHIA	नौगछिया	\N	t
1683	10	192	1683	PIRPAINTI	Pirpainti	\N	t
1684	10	192	1684	RANGRACHOWK	रंगराचौक	\N	t
1685	10	192	1685	SABOUR	सबौर	\N	t
1686	10	192	1686	SHAHKUND	शाहकुंड	\N	t
1687	10	192	1687	SONHAULA	सोनहौला	\N	t
1688	10	192	1688	SULTANGANJ	सुल्तानगंज	\N	t
1689	10	193	1689	AGIAON	अगिआंव	\N	t
1690	10	193	1690	ARA	आरा	\N	t
1691	10	193	1691	BARHARA	बरहरा	\N	t
1692	10	193	1692	BEHEA	बेहया	\N	t
1693	10	193	1693	CHARPOKHARI	चरपोखरी	\N	t
1694	10	193	1694	GARHANI	गड़हनी	गड़हनी	t
1695	10	193	1695	JAGDISHPUR	जगदीशपुर	\N	t
1696	10	193	1696	KOILWAR	कोईलवर	\N	t
1697	10	193	1697	PIRO	पिरो	\N	t
1698	10	193	1698	SAHAR	सहार	सहार	t
1699	10	193	1699	SANDESH	संदेश	\N	t
1700	10	193	1700	SHAHPUR	शाहपुर	\N	t
1701	10	193	1701	TARARI	तरारी	\N	t
1702	10	193	1702	UDWANTNAGAR	उदवंतनगर	उदवंतनगर	t
1703	10	194	1703	BRAHMPUR	ब्रह्मपुर	\N	t
1704	10	194	1704	BUXAR	बक्सर	\N	t
1705	10	194	1705	CHAKKI	चक्की	\N	t
1706	10	194	1706	CHAUSA	चौसा	\N	t
1707	10	194	1707	CHOUGAIN	चौगाईं	\N	t
1708	10	194	1708	DUMRAON	दुमरांव	\N	t
1709	10	194	1709	ITARHI	इटाढ़ी	\N	t
1710	10	194	1710	KESATH	केसठ	\N	t
1711	10	194	1711	NAWANAGAR	नवानगर	\N	t
1712	10	194	1712	RAJPUR	राजपुर	\N	t
1713	10	194	1713	SIMRI	सिमरी	\N	t
1714	10	195	1714	ALINAGAR	अलीनगर	अलीनगर	t
1715	10	195	1715	BAHADURPUR	बहादुरपुर	बहादुरपुर	t
1716	10	195	1716	BAHERI	बहेरी	बहेरी	t
1717	10	195	1717	BENIPUR	बेनीपुर	बेनीपुर	t
1718	10	195	1718	BIRAUL	बिरौल	बिरौल	t
1719	10	195	1719	DARBHANGA	दरभंगा	दरभंगा	t
1720	10	195	1720	GAURABAURAM	गौराबौराम	गौरबौरम	t
1721	10	195	1721	GHANSHYAMPUR	घनश्यामपुर	घनश्यामपुर	t
1722	10	195	1722	HANUMAN NAGAR	हनुमान नगर	हनुमाननगर	t
1723	10	195	1723	HAYAGHAT	हायाघाट	हायाघाट	t
1724	10	195	1724	JALE	जले	जाले	t
1725	10	195	1725	KEOTIRUNWAY	केओतिरुनवे	केवटी	t
1726	10	195	1726	KIRATPUR	किरतपुर	किरतपुर	t
1727	10	195	1727	KUSHESHWAR ASTHAN	कुशेश्वरस्थान	कुशेश्वर स्थान	t
1728	10	195	1728	KUSHESWAR ASTHAN EAST	कुशेश्वर स्थान पूर्वी	कुशेश्वर स्थान पूर्वी	t
1729	10	195	1729	MANIGACHHI	मनीगाछी	मनीगाछी	t
1730	10	195	1730	SINGHWARA	सिंहवाड़ा	सिंघवारा	t
1731	10	195	1731	TARDIH	तारडीह	तारडीह	t
1732	10	196	1732	AMAS	AMAS	आमस	t
1733	10	196	1733	ATRI	अत्री	\N	t
1734	10	196	1734	BANKEY BAZAR	बांकी बाजार	\N	t
1735	10	196	1735	BARACHATTI	बाराचट्टी	बाराचट्टी	t
1736	10	196	1736	BELAGANJ	बेलागंज	\N	t
1737	10	196	1737	BODHGAYA	बोधगया	\N	t
1738	10	196	1738	DOBHI	डोभी	\N	t
1739	10	196	1739	DUMARIA	डुमरिया	\N	t
1740	10	196	1740	FATEHPUR	फ़तेहपुर	\N	t
1741	10	196	1741	GAYA TOWN	गया शहर	\N	t
1742	10	196	1742	GURARU	गुरारू	\N	t
1743	10	196	1743	GURUA	गुरुआ	\N	t
1744	10	196	1744	IMAMGANJ	इमामगंज	\N	t
1745	10	196	1745	KHIZARSARAI	खिजरसराय	खिज़रसराय	t
1746	10	196	1746	KONCH	कोंच	\N	t
1747	10	196	1747	MANPUR	मानपुर	\N	t
1748	10	196	1748	MOHANPUR	मोहनपुर	\N	t
1749	10	196	1749	MOHRA	मोहरा	\N	t
1750	10	196	1750	NEEMCHAK BATHANI	नीमचक बथानी	\N	t
1751	10	196	1751	PARAIYA	परैया	\N	t
1752	10	196	1752	SHERGHATTY	शेरघाटी	\N	t
1753	10	196	1753	TANKUPPA	टनकुप्पा	\N	t
1754	10	196	1754	TEKARI	टेकारी	\N	t
1755	10	196	1755	WAZIRGANJ	Wazirganj	\N	t
1756	10	197	1756	BAIKUNTHPUR	बैकुंठपुर	\N	t
1757	10	197	1757	BARAULI	बरौली	\N	t
1758	10	197	1758	BHOREY	भोरे	\N	t
1759	10	197	1759	BIJAIPUR	बिजयपुर	\N	t
1760	10	197	1760	GOPALGANJ	गोपालगंज	\N	t
1761	10	197	1761	HATHUA	हथुआ	\N	t
1762	10	197	1762	KATAIYA	कटैया	\N	t
1763	10	197	1763	KUCHAIKOTE	कुचायकोटे प्रखण्ड	\N	t
1764	10	197	1764	MANJHA	मांझा	\N	t
1765	10	197	1765	PANCHDEORI	पंचदेवरी	\N	t
1766	10	197	1766	PHULWARIYA	फुलवरिया	\N	t
1767	10	197	1767	SIDHWALIYA	सिधवलिया	\N	t
1768	10	197	1768	THAWE	थावे	\N	t
7440	8	102	7440	ANDHI	अँधी	\N	t
1769	10	197	1769	UCHKAGAON	उचकागांव	\N	t
1770	10	198	1770	BARHAT	बरहट	\N	t
1771	10	198	1771	CHAKAI	चकाई	चकाई	t
1772	10	198	1772	GIDHOR	गिद्धौर	\N	t
1773	10	198	1773	ISLAMNAGAR ALIGANJ	इस्लामनगर अलीगंज	\N	t
1774	10	198	1774	JAMUI	जमुई	\N	t
1775	10	198	1775	JHAJHA	झाझा	\N	t
1776	10	198	1776	KHAIRA	खैरा	\N	t
1777	10	198	1777	LAXMIPUR	लक्ष्मीपुर	\N	t
1778	10	198	1778	SIKANDRA	सिकंदरा	\N	t
1779	10	198	1779	SONO	सोनो	\N	t
1780	10	199	1780	GHOSHI	घोषी	घोषी	t
1781	10	199	1781	HULASGANJ	हुलासगंज	हुलासगंज	t
1782	10	199	1782	JEHANABAD	जहानाबाद	जहानाबाद	t
1783	10	199	1783	KAKO	काको	काको	t
1784	10	199	1784	MAKHDUMPUR	मखदुमपुर	मखदुमपुर	t
3846	23	406	3846	GUNA	गुना	\N	t
1785	10	199	1785	MODANGANJ	मोदनगंज	मोदनगंज	t
1786	10	199	1786	RATNI FARIDPUR	रतनी फरीदपुर	रतनीफरीदपुर	t
1787	10	200	1787	ADHAURA	अधौरा	\N	t
1788	10	200	1788	BHABUA	भभुआ	\N	t
1789	10	200	1789	BHAGWANPUR	भगवानपुर	\N	t
1790	10	200	1790	CHAINPUR	चैनपुर	\N	t
1791	10	200	1791	CHAND	चांद	\N	t
1792	10	200	1792	DURGAWATI	दुर्गावती	\N	t
1793	10	200	1793	KUDRA	कुदरा	\N	t
1794	10	200	1794	MOHANIA	मोहनिया	\N	t
1795	10	200	1795	NUAON	नुआंव	\N	t
1796	10	200	1796	RAMGARH	रामगढ़	\N	t
1797	10	200	1797	RAMPUR	रामपुर	\N	t
1798	10	201	1798	AMDABAD	अहमदाबाद	\N	t
1799	10	201	1799	AZAMNAGAR	आजमनगर	\N	t
1800	10	201	1800	BALRAMPUR	बलरामपुर	\N	t
1801	10	201	1801	BARARI	बरारी	\N	t
1802	10	201	1802	BARSOI	बरसोई	बारसोई	t
1803	10	201	1803	DANDKHORA	डंडखोरा	डंडखोरा	t
1804	10	201	1804	FALKA	फलका	\N	t
1805	10	201	1805	HASANGANJ	हसनगंज	\N	t
1806	10	201	1806	KADWA	कदवा	\N	t
1807	10	201	1807	KATIHAR	कटिहार	\N	t
1808	10	201	1808	KORHA	कोरहा	\N	t
1809	10	201	1809	KURSELA	कुरसेला	\N	t
1810	10	201	1810	MANIHARI	मनिहारी	\N	t
1811	10	201	1811	MANSAHI	मनसाही	\N	t
1812	10	201	1812	PRANPUR	प्राणपुर	\N	t
1813	10	201	1813	SAMELI	समेली	\N	t
1814	10	202	1814	ALAULI	अलौली	\N	t
1815	10	202	1815	BELDAUR	बेलदौर	\N	t
1816	10	202	1816	CHAUTHAM	चौथम	\N	t
1817	10	202	1817	GOGRI	गोगरी	\N	t
1818	10	202	1818	KHAGARIA	खगरिया	\N	t
1819	10	202	1819	MANSI	मानसी	\N	t
1820	10	202	1820	PARBATTA	परबत्ता	\N	t
1821	10	203	1821	BAHADURGANJ	बहादुरगंज	\N	t
1822	10	203	1822	DIGHALBANK	दिघलबैंक	\N	t
1823	10	203	1823	KISHANGANJ	किशनगंज	\N	t
1824	10	203	1824	KOCHADHAMAN	कोचाधामन	\N	t
1825	10	203	1825	POTHIA	पोठिया	\N	t
1826	10	203	1826	TERHAGACHH	टेढ़ागाछ	\N	t
1827	10	203	1827	THAKURGANJ	ठाकुरगंज	\N	t
1828	10	204	1828	BARAHIYA	बड़हिया प्रखण्ड	\N	t
1829	10	204	1829	CHANNAN	चान्नन	\N	t
1830	10	204	1830	HALSI	HALSI	\N	t
1831	10	204	1831	LAKHISARAI	लखीसराय	\N	t
1832	10	204	1832	PIPARIYA	पिपरिया	\N	t
1833	10	204	1833	RAMGARH CHOWK	रामगढ चौक	\N	t
1834	10	204	1834	SURAJGARHA	सूरजगढ़ा	\N	t
1835	10	205	1835	ALAMNAGAR	आलमनगर	आलमनगर	t
1836	10	205	1836	BIHARIGANJ	बिहारीगंज	बिहारीगंज	t
1837	10	205	1837	CHAUSA	चौसा	चौसा	t
1838	10	205	1838	GAMHARIYA	गम्हरिया	गम्हरिया	t
1839	10	205	1839	GHELARH	घेलढ़	घेलाढ	t
1840	10	205	1840	GWALPARA	ग्वालपारा	ग्वालपारा	t
1841	10	205	1841	KUMARKHAND	कुमारखंड	कुमारखंड	t
1842	10	205	1842	MADHEPURA	मधेपुरा	मधेपुरा	t
1843	10	205	1843	MURLIGANJ	मुरलीगंज	मुरलीगंज	t
1844	10	205	1844	PURANI	पुरानी	पुरैनी	t
1845	10	205	1845	SHANKARPUR	शंकरपुर	शंकरपुर	t
1846	10	205	1846	SINGHESHWAR	सिंगेश्वर-स्थान प्रखण्ड	सिंघेश्वर	t
1847	10	205	1847	UDAKISHUNGANJ	उदाकिशुनगंज	उदाकिशुनगंज	t
1848	10	206	1848	ANDHRATHARHI	अंधराठारी	अंधराठाढ़ी	t
1849	10	206	1849	BABU BARHI	बाबू बरही	बाबूबरही	t
1850	10	206	1850	BASOPATTI	बासोपट्टी	बासोपट्टी	t
1851	10	206	1851	BENIPATTI	बेनीपट्टी	बेनीपट्टी	t
1852	10	206	1852	BISFI	बिस्फी	बिस्फी	t
1853	10	206	1853	GHOGHARDIHA	घोघरडीहा	घोघरडीहा	t
1854	10	206	1854	HARLAKHI	हरलाखी	हरलाखी	t
1855	10	206	1855	JAINAGAR	जयनगर	जयनगर	t
1856	10	206	1856	JHANJHARPUR	झंझारपुर	झंझारपुर	t
1857	10	206	1857	KALUAHI	कलुआही	कलुआही	t
1858	10	206	1858	KHAJAULI	खजौली	खजौली	t
1859	10	206	1859	LADANIA	लदनिया	लदनिया	t
1860	10	206	1860	LAKHNAUR	लखनौर	लखनौर	t
1861	10	206	1861	LAUKAHA (KHUTAUNA)	लौकहा (खुटौना)	खुटौना	t
1862	10	206	1862	LAUKAHI	लौकही	लौकही	t
1863	10	206	1863	MADHEPUR	मधेपुर	मधेपुर	t
1864	10	206	1864	RAHIKA	रहिका	रहिका	t
1865	10	206	1865	MADHWAPUR	मधवापुर प्रखण्ड	मधवापुर	t
1866	10	206	1866	PANDAUL	पंडौल	पंडौल	t
1867	10	206	1867	PHULPARAS	फुलपरास	फुलपरास	t
1868	10	206	1868	RAJNAGAR	राजनगर	राजनगर	t
1869	10	207	1869	ASARGANJ	असरगंज	\N	t
1870	10	207	1870	BARIYARPUR	बरियारपुर	\N	t
1871	10	207	1871	DHARHARA	धरहरा	\N	t
1872	10	207	1872	JAMALPUR	जमालपुर	\N	t
1873	10	207	1873	KHARAGPUR	खड़गपुर	\N	t
1874	10	207	1874	MUNGER SADAR	मुंगेर सदर	\N	t
1875	10	207	1875	SANGRAMPUR	संग्रामपुर	\N	t
1876	10	207	1876	TARAPUR	तारापुर	\N	t
1877	10	207	1877	TETIABAMBAR	टेटियाबंबर	\N	t
1878	10	208	1878	AURAI	औराई	\N	t
1879	10	208	1879	BANDRA	बांद्रा	\N	t
1880	10	208	1880	BOCHAHAN	बोचहां	\N	t
1881	10	208	1881	GAIGHAT	गायघाट	\N	t
1882	10	208	1882	KANTI	कांति	काँटी	t
1883	10	208	1883	KATRA	कटरा	\N	t
1884	10	208	1884	KURHANI	कुरहनी	\N	t
1885	10	208	1885	MARWAN	मरवन	\N	t
1886	10	208	1886	MINAPUR	मीनापुर	\N	t
1887	10	208	1887	MOTIPUR	मोतीपुर	\N	t
1888	10	208	1888	MURAUL	मुरौल	\N	t
1889	10	208	1889	MUSHAHARI	मुशहरी	\N	t
1890	10	208	1890	PAROO	पारू	\N	t
1891	10	208	1891	SAHEBGANJ	साहेबगंज	\N	t
1892	10	208	1892	SAKRA	सकरा	\N	t
1893	10	208	1893	SARAIYA	सरैया	\N	t
1894	10	209	1894	ASTHAWAN	अस्थावां	\N	t
1895	10	209	1895	BEN	बेन	\N	t
1896	10	209	1896	BIHARSHARIF	बिहारशरीफ	\N	t
1897	10	209	1897	BIND	बाँध	\N	t
1898	10	209	1898	CHANDI	चंडी	\N	t
1899	10	209	1899	EKANGARSARAI	एकंगरसराय	\N	t
1900	10	209	1900	GIRIAK	गिरियक	\N	t
1901	10	209	1901	HARNAUT	हरनौत	\N	t
1902	10	209	1902	HILSA	हिलसा	\N	t
1903	10	209	1903	ISLAMPUR	इस्लामपुर	\N	t
1904	10	209	1904	KARAI PARSURAI	कराय परसुराय	\N	t
1905	10	209	1905	KATRISARAI	कतरीसराय	\N	t
1906	10	209	1906	NAGAR NAUSA	नगर नौसा	\N	t
1907	10	209	1907	NOORSARAI	नूरसराय	\N	t
1908	10	209	1908	PARBALPUR	परबलपुर	\N	t
1909	10	209	1909	RAHUI	राहुई	\N	t
1910	10	209	1910	RAJGIR	राजगीर	\N	t
1911	10	209	1911	SARMERA	सरमेरा	\N	t
1912	10	209	1912	SILAO	सिलाओ	\N	t
1913	10	209	1913	THARTHARI	थरथरी	\N	t
1914	10	210	1914	AKBARPUR	अकबरपुर	\N	t
1915	10	210	1915	GOBINDPUR	गोविंदपुर	\N	t
1916	10	210	1916	HISUA	हिसुआ	\N	t
1917	10	210	1917	KASHICHAK	काशीचक	\N	t
1918	10	210	1918	KAWAKOLE	कावाकोले	\N	t
1919	10	210	1919	MESCAUR	मेसकौर	\N	t
1920	10	210	1920	NARDIGANJ	नारदीगंज	\N	t
1921	10	210	1921	NARHAT	नरहट	\N	t
1922	10	210	1922	NAWADA	नवादा	\N	t
1923	10	210	1923	PAKRI BARAWAN	पकरीबरावां	PAKRIBARAWAN	t
1924	10	210	1924	RAJAULI	रजौली	\N	t
1925	10	210	1925	ROH	आरओएच	\N	t
1926	10	210	1926	SIRDALA	सिरदला	\N	t
1927	10	210	1927	WARISALIGANJ	वारिसलीगंज	\N	t
1928	10	211	1928	BAGAHA-I	बगहा-1	बगहा-1	t
1929	10	211	1929	BAGAHA-II	बगहा-II	बगहा-2	t
1930	10	211	1930	BAIRIA	बैरिया	बैरिया	t
1931	10	211	1931	BETTIAH	बेतिया	बेतिया	t
1932	10	211	1932	BHITAHA	भितहा	भितहां	t
1933	10	211	1933	CHANPATIA	चनपटिया	चनपटिया	t
1934	10	211	1934	GAUNAHA	गौनाहा	गौनाहा	t
1935	10	211	1935	JOGAPATTI	जोगापट्टी	योगापट्टी	t
1936	10	211	1936	LAURIYA	लौरिया	लौरिया	t
1937	10	211	1937	MADHUBANI	मधुबनी	मधुबनी	t
1938	10	211	1938	MAINATAND	मैनाटांड़	मैनाटांड	t
1939	10	211	1939	MAJHAULIA	मझौलिया	मझौलिया	t
1940	10	211	1940	NARKATIAGANJ	नरकटियागंज	नरकटियागंज	t
1941	10	211	1941	NAUTAN	नौतन	नौतन	t
1942	10	211	1942	PIPRASI	पिपरासी	पिपरासी	t
1943	10	211	1943	RAMNAGAR	रामनगर	रामनगर	t
1944	10	211	1944	SIKTA	सिक्ता	सिकटा	t
1945	10	211	1945	THAKRAHAN	ठकराहां	ठकराहां	t
1946	10	212	1946	ATHAMALGOLA	अथमलगोला	अथमलगोला	t
1947	10	212	1947	BAKHTIARPUR	बख्तियारपुर	बख्तियारपुर	t
1948	10	212	1948	BARH	बाढ़	बाढ	t
1949	10	212	1949	BELCHCHI	बेल्ची	बेलछी	t
1950	10	212	1950	BIHTA	बिहटा	बिहटा	t
1951	10	212	1951	BIKRAM	बिक्रम	बिक्रम	t
1952	10	212	1952	DANIYAWAN	दनियावां	दनियावां	t
1953	10	212	1953	DHANARUA	धनरुआ	धनरूआ	t
1954	10	212	1954	DINAPUR	दीनापुर	दानापुर	t
1955	10	212	1955	DULHIN BAZAR	दुल्हिन बाजार	दुल्हिन बाजार	t
1956	10	212	1956	FATUHA	फतुहा	फतुहॉ	t
1957	10	212	1957	GHOSWARI	घोसवारी	घोसवरी	t
1958	10	212	1958	KHUSRUPUR	खुसरूपुर	खुसरुपुर	t
1959	10	212	1959	MANER	मनेर	मनेर	t
1960	10	212	1960	MASAURHI	मसौर्ही	मसौढ़ी	t
1961	10	212	1961	MOKAMA	मोकामा	मोकामा	t
1962	10	212	1962	NAUBATPUR	नौबतपुर	नौबतपुर	t
1963	10	212	1963	PALIGANJ	पालीगंज	पालीगंज	t
1964	10	212	1964	PANDARAK	पंडारक	पंडारक	t
1965	10	212	1965	PATNA SADAR	पटना सदर	पटना सदर	t
1966	10	212	1966	PHULWARI	फुलवारी	फुलवारीशरीफ	t
1967	10	212	1967	PUNPUN	पुनपुन	पुनपुन	t
1968	10	212	1968	SAMPATCHAK	संपतचक	संपतचक	t
1969	10	213	1969	ADAPUR	आदापुर	\N	t
1970	10	213	1970	ARERAJ	अरेराज	\N	t
1971	10	213	1971	BANJARIYA	बंजरिया	\N	t
1972	10	213	1972	BANKATWA	बनकटवा	\N	t
1973	10	213	1973	CHAKIA (PIPRA)	चकिया (पिपरा)	\N	t
1974	10	213	1974	CHAWRADANO	छौरादानो	\N	t
1975	10	213	1975	CHIRAIYA	चिरैया	\N	t
1976	10	213	1976	DHAKA	ढाका	\N	t
1977	10	213	1977	GHORASAHAN	घोड़ासहन	\N	t
1978	10	213	1978	HARSIDHI	हरसिद्धि	\N	t
1979	10	213	1979	KALYANPUR	कल्याणपुर	\N	t
1980	10	213	1980	KESARIA	केसरिया	\N	t
1981	10	213	1981	KOTWA	कोटवा	\N	t
1982	10	213	1982	MADHUBAN	मधुबन	\N	t
1983	10	213	1983	MEHSI	मेहसी	\N	t
1984	10	213	1984	MOTIHARI	मोतिहारी	\N	t
1985	10	213	1985	PAHARPUR	पहाड़पुर	\N	t
1986	10	213	1986	PAKRIDAYAL	पकड़ीदयाल	\N	t
1987	10	213	1987	PATAHI	पताही	\N	t
1988	10	213	1988	PHENHARA	फेनहारा	\N	t
1989	10	213	1989	PIPRA KOTHI	पिपराकोठी	\N	t
1990	10	213	1990	RAMGARHWA	रामगढ़वा	\N	t
1991	10	213	1991	RAXAUL	रक्सौल	\N	t
1992	10	213	1992	SANGRAMPUR	संग्रामपुर	\N	t
1993	10	213	1993	SUGAULI	सुगौली	\N	t
1994	10	213	1994	TETARIYA	तेतरिया	\N	t
1995	10	213	1995	TURKAULIA	तुरकौलिया	\N	t
1996	10	214	1996	AMOUR	प्रणय	\N	t
1997	10	214	1997	BAISA	बैसा	\N	t
1998	10	214	1998	BAISI	बैसी	\N	t
1999	10	214	1999	BANMANKHI	बनमनखी	\N	t
2000	10	214	2000	BARHARA	बरहरा	\N	t
2001	10	214	2001	BHAWANIPUR	भवानीपुर	\N	t
2002	10	214	2002	DAGRAUA	डगरुआ	\N	t
2003	10	214	2003	DHAMDAHA	धमदाहा	\N	t
2004	10	214	2004	JALALGARH	जलालगढ़	\N	t
2005	10	214	2005	KASBA	कस्बा	\N	t
2006	10	214	2006	KRITYANAND NAGAR	कृत्यानंद नगर	\N	t
2007	10	214	2007	PURNIA EAST	पूर्णिया पूर्व	\N	t
2008	10	214	2008	RUPOULI	रुपौली	\N	t
2009	10	214	2009	SRINAGAR	श्रीनगर	\N	t
2010	10	215	2010	AKORHIGOLA	अकोढ़ीगोला	अकोढ़ीगोला	t
2011	10	215	2011	BIKRAMGANJ	बिक्रमगंज	बिक्रमगंज	t
2012	10	215	2012	CHENARI	चेनारी	चेनारी	t
2013	10	215	2013	DAWATH	दावथ	दावथ	t
2014	10	215	2014	DEHRI	डेहरी	डेहरी	t
2015	10	215	2015	DINARA	दिनारा	दिनारा	t
2016	10	215	2016	KARAKAT	काराकाट लोक सभा निर्वाचन क्षेत्र	काराकाट	t
2017	10	215	2017	KARGAHAR	करगहर	करगहर	t
2018	10	215	2018	KOCHAS	कोचस	कोचस	t
2019	10	215	2019	NASRIGANJ	Nasriganj	नासरीगंज	t
2020	10	215	2020	NAWHATTA	नौहट्टा	नौहट्टा	t
2021	10	215	2021	NOKHA	नोखा	नोखा	t
2022	10	215	2022	RAJPUR	राजपुर	राजपुर	t
2023	10	215	2023	ROHTAS	रोहतास	रोहतास	t
2024	10	215	2024	SANJHOULI	संझौली	संझौली	t
2025	10	215	2025	SASARAM	सासाराम	सासाराम	t
2026	10	215	2026	SHEOSAGAR	श्योसागर	शिवसागर	t
2027	10	215	2027	SURAJPURA	सूरजपुरा	सूर्यपुरा	t
2028	10	215	2028	TILOUTHU	तिलौथू	तिलौथू	t
2029	10	216	2029	BANMA ITAHARI	बनमा इटाहारी	बनमा इटहरी	t
2030	10	216	2030	KAHARA	कहारा	कहरा	t
2031	10	216	2031	MAHISHI	महिषी	महिषी	t
2032	10	216	2032	NAUHATTA	नौहट्टा	नवहट्टा	t
2033	10	216	2033	PATARGHAT	पतरघट	पतरघट	t
2034	10	216	2034	SALKHUA	सलखुआ	सलखुआ	t
2035	10	216	2035	SATTAR KATTAIYA	सत्तार कटैया	सत्तरकटैया	t
2036	10	216	2036	SIMRI BAKHTIARPUR	सिमरी बख्तियारपुर	सिमरीबख्तियारपुर	t
2037	10	216	2037	SONBARSA	सोनबरसा	सोनबरसा	t
2038	10	216	2038	SOUR BAZAR	सौरबाजार	सौरबाजार	t
2039	10	217	2039	BIBHUTPUR	बिभूतपुर	\N	t
2040	10	217	2040	BITHAN	बिथान	\N	t
2041	10	217	2041	DALSINGHSARAI	Dalsinghsarai	\N	t
2042	10	217	2042	HASANPUR	हसनपुर	\N	t
2043	10	217	2043	KALYANPUR	कल्याणपुर	\N	t
2044	10	217	2044	KHANPUR	खानपुर	\N	t
2045	10	217	2045	MOHANPUR	मोहनपुर	\N	t
2046	10	217	2046	MOHIUDDINAGAR	मोहिउद्दीननगर	\N	t
2047	10	217	2047	MORWA	मोरवा	\N	t
2048	10	217	2048	PATORI	पटोरी	\N	t
2050	10	217	2050	ROSERA	रोसेरा	\N	t
2051	10	217	2051	SAMASTIPUR	समस्तीपुर	\N	t
2052	10	217	2052	SARAIRANJAN	सरायरंजन	\N	t
2053	10	217	2053	SHIVAJI NAGAR	शिवाजी नगर	\N	t
2054	10	217	2054	SINGHIA	सिंघिया	\N	t
2055	10	217	2055	TAJPUR	ताजपुर	\N	t
2056	10	217	2056	UJIARPUR	उजियारपुर लोक सभा निर्वाचन क्षेत्र	\N	t
2057	10	217	2057	VIDYAPATI NAGAR	विद्यापति नगर	\N	t
2058	10	217	2058	WARISNAGAR	वारिसनगर	\N	t
2059	10	218	2059	AMNOUR	अमनौर	\N	t
2060	10	218	2060	BANIAPUR	बनियापुर	\N	t
2061	10	218	2061	CHHAPRA	छपरा	\N	t
2062	10	218	2062	DARIAPUR	दरियापुर	\N	t
2063	10	218	2063	DIGHWARA	दिघवारा	\N	t
2064	10	218	2064	EKMA	एकमा	\N	t
2065	10	218	2065	GARKHA	गरखा	\N	t
2066	10	218	2066	ISUAPUR	इसुआपुर	\N	t
2067	10	218	2067	JALALPUR	जलालपुर	\N	t
2068	10	218	2068	LAHLADPUR	लहलादपुर	\N	t
2069	10	218	2069	MAKER	निर्माता	\N	t
2070	10	218	2070	MANJHI	मांझी	\N	t
2071	10	218	2071	MARHAURAH	मढ़ौरा	\N	t
2072	10	218	2072	MASHRAKH	मशरख	\N	t
2073	10	218	2073	NAGRA	नगरा	\N	t
2074	10	218	2074	PANAPUR	पानापुर	\N	t
2075	10	218	2075	PARSA	परसा	\N	t
2076	10	218	2076	REVELGANJ	रिवेलगंज	\N	t
2077	10	218	2077	SONEPUR	सोनेपुर	\N	t
2078	10	218	2078	TARAIYA	तरैया	\N	t
2079	10	219	2079	ARIARI	अरियारी	अरियरी	t
2080	10	219	2080	BARBIGHA	बरबीघा	बरबीघा	t
2081	10	219	2081	CHEWARA	चेवारा	चेवाड़ा	t
2082	10	219	2082	GHATKUSUMBHA	घाटकुसुम्भा	घाटकुसुम्भा	t
2083	10	219	2083	SHEKHOPUR SARAI	शेखोपुर सराय	शेखोपुरसराय	t
2084	10	219	2084	SHEIKHPURA	शेखपुरा	शेखपुरा	t
2085	10	220	2085	DUMARI KATSARI	डुमरी कटसरी	डुमरी कटसरी	t
2086	10	220	2086	PIPRAHI	पिपराही	पिपराही	t
2087	10	220	2087	PURNAHIYA	पुरनहिया	पुरनहिया	t
2088	10	220	2088	SHEOHAR	शिवहर	शिवहर	t
2089	10	220	2089	TARIYANI	तरियानी	तरियानी	t
2090	10	221	2090	BAIRGANIA	बैरगनिया	\N	t
2091	10	221	2091	BAJPATTI	बाजपट्टी	\N	t
2092	10	221	2092	BATHANAHA	बथनाहा	\N	t
2093	10	221	2093	BELSAND	बेलसंड	\N	t
2094	10	221	2094	BOKHRA	बोखड़ा	\N	t
2095	10	221	2095	CHORAUT	चोरौत	\N	t
2096	10	221	2096	DUMRA	डुमरा	\N	t
2097	10	221	2097	MAJORGANJ	मेजरगंज	\N	t
2098	10	221	2098	NANPUR	नानपुर	\N	t
2099	10	221	2099	PARIHAR	परिहार	\N	t
2100	10	221	2100	PARSAUNI	परसौनी	\N	t
2101	10	221	2101	PUPRI	पुपरी	\N	t
2102	10	221	2102	RIGA	रीगा	\N	t
2103	10	221	2103	RUNNISAIDPUR	रून्नीसैदपुर	\N	t
2104	10	221	2104	SONBARSA	सोनबरसा	\N	t
2105	10	221	2105	SUPPI	सुप्पी	\N	t
2106	10	221	2106	SURSAND	सुरसंड	\N	t
2107	10	222	2107	ANDAR	अंदर	आन्दर	t
2108	10	222	2108	BARHARIA	बड़हरिया	बड़हरिया	t
2109	10	222	2109	BASANTPUR	बसंतपुर	बसंतपुर	t
2110	10	222	2110	BHAGWANPUR HAT	भगवानपुर हाट	भगवानपुर हाट	t
2111	10	222	2111	DARAULI	दरौली	दरौली	t
2112	10	222	2112	DARAUNDHA	दरौंदा	दरौन्दा	t
2113	10	222	2113	GORIAKOTHI	गोरियाकोठी	गोरेयाकोठी	t
2114	10	222	2114	GUTHANI	गुठनी	गुठनी	t
2115	10	222	2115	HASAN PURA	हसन पुरा	हसनपुरा	t
2116	10	222	2116	HUSSAINGANJ	Hussainganj	हुसैनगंज	t
2117	10	222	2117	LAKRI NABIGANJ	लकरी नबीगंज	लकड़ी नबीगंज	t
2118	10	222	2118	MAHARAJGANJ	महाराजगंज	महराजगंज	t
2119	10	222	2119	MAIRWA	मैरवा	मैरवा	t
2120	10	222	2120	NAUTAN	नौतन	नौतन	t
2121	10	222	2121	PACHRUKHI	पचरुखी	पचरुखी	t
2122	10	222	2122	RAGHUNATHPUR	रघुनाथपुर	रघुनाथपुर	t
2123	10	222	2123	SISWAN	सिसवन	सिसवन	t
2124	10	222	2124	SIWAN	सिवान	सिवान सदर	t
2125	10	222	2125	ZIRADEI	ज़िरादेई	जीरादेई	t
2126	10	223	2126	BASANTPUR	बसंतपुर	\N	t
2127	10	223	2127	CHHATAPUR	छातापुर	\N	t
2128	10	223	2128	KISHANPUR	किशनपुर	\N	t
2129	10	223	2129	MARAUNA	मरौना	\N	t
2130	10	223	2130	NIRMALI	निर्मली	\N	t
2131	10	223	2131	PIPRA	पिपरा	\N	t
2132	10	223	2132	PRATAPGANJ	प्रतापगंज	\N	t
2133	10	223	2133	RAGHOPUR	राघोपुर	\N	t
2134	10	223	2134	SARAIGARH BHAPTIYAHI	सरायगढ़ भपटियाही	\N	t
2135	10	223	2135	SUPAUL	सुपौल	\N	t
2136	10	223	2136	TRIBENIGANJ	ट्राइबेनीगंज	\N	t
2137	10	224	2137	BHAGWANPUR	भगवानपुर	\N	t
2138	10	224	2138	BIDUPUR	बिदुपुर	\N	t
2139	10	224	2139	CHEHRAKALA	चेहराकला	\N	t
2140	10	224	2140	DESRI	देसरी	\N	t
2141	10	224	2141	GARAUL	गरौल	\N	t
2142	10	224	2142	HAJIPUR	हाजीपुर	\N	t
2143	10	224	2143	JANDAHA	जंदाहा	\N	t
2144	10	224	2144	LALGANJ	लालगंज	\N	t
2145	10	224	2145	MAHNAR	महनार	\N	t
2146	10	224	2146	MAHUA	महुआ	\N	t
2147	10	224	2147	PATEDHI BELSAR	पटेढ़ी बेलसर	\N	t
2148	10	224	2148	PATEPUR	पातेपुर	\N	t
2149	10	224	2149	RAGHOPUR	राघोपुर	\N	t
2150	10	224	2150	RAJAPAKAR	राजापाकर	\N	t
2151	10	224	2151	SAHDEI BUZURG	सहदेई बुजुर्ग	\N	t
2152	10	224	2152	VAISHALI	वैशाली	\N	t
2153	11	225	2153	NANDOK	नंदोक	\N	t
2154	11	741	2154	PAKYONG	पाकयोंग	\N	t
2155	11	226	2155	CHUNGTHANG	चुंगथांग	\N	t
2156	11	226	2156	MANGAN	मंगन	\N	t
2157	11	227	2157	NAMCHI	नामची	\N	t
2158	11	227	2158	RAVANGLA	Ravangla	\N	t
2159	11	228	2159	GYALSHING	गेजिंग	\N	t
2160	11	742	2160	SORENG	सोरेंग	\N	t
2161	12	229	2161	BORDUMSA	बोर्डुम्सा	\N	t
2162	12	229	2162	CHANGLANG	चांगलांग	\N	t
2166	12	229	2166	Khagam-Miao	खगम-मियाओ	\N	t
2167	12	229	2167	NAMPONG	नामपोंग	NAMPONG	t
2169	12	230	2169	ANINI-MEPI	अनिनी-मेपी	\N	t
2172	12	231	2172	BAMENG	बामेंग	BAMENG	t
2174	12	231	2174	CHAYANGTAJO	चायंगताजो	\N	t
2175	12	723	2175	PAKKEKESSANG	पक्केकेसांग	\N	t
2180	12	231	2180	SEPPA	सेप्पा	\N	t
2186	12	232	2186	MEBO	मेबो	\N	t
2189	12	679	2189	PANGIN	पैंगिन	\N	t
2192	12	677	2192	CHAMBANG	चंबांग	\N	t
2193	12	233	2193	DAMIN	डेमिन	\N	t
2195	12	233	2195	KOLORIANG	कोलोरियांग	\N	t
2196	12	233	2196	NYAPIN	न्यापिन	\N	t
2197	12	677	2197	PALIN	पॉलिन	\N	t
2202	12	677	2202	TALI	ताली	\N	t
2207	12	628	2207	HAWAI-WALONG	हवाई-वालोंग	\N	t
2208	12	628	2208	HAYULIANG	ह्युलिआंग	\N	t
2214	12	234	2214	TEZU	तेजु	\N	t
2216	12	234	2216	WAKRO	वाकरो	\N	t
2218	12	235	2218	HUNLI-KRONLI	हुनली-क्रोनली	HUNLI KRONLI	t
2222	12	235	2222	ROING	रोइंग	\N	t
2225	12	236	2225	HONG-HARI	हाँग-हरि	HONG-HARI	t
2232	12	718	2232	TAMEN-RAGA	तामें-रागा	TAMEN-RAGA	t
2233	12	236	2233	ZIRO-I	जीरो-I	ZIRO-I	t
2236	12	236	2236	ZIRO-II	जीरो-द्वितीय	\N	t
2238	12	237	2238	DOIMUKH	दोईमुख	\N	t
2243	12	237	2243	SAGALEE	सागाली	\N	t
2247	12	238	2247	JANG-THINGBU	जंग-थिंगबू	\N	t
2249	12	238	2249	LUMLA	लुमला	\N	t
2251	12	238	2251	TAWANG	तवांग	\N	t
2270	12	240	2270	MARIYANG	मरियांग	\N	t
2271	12	240	2271	TUTING	तूतिंग	\N	t
2272	12	240	2272	YINGKIONG	यिंगकियोंग	\N	t
2275	12	241	2275	GIBA	गीबा	\N	t
2276	12	241	2276	DAPORIJO	डेपोरिजो	\N	t
2278	12	241	2278	DUMPORIJO	डम्पोरिजो	\N	t
2281	12	241	2281	NACHO	नाचो	\N	t
2285	12	241	2285	TALIHA	तलिहा	\N	t
2287	12	242	2287	DIRANG	दिरांग	\N	t
2289	12	242	2289	KALAKTANG	कलाक्तंग	\N	t
2294	12	242	2294	THRIZINO	थ्रिज़िनो	\N	t
2299	12	243	2299	ALONG WEST	पश्चिम के साथ	\N	t
2300	12	724	2300	BASAR	बसर	\N	t
2303	12	719	2303	GENSI	जेनसी	\N	t
2305	12	679	2305	KAYING PAYUM	कायिंग पायुम	\N	t
2307	12	243	2307	LIROMOBA-YOMCHA	लिरोमोबा-योमचा	\N	t
2309	12	725	2309	MECHUKA-TATO	मेचुका-टाटो	\N	t
2311	12	679	2311	RUMGONG	रमगोंग	\N	t
2313	13	244	2313	DHANSIRIPAR	धनसिरीपार	\N	t
2314	13	244	2314	KUHUBOTO	कुहुबोटो	\N	t
2315	13	244	2315	MEDZIPHEMA	मेडज़िपेमा	\N	t
2316	13	244	2316	NIULAND	न्यूलैंड	\N	t
2317	13	245	2317	CHIEPHOBOZOU	चीफ़ोबोज़ोउ	\N	t
2318	13	245	2318	JAKHAMA	जखामा	\N	t
2319	13	613	2319	JALUKIE	जलुकी	\N	t
2320	13	245	2320	KOHIMA	कोहिमा	\N	t
2321	13	613	2321	PEREN	पेरेन	\N	t
2322	13	613	2322	TENNING	टेनिंग	\N	t
2323	13	245	2323	TSEMINYU	त्सेमिन्यु	\N	t
2324	13	246	2324	CHANGTONGYA	चांगटोंग्या	\N	t
2325	13	246	2325	KUBOLONG	कुबोलोंग	\N	t
2326	13	246	2326	LONGCHEM	लॉन्गकेम	\N	t
2327	13	246	2327	MANGKOLEMBA	मैंगकोलेम्बा	\N	t
2328	13	246	2328	ONGPANGKONG(NORTH)	ओंगपांगकोंग(उत्तर)	\N	t
2329	13	246	2329	ONGPANGKONG(SOUTH)	ओंगपांगकोंग(दक्षिण)	\N	t
2330	13	247	2330	CHEN	चेन	\N	t
2331	13	247	2331	MON	सोमवार	\N	t
2332	13	247	2332	PHOMCHING	फोमचिंग	\N	t
2333	13	247	2333	TIZIT	टिज़िट	\N	t
2334	13	247	2334	TOBU	टोबू	\N	t
2335	13	247	2335	WAKCHING	वाकिंग	\N	t
2336	13	248	2336	KIKRUMA	किक्रुमा	\N	t
2337	13	248	2337	MELURI	मेलुरी	\N	t
2338	13	248	2338	PFUTSERO	PFUTSERO	\N	t
2339	13	248	2339	PHEK	PHEK	\N	t
2340	13	248	2340	SEKRUZU	SEKRUZU	\N	t
2341	13	249	2341	CHARE	चरे	\N	t
2342	13	249	2342	CHESSORE	चेसोर	\N	t
2343	13	249	2343	LONGKHIM	लोंगखिम	\N	t
2344	13	249	2344	NOKLAK	नोक्लाक	\N	t
2345	13	249	2345	NOKSEN	नोकसेन	\N	t
2346	13	249	2346	SANGSANGYU	संगसांग्यु	\N	t
2347	13	249	2347	SHAMATOR	शमेटर	\N	t
2348	13	249	2348	THONOKNYU	Thonoknyu	\N	t
2349	13	250	2349	BHANDARI	भंडारी	\N	t
2350	13	250	2350	CHUKITONG	चुकिटोंग	\N	t
2351	13	250	2351	SANIS	SANIS	\N	t
2352	13	250	2352	WOKHA	वोखा	\N	t
2353	13	250	2353	WOZHURO-RALAN	वोज़ुरो-रालान	\N	t
2354	13	251	2354	AKULUTO	अकुलुतो	\N	t
2355	13	251	2355	GHATHASHI	घाटशी	\N	t
2356	13	251	2356	SATAKHA	सताखा	\N	t
2357	13	251	2357	TOKIYE	टोकिये	\N	t
2358	13	251	2358	ZUNHEBOTO	जुन्हेबोटो	\N	t
2359	14	252	2359	BISHNUPUR	बिश्नुपुर	\N	t
2360	14	252	2360	MOIRANG	मोइरांग	\N	t
2361	14	253	2361	CHAKPIKARONG	चकपिकरोंग	\N	t
2362	14	253	2362	CHANDEL	चंदेल	\N	t
2363	14	716	2363	MACHI	माची	\N	t
2364	14	716	2364	TENGNOUPAL	टेंग्नोउपल	\N	t
2368	14	256	2368	HAORANGSABAL	हाओरंगसबल	HAORANGSABAL	t
2369	14	256	2369	WANGOI	वांगोई	WANGOI	t
2370	14	712	2370	KANGPOKPI	कांगपोकपी	\N	t
2371	14	257	2371	PAOMATA	पाओमाटा	\N	t
2372	14	257	2372	PURUL	पुरुल	\N	t
2373	14	712	2373	SAIKUL	सैकुल	\N	t
2374	14	712	2374	SAITU GAMPHAZOL	सैतु गम्फाज़ोल	\N	t
2375	14	257	2375	TADUBI	ताडुबी	\N	t
2376	14	714	2376	NUNGBA	नुंगबा	\N	t
2377	14	258	2377	TAMEI	तमई	\N	t
2378	14	258	2378	TAMENGLONG	तामेंगलांग	\N	t
2379	14	258	2379	TOUSEM	TOUSEM	\N	t
2380	14	711	2380	KAKCHING	कचिंग	\N	t
2381	14	259	2381	THOUBAL	थौबल	\N	t
2382	14	260	2382	CHINGAI	चिंगाई	\N	t
2383	14	717	2383	KAMJONG	कामजोंग	\N	t
2384	14	717	2384	KASOM KHULLEN	कसोम खुल्लेन	\N	t
2385	14	717	2385	PHUNGYAR	फुंगयार	\N	t
2386	14	260	2386	UKHRUL	उखरूल	\N	t
2387	15	261	2387	AIBAWK	एआईबीओके	\N	t
2388	15	261	2388	DARLAWN	डार्लॉन	\N	t
2389	15	727	2389	PHULLEN	फुललेन	\N	t
2390	15	261	2390	THINGSULTHLIAH	थिंग्सुल्थलिया	\N	t
2391	15	261	2391	TLANGNUAM	TLANGNUAM	\N	t
2392	15	262	2392	KHAWBUNG	ख्वाबुंग	\N	t
2393	15	728	2393	KHAWZAWL	ख्वाज़वल	\N	t
2394	15	727	2394	NGOPA	एनजीओपीए	\N	t
2395	15	263	2395	THINGDAWL	थिंगडॉल	\N	t
2396	15	264	2396	BUNGTLANG SOUTH	बंग्लांग दक्षिण	\N	t
2397	15	264	2397	CHAWNGTE	चावंगते	\N	t
2398	15	264	2398	LAWNGTLAI	लॉन्गत्लाई	\N	t
2399	15	264	2399	SANGAU	संगौ	\N	t
2400	15	265	2400	BUNGHMUN	बंगमुन	\N	t
2401	15	726	2401	HNAHTHIAL	हनाथियाल	\N	t
2402	15	265	2402	LUNGLEI	लुंगलेई	\N	t
2403	15	265	2403	LUNGSEN	लुंगसेन	\N	t
2404	15	266	2404	REIEK	रेइक	\N	t
2405	15	266	2405	WEST PHAILENG	वेस्ट फेलेन्ग	\N	t
2406	15	266	2406	ZAWLNUAM	ज़वलनुआम	\N	t
2407	15	267	2407	SAIHA	सैहा	\N	t
2409	15	267	2409	TUIPANG	तुइपांग	\N	t
2410	16	269	2410	Ambassa	अंबासा	আমবাসা	t
2411	16	269	2411	Chawmanu	चौमनु	ছাওমনু	t
2412	16	269	2412	Dumburnagar	डुम्बुरनगर	ডম্বুরনগর	t
2413	16	269	2413	Manu	मनु	মনু	t
2414	16	269	2414	Salema	सलेमा	সালেমা	t
2415	16	270	2415	Damcherra	दमचेर्रा	দামছড়া	t
2416	16	270	2416	Dasda	दसदा	দশদা	t
2417	16	655	2417	Gournagar	गौरनगर	গৌরনগর	t
2418	16	270	2418	Jampui Hills	जम्पुई हिल्स	জম্পুইহিলস	t
2419	16	270	2419	Kadamtala	कदमताला	কদমতলা	t
2420	16	655	2420	Kumarghat	कुमारघाट	কুমারঘাট	t
2421	16	270	2421	Panisagar	पानीसागर	পানিসাগর	t
2422	16	655	2422	Pecharthal	पिचरथल	পেঁচারথল	t
2423	16	654	2423	Amarpur	अमरपुर	অমরপুর	t
2424	16	271	2424	Bokafa	बोकाफा	বকাফা	t
2425	16	271	2425	Hrishyamukh	हृष्यमुख	ঋষ্যমুখ	t
2426	16	654	2426	Kakraban	ककराबन	কাঁকড়াবন	t
2427	16	654	2427	Karbook	कारबुक	করবুক	t
2428	16	654	2428	Killa	किल्ला	কিল্লা	t
2429	16	654	2429	Matabari	माताबारी	মাতাবাড়ী	t
2430	16	654	2430	Ompi	ओमपी	ওম্পি	t
2431	16	271	2431	Rajnagar	राजनगर	রাজনগর	t
2432	16	271	2432	Rupaichari	रुपइचारी	রুপাইছড়ি	t
2433	16	271	2433	Satchand	शतचंद	সাঁতচাদ	t
2434	16	653	2434	Bishalgarh	बिशालगढ़	বিশালগড়	t
2435	16	653	2435	Boxanagar	बक्सानगर	বক্সনগর	t
2436	16	272	2436	Dukli	डुकली	ডুকলি	t
2437	16	272	2437	Hezamara	हेज़ामारा	হেজামারা	t
2438	16	653	2438	Jampuijala	जम्पुइजाला	জম্পুইজলা	t
2439	16	272	2439	Jirania	जिरानिया	জিরানিয়া	t
2440	16	652	2440	Kalyanpur	कल्याणपुर	কল্যাণপুর	t
2441	16	653	2441	Kathalia	कथलिया	কাঁঠালিয়া	t
2442	16	652	2442	Khowai	खोवाई	খোয়াই	t
2443	16	272	2443	Mandwai	मांडवई	মান্দাই	t
2444	16	653	2444	Nalchar	नलचर	নলছর	t
2445	16	272	2445	Mohanpur	मोहनपुर	মোহনপুর	t
2446	16	652	2446	Mungiakami	मुंगियाकामी	মুঙ্গিয়াকামী	t
2447	16	652	2447	Padmabil	पद्माबिल	পদ্মবিল	t
2448	16	652	2448	Teliamura	तेलियामुरा	তেলিয়ামুড়া	t
2449	16	652	2449	Tulashikhar	तुलाशिखर	তুলাশিখর	t
2450	17	273	2450	DAMBO RONGJENG	डम्बो रोंगजेंग	\N	t
2451	17	656	2451	KHARKUTTA	खरकुट्टा	\N	t
2452	17	656	2452	RESUBELPARA	Resubelpara	\N	t
2453	17	273	2453	SAMANDA	समंदा	\N	t
2454	17	273	2454	SONGSAK	सोंगसाक	\N	t
2455	17	274	2455	KHADARSHNONG-LAITKROH	खदरश्नोंग-लाइत्क्रोह	\N	t
2456	17	274	2456	MAWKYNREW	मावकिनरेव	\N	t
2457	17	274	2457	MAWPHLANG	मावफलांग	\N	t
2458	17	274	2458	MAWRYNGKNENG	मावरिंगकेनेंग	\N	t
2459	17	274	2459	MAWSYNRAM	मौसिनराम	\N	t
2460	17	274	2460	MYLLIEM	माइलीम	\N	t
2461	17	274	2461	PYNURSLA	पाइनुरस्ला	\N	t
2462	17	274	2462	SHELLA BHOLAGANJ	शैला भोलागंज	\N	t
2463	17	275	2463	AMLAREM	अमलरेम	\N	t
2464	17	657	2464	KHLIEHRIAT	खलीहरियात	\N	t
2465	17	275	2465	LASKEIN	लास्केन	\N	t
2466	17	657	2466	SAIPUNG	सैपुंग	\N	t
2467	17	275	2467	THADLASKEIN	थड्लास्केन	\N	t
2468	17	276	2468	JIRANG	जिरांग	\N	t
2469	17	276	2469	UMLING	उमलिंग	\N	t
2470	17	276	2470	UMSNING	उम्सनिंग	\N	t
2471	17	277	2471	BAGHMARA	बाघमारा	\N	t
2472	17	277	2472	CHOKPOT	चोकपोट	\N	t
2473	17	277	2473	GASUAPARA	गैसुआपारा	\N	t
2474	17	277	2474	RONGARA	रोंगारा	\N	t
2475	17	663	2475	BETASING	शर्त लगाना	\N	t
2476	17	278	2476	DADENGGIRI	दादेंगिरि	DADENGGIRI	t
2477	17	278	2477	DALU	डालू	\N	t
2478	17	278	2478	GAMBEGRE	गैम्बेग्रे	\N	t
2479	17	278	2479	RONGRAM	रोन्ग्राम	\N	t
2480	17	278	2480	SALSELLA	साल्सेला	\N	t
2481	17	278	2481	TIKRIKILLA	टिकरीकिल्ला	\N	t
2482	17	663	2482	ZIKZAK	ज़िकज़ैक	\N	t
2483	17	740	2483	MAIRANG	मायरंग	\N	t
2484	17	658	2484	MAWKYRWAT	मावकीरवाट	\N	t
2485	17	279	2485	MAWSHYNRUT	मावशिनरुट	\N	t
2486	17	740	2486	MAWTHADRAISHAN	मावठरायशान	\N	t
2487	17	279	2487	NONGSTOIN	नोंगस्टोइन	\N	t
2488	17	658	2488	RANIKOR	रानीकोर	\N	t
2489	18	739	2489	BAJALI	बाजाली	\N	t
2490	18	280	2490	BARPETA	बारपेटा	\N	t
2491	18	739	2491	BHABANIPUR	भबनिपुर	\N	t
2492	18	280	2492	CHAKCHAKA	चकाचक	\N	t
2493	18	280	2493	CHENGA	चेंगा	\N	t
2494	18	280	2494	GOBARDHANA	गोबर्धना	\N	t
2495	18	280	2495	GOMAPHULBARI	गोमाफुलबाड़ी	\N	t
2496	18	616	2496	JALAH	जलाहा	\N	t
2497	18	280	2497	MANDIA	मंडिया	\N	t
2498	18	280	2498	PAKABETBARI	पकाबेटबारी	\N	t
2499	18	280	2499	RUPOSHI	रूपोशी	\N	t
2500	18	280	2500	SARUKHETRI	सरुखेत्री	\N	t
2501	18	281	2501	BOITAMARI	बोइटामारी	\N	t
2502	18	612	2502	BOROBAZAR	बोरोबाजार	\N	t
2503	18	281	2503	DANGTOL	डांगटोल	\N	t
2504	18	612	2504	MANIKPUR	मानिकपुर	\N	t
2505	18	612	2505	SIDLI-CHIRANG	सिडली-चिरांग	\N	t
2506	18	281	2506	SRIJANGRAM	सृजनग्राम	\N	t
2507	18	281	2507	TAPATTARY	टेपटरी	\N	t
2508	18	282	2508	BANSKANDI	बांसकांडी	\N	t
2509	18	282	2509	BARJALENGA	बरजालेंगा	\N	t
2510	18	282	2510	BINNAKANDI	बिन्नाकांडी	\N	t
2511	18	282	2511	BORKHOLA	बोरखोला	\N	t
2512	18	282	2512	KALAIN	कलैन	\N	t
2513	18	282	2513	KATIGORAH	कटिगोराह	\N	t
2514	18	282	2514	LAKHIPUR	लखीपुर	\N	t
2515	18	282	2515	NARSINGPUR	नरसिंहपुर	\N	t
2516	18	282	2516	PALONGHAT	पालोंघाट	\N	t
2517	18	282	2517	RAJABAZAR	Rajabazar	\N	t
2518	18	282	2518	SALCHAPRA	सलचपरा	\N	t
2519	18	282	2519	SILCHAR	सिलचर	\N	t
2520	18	282	2520	SONAI	सोनाई	\N	t
2521	18	282	2521	TAPANG	तपंग	\N	t
2522	18	282	2522	UDHARBOND	उधारबॉन्ड	\N	t
2523	18	283	2523	BECHIMARI	बेचिमारी	\N	t
2527	18	283	2527	DALGAON-SIALMARI	दलगांव-सियालमारी	\N	t
2528	18	283	2528	KALAIGAON	कलाईगांव	\N	t
2535	18	283	2535	PACHIM-MANGALDAI	पछिम-मंगलदै	\N	t
2537	18	283	2537	PUB-MANGALDAI	पब-मंगलदाई	\N	t
2540	18	283	2540	SIPAJHAR	सिपाझार	\N	t
2544	18	284	2544	SISSIBORGAON	सिसिबोरगांव	\N	t
2545	18	284	2545	BORDOLONI	बोर्डोलोनी	\N	t
2546	18	284	2546	DHEMAJI	धेमाजी	\N	t
2547	18	284	2547	MACHKHOWA	मचखोवा	\N	t
2548	18	284	2548	MURKONGSELEK	मुरकोंगसेलेक	\N	t
2549	18	285	2549	AGOMANI	एगोमानी	\N	t
2550	18	294	2550	BILASIPARA	बिलासीपारा	\N	t
2551	18	285	2551	BIRSHING-JARUA	बिरशिंग-जरूआ	\N	t
2552	18	294	2552	CHAPAR SALKOCHA	छापर सालकोचा	\N	t
2553	18	294	2553	DEBITOLA	डेबिटोला	\N	t
2554	18	707	2554	FEKAMARI	फेकमारी	\N	t
2555	18	285	2555	GAURIPUR	गौरीपुर	\N	t
2556	18	294	2556	GOLAKGANJ	गोलकगंज	\N	t
2557	18	285	2557	JAMADARHAT	जमादारहाट	\N	t
2558	18	294	2558	MAHAMAYA	महामाया	\N	t
2559	18	707	2559	MANKACHAR	मनकाचर	\N	t
2560	18	285	2560	NAYERALGA	नायरलगा	\N	t
2561	18	294	2561	RUPSHI	रूपशी	\N	t
2562	18	285	2562	SOUTH SALMARA	दक्षिण सलमारा	\N	t
2563	18	286	2563	BARBARUAH	बरबरूआ	\N	t
2564	18	286	2564	JOYPUR	जॉयपुर	\N	t
2565	18	286	2565	KHOWANG	खोवांग	\N	t
2566	18	286	2566	LAHOAL	लाहौल	\N	t
2567	18	286	2567	PANITOLA	पैनिटोला	\N	t
2568	18	286	2568	TENGAKHAT	तेंगाखाट	\N	t
2569	18	286	2569	TINGKHONG	तिंगखोंग	\N	t
2570	18	287	2570	BALIJANA	बलियाना	\N	t
2571	18	287	2571	JALESWAR	जलेश्वर	\N	t
2572	18	287	2572	KHARMUZA	खरमुजा	\N	t
2573	18	287	2573	KRISHNAI	कृष्णाय	\N	t
2574	18	287	2574	KUCHDHOWA	कुचढ़ौआ	\N	t
2575	18	287	2575	LAKHIPUR	लखीपुर	\N	t
2576	18	287	2576	MATIA	मटिया	\N	t
2577	18	287	2577	RONGJULI	रोंगजूली	\N	t
2578	18	288	2578	GOLAGHAT CENTRAL	गोलाघाट सेंट्रल	\N	t
2579	18	288	2579	GOLAGHAT EAST	गोलाघाट पूर्व	\N	t
2580	18	288	2580	GOLAGHAT NORTH	गोलाघाट उत्तर	\N	t
2581	18	288	2581	GOLAGHAT SOUTH	गोलाघाट दक्षिण	\N	t
2582	18	288	2582	GOLAGHAT WEST	गोलाघाट पश्चिम	\N	t
2583	18	288	2583	GOMARIGURI	गोमारिगुड़ी	\N	t
2584	18	288	2584	KAKODONGA	काकोदोंगा	\N	t
2585	18	288	2585	MORONGI	मोरोंगी	\N	t
2586	18	289	2586	ALGAPUR	अल्गापुर	\N	t
2587	18	289	2587	HAILAKANDI	हैलाकांडी	\N	t
2588	18	289	2588	KATLICHERRA	कैटलीचेर्रा	\N	t
2589	18	289	2589	LALA	लाला	\N	t
2590	18	289	2590	SOUTH HAILAKANDI	दक्षिण हैलाकांडी	\N	t
2591	18	290	2591	JORHAT	जोरहाट	\N	t
2592	18	290	2592	JORHAT CENTRAL	जोरहाट सेंट्रल	\N	t
2593	18	290	2593	JORHAT EAST	जोरहाट पूर्व	\N	t
2594	18	290	2594	KALIAPANI	कालियापानी	\N	t
2595	18	706	2595	MAJULI	माजुली	\N	t
2596	18	290	2596	NORTH WEST JORHAT	उत्तर पश्चिम जोरहाट	\N	t
2597	18	290	2597	TITABOR	टिटाबोर	\N	t
2598	18	706	2598	UJANI MAJULI	उझानी माजुली	\N	t
2599	18	291	2599	BEZERA	बेजेरा	\N	t
2600	18	291	2600	BIHDIA -JAJIKONA	बिहड़िया-जाजीकोना	\N	t
2601	18	291	2601	BOKO	नाक	\N	t
2602	18	291	2602	BONGAON	बनगांव	\N	t
2603	18	291	2603	CHAMARIA	चमरिया	\N	t
2604	18	618	2604	CHANDRAPUR	चंद्रपुर	\N	t
2605	18	291	2605	CHAYANI	चयानी	\N	t
2606	18	291	2606	CHAYGAON	छयगांव	\N	t
2607	18	618	2607	DIMORIA	डिमोरिया	\N	t
2608	18	756	2608	GORESWAR	गोरेश्वर	\N	t
2609	18	291	2609	GOROIMARI	गोरोइमारी	\N	t
2610	18	291	2610	HAJO	हाजो	\N	t
2611	18	291	2611	KAMALPUR	कमालपुर	\N	t
2612	18	291	2612	RAMPUR	रामपुर	\N	t
2613	18	291	2613	RANGIA	रंगिया	\N	t
2614	18	291	2614	RANI	रानी	\N	t
2615	18	291	2615	SUALKUCHI	सुआलकुची	\N	t
2616	18	710	2616	AMRI	अमरी	\N	t
2617	18	292	2617	BOKAJAN	बोकाजान	\N	t
2618	18	710	2618	CHINTHONG	चिनथोंग	\N	t
2619	18	292	2619	HOWRAGHAT	हावड़ाघाट	\N	t
2620	18	292	2620	LANGSOMEPI	लैंगसोमेपि	\N	t
2621	18	292	2621	LUMBAJONG	लुंबाजोंग	\N	t
2622	18	292	2622	NILIP	निलिप	\N	t
2623	18	710	2623	RONGKHANG	रोंगखांग	\N	t
2624	18	292	2624	RONGMONGWE	रोंगमोंगवे	\N	t
2625	18	292	2625	SAMELANGSO	सैमलांग्सो	\N	t
2626	18	710	2626	SOCHENG	सोचेंग	\N	t
2627	18	293	2627	BADARPUR	बदरपुर	\N	t
2628	18	293	2628	DULLAVCHERRA	दुल्लावचेर्रा	\N	t
2629	18	293	2629	LOWAIRPOA	लोएरपोआ	\N	t
2630	18	293	2630	NORTH KARIMGANJ	उत्तर करीमगंज	\N	t
2631	18	293	2631	PATHARKANDI	पथरकंडी	\N	t
2632	18	293	2632	RAMKRISHNA NAGAR	रामकृष्ण नगर	\N	t
2633	18	293	2633	SOUTH KARIMGANJ	दक्षिण करीमगंज	\N	t
2634	18	294	2634	Dotma	Dotma	\N	t
2635	18	294	2635	Gossaigaon	गोसाईगांव	\N	t
2636	18	294	2636	Hatidhura	हाथीधुरा	\N	t
2637	18	294	2637	Kachugaon	कचुगांव	\N	t
2638	18	294	2638	Kokrajhar	कोकराझार	\N	t
2640	18	295	2640	BIHPURIA	बिहपुरिया	\N	t
2641	18	295	2641	BOGINADI	बोगिनाडी	\N	t
2642	18	295	2642	DHAKUAKHANA	ढकुआखाना	\N	t
2643	18	295	2643	GHILAMARA	घिलामारा	\N	t
2644	18	295	2644	KARUNABARI	करुणाबाड़ी	\N	t
2645	18	295	2645	LAKHIMPUR	लखीमपुर	\N	t
2646	18	295	2646	NARAYANPUR	नारायणपुर	\N	t
2647	18	295	2647	NOWBOICHA	अबोइचा	\N	t
2648	18	295	2648	TELAHI	तेलाही	\N	t
2649	18	296	2649	BATABRABA (PART)	बटाबराबा (भाग)	\N	t
2650	18	296	2650	BHURBANDHA	भुरबंधा	\N	t
2651	18	296	2651	DOLONGGHAT (PART)	डोलोंगघाट (भाग)	\N	t
2652	18	296	2652	KAPILI	कपिली	\N	t
2653	18	296	2653	LAHARIGHAT	लहरीघाट	\N	t
2654	18	296	2654	MAYANG	मायंग	\N	t
2655	18	296	2655	MOIRABARI	मोइराबारी	\N	t
2656	18	297	2656	BAJIAGAON	बाजीगांव	\N	t
2657	18	297	2657	BARHAMPUR	बरहामपुर	\N	t
2658	18	297	2658	BATADRAVA	बातद्रवा	\N	t
2659	18	709	2659	BINAKANDI	बीनाकांडी	\N	t
2660	18	709	2660	DHALPUKHURI	धालपुखुरी	\N	t
2661	18	297	2661	DOLONGGHAT	डोलोंगघाट	\N	t
2662	18	709	2662	JUGIJAN	जुगिजन	\N	t
2663	18	297	2663	JURIA	जुरिया	\N	t
2664	18	297	2664	KALIABOR	कलियाबोर	\N	t
2665	18	297	2665	KAPILI PT.I	कपिली पीटी.आई	\N	t
2666	18	297	2666	KATHIATOLI	कठियाटोली	\N	t
2667	18	297	2667	KHAGARIJAN	खगड़ीजान	\N	t
2668	18	297	2668	LAOKHOWA	लाओखोवा	\N	t
2669	18	709	2669	LUMDING	लुमडिंग	\N	t
2670	18	297	2670	MOIRABARI PART	मोइराबारी भाग	\N	t
2671	18	297	2671	PACHIM KALIABOR	पछिम कलियाबोर	\N	t
2672	18	297	2672	PAKHIMORIA	पाखीमोरिया	\N	t
2673	18	297	2673	RAHA	राहा	\N	t
2674	18	297	2674	RUPAHI	रुपही	\N	t
2675	18	709	2675	UDALI	उदाली	\N	t
2676	18	616	2676	BARAMA	बारामा	\N	t
2677	18	298	2677	BARIGOG BANBHAG	बरिगोग बनभाग	\N	t
2678	18	298	2678	BARKHETRI	बरखेतरी	\N	t
2679	18	616	2679	BASKA	बास्का	\N	t
2680	18	298	2680	BORBHAG	बोरबाग	\N	t
2681	18	616	2681	DHAMDHAMA	धमधमा	\N	t
2682	18	298	2682	MADHUPUR	मधुपुर	\N	t
2683	18	756	2683	NAGRIJULI	नागरिजुली	\N	t
2684	18	298	2684	PASCHIM NALBARI	पश्चिम नलबारी	\N	t
2685	18	298	2685	PUB NALBARI	पब नलबारी	\N	t
2686	18	756	2686	TAMULPUR	तामुलपुर	\N	t
2687	18	298	2687	TIHU	TIHU	\N	t
2688	18	299	2688	DIYANG VALLEY	डियांग घाटी	\N	t
2689	18	299	2689	DIYUNGBRA	DIYUNGBRA	\N	t
2690	18	299	2690	HARANGAJAO	हरनगाजाओ	\N	t
2691	18	299	2691	JATINGA VALLEY	जटिंगा घाटी	\N	t
2692	18	299	2692	NEW SANGBAR	नया संगबार	\N	t
2693	18	300	2693	AMGURI	अमगुरी	\N	t
2694	18	300	2694	DEMOW	डेमो	\N	t
2695	18	300	2695	GAURISAGAR	गौरीसागर	\N	t
2696	18	708	2696	LAKUWA	लकुवा	\N	t
2697	18	300	2697	NAZIRA	नाज़िरा	\N	t
2698	18	708	2698	SAPEKHATI	सापेखाती	\N	t
2699	18	300	2699	SIVASAGAR	शिवसागर	\N	t
2700	18	708	2700	SONARI	सोनारी	\N	t
2701	18	708	2701	WEST ABHAIPUR	पश्चिम अभयपुर	\N	t
2702	18	705	2702	BAGHMARA	बाघमारा	\N	t
2703	18	301	2703	BALIPARA	बलिपारा	\N	t
2704	18	705	2704	BEHALI	बेहली	\N	t
2705	18	301	2705	BIHAGURI	बिहागुड़ी	\N	t
2706	18	705	2706	BISWANATH	बिश्वनाथ	\N	t
2707	18	301	2707	BORCHALA	बोरचला	\N	t
2708	18	705	2708	CHAIDUAR	चैदुआर	\N	t
2709	18	301	2709	DHEKIAJULI	Dhekiajuli	\N	t
2710	18	301	2710	GABHORU	गभोरू	\N	t
2711	18	301	2711	NADUAR	नाडुआर	\N	t
2712	18	705	2712	PUB CHAIDUAR	पब चैदुआर	\N	t
2713	18	301	2713	RANGAPARA	रंगपारा	\N	t
2714	18	705	2714	SAKOMATHA	साकोमाथा	\N	t
2715	18	705	2715	SOOTEA	SOOTEA	\N	t
2716	18	302	2716	GUIJAN	गुइजान	\N	t
2717	18	302	2717	HAPJAN	हपजान	\N	t
2718	18	302	2718	ITAKHULI	इटाखुली	\N	t
2719	18	302	2719	KAKOPATHAR	काकोपाथर	\N	t
2720	18	302	2720	MARGHERITA	मार्गेरिटा	\N	t
2721	18	302	2721	SADIYA	सादिया	\N	t
2722	18	302	2722	SAIKHOWA	सैखोवा	\N	t
2723	19	303	2723	AMDANGA	अमडांगा	\N	t
2724	19	303	2724	BADURIA	बदुरिया	\N	t
2726	19	303	2726	BARASAT-I	बारासात-I	\N	t
2727	19	303	2727	BARASAT-II	बारासात-II	\N	t
2728	19	303	2728	BARRACKPUR-I	बैरकपुर-I	\N	t
2729	19	303	2729	BARRACKPUR-II	बैरकपुर-II	\N	t
2730	19	303	2730	BASIRHAT-I	बशीरहाट-I	\N	t
2731	19	303	2731	BASIRHAT-II	बशीरहाट-II	\N	t
2732	19	303	2732	BONGAON	बनगांव	\N	t
2733	19	303	2733	DEGANGA	डेगांगा	\N	t
2734	19	303	2734	GAIGHATA	गायघाटा	\N	t
2735	19	303	2735	HABRA-I	हाबरा-I	\N	t
2736	19	303	2736	HABRA-II	हाबरा-द्वितीय	\N	t
2737	19	303	2737	HAROA	हरोआ	\N	t
2738	19	303	2738	HASNABAD	हसनाबाद	\N	t
2739	19	303	2739	HINGALGANJ	हिंगलगंज	\N	t
2740	19	303	2740	MINAKHAN	Minakhan	\N	t
2741	19	303	2741	RAJARHAT	राजारहाट	\N	t
2742	19	303	2742	SANDESHKHALI-I	संदेशखाली-I	\N	t
2743	19	303	2743	SANDESHKHALI-II	संदेशखाली-II	\N	t
2744	19	303	2744	SWARUPNAGAR	स्वरूपनगर	\N	t
2745	19	304	2745	BARUIPUR	बरूईपुर	\N	t
2746	19	304	2746	BASANTI	बसंती	\N	t
2747	19	304	2747	BHANGAR-I	भांगर-I	\N	t
2748	19	304	2748	BHANGAR-II	भांगर-II	\N	t
2749	19	304	2749	BISHNUPUR-I	बिष्णुपुर-I	\N	t
2750	19	304	2750	BISHNUPUR-II	बिष्णुपुर-II	\N	t
2751	19	304	2751	BUDGE BUDGE-I	बज बज-I	\N	t
2752	19	304	2752	BUDGE BUDGE-II	बज बज-II	\N	t
2753	19	304	2753	CANNING-I	कैनिंग-I	\N	t
2754	19	304	2754	CANNING-II	कैनिंग-II	\N	t
2755	19	304	2755	DIAMOND HARBOUR-I	डायमंड हार्बर-I	\N	t
2756	19	304	2756	DIAMOND HARBOUR-II	डायमंड हार्बर-II	\N	t
2757	19	304	2757	FALTA	फाल्टा	\N	t
2758	19	304	2758	GOSABA	गोसाबा	\N	t
2759	19	304	2759	JAYNAGAR-I	जयनगर-I	\N	t
2760	19	304	2760	JAYNAGAR-II	जयनगर-II	\N	t
2761	19	304	2761	KAK DWIP	काक द्वीप	\N	t
2762	19	304	2762	KULPI	कुलपी	\N	t
2763	19	304	2763	KULTALI	कुलतली	\N	t
2764	19	304	2764	MAGRA HAT-I	मगरा टोपी-I	\N	t
2765	19	304	2765	MAGRA HAT-II	मगरा टोपी-द्वितीय	\N	t
2766	19	304	2766	MANDIRBAZAR	मंदिरबाजार	\N	t
2767	19	304	2767	MATHURAPUR I	मथुरापुर I	\N	t
2768	19	304	2768	MATHURAPUR-II	मथुरापुर-द्वितीय	\N	t
2769	19	304	2769	NAMKHANA	नामखाना	\N	t
2770	19	304	2770	PATHAR PRATIMA	पथर प्रतिमा	\N	t
2771	19	304	2771	SAGAR	सागर	\N	t
2772	19	304	2772	SONARPUR	सोनारपुर	\N	t
2773	19	304	2773	THAKURPUKUR MAHESTOLA	ठाकुरपुकुर महेस्तोला	\N	t
2774	19	305	2774	BANKURA-I	बांकुरा-I	\N	t
2775	19	305	2775	BANKURA-II	बांकुरा-II	\N	t
2776	19	305	2776	BARJORA	Barjora	\N	t
2777	19	305	2777	CHHATNA	छतना	\N	t
2778	19	305	2778	GANGAJAL GHATI	गंगाजल घाटी	\N	t
2779	19	305	2779	HIRBANDH	हिरबंध	\N	t
2780	19	305	2780	INDPUR	इन्दपुर	\N	t
2781	19	305	2781	INDUS	सिंधु	\N	t
2782	19	305	2782	JAYPUR	जयपुर	\N	t
2783	19	305	2783	KHATRA-I	खतरा-I	\N	t
2784	19	305	2784	KOTULPUR	कोतुलपुर	\N	t
2785	19	305	2785	MEJHIA	मेझिया	\N	t
2786	19	305	2786	ONDA	ओंडा	\N	t
2787	19	305	2787	PATRASAYER	पैट्रसयेर	\N	t
2788	19	305	2788	RAIPUR-I	रायपुर-I	\N	t
2789	19	305	2789	RANIBUNDH	रानीबांध	\N	t
2790	19	305	2790	SALTORA	साल्टोरा	\N	t
2791	19	305	2791	SARENGA	सारेंगा	\N	t
2792	19	305	2792	SIMLAPAL	सिमलापाल	\N	t
2793	19	305	2793	SONAMUKHI	सोनामुखी	\N	t
2794	19	305	2794	TALDANGRA	तालडंगरा	\N	t
2795	19	305	2795	VISHNUPUR	विष्णुपुर	\N	t
2796	19	306	2796	AUSGRAM-I	ऑसग्राम-I	\N	t
2797	19	306	2797	AUSGRAM-II	ऑसग्राम-II	\N	t
2798	19	704	2798	BARABANI	बाराबनी	\N	t
2799	19	306	2799	BHATAR	भतार	\N	t
2800	19	306	2800	BURDWAN-I	बर्दवान-I	\N	t
2801	19	306	2801	BURDWAN-II	बर्दवान-II	\N	t
2802	19	704	2802	FARIDPUR - DURGAPUR	फरीदपुर-दुर्गापुर	\N	t
2803	19	306	2803	GALSI -I	गलसी-आई	\N	t
2804	19	306	2804	GALSI-II	GALSI-II	\N	t
2805	19	306	2805	JAMAL PUR	जमालपुर	\N	t
2806	19	704	2806	JAMURIA	जमुरिया	\N	t
2807	19	306	2807	KALNA II	कलना द्वितीय	\N	t
2808	19	306	2808	KALNA-I	कलना-I	\N	t
2809	19	704	2809	KANKSA	कांकसा	\N	t
2810	19	306	2810	KATWA-I	कटवा-I	\N	t
2811	19	306	2811	KATWA-II	कटवा-II	\N	t
2812	19	306	2812	KETUGRAM-II	केतुग्राम-II	\N	t
2813	19	306	2813	KETUGRAM_I	केतुग्राम_I	\N	t
2814	19	306	2814	KHANDAGHOSH	खंडघोष	\N	t
2815	19	306	2815	MANGOLKOTE	मंगोलकोट	\N	t
2816	19	306	2816	MANTESWAR	मंतेश्वर	\N	t
2817	19	306	2817	MEMARI-1	मेमारी-1	\N	t
2818	19	306	2818	MEMARI-II	मेमारी-II	\N	t
2819	19	704	2819	ONDAL	ओन्डाल	\N	t
2820	19	704	2820	PANDABESWAR	पण्डाबेश्वर	\N	t
2821	19	306	2821	PURBASTHALI-I	पूर्बस्थली-I	\N	t
2822	19	306	2822	PURBASTHALI-II	पूर्बस्थली-II	\N	t
2823	19	306	2823	RAINA-I	रैना-I	\N	t
2824	19	306	2824	RAINA-II	रैना-II	\N	t
2825	19	704	2825	RANIGANJ	रानीगंज	\N	t
2826	19	704	2826	SALANPUR	सालानपुर	\N	t
2827	19	307	2827	BOLPUR-SRINIKETAN	बोलपुर-श्रीनिकेतन	\N	t
2828	19	307	2828	DUBRAJPUR	दुबराजपुर	\N	t
2829	19	307	2829	ILLAMBAZAR	इलमबाजार	\N	t
2830	19	307	2830	KHOYRASOL	खोयरासोल	\N	t
2831	19	307	2831	LABPUR	लबपुर	\N	t
2832	19	307	2832	MAYURESWAR-I	MAYURESWAR-मैं	\N	t
2833	19	307	2833	MAYURESWAR-II	मयूरेश्वर-II	\N	t
2834	19	307	2834	MOHAMMAD BAZAR	मोहम्मद बाजार	\N	t
2835	19	307	2835	MURARAI-I	मुरारई-I	\N	t
2836	19	307	2836	MURARAI-II	MURARAI द्वितीय	\N	t
2837	19	307	2837	NALHATI-I	नलहाटी-I	\N	t
2838	19	307	2838	NALHATI-II	नलहाटी द्वितीय	\N	t
2839	19	307	2839	NANOOR	नानूर	\N	t
2840	19	307	2840	RAJNAGAR	राजनगर	\N	t
2841	19	307	2841	RAMPURHAT-I	रामपुरहाट-I	\N	t
2842	19	307	2842	RAMPURHAT-II	रामपुरहाट-II	\N	t
2843	19	307	2843	SAINTHIA	सैंथिया	\N	t
2844	19	307	2844	SURI-I	सूरी-मैं	\N	t
2845	19	307	2845	SURI-II	सूरी-द्वितीय	\N	t
2846	19	308	2846	COOCH BEHAR II	कूचबिहार II	\N	t
2847	19	308	2847	COOCHBEHAR I	कूचबिहार I	\N	t
2848	19	308	2848	DINHATA-I	दिनहाटा-I	\N	t
2849	19	308	2849	DINHATA-II	दिनहाटा-II	\N	t
2850	19	308	2850	HALDIBARI	हल्दीबारी	\N	t
2851	19	308	2851	MATHABHANGA II	माथाभंगा II	\N	t
2852	19	308	2852	MATHABHANGA-I	माथाभांगा-I	\N	t
2853	19	308	2853	MEKLIGANJ	मेकलीगंज	\N	t
2854	19	308	2854	SITAI	सीताई	\N	t
2855	19	308	2855	SITALKUCHI	सीतलकुची	\N	t
2856	19	308	2856	TUFANGANJ-I	तुफानगंज-I	\N	t
2857	19	308	2857	TUFANGANJ-II	तुफानगंज-II	\N	t
2858	19	309	2858	DARJEELING-PULBAZAR	दार्जिलिंग-पुलबाजार	\N	t
2859	19	702	2859	GORUBATHAN	गोरुबथान	\N	t
2860	19	309	2860	JORE BUNGLOW-SUKIAPOKHRI	जोर बंगला-सुकियापोखरी	\N	t
2861	19	702	2861	KALIMPONG-I	कालिम्पोंग-I	\N	t
2862	19	702	2862	Lava	लावा	\N	t
2863	19	309	2863	KHARIBARI	खरीबारी	\N	t
2864	19	309	2864	KURSEONG	कुर्सियांग	\N	t
2865	19	309	2865	MATIGARA	मतिग्र	\N	t
2866	19	309	2866	MIRIK	मिरिक	\N	t
2867	19	309	2867	NAXAL BARI	नक्सली बाड़ी	\N	t
2868	19	309	2868	PHANSIDEWA	फाँसीदेवा	\N	t
2869	19	309	2869	RANGLI RANGLIOT	रंगली रंगलियोट	\N	t
2870	19	310	2870	BALURGHAT	बेलूरघाट	\N	t
2871	19	310	2871	BANSIHARI	बंशीहारी	\N	t
2872	19	310	2872	GANGARAMPUR	गंगारामपुर	\N	t
2873	19	310	2873	HARIRAMPUR	हरिरामपुर	\N	t
2874	19	310	2874	HILI	हिलि	\N	t
2875	19	310	2875	KUMARGANJ	कुमारगंज	\N	t
2876	19	310	2876	KUSHMANDI	कुशमंडी	\N	t
2877	19	310	2877	TAPAN	तपन	\N	t
2878	19	311	2878	CHOPRA	चोपड़ा	\N	t
2879	19	311	2879	GOALPOKHAR II	गोलपोखर II	\N	t
2880	19	311	2880	GOALPOKHAR-I	गोलपोखर-I	\N	t
2881	19	311	2881	HEMTABAD	हेमताबाद	\N	t
2882	19	311	2882	ISLAMPUR	इस्लामपुर	\N	t
2883	19	311	2883	ITAHAR	इटाहार	\N	t
2884	19	311	2884	KALIAGANJ	कालियागंज	\N	t
2885	19	311	2885	KARANDIGHI	करणदिघी	\N	t
2886	19	311	2886	RAIGANJ	रायगंज	\N	t
2887	19	312	2887	ARAMBAGH	आरामबाग	\N	t
2888	19	312	2888	BALAGARH	बालागढ़	\N	t
2889	19	312	2889	CHANDITALA-I	चंडीतला-I	\N	t
2890	19	312	2890	CHANDITALA-II	चंडीतला-II	\N	t
2891	19	312	2891	CHINSURAH-MAGRAH	चिनसुराह-मगरा	\N	t
2892	19	312	2892	DHANIAKHALI	Dhaniakhali	\N	t
2893	19	312	2893	GOGHAT-I	गोघाट-I	\N	t
2894	19	312	2894	GOGHAT-II	गोघाट-II	\N	t
2895	19	312	2895	HARIPAL	हरिपाल	\N	t
2896	19	312	2896	JANGIPARA	जंगीपाड़ा	\N	t
2897	19	312	2897	KHANAKUL-I	खानाकुल-I	\N	t
2898	19	312	2898	KHANAKUL-II	खानाकुल-द्वितीय	\N	t
2899	19	312	2899	PANDUA	पांडुआ	\N	t
2900	19	312	2900	POLBA-DADPUR	पोल्बा-दादपुर	\N	t
2901	19	312	2901	PURSURAH	पुरसूरा	\N	t
2902	19	312	2902	SINGUR	सिंगूर	\N	t
2903	19	312	2903	SIRAMPUR-UTTARPARA	सिरमपुर-उत्तरपारा	\N	t
2904	19	312	2904	TARAKESWAR	तारकेश्वर	\N	t
2905	19	313	2905	AMTA-I	AMTA-I	\N	t
2906	19	313	2906	AMTA-II	एएमटीए-II	\N	t
2907	19	313	2907	BAGNAN-I	बैगनान-I	\N	t
2908	19	313	2908	BAGNAN-II	बैगनान-द्वितीय	\N	t
2909	19	313	2909	BALLY-JAGACHA	बल्ली-जगाछा	\N	t
2910	19	313	2910	DOMJUR	डोम्जुर	\N	t
2911	19	313	2911	JAGATBALLAVPUR	जगतबल्लवपुर	\N	t
2912	19	313	2912	PANCHLA	पंचला	\N	t
2913	19	313	2913	SANKRAIL	सांकराइल	\N	t
2914	19	313	2914	SHYAMPUR-I	श्यामपुर-I	\N	t
2915	19	313	2915	SHYAMPUR-II	श्यामपुर-द्वितीय	\N	t
2916	19	313	2916	UDAYNARAYANPUR	उदयनारायणपुर	\N	t
2917	19	313	2917	ULUBERIA-I	उलूबेरिया-I	\N	t
2918	19	313	2918	ULUBERIA-II	उलूबेरिया द्वितीय	\N	t
2919	19	664	2919	ALIPURDUAR-I	अलीपुरद्वार-I	\N	t
2920	19	664	2920	ALIPURDUAR-II	अलीपुरद्वार-II	\N	t
2921	19	314	2921	DHUPGURI	धूपगुड़ी	\N	t
2922	19	664	2922	FALAKATA	फालाकाटा	\N	t
2923	19	314	2923	JALPAIGURI	जलपाईगुड़ी	\N	t
2924	19	664	2924	KALCHINI	कालचीनी	\N	t
2925	19	664	2925	KUMARGRAM	कुमारग्राम	\N	t
2926	19	664	2926	MADARIHAT	मदारीहाट	\N	t
2927	19	314	2927	MAL	मल	\N	t
2928	19	314	2928	MATIALI	मटियाली	\N	t
2929	19	314	2929	MAYNAGURI	Maynaguri	\N	t
2930	19	314	2930	NAGRAKATA	नागराकाटा	\N	t
2931	19	314	2931	RAJGANJ	राजगंज	\N	t
2932	19	316	2932	BAMONGOLA	बमोंगोला	\N	t
2933	19	316	2933	CHANCHAL-I	चंचल-I	\N	t
2934	19	316	2934	CHANCHAL-II	चंचल-II	\N	t
2935	19	316	2935	ENGLISH BAZAR	अंग्रेजी बाज़ार	\N	t
2936	19	316	2936	GAZOLE	गज़ोल	\N	t
2937	19	316	2937	HABIBPUR	हबीबपुर	\N	t
2938	19	316	2938	HARISHCHANDRAPUR-I	हरिश्चंद्रपुर-I	\N	t
2939	19	316	2939	HARISHCHANDRAPUR-II	हरिश्चंद्रपुर-II	\N	t
2940	19	316	2940	KALIACHAK-I	कालियाचक-I	\N	t
2941	19	316	2941	KALIACHAK-II	कालियाचक-द्वितीय	\N	t
2942	19	316	2942	KALIACHAK-III	कालियाचक-तृतीय	\N	t
2943	19	316	2943	MANIKCHAK	मानिकचक	\N	t
2944	19	316	2944	OLD MALDA	पुराना मालदा	\N	t
2945	19	316	2945	RATUA-I	रतुआ-I	\N	t
2946	19	316	2946	RATUA-II	रतुआ-II	\N	t
2947	19	317	2947	BHAGAWANPUR-I	भगवानपुर-I	\N	t
2948	19	317	2948	BHAGAWANPUR-II	भगवानपुर-II	\N	t
2949	19	317	2949	CHANDIPUR	चांदीपुर	\N	t
2950	19	317	2950	CONTAI-I	CONTAI-I	\N	t
2951	19	317	2951	CONTAI-III	CONTAI-III	\N	t
2952	19	317	2952	DESHAPRAN	देशप्राण	\N	t
2953	19	317	2953	EGRA-I	EGRA-I	\N	t
2954	19	317	2954	EGRA-II	EGRA-II	\N	t
2955	19	317	2955	HALDIA	हल्दिया	\N	t
2956	19	317	2956	KHEJURI-I	खेजुरी-I	\N	t
2957	19	317	2957	KHEJURI-II	खेजुरी-II	\N	t
2958	19	317	2958	KOLAGHAT	कोलाघाट	\N	t
2959	19	317	2959	MAHISHADAL	महिषादल	\N	t
2960	19	317	2960	MOYNA	मोयना	\N	t
2961	19	317	2961	NANDAKUMAR	नंदकुमार	\N	t
2962	19	317	2962	NANDIGRAM-I	नंदीग्राम-I	\N	t
2963	19	317	2963	NANDIGRAM-II	नंदीग्राम-II	\N	t
2964	19	317	2964	PANSKURA-I	पांस्कुरा-I	\N	t
2965	19	317	2965	PATASHPUR-I	पटाशपुर-I	\N	t
2966	19	317	2966	PATASHPUR-II	पटाशपुर-II	\N	t
2967	19	317	2967	RAMNAGAR-I	रामनगर-I	\N	t
2968	19	317	2968	RAMNAGAR-II	रामनगर-II	\N	t
2969	19	317	2969	SHAHID MATANGINI	शाहिद मातंगिनी	\N	t
2970	19	317	2970	SUTAHATA	सुताहटा	\N	t
2971	19	317	2971	TAMLUK	तामलुक	\N	t
2972	19	703	2972	BINPUR-I	बिनपुर-I	\N	t
2973	19	703	2973	BINPUR-II	बिनपुर-II	\N	t
2974	19	318	2974	CHANDRAKONA-I	चंद्रकोना-I	\N	t
2975	19	318	2975	CHANDRAKONA-II	चंद्रकोण-II	\N	t
2976	19	318	2976	DANTAN-I	दांतन-I	\N	t
2977	19	318	2977	DANTAN-II	दांतन-द्वितीय	\N	t
2978	19	318	2978	DASPUR-I	दासपुर-I	\N	t
2979	19	318	2979	DASPUR-II	दासपुर-II	\N	t
2980	19	318	2980	DEBRA	डेबरा	\N	t
2981	19	318	2981	GARBETA-I	गारबेटा-I	\N	t
2982	19	318	2982	GARBETA-II	गार्बेटा-II	\N	t
2983	19	318	2983	GARBETA-III	गार्बेटा-III	\N	t
2984	19	318	2984	GHATAL	घाटल	\N	t
2985	19	703	2985	GOPIBALLAV PUR -II	गोपीबल्लव पुर-II	\N	t
2986	19	703	2986	GOPIBALLAVPUR-I	गोपीबल्लवपुर-I	\N	t
2987	19	703	2987	JAMBANI	जामबानी	\N	t
2988	19	703	2988	JHARGRAM	झारग्राम	\N	t
2989	19	318	2989	KESHIARY	केशियारी	\N	t
2990	19	318	2990	KESHPUR	केशपुर	\N	t
2991	19	318	2991	KHARAGPUR-I	खड़गपुर-I	\N	t
2992	19	318	2992	KHARAGPUR-II	खड़गपुर-II	\N	t
2993	19	318	2993	MIDNAPORE	मिदनापुर	\N	t
2994	19	318	2994	MOHANPUR	मोहनपुर	\N	t
2995	19	318	2995	NARAYANGARH	नारायणगढ़	\N	t
2996	19	703	2996	NAYAGRAM	नयाग्राम	\N	t
2997	19	318	2997	PINGLA	पिंगला	\N	t
2998	19	318	2998	SABANG	सबांग	\N	t
2999	19	318	2999	SALBANI	सालबनी	\N	t
3000	19	703	3000	SANKRAIL	सांकराइल	\N	t
3001	19	319	3001	BELDANGA-I	बेलडांगा-I	\N	t
3002	19	319	3002	BELDANGA-II	बेलडांगा-II	\N	t
3003	19	319	3003	BERHAMPORE	बरहामपुर	\N	t
3004	19	319	3004	BHAGABANGOLA-II	भागबंगोला-II	\N	t
3005	19	319	3005	BHAGAWANGOLA-I	भगवानगोला-I	\N	t
3006	19	319	3006	BHARATPUR-I	भरतपुर-I	\N	t
3007	19	319	3007	BHARATPUR-II	भरतपुर-द्वितीय	\N	t
3008	19	319	3008	BURWAN	बरवां	\N	t
3009	19	319	3009	DOMKAL	डोमकल	\N	t
3010	19	319	3010	FARAKKA	फरक्का	\N	t
3011	19	319	3011	HARIHARPARA	हरिहरपारा	\N	t
3012	19	319	3012	JALANGI	जलांगी	\N	t
3013	19	319	3013	KANDI	कंडी	\N	t
3014	19	319	3014	KHARGRAM	खरग्राम	\N	t
3015	19	319	3015	LALGOLA	लालगोला	\N	t
3016	19	319	3016	MURSHIDABAD-JIAGUNJ	मुर्शिदाबाद-जियागंज	\N	t
3017	19	319	3017	NABAGRAM	नबाग्राम	\N	t
3018	19	319	3018	NAWDA	नवादा	\N	t
3019	19	319	3019	RAGHUNATHGANJ-I	रघुनाथगंज-प्रथम	\N	t
3020	19	319	3020	RAGHUNATHGANJ-II	रघुनाथगंज-द्वितीय	\N	t
3021	19	319	3021	RANINAGAR-I	रानीनगर-I	\N	t
3022	19	319	3022	RANINAGAR-II	रानीनगर-द्वितीय	\N	t
3023	19	319	3023	SAGARDIGHI	सागरदिघी	\N	t
3024	19	319	3024	SHAMSHERGANJ	शमशेरगंज	\N	t
3025	19	319	3025	SUTI-I	Suti-मैं	\N	t
3026	19	319	3026	SUTI-II	सुति-II	\N	t
3027	19	320	3027	CHAKDAH	चकदह	\N	t
3028	19	320	3028	CHAPRA	छपरा	\N	t
3029	19	320	3029	HANSKHALI	हंसखाली	\N	t
3030	19	320	3030	HARINGHATA	हरिनघाटा	\N	t
3031	19	320	3031	KALIGANJ	कालीगंज	\N	t
3032	19	320	3032	KARIMPUR-1	करीमपुर-1	\N	t
3033	19	320	3033	KARIMPUR-II	करीमपुर-II	\N	t
3034	19	320	3034	KRISHNAGANJ	कृष्णागंज	\N	t
3035	19	320	3035	KRISHNAGAR-I	कृष्णानगर-I	\N	t
3036	19	320	3036	KRISHNAGAR-II	कृष्णानगर-II	\N	t
3037	19	320	3037	NABADWIP	नवद्वीप	\N	t
3038	19	320	3038	NAKASHIPARA	नकाशीपारा	\N	t
3039	19	320	3039	RANAGHAT-I	राणाघाट-I	\N	t
3040	19	320	3040	RANAGHAT-II	राणाघाट-II	\N	t
3041	19	320	3041	SANTIPUR	शांतिपुर	\N	t
3042	19	320	3042	TEHATTA-I	तेहत्ता-I	\N	t
3043	19	320	3043	TEHATTA-II	तेहट्टा-II	\N	t
3044	19	321	3044	ARSHA	अर्शा	\N	t
3045	19	321	3045	BAGMUNDI	बागमुंडी	\N	t
3046	19	321	3046	BALARAMPUR	बलरामपुर	\N	t
3047	19	321	3047	BARABAZAR	बाराबाजार	\N	t
3048	19	321	3048	BUNDWAN	बुंदवान	\N	t
3049	19	321	3049	HURA	हुरा	\N	t
3050	19	321	3050	JAIPUR	जयपुर	\N	t
3051	19	321	3051	JHALDA-I	झालदा-मैं	\N	t
3052	19	321	3052	JHALDA-II	झालदा-II	\N	t
3053	19	321	3053	KASHIPUR	काशीपुर	\N	t
3054	19	321	3054	MANBAZAR-I	मनबाज़ार-I	\N	t
3055	19	321	3055	MANBAZAR-II	मनबाज़ार-II	\N	t
3056	19	321	3056	NETURIA	नेटुरिया	\N	t
3057	19	321	3057	PARA	पैरा	\N	t
3058	19	321	3058	PUNCHA	पुंछा	\N	t
3059	19	321	3059	PURULIA-I	पुरुलिया-I	\N	t
3060	19	321	3060	PURULIA-II	पुरुलिया-II	\N	t
3061	19	321	3061	RAGHUNATH PUR-I	रघुनाथपुर-I	\N	t
3062	19	321	3062	RAGHUNATHPUR-II	रघुनाथपुर द्वितीय	\N	t
3063	19	321	3063	SANTURI	सैंटुरी	\N	t
3064	20	322	3064	BERMO	बेरमो	\N	t
3065	20	322	3065	CHANDANKIYARI	चंदनकियारी	\N	t
3066	20	322	3066	CHAS	चास	\N	t
3067	20	322	3067	GOMIA	गोमिया	\N	t
3068	20	322	3068	JARIDIH	जरीडीह	\N	t
3069	20	322	3069	KASMAR	कसमार	\N	t
3070	20	322	3070	NAWADIH	नवादाडीह	\N	t
3071	20	322	3071	PETERWAR	पीटरवार	\N	t
3072	20	323	3072	CHATRA	चतरा	\N	t
3073	20	323	3073	GIDDHOR	गिद्धौर	\N	t
3074	20	323	3074	SHALIGRAM RAM NARAYANPUR ALIAS HUNTERGANJ	शालिग्राम राम नारायणपुर उर्फ	\N	t
3075	20	323	3075	ITKHORI	इटखोरी	\N	t
3076	20	323	3076	KUNDA	कुंदा	\N	t
3077	20	323	3077	LAWALONG	लॉवालॉन्ग	\N	t
3078	20	323	3078	PATHALGADA	पत्थलगडा	\N	t
3079	20	323	3079	PRATAPPUR	प्रतापपुर	\N	t
3080	20	323	3080	SIMARIA	सिमरिया	\N	t
3081	20	323	3081	TANDWA	टंडवा	\N	t
3082	20	324	3082	DEOGHAR	देवघर	\N	t
3083	20	324	3083	DEVIPUR	देवीपुर	\N	t
3084	20	324	3084	KAROWN	कैरोउन	\N	t
3085	20	324	3085	MADHUPUR	मधुपुर	\N	t
3086	20	324	3086	MOHANPUR	मोहनपुर	\N	t
3087	20	324	3087	PALOJORI	पालोजोरी	\N	t
3088	20	324	3088	SARATH	सरत	\N	t
3089	20	324	3089	SARWAN	सारवां	\N	t
3090	20	325	3090	BAGHMARA	बाघमारा	\N	t
3091	20	325	3091	BALIAPUR	बलियापुर	\N	t
3092	20	325	3092	DHANBAD	धनबाद	\N	t
3093	20	325	3093	GOVINDPUR	गोविंदपुर	\N	t
3095	20	325	3095	NIRSA	निरसा	\N	t
3096	20	325	3096	TOPCHANCHI	तोपचांची	\N	t
3097	20	325	3097	TUNDI	टुंडी	\N	t
3098	20	326	3098	DUMKA	दुमका	\N	t
3099	20	326	3099	GOPIKANDER	गोपीकांदर	\N	t
3100	20	326	3100	JAMA	जामा	\N	t
3101	20	326	3101	JARMUNDI	जरमुण्डी	\N	t
3102	20	326	3102	KATHIKUND	काठीकुंड	\N	t
3103	20	326	3103	MASALIYA	मसलिया	\N	t
3104	20	326	3104	RAMGARH	रामगढ़	\N	t
3105	20	326	3105	RANISHWAR	रानीश्वर	\N	t
3106	20	326	3106	SARAIYAHAT	सरैयाहाट	\N	t
3107	20	326	3107	SIKARIPARA	सिकरीपाड़ा	\N	t
3108	20	327	3108	BAHRAGORA	बहरागोड़ा	\N	t
3109	20	327	3109	CHAKULIA	चाकुलिया	\N	t
3110	20	327	3110	DHALBHUMGARH	Dhalbhumgarh	\N	t
3111	20	327	3111	DUMARIA	डुमरिया	\N	t
3112	20	327	3112	GHATSHILA	घाटशिला	\N	t
3113	20	327	3113	GOLMURI CUM JUGSALAI	गोलमुरी सह जुगसलाई	\N	t
3114	20	327	3114	MUSABANI	मुसाबनी	\N	t
3115	20	327	3115	PATAMDA	पटमदा	\N	t
3116	20	327	3116	POTKA	पोटका	\N	t
3117	20	328	3117	BHANDARIA	भंडरिया	\N	t
3118	20	328	3118	BHAWNATHPUR	भवनाथपुर	\N	t
3119	20	328	3119	CHINIA	चिनिया	\N	t
3120	20	328	3120	DANDAI	डंडई	\N	t
3121	20	328	3121	DHURKI	धुरकी	\N	t
3122	20	328	3122	GARHWA	गढ़वा	\N	t
3123	20	328	3123	KANDI	कंडी	\N	t
3124	20	328	3124	KHARAUNDHI	खरौंधी	\N	t
3125	20	328	3125	MANJHIAON	मंझियाआंव	\N	t
3126	20	328	3126	MERAL	मेराल	\N	t
3127	20	328	3127	NAGAR UNTARI	नगर उंटारी	\N	t
3128	20	328	3128	RAMKANDA	रमकंडा	\N	t
3129	20	328	3129	RAMNA	रमना	\N	t
3130	20	328	3130	RANKA	रांका	\N	t
3131	20	329	3131	BAGODAR	बगोदर	\N	t
3132	20	329	3132	BENGABAD	बेंगाबाद	\N	t
3133	20	329	3133	BIRNI	बिरनी	\N	t
3134	20	329	3134	DEORI	देवरी	\N	t
3135	20	329	3135	DHANWAR	धनवार	\N	t
3136	20	329	3136	DUMRI	डुमरी	\N	t
3137	20	329	3137	GANDEY	गांडेय	\N	t
3138	20	329	3138	GAWAN	गावां	\N	t
3139	20	329	3139	GIRIDIH	गिरिडीह	\N	t
3140	20	329	3140	JAMUA	जमुआ	\N	t
3141	20	329	3141	PIRTAND	पीरटांड	\N	t
3142	20	329	3142	TISRI	तिसरी	\N	t
3143	20	330	3143	BOARIJOR	बोआरिजोर	\N	t
3144	20	330	3144	GODDA	गोड्डा	\N	t
3145	20	330	3145	MAHAGAMA	महगामा	\N	t
3146	20	330	3146	MEHARMA	मेहरमा	\N	t
3147	20	330	3147	PATHARGAMA	पथरगामा	\N	t
3148	20	330	3148	PORAIYAHAT	पोरैयाहाट	\N	t
3149	20	330	3149	SUNDARPAHARI	सुंदरपहाड़ी	\N	t
3150	20	330	3150	THAKURGANGTI	ठाकुरगंगटी	\N	t
3151	20	331	3151	BASIA	बसिया	\N	t
3152	20	331	3152	BHARNO	भरनो	\N	t
3153	20	331	3153	BISHUNPUR	बिशुनपुर	\N	t
3154	20	331	3154	CHAINPUR	चैनपुर	\N	t
3155	20	331	3155	DUMRI	डुमरी	\N	t
3156	20	331	3156	GHAGHRA	घाघरा	\N	t
3157	20	331	3157	GUMLA	गुमला	\N	t
3158	20	331	3158	KAMDARA	कामदरा	\N	t
3159	20	331	3159	PALKOT	पालकोट	\N	t
3160	20	331	3160	RAIDIH	रायडीह	\N	t
3161	20	331	3161	SISAI	सिसई	\N	t
3162	20	332	3162	BARHI	बरही	\N	t
3163	20	332	3163	BARKAGAON	बरकागांव	\N	t
3164	20	332	3164	BARKATHA	बरकट्ठा	\N	t
3165	20	332	3165	BISHNUGARH	विष्णुगढ़	\N	t
3166	20	332	3166	CHOUPARAN	चौपारण	\N	t
3167	20	332	3167	CHURCHU	चुरचू	\N	t
3168	20	607	3168	GOLA	गोला	\N	t
3169	20	332	3169	ICHAK	इचाक	\N	t
3170	20	332	3170	KATKAMSANDI	कटकमसांडी	\N	t
3171	20	332	3171	KEREDARI	केरेडारी	\N	t
3172	20	607	3172	MANDU	मांडू	\N	t
3173	20	332	3173	PADMA	पद्मा	\N	t
3174	20	607	3174	PATRATU	पतरातू	\N	t
3175	20	607	3175	RAMGARH	रामगढ़	\N	t
3176	20	332	3176	SADAR	सदर	\N	t
3177	20	333	3177	JAMTARA	जामताड़ा	\N	t
3178	20	333	3178	KUNDHIT	कुंडहित	\N	t
3179	20	333	3179	NALA	नाला	\N	t
3180	20	333	3180	NARAYANPUR	नारायणपुर	\N	t
3181	20	334	3181	CHANDWARA	चंदवारा	\N	t
3182	20	334	3182	JAINAGAR	जयनगर	\N	t
3183	20	334	3183	KODERMA	कोडरमा	\N	t
3184	20	334	3184	MARKACHO	मार्काचो	\N	t
3185	20	334	3185	SATGAWAN	सतगावां	\N	t
3186	20	335	3186	BALUMATH	बालूमाथ	\N	t
3187	20	335	3187	BARWADIH	बरवाडीह	\N	t
3188	20	335	3188	CHANDWA	चंदवा	\N	t
3189	20	335	3189	GARU	गारू	\N	t
3190	20	335	3190	LATEHAR	लातेहार	\N	t
3191	20	335	3191	MAHUADANR	महुआडांड़	\N	t
3192	20	335	3192	MANIKA	मणिका	\N	t
3193	20	336	3193	BHANDRA	भंडरा	\N	t
3194	20	336	3194	KISKO	किस्को	\N	t
3195	20	336	3195	KURU	कुरु	\N	t
3196	20	336	3196	LOHARDAGA	लोहरदगा	\N	t
3197	20	336	3197	SENHA	सेन्हा	\N	t
3198	20	337	3198	AMRAPARA	अम्रपाड़ा	\N	t
3199	20	337	3199	HIRANPUR	हिरणपुर	\N	t
3200	20	337	3200	LITTIPARA	लिट्टीपाड़ा	\N	t
3201	20	337	3201	MAHESHPUR	महेशपुर	\N	t
3202	20	337	3202	PAKUR	पाकुर	\N	t
3203	20	337	3203	PAKURIA	पाकुड़िया	\N	t
3204	20	338	3204	BISHRAMPUR	बिश्रामपुर	\N	t
3205	20	338	3205	CHAINPUR	चैनपुर	\N	t
3206	20	338	3206	CHHATARPUR	छतरपुर	\N	t
3207	20	338	3207	MEDININAGAR	मेदिनीनगर	\N	t
3208	20	338	3208	HAIDERNAGAR	हैदरनगर	\N	t
3209	20	338	3209	HARIHARGANJ	हरिहरगंज	\N	t
3210	20	338	3210	HUSSAINABAD	हुसैनाबाद	\N	t
3211	20	338	3211	LESLIGANJ	लेस्लीगंज	\N	t
3212	20	338	3212	MANATU	मनातू	\N	t
3213	20	338	3213	PANDU	पाण्डु	\N	t
3214	20	338	3214	PANKI	पनकी	\N	t
3215	20	338	3215	PATAN	पाटन	\N	t
3216	20	338	3216	SATBARWA	सतबरवा	\N	t
3217	20	339	3217	ANGARA	अंगारा	\N	t
3218	20	606	3218	ARKI	अर्की	\N	t
3219	20	339	3219	BERO	बेरो	\N	t
3220	20	339	3220	BUNDU	बुंडू	\N	t
3221	20	339	3221	BURMU	बर्मू	\N	t
3222	20	339	3222	CHANHO	चान्हो	\N	t
3223	20	339	3223	KANKE	कांके	\N	t
3224	20	606	3224	KARRA	कर्रा	\N	t
3225	20	606	3225	KHUNTI	खूंटी	\N	t
3226	20	339	3226	LAPUNG	लापुंग	\N	t
3227	20	339	3227	MANDAR	मंदार	\N	t
3228	20	606	3228	MURHU	मुरहू	\N	t
3229	20	339	3229	NAMKUM	Namkum	\N	t
3230	20	339	3230	ORMANJHI	ओरमांझी	\N	t
3231	20	606	3231	RANIA	रनिया	\N	t
3232	20	339	3232	RATU	रातू	\N	t
3233	20	339	3233	SILLI	सिल्ली	\N	t
3234	20	339	3234	SONAHATU	सोनाहातू	\N	t
3235	20	339	3235	TAMAR	तामार	\N	t
3236	20	606	3236	TORPA	तोरपा	\N	t
3237	20	340	3237	BARHAIT	बरहेट	\N	t
3238	20	340	3238	BARHARWA	बरहरवा	\N	t
3239	20	340	3239	BORIO	बोरियो	\N	t
3240	20	340	3240	MANDRO	मांड्रो	\N	t
3241	20	340	3241	PATHNA	पथना	\N	t
3242	20	340	3242	RAJMAHAL	राजमहल	\N	t
3243	20	340	3243	SAHIBGANJ	साहिबगंज	\N	t
3244	20	340	3244	TALJHARI	तालझारी	\N	t
3245	20	340	3245	UDHWA	उधवा	\N	t
3246	20	341	3246	CHANDIL	चांडिल	\N	t
3247	20	341	3247	GAMHARIA	गम्हरिया	\N	t
3248	20	341	3248	ICHAGARH	इच्छागढ़	\N	t
3249	20	341	3249	KHARSAWAN	खरसावां	\N	t
3250	20	341	3250	KUCHAI	कुचाई	\N	t
3251	20	341	3251	NIMDIH	NIMDIH	\N	t
3252	20	341	3252	RAJNAGAR	राजनगर	\N	t
3253	20	341	3253	SERAIKELLA	सरायकेला	\N	t
3254	20	342	3254	BANO	बनो	\N	t
3255	20	342	3255	BOLBA	बोल्बा	\N	t
3256	20	342	3256	JALDEGA	जलडेगा	\N	t
3257	20	342	3257	KOLEBIRA	कोलेबिरा	\N	t
3258	20	342	3258	KURDEG	कुरडेग	\N	t
3259	20	342	3259	SIMDEGA	सिमडेगा	\N	t
3260	20	342	3260	THETHAITANGER	Thethaitanger	\N	t
3261	20	343	3261	BANDGAON	बंदगांव	\N	t
3262	20	343	3262	CHAIBASA	चाईबासा	\N	t
3263	20	343	3263	CHAKRADHARPUR	चक्रधरपुर	\N	t
3264	20	343	3264	GOELKERA	गोइलकेरा	\N	t
3265	20	343	3265	JAGANNATHPUR	जगन्नाथपुर	\N	t
3266	20	343	3266	JHINKPANI	झींकपानी	\N	t
3267	20	343	3267	KHUNTPANI	खूंटपानी	\N	t
3268	20	343	3268	KUMARDUNGI	कुमारदुंगी	\N	t
3269	20	343	3269	MANJHARI	मंझारी	\N	t
3270	20	343	3270	MANJHGAON	मंझगांव	\N	t
3271	20	343	3271	MANOHARPUR	मनोहरपुर	\N	t
3272	20	343	3272	NOAMUNDI	नोवामुंडी	\N	t
3273	20	343	3273	SONUA	सोनुआ	\N	t
3274	20	343	3274	TANTNAGAR	तांतनगर	\N	t
3275	20	343	3275	TONTO	टोंटो	\N	t
3276	21	344	3276	ANUGUL	अनुगुल	\N	t
3277	21	344	3277	ATHMALLIK	अथमलिक	\N	t
3278	21	344	3278	BANARPAL	बनारसपाल	\N	t
3279	21	344	3279	CHHENDIPADA	छेंडिपाड़ा	\N	t
3280	21	344	3280	KANIHA	कनिहा	\N	t
3281	21	344	3281	KISHORENAGAR	किशोरनगर	\N	t
3282	21	344	3282	PALALAHADA	पलालाहाडा	\N	t
3283	21	344	3283	TALACHER	तालचेर	\N	t
3284	21	345	3284	AGALPUR	अगलपुर	\N	t
3285	21	345	3285	BALANGIR	बलांगीर	\N	t
3286	21	345	3286	BANGOMUNDA	बंगोमुंडा	\N	t
3287	21	345	3287	BELPARA	बेलपारा	\N	t
3288	21	345	3288	DEOGAON	देवगांव	\N	t
3289	21	345	3289	GUDVELLA	गुडवेला	\N	t
3290	21	345	3290	KHAPRAKHOL	खपराखोल	\N	t
3291	21	345	3291	LOISINGA	लोइसिंगा	\N	t
3292	21	345	3292	MURIBAHAL	मुरीबहाल	\N	t
3293	21	345	3293	PATNAGARH	पटनागढ़	\N	t
3294	21	345	3294	PUINTALA	पुइन्ताला	\N	t
3295	21	345	3295	SAINTALA	सैंटाला	\N	t
3296	21	345	3296	TITLAGARH	टिटलागढ़	\N	t
3297	21	345	3297	TUREKELA	तुरेकेला	\N	t
3298	21	346	3298	BAHANAGA	बहनागा	\N	t
3299	21	346	3299	BALESHWAR	बालेश्वर	\N	t
3300	21	346	3300	BALIAPAL	बलियापाल	\N	t
3301	21	346	3301	BASTA	बस्ता	\N	t
3302	21	346	3302	BHOGRAI	भोगराई	\N	t
3303	21	346	3303	JALESWAR	जलेश्वर	\N	t
3304	21	346	3304	KHAIRA	खैरा	\N	t
3305	21	346	3305	NILGIRI	नीलगिरि	\N	t
3306	21	346	3306	OUPADA	उपपाडा	\N	t
3307	21	346	3307	REMUNA	रेमुना	\N	t
3308	21	346	3308	SIMULIA	सिमुलिया	\N	t
3309	21	346	3309	SORO	सोरो	\N	t
3310	21	347	3310	AMBABHONA	अम्बाभोना	\N	t
3311	21	347	3311	ATTABIRA	Attabira	\N	t
3312	21	347	3312	BARGARH	बारगढ़	\N	t
3313	21	347	3313	BARPALI	बरपाली	\N	t
3314	21	347	3314	BHATLI	भटली	\N	t
3315	21	347	3315	BHEDEN	भेडें	\N	t
3316	21	347	3316	BIJEPUR	बीजेपुर	\N	t
3317	21	347	3317	GAISILET	गैसिलेट	\N	t
3318	21	347	3318	JHARBANDH	झारबंध	\N	t
3319	21	347	3319	PADAMPUR	पदमपुर	\N	t
3320	21	347	3320	PAIKMAL	पैकमल	\N	t
3321	21	347	3321	SOHELLA	सोहेला	\N	t
3322	21	348	3322	BASUDEVPUR	बासुदेवपुर	\N	t
3323	21	348	3323	BHADRAK	भद्रक	\N	t
3324	21	348	3324	BHANDARIPOKHARI	Bhandaripokhari	\N	t
3325	21	348	3325	BONTH	बोंथ	\N	t
3326	21	348	3326	CHANDABALI	चांदबली	\N	t
3327	21	348	3327	DHAMANAGAR	धामनगर	\N	t
3328	21	348	3328	TIHIDI	तिहिडी	\N	t
3329	21	349	3329	BOUDH	बौध	\N	t
3330	21	349	3330	HARABHANGA	हरभंगा	\N	t
3331	21	349	3331	KANTAMAL	कांतमल	\N	t
3332	21	350	3332	ATHAGAD	आठगढ़	\N	t
3333	21	350	3333	BADAMBA	बदामबा	\N	t
3334	21	350	3334	BANKI	बांकी	\N	t
3335	21	350	3335	BANKI- DAMPARA	बांकी-डंपाड़ा	\N	t
3336	21	350	3336	BARANGA	बारंगा	\N	t
3337	21	350	3337	CUTTACKSADAR	कटकसादर	\N	t
3338	21	350	3338	KANTAPADA	कांटापाड़ा	\N	t
3339	21	350	3339	MAHANGA	महंगा	\N	t
3340	21	350	3340	NARASINGHPUR	नरसिंहपुर	\N	t
3341	21	350	3341	NIALI	नियाली	\N	t
3342	21	350	3342	NISCHINTA KOILI	निश्चिंत कोइली	\N	t
3343	21	350	3343	SALEPUR	सालेपुर	\N	t
3344	21	350	3344	TANGI CHOUDWAR	टांगी चौद्वार	\N	t
3345	21	350	3345	TIGIRIA	टिगिरिया	\N	t
3346	21	351	3346	BARKOTE	बरकोट	\N	t
3347	21	351	3347	REAMAL	रीमल	\N	t
3348	21	351	3348	TILEIBANI	तिलेइबानी	\N	t
3349	21	352	3349	BHUBAN	भुबन	\N	t
3350	21	352	3350	DHENKANAL SADAR	ढेंकनाल सदर	\N	t
3351	21	352	3351	GONDIA	गोंदिया	\N	t
3352	21	352	3352	HINDOL	हिंडोल	\N	t
3353	21	352	3353	KAMAKHYANAGAR	कमाख्यानगर	\N	t
3354	21	352	3354	KANKADA HAD	कांकडा के पास था	\N	t
3355	21	352	3355	ODAPADA	ओडापाडा	\N	t
3356	21	352	3356	PARJANG	परजंग	\N	t
3357	21	353	3357	GOSANI	गोसानी	\N	t
3358	21	353	3358	GUMMA	गुम्मा	\N	t
3359	21	353	3359	KASINAGAR	काशीनगर	\N	t
3360	21	353	3360	MOHANA	मोहन	MOHANA	t
3361	21	353	3361	NUAGADA	नुआगाड़ा	\N	t
3362	21	353	3362	R.UDAYAGIRI	आर.उदयगिरी	\N	t
3363	21	353	3363	RAYAGADA	रायगढ़	\N	t
3364	21	354	3364	ASKA	ASKA	\N	t
3365	21	354	3365	BEGUNIAPADA	बेगुनियापाड़ा	\N	t
3366	21	354	3366	BELLAGUNTHA	बेलागुंठा	\N	t
3367	21	354	3367	BHANJANAGAR	भंजनगर	\N	t
3368	21	354	3368	BUGUDA	बुगुडा	\N	t
3369	21	354	3369	CHATRAPUR	छत्रपुर	\N	t
3370	21	354	3370	CHIKITI	चिकिटी	\N	t
3371	21	354	3371	DHARAKOTE	धाराकोट	\N	t
3372	21	354	3372	DIGAPAHANDI	डिगपहंडी	\N	t
3373	21	354	3373	GANJAM	गंजम	\N	t
3374	21	354	3374	HINJILICUT	हिन्जिलिकट	\N	t
3375	21	354	3375	JAGANNATHPRASAD	जगन्नाथप्रसाद	\N	t
3376	21	354	3376	KABISURYANAGAR	कबीसूर्यानगर	\N	t
3377	21	354	3377	KHALLIKOTE	Khallikote	\N	t
3378	21	354	3378	KUKUDAKHANDI	कुकुड़ाखंडी	\N	t
3379	21	354	3379	PATRAPUR	पात्रपुर	\N	t
3380	21	354	3380	POLOSARA	Polasara	\N	t
3381	21	354	3381	PURUSHOTTAMPUR	पुरूषोत्तमपुर	\N	t
3382	21	354	3382	RANGEILUNDA	रेंजीलुंडा	\N	t
3383	21	354	3383	SANAKHEMUNDI	सनाखेमुंडी	\N	t
3384	21	354	3384	SHERAGADA	शेरागड़ा	\N	t
3385	21	354	3385	SURADA	सुरदा	\N	t
3386	21	355	3386	BALIKUDA	बालीकुड़ा	\N	t
3387	21	355	3387	BIRIDI	बिरिडी	\N	t
3388	21	355	3388	ERASAMA	इरासामा	\N	t
3389	21	355	3389	JAGATSINGHPUR	जगतसिंहपुर	\N	t
3390	21	355	3390	KUJANG	कुजंग	\N	t
3391	21	355	3391	NAUGAON	नौगांव	\N	t
3392	21	355	3392	RAGHUNATHPUR	रघुनाथपुर	\N	t
3393	21	355	3393	TIRTOL	टिर्टोल	\N	t
3394	21	356	3394	BADCHANA	बड़चना	\N	t
3396	21	356	3396	BINJHARPUR	बिंझरपुर	\N	t
3397	21	356	3397	DAHRMASALA	Dahrmasala	\N	t
3398	21	356	3398	DANAGADI	दानगड़ी	\N	t
3399	21	356	3399	DASARATHAPUR	दशरथपुर	\N	t
3400	21	356	3400	JAJPUR	जाजपुर	\N	t
3401	21	356	3401	KOREI	कोरिया	\N	t
3402	21	356	3402	RASULPUR	रसूलपुर	\N	t
3403	21	356	3403	SUKINDA	सुकिंदा	\N	t
3404	21	357	3404	JHARSUGUDA	झारसुगुडा	\N	t
3405	21	357	3405	KIRMIRA	किरमिरा	\N	t
3406	21	357	3406	KOLABIRA	कोलाबीरा	\N	t
3407	21	357	3407	LAIKERA	लाइकेरा	\N	t
3408	21	357	3408	LAKHANPUR	लखनपुर	\N	t
3409	21	358	3409	BHAWANIPATNA	भवानीपटना	\N	t
3410	21	358	3410	DHARAMAGARH	धर्मगढ़	\N	t
3411	21	358	3411	GOLAMUNDA	गोलामुंडा	\N	t
3412	21	358	3412	JAYAPATNA	जयपटना	\N	t
3413	21	358	3413	JUNAGARH	जूनागढ़	\N	t
3414	21	358	3414	KALAMPUR	कलामपुर	\N	t
3415	21	358	3415	KARLAMUNDA	कार्लामुंडा	\N	t
3416	21	358	3416	KESINGA	केसिंगा	\N	t
3417	21	358	3417	KOKASARA	कोकसरा	\N	t
3418	21	358	3418	LANJIGARH	लांजीगढ़	\N	t
3419	21	358	3419	MADANPUR RAMPUR	मदनपुर रामपुर	\N	t
3420	21	358	3420	NARALA	नराला	\N	t
3421	21	358	3421	THUAMUL RAM PUR	थुआमुल रामपुर	\N	t
3422	21	359	3422	BALIGUDA	बालीगुडा	\N	t
3423	21	359	3423	CHAKAPAD	चकपाड़	\N	t
3424	21	359	3424	DARINGIBADI	Daringbadi	\N	t
3425	21	359	3425	G.UDAYAGIRI	जी.उदयगिरि	\N	t
3426	21	359	3426	K.NUAGAN	के.नुआगन	\N	t
3427	21	359	3427	KHAJURIPADA	खजुरीपाड़ा	\N	t
3428	21	359	3428	KOTAGARH	कोटागढ़	\N	t
3429	21	359	3429	PHIRINGIA	फ़िरिंगिया	\N	t
3430	21	359	3430	PHULBANI	फूलबनी	\N	t
3431	21	359	3431	RAIKIA	रायकिया	\N	t
3432	21	359	3432	TIKABALI	टिकाबली	\N	t
3433	21	359	3433	TUMUDIBANDH	तुमुडीबांध	\N	t
3434	21	360	3434	AUL	ओल	\N	t
3435	21	360	3435	DERABISH	डेराबिश	\N	t
3436	21	360	3436	GARADAPUR	गरदापुर	\N	t
3437	21	360	3437	KENDRAPADA	केंद्रपाड़ा	\N	t
3438	21	360	3438	MAHAKALAPADA	महाकालपद	\N	t
3439	21	360	3439	MARSAGHAI	मार्साघई	\N	t
3440	21	360	3440	PATTAMUNDAI	पट्टामुंडाई	\N	t
3441	21	360	3441	RAJKANIKA	राजकनिका	\N	t
3442	21	360	3442	RAJNAGAR	राजनगर	\N	t
3443	21	361	3443	ANANDAPUR	आनंदपुर	\N	t
3444	21	361	3444	BANSAPAL	बांसपाल	\N	t
3445	21	361	3445	CHAMPUA	चंपुआ	\N	t
3446	21	361	3446	GHASIPURA	घासीपुरा	\N	t
3447	21	361	3447	GHATGAON	घाटगांव	\N	t
3448	21	361	3448	HARICHADANPUR	हरिचादनपुर	\N	t
3449	21	361	3449	HATADIHI	हाताडीही	\N	t
3450	21	361	3450	JHUMPURA	झुमपुरा	\N	t
3451	21	361	3451	JODA	जोडा	\N	t
3452	21	361	3452	KENDUJHAR SADAR	केंदुझर सदर	\N	t
3453	21	361	3453	PATANA	पटना	\N	t
3454	21	361	3454	SAHARAPADA	सहारापाड़ा	\N	t
3455	21	361	3455	TELKOI	Telkoi	\N	t
3456	21	362	3456	BALIANTA	बालियंता	\N	t
3457	21	362	3457	BALIPATNA	बालीपटना	\N	t
3458	21	362	3458	BANAPUR	बानापुर	\N	t
3459	21	362	3459	BEGUNIA	बेगुनिया	\N	t
3460	21	362	3460	BHUBANESWAR	भुवनेश्वर	\N	t
3461	21	362	3461	BOLAGARH	बोलागढ़	\N	t
3462	21	362	3462	CHILIKA	चिलका	\N	t
3463	21	362	3463	JATNI	जाटनी	\N	t
3464	21	362	3464	KHORDHA	खोरधा	\N	t
3465	21	362	3465	TANGI	टांगी	\N	t
3466	21	363	3466	BANDHUGAON	बंधुगांव	\N	t
3467	21	363	3467	BOIPARIGUDA	बोइपरिगुडा	\N	t
3468	21	363	3468	BORIGUMMA	बोरिगुमा	\N	t
3469	21	363	3469	DASAMANTAPUR	दशमंतपुर	\N	t
3470	21	363	3470	JEYPORE	जयपोर	\N	t
3471	21	363	3471	KORAPUT	कोरापुट	\N	t
3472	21	363	3472	KOTPAD	कोटपाड	\N	t
3473	21	363	3473	KUNDURA	कुंडुरा	\N	t
3474	21	363	3474	LAMTAPUT	लामतापुत	\N	t
3475	21	363	3475	LAXMIPUR	लक्ष्मीपुर	\N	t
3476	21	363	3476	NANDAPUR	नंदपुर	\N	t
3477	21	363	3477	NARAYAN PATANA	नारायणपटना	\N	t
3478	21	363	3478	POTTANGI	पोट्टांगी	\N	t
3479	21	363	3479	SEMILIGUDA	सेमिलिगुडा	\N	t
3480	21	364	3480	KALIMELA	कालीमेला	\N	t
3481	21	364	3481	KHAIRAPUT	खैरापुट	\N	t
3482	21	364	3482	KORUKONDA	कोरुकोंडा	\N	t
3483	21	364	3483	CHITRAKONDA	चित्रकोंडा	CHITRAKONDA	t
3484	21	364	3484	MALKANGIRI	मल्कानगिरी	\N	t
3485	21	364	3485	MATHILI	मैथिली	\N	t
3486	21	364	3486	PODIA	पोडिया	\N	t
3487	21	365	3487	BADASAHI	बादशाही	\N	t
3488	21	365	3488	BAHALDA	बहलदा	\N	t
3489	21	365	3489	BANGRIPOSI	बंग्रिपोसी	\N	t
3490	21	365	3490	BARIPADA	बारीपाड़ा	\N	t
3491	21	365	3491	BETNOTI	बेट्नोटी	\N	t
3492	21	365	3492	BIJATALA	बिजाटाला	\N	t
3493	21	365	3493	BISOI	बिसोई	\N	t
3494	21	365	3494	GOPABANDHUNAGAR	गोपबन्धुनगर	\N	t
3495	21	365	3495	JAMDA	जामदा	\N	t
3496	21	365	3496	JOSHIPUR	जोशीपुर	\N	t
3497	21	365	3497	KAPTIPADA	कप्टिपाड़ा	\N	t
3498	21	365	3498	KARANJIA	करंजिया	\N	t
3499	21	365	3499	KHUNTA	खूंटा	\N	t
3500	21	365	3500	KULIANA	कुलियाना	\N	t
3501	21	365	3501	KUSUMI	कुसुमी	\N	t
3502	21	365	3502	MORADA	मोरादा	\N	t
3503	21	365	3503	RAIRANGPUR	रायरंगपुर	\N	t
3504	21	365	3504	RARUAN	ररुअन	\N	t
3505	21	365	3505	RASGOVINDPUR	रसगोविंदपुर	\N	t
3506	21	365	3506	SAMAKHUNTA	समाखुंटा	\N	t
3507	21	365	3507	SARASKANA	सरस्काना	\N	t
3508	21	365	3508	SUKRULI	सुक्रौली	\N	t
3509	21	365	3509	SULIAPADA	सुलियापाड़ा	\N	t
3510	21	365	3510	THAKURMUNDA	ठाकुरमुंडा	\N	t
3511	21	365	3511	TIRING	थकाऊ	\N	t
3512	21	365	3512	UDALA	उडाला	\N	t
3513	21	366	3513	CHANDAHANDI	चंदाहांडी	\N	t
3514	21	366	3514	DABUGAM	डबुगम	\N	t
3515	21	366	3515	JHARIGAM	झरिगाम	\N	t
3516	21	366	3516	KOSAGUMUDA	कोसागुमुडा	\N	t
3517	21	366	3517	NABARANGPUR	नबरंगपुर	\N	t
3518	21	366	3518	NANDAHANDI	नंदाहांडी	\N	t
3519	21	366	3519	PAPADAHANDI	पापदाहांडी	\N	t
3520	21	366	3520	RAIGHAR	रायघर	\N	t
3521	21	366	3521	TENTULIKHUNTI	Tentulikhunti	\N	t
3522	21	366	3522	UMERKOTE	उमरकोटे	\N	t
3523	21	367	3523	BHAPUR	भापुर	\N	t
3524	21	367	3524	DASAPALLA	दशपल्ला	\N	t
3525	21	367	3525	GANIA	गनिया	\N	t
3526	21	367	3526	KHANDAPARA	खंडापारा	\N	t
3527	21	367	3527	NAYAGARH	नयागढ़	\N	t
3528	21	367	3528	NUAGAON	नौगांव	\N	t
3529	21	367	3529	ODAGAON	ओडागांव	\N	t
3530	21	367	3530	RANAPUR	राणापुर	\N	t
3531	21	368	3531	BODEN	Boden	\N	t
3532	21	368	3532	KHARIAR	खारियर	\N	t
3533	21	368	3533	KOMNA	कोमना	\N	t
3534	21	368	3534	NUAPADA	नुआपाड़ा	\N	t
3535	21	368	3535	SINAPALI	सिनापाली	\N	t
3536	21	369	3536	ASTARANGA	अस्तरंग	\N	t
3537	21	369	3537	BRAHMAGIRI	ब्रह्मगिरी	\N	t
3538	21	369	3538	DELANGA	डेलंगा	\N	t
3539	21	369	3539	GOP	जीओपी	\N	t
3540	21	369	3540	KAKAT PUR	काकतपुर	\N	t
3541	21	369	3541	KANAS	कनास	\N	t
3542	21	369	3542	KRUSHNAPRASAD	कृष्णप्रसाद	\N	t
3543	21	369	3543	NIMAPADA	नीमापाड़ा	\N	t
3544	21	369	3544	PIPILI	पिपिली	\N	t
3545	21	369	3545	SADAR	सदर	\N	t
3546	21	369	3546	SATYABADI	सत्यबाड़ी	\N	t
3547	21	370	3547	BISSAMCUTTACK	बिस्समकटक	\N	t
3548	21	370	3548	CHANDRAPUR	चंद्रपुर	\N	t
3549	21	370	3549	GUDARI	गुदड़ी	\N	t
3550	21	370	3550	GUNUPUR	गुनुपुर	\N	t
3551	21	370	3551	KALYANSINGPUR	कल्याणसिंहपुर	\N	t
3552	21	370	3552	KASIPUR	काशीपुर	\N	t
3553	21	370	3553	KOLNARA	कोलनारा	\N	t
3554	21	370	3554	MUNIGUDA	मुनिगुड़ा	\N	t
3555	21	370	3555	PADMAPUR	पदमपुर	\N	t
3556	21	370	3556	RAMANAGUDA	रमनागुडा	\N	t
3557	21	370	3557	RAYAGADA	रायगढ़	\N	t
3558	21	371	3558	BAMRA	बामड़ा	\N	t
3559	21	371	3559	DHANKAUDA	धनकौड़ा	\N	t
3560	21	371	3560	JAMANKIRA	जमनकिरा	\N	t
3561	21	371	3561	JUJOMURA	जुजोमुरा	\N	t
3562	21	371	3562	KUCHINDA	कुचिंडा	\N	t
3563	21	371	3563	MANESWAR	मानेस्वर	\N	t
3564	21	371	3564	NAKTIDEUL	NAKTIDEUL	\N	t
3565	21	371	3565	RAIRAKHOL	रायराखोल	\N	t
3566	21	371	3566	RENGALI	रेंगाली	\N	t
3567	21	372	3567	BINIKA	बिनका	\N	t
3568	21	372	3568	BIRMAHARAJPUR	बीरमहाराजपुर	\N	t
3569	21	372	3569	DUNGURIPALI	डूंगुरीपाली	\N	t
3570	21	372	3570	SONEPUR	सोनेपुर	\N	t
3571	21	372	3571	TARBHA	तारभा	\N	t
3572	21	372	3572	ULLUNDA	उलुंडा	\N	t
3573	21	373	3573	BALISANKARA	बलिसंकरा	\N	t
3574	21	373	3574	BARGAON	बड़ागांव	\N	t
3575	21	373	3575	BISRA	बिसरा	\N	t
3576	21	373	3576	BONAIGARH	बोनाईगढ़	\N	t
3577	21	373	3577	GURUNDIA	गुरुंडिया	\N	t
3578	21	373	3578	HEMGIR	हेमगिर	\N	t
3579	21	373	3579	KOIDA	कोइदा	\N	t
3580	21	373	3580	KUARMUNDA	कुआरमुंडा	\N	t
3581	21	373	3581	KUTRA	कुतरा	\N	t
3582	21	373	3582	LAHUNIPARA	लहुनिपारा	\N	t
3583	21	373	3583	LATHIKATA	लाठीकटा	\N	t
3584	21	373	3584	LEPHRIPARA	लेफ्रिपारा	\N	t
3585	21	373	3585	NUAGAON	नौगांव	\N	t
3586	21	373	3586	RAJGANGPUR	Rajgangpur	\N	t
3587	21	373	3587	SUBDEGA	सबडेगा	\N	t
3588	21	373	3588	SUNDARGARH	सुंदरगढ़	\N	t
3589	21	373	3589	TANGARPALI	टांगरपाली	\N	t
3590	22	643	3590	BADERAJPUR	बड़ेराजपुर	बदेराजपुर	t
3591	22	374	3591	BAKAWAND	बकावंड	बकावंड	t
3592	22	374	3592	BASTANAR	बास्तानार	बस्तानर	t
3593	22	374	3593	BASTAR	बस्तर	बस्तर	t
3594	22	374	3594	DARBHA	दरभा	दरभा	t
3595	22	374	3595	JAGDALPUR	जगदलपुर	जगदलपुर	t
3596	22	643	3596	KESHKAL	केशकल	केशकाल	t
3597	22	643	3597	KONDAGAON	कोंडागांव	कोंडागांव	t
3598	22	374	3598	LOHANDIGUDA	लोहंडीगुड़ा	लोहान्दिगुदा	t
3599	22	643	3599	MAKDI	माकड़ी	माकडी	t
3600	22	637	3600	NARAYANPUR	नारायणपुर	नारायणपुर	t
3601	22	637	3601	ORCHHA(ABHUJMAD)	ओरछा(अभुजमाड़)	ओरछा	t
3602	22	643	3602	PHARASGAON	फरसगांव	फरसगांव	t
3603	22	374	3603	TOKAPAL	टोकापाल	तोकापाल	t
3604	22	375	3604	BELHA	बेल्हा	बेल्हा	t
3605	22	734	3605	GAURELLA-1	गौरेला-1	गौरेल्ला-1	t
3606	22	734	3606	GAURELLA-2	गौरेला-2	गौरेल्ला-2	t
3607	22	375	3607	KOTA	कोटा	कोटा	t
3608	22	647	3608	LORMI	लोरमी	लोरमी	t
3609	22	734	3609	MARWAHI	मरवाही	मरवाही	t
3610	22	375	3610	MASTURI	मस्तूरी	मस्तुरी	t
3611	22	647	3611	MUNGELI	मुंगेली	मुंगेली	t
3612	22	647	3612	PATHARIYA	पथरिया	पथरिया	t
3613	22	375	3613	TAKHATPUR	तखतपुर	तखतपुर	t
3614	22	636	3614	BHAIRAMGARH	भैरमगढ़	भैरमगढ़	t
3615	22	636	3615	BHOPAL PATNAM	भोपालपटनम	भोपाल पटनम	t
3616	22	636	3616	BIJAPUR	बीजापुर	बीजापुर	t
3617	22	642	3617	CHHINDGARH	छिंदगढ़	छिन्द्गढ़	t
3618	22	376	3618	DANTEWADA	दंतेवाड़ा	दंतेवाडा	t
3619	22	376	3619	GEEDAM	गीदम	गीदम	t
3620	22	376	3620	KATEKALYAN	कटेकल्याण	कटेकल्याण	t
3621	22	642	3621	KONTA	कोंटा	कोंटा	t
3622	22	376	3622	KUWAKONDA	कुवाकोंडा	कुवाकोंडा	t
3623	22	642	3623	SUKMA	सुकमा	सुकमा	t
3624	22	636	3624	USOOR	उसूर	उसूर	t
3625	22	377	3625	DHAMTARI	धमतरी	धमतरी	t
3626	22	377	3626	KURUD	कुरुद	कुरूद	t
3627	22	377	3627	MAGARLOD	मगरलोड	मगरलोड	t
3628	22	377	3628	NAGARI	नगरी	नगरी	t
3629	22	646	3629	BALOD	बालोद	बालोद	t
3630	22	650	3630	BEMETARA	बेमेतरा	बेमेतरा	t
3631	22	650	3631	BERLA	बेरला	बेरला	t
3632	22	378	3632	DHAMDHA	धमधा	धमधा	t
3633	22	646	3633	DONDI	डोंडी	डोंडी	t
3634	22	646	3634	DONDILOHARA	डौंडीलोहारा	डोंडीलोहरा	t
3635	22	378	3635	DURG	दुर्ग	दुर्ग	t
3636	22	646	3636	GUNDERDEHI	Gunderdehi	गुन्दरदेही	t
3637	22	646	3637	GURUR	गुरुर	गुरुर	t
3638	22	650	3638	NAWAGARH	नवागढ़	नवागढ़	t
3639	22	378	3639	PATAN	पाटन	पाटन	t
3640	22	650	3640	SAJA	साजा	साजा	t
3641	22	379	3641	AKALTARA	अकलतरा	अकलतरा	t
3642	22	379	3642	BAMHINDIH	बम्हंडीडीह	बम्हनीडीह	t
3643	22	379	3643	BALODA	बलोदा	बलोदा	t
3644	22	379	3644	DABHARA	डभरा	डभरा	t
3645	22	379	3645	JAIJAIPUR	जैजैपुर	जैजैपुर	t
3646	22	379	3646	MALKHARODA	मालखरौदा	मालखरोदा	t
3647	22	379	3647	NAWAGARH	नवागढ़	नवागढ़	t
3648	22	379	3648	PAMGARH	पामगढ़	पामगढ़	t
3649	22	379	3649	SAKTI	सक्ती	सकती	t
3650	22	380	3650	BAGICHA	बगीचा	बागीचा	t
3651	22	380	3651	DULDULA	दुलदुला	दुलदुला	t
3652	22	380	3652	JASHPUR	जशपुर	जशपुर	t
3653	22	380	3653	KANSABEL	कांसाबेल	कांसाबेल	t
3654	22	380	3654	KUNKURI	कुनकुरी	कुनकुरी	t
3655	22	380	3655	MANORA	मनोरा	मनोरा	t
3656	22	380	3656	PATTHALGAON	पत्थलगांव	पत्थलगांव	t
3657	22	380	3657	PHARSABAHAR	फरसाबहार	फरसाबहार	t
3658	22	381	3658	ANTAGARH	अंतागढ़	अंतागढ़	t
3659	22	381	3659	BHANUPRATAPPUR	भानुप्रतापपुर	भानुप्रतापपुर	t
3660	22	381	3660	CHARAMA	चारामा	चारामा	t
3661	22	381	3661	DURGUKONDAL	दुर्गूकोंदल	दुर्गुकोंदल	t
3662	22	381	3662	KANKER	कांकेर	कांकेर	t
3663	22	381	3663	KOILEBEDA	कोइलेबेड़ा	कोइलबेड़ा	t
3664	22	381	3664	NARHARPUR	नरहरपुर	नरहरपुर	t
3665	22	382	3665	BODLA	बोदला	बोडला	t
3666	22	382	3666	KAWARDHA	कवर्धा	कवर्धा	t
3667	22	382	3667	PANDARIYA	पंडरिया	पंडरिया	t
3668	22	382	3668	S.LOHARA	एस.लोहारा	स.लोहरा	t
3669	22	383	3669	KARTALA	करतला	करतला	t
3670	22	383	3670	KATGHORA	कटघोरा	कटघोरा	t
3671	22	383	3671	KORBA	कोरबा	कोरबा	t
3672	22	383	3672	PALI	पाली	पाली	t
3673	22	383	3673	PODI UPARODA	पोड़ी उपरोडा	पोड़ी उपरोड़ा	t
3675	22	760	3675	BHARATPUR	भरतपुर	भरतपुर	t
3676	22	384	3676	KHADGAWANA	खड़गवां	खडगवां	t
3677	22	384	3677	MANENDRAGARH	मनेन्द्रगढ़	मनेन्द्रगढ़	t
3678	22	384	3678	SONHAT	सोनहत	सोनहत	t
3679	22	385	3679	BAGBAHARA	बागबहरा	बागबाहरा	t
3680	22	385	3680	BASNA	बसना	बसना	t
3681	22	385	3681	MAHASAMUND	महासमुंद	महासमुंद	t
3682	22	385	3682	PITHORA	पिथौरा	पिथोरा	t
3683	22	385	3683	SARAIPALI	सरायपाली	सरईपाली	t
3684	22	386	3684	BARAMKELA	बारामकेला	बरमकेला	t
3685	22	386	3685	DHARAMJAIGARH	धरमजयगढ़	धरमजैगढ़	t
3686	22	386	3686	GHARGHODA	घरघोडा	घरघोड़ा	t
3687	22	386	3687	KHARSIA	खरसिया	खरसिया	t
3688	22	386	3688	LAILUNGA	लैलूंगा	लैलूंगा	t
3689	22	386	3689	PUSSORE	पुसौर	पुससौर	t
3690	22	386	3690	RAIGARH	रायगढ़	रायगढ़	t
3691	22	386	3691	SARANGARH	सारंगढ़	सारंगगढ़	t
3692	22	386	3692	TAMNAR	तमनार	तमनार	t
3693	22	387	3693	ABHANPUR	अभनपुर	अभनपुर	t
3694	22	387	3694	ARANG	आरंग	आरंग	t
3695	22	644	3695	BALODA BAZAR	बलौदाबाजार	बलोदा बाज़ार	t
3696	22	644	3696	BHATAPARA	भाटापारा	भाटापारा	t
3697	22	644	3697	BILAIGARH	बिलाईगढ़	बिलाईगढ़	t
3698	22	645	3698	CHHURRA	छुर्रा	छुरा	t
3699	22	645	3699	DEOBHOG	देवभोग	देवभोग	t
3700	22	387	3700	DHARSIWA	धरसीवा	धरसीवा	t
3701	22	645	3701	FINGESHWAR	फिंगेश्वर	फिंगेश्वर	t
3702	22	645	3702	GARIYABAND	गरियाबंद	गरियाबंद	t
3703	22	644	3703	KASDOL	कसडोल	कसडोल	t
3704	22	645	3704	MAINPUR	मैनपुर	मैनपुर	t
3705	22	644	3705	PALARI	पलारी	पलारी	t
3706	22	644	3706	SIMGA	SIMGA	सिमगा	t
3707	22	387	3707	TILDA	टिल्डा	तिल्दा	t
3708	22	388	3708	A.CHOWKI (TD)	ए.चौकी (टीडी)	अ.चौकी(तद)	t
3709	22	388	3709	CHHUIKHADAN	छुईखदान	छुईखदान	t
3710	22	388	3710	CHHURIYA	छुरिया	छुरिया	t
3711	22	388	3711	DONGARGAON	डोंगरगांव	डोंगरगांव	t
3712	22	388	3712	DONGARGHAR	डोंगरघर	दोंगढ़ार	t
3713	22	388	3713	KHAIRAGARH	खैरागढ़	खैरागढ़	t
3714	22	388	3714	MANPUR (TD)	मानपुर (टीडी)	मानपुर(तद)	t
3715	22	388	3715	MOHALA (TD)	मोहला (टीडी)	मोहला (तद)	t
3716	22	388	3716	RAJNANDGAON	राजनंदगांव	राजनांदगांव	t
3717	22	389	3717	AMBIKAPUR	अंबिकापुर	अंबिकापुर	t
3718	22	649	3718	BALRAMPUR	बलरामपुर	बलरामपुर	t
3719	22	389	3719	BATAULI	बतौली	बतौली	t
3720	22	648	3720	BHAIYATHAN	भैयाथान	भैयाथान	t
3721	22	649	3721	KUSMI	कुसमी	कुसमी	t
3722	22	389	3722	LAKHANPUR	लखनपुर	लखनपुर	t
3723	22	389	3723	LUNDRA	लुंड्रा	लुन्द्रा	t
3724	22	389	3724	MAINPAT	मैनपाट	मैनपाट	t
3725	22	648	3725	ODAGI	ODAGI	ओडागी	t
3726	22	648	3726	PRATAPPUR	प्रतापपुर	प्रतापपुर	t
3727	22	648	3727	PREMNAGAR	प्रेमनगर	प्रेमनगर	t
3728	22	649	3728	RAJPUR	राजपुर	राजपुर	t
3729	22	648	3729	RAMANUJNAGAR	रामानुजनगर	रामानुजनगर	t
3730	22	649	3730	RAMCHANDRAPUR	रामचन्द्रपुर	रामचन्द्रपुर	t
3731	22	649	3731	SHANKARGARH	शंकरगढ़	शंकरगढ़	t
3732	22	389	3732	SITAPUR	सीतापुर	सीतापुर	t
3733	22	648	3733	SURAJPUR	Surajpur	सूरजपुर	t
3734	22	389	3734	UDAIPUR	उदयपुर	उदयपुर	t
3735	22	649	3735	WADRAFNAGAR	वाड्रफनगर	वाड्रफनगर	t
3736	23	390	3736	ANUPPUR	अनुपपुर	\N	t
3737	23	390	3737	JAITHARI	जैतहरी	\N	t
3738	23	390	3738	KOTMA	कोतमा	\N	t
3739	23	390	3739	PUSHPRAJGARH	पुष्पराजगढ़	\N	t
3740	23	391	3740	ASHOKNAGAR	अशोकनगर	\N	t
3741	23	391	3741	CHANDERI	चंदेरी	\N	t
3742	23	391	3742	ISAGARH	ईसागढ़	\N	t
3743	23	391	3743	MUNGAOLI	मुंगावली	\N	t
3744	23	392	3744	BAIHAR	बैहर	\N	t
3745	23	392	3745	BALAGHAT	बालाघाट	\N	t
3746	23	392	3746	BIRSA	बिरसा	\N	t
3747	23	392	3747	KATANGI	कटंगी	\N	t
3748	23	392	3748	KHAIRLANJI	खैरलांजी	\N	t
3749	23	392	3749	KIRNAPUR	किरनापुर	\N	t
3750	23	392	3750	LALBARRA	लालबर्रा	\N	t
3751	23	392	3751	LANJI	लांजी	\N	t
3752	23	392	3752	PARASWADA	परसवाड़ा	\N	t
3753	23	392	3753	WARASEONI	वारसोनी	\N	t
3754	23	393	3754	BARWANI	बड़वानी	बड़वानी	t
3755	23	393	3755	NEWALI	NEWALI	निवाली	t
3756	23	393	3756	PANSEMAL	पानसेमल	पानसेमल	t
3757	23	393	3757	PATI	पति	पाटी	t
3758	23	393	3758	RAJPUR	राजपुर	राजपुर	t
3759	23	393	3759	SENDHAWA	सेंधवा	सेंधवा	t
3760	23	393	3760	THIKRI	ठीकरी	ठीकरी	t
3761	23	394	3761	AMLA	आंवला	\N	t
3762	23	394	3762	ATHNER	आठनेर	\N	t
3763	23	394	3763	BETUL	बेतुल	\N	t
3764	23	394	3764	BHAINSDEHI	भैंसदेही	\N	t
3765	23	394	3765	BHIMPUR	भीमपुर	\N	t
3766	23	394	3766	CHICHOLI	चिचोली	\N	t
3767	23	394	3767	GHORADONGRI	घोड़ाडोंगरी	\N	t
3768	23	394	3768	MULTAI	मुल्ताई	\N	t
3769	23	394	3769	PRABHAT PATTAN	प्रभात पट्टन	\N	t
3770	23	394	3770	SHAHPUR	शाहपुर	\N	t
3771	23	395	3771	ATER	अटर	\N	t
3772	23	395	3772	BHIND	भिंड	\N	t
3773	23	395	3773	GOHAD	गोहाद	\N	t
3774	23	395	3774	LAHAR	लहार	\N	t
3775	23	395	3775	MEHGAON	मेहगांव	\N	t
3776	23	395	3776	RAON	रौन	\N	t
3777	23	396	3777	BERASIA	बैरसिया	\N	t
3778	23	396	3778	PHANDA	फंदा	\N	t
3779	23	397	3779	BURHANPUR	बुरहानपुर	\N	t
3780	23	397	3780	KHAKNAR	खकनार	\N	t
3781	23	398	3781	BADA MALEHARA	बड़ा मलेहरा	\N	t
3782	23	398	3782	BARIGARH	बारीगढ़	\N	t
3783	23	398	3783	BIJAWAR	बिजावर	\N	t
3784	23	398	3784	BUXWAHA	बक्सवाहा	\N	t
3785	23	398	3785	CHHATARPUR	छतरपुर	\N	t
3786	23	398	3786	LAUNDI	लौंडी	\N	t
3787	23	398	3787	NOWGONG	नौगांव	\N	t
3788	23	398	3788	RAJNAGAR	राजनगर	\N	t
3789	23	399	3789	AMARWARA	अमरवाड़ा	\N	t
3790	23	399	3790	BICHHUA	बिछुआ	\N	t
3791	23	399	3791	CHAURAI	चौरई	\N	t
3792	23	399	3792	CHHINDWARA	छिंदवाड़ा	\N	t
3793	23	399	3793	HARRAI	हर्रई	\N	t
3794	23	399	3794	JAMAI	जमाई	\N	t
3795	23	399	3795	MOHKHED	मोहखेड़	\N	t
3796	23	399	3796	PANDHURNA	पंधुरना	\N	t
3797	23	399	3797	PARASIA	परासिया	\N	t
3798	23	399	3798	SAUSAR	सौसर	\N	t
3799	23	399	3799	TAMIA	तामिया	\N	t
3800	23	400	3800	BATIYAGARH	बटियागढ़	\N	t
3801	23	400	3801	DAMOH	दमोह	\N	t
3802	23	400	3802	HATTA	हट्टा	\N	t
3803	23	400	3803	JABERA	जबेरा	\N	t
3804	23	400	3804	PATERA	एक प्रकार का बरतन	\N	t
3805	23	400	3805	PATHARIYA	पथरिया	\N	t
3806	23	400	3806	TENDUKHEDA	Tendukheda	\N	t
3807	23	401	3807	BHANDER	भांडेर	भांडेर	t
3808	23	401	3808	DATIA	दतिया	दतिया	t
3809	23	401	3809	SEONDHA	स्योंधा	सियोंदा	t
3810	23	402	3810	BAGLI	बागली	\N	t
3811	23	402	3811	DEWAS	देवास	\N	t
3812	23	402	3812	KANNOD	कन्नोड	\N	t
3813	23	402	3813	KHATEGAON	खातेगांव	\N	t
3814	23	402	3814	SONKATCH	सोनकैच	\N	t
3815	23	402	3815	TONK KHURD	टोंक खुर्द	\N	t
3816	23	403	3816	BADNAWAR	बदनावर	\N	t
3817	23	403	3817	BAGH	बाग	\N	t
3818	23	403	3818	DAHI	दही	\N	t
3819	23	403	3819	DHAR	धार	\N	t
3820	23	403	3820	DHARAMPURI	धरमपुरी	\N	t
3821	23	403	3821	GANDHWANI	गंधवानी	\N	t
3822	23	403	3822	KUKSHI	कुक्षी	\N	t
3823	23	403	3823	MANAWAR	मनावर	\N	t
3824	23	403	3824	NALCHHA	नालछा	\N	t
3825	23	403	3825	NISARPUR	निसरपुर	\N	t
3826	23	403	3826	SARDARPUR	सरदारपुर	\N	t
3827	23	403	3827	TIRLA	तिरला	\N	t
3828	23	403	3828	UMARBAN	उमरबन	\N	t
3829	23	404	3829	AMARPUR	अमरपुर	\N	t
3830	23	404	3830	BAJAG	बजाग	\N	t
3831	23	404	3831	DINDORI	डिंडोरी	\N	t
3832	23	404	3832	KARANJIYA	करंजिया	\N	t
3833	23	404	3833	MEHANDWANI	मेहंदवानी	\N	t
3834	23	404	3834	SAMNAPUR	समनापुर	\N	t
3835	23	404	3835	SHAHPURA	शाहपुरा	\N	t
3836	23	405	3836	BALADI	बैलाडी	\N	t
3837	23	405	3837	CHHAIGAON MAKHAN	छैगांव माखन	\N	t
3838	23	405	3838	HARSUD	हरसूद	\N	t
3839	23	405	3839	KHALWA	खालवा	\N	t
3840	23	405	3840	KHANDWA	खंडवा	\N	t
3841	23	405	3841	PANDHANA	पंधाना	\N	t
3842	23	405	3842	PUNASA	पुनासा	\N	t
3843	23	406	3843	ARON	एरन	\N	t
3844	23	406	3844	BAMORI	बमोरी	\N	t
3845	23	406	3845	CHANCHODA	चांचौड़ा	\N	t
3847	23	406	3847	RAGHOGARH	राघोगढ़	\N	t
3848	23	407	3848	BHITARWAR	भितरवार	\N	t
3849	23	407	3849	DABRA	डबरा	\N	t
3850	23	407	3850	GHATIGAON	घाटीगांव	\N	t
3851	23	407	3851	MORAR	मोरार	\N	t
3852	23	408	3852	HARDA	हरदा	\N	t
3853	23	408	3853	KHIRKIYA	खिरकिया	\N	t
3854	23	408	3854	TIMARNI	टिमरनी	\N	t
3855	23	409	3855	BABAI	बाबाई	\N	t
3856	23	409	3856	BANKHEDI	बनखेड़ी	\N	t
3857	23	409	3857	HOSHANGABAD	होशंगाबाद	\N	t
3858	23	409	3858	KESLA	केसला	\N	t
3859	23	409	3859	PIPARIYA	पिपरिया	\N	t
3860	23	409	3860	SEONI MALWA	सिवनी मालवा	\N	t
3861	23	409	3861	SOHAGPUR	सोहागपुर	\N	t
3862	23	410	3862	DEPALPUR	देपालपुर	\N	t
3863	23	410	3863	INDORE	इंदौर	\N	t
3864	23	410	3864	MHOW	महू	\N	t
3865	23	410	3865	SANWER	सांवेर	\N	t
3866	23	411	3866	JABALPUR	जबलपुर	\N	t
3867	23	411	3867	KUNDAM	कुंडम	\N	t
3868	23	411	3868	MAJHOULI	मझौली	\N	t
3869	23	411	3869	PANAGAR	पनागर	\N	t
3870	23	411	3870	PATAN	पाटन	\N	t
3871	23	411	3871	SHAHPURA	शाहपुरा	\N	t
3872	23	411	3872	SIHORA	सिहोरा	\N	t
3873	23	639	3873	ALIRAJPUR	अलीराजपुर	\N	t
3874	23	639	3874	BHABRA	भाबरा	\N	t
3875	23	412	3875	JHABUA	झाबुआ	\N	t
3876	23	639	3876	JOBAT	जोबट	\N	t
3877	23	639	3877	KATTHIWADA	कट्ठीवाड़ा	\N	t
3878	23	412	3878	MEGHNAGAR	मेघनगर	\N	t
3879	23	412	3879	PETLAWAD	पेटलावद	\N	t
3880	23	412	3880	RAMA	राम अ	\N	t
3881	23	412	3881	RANAPUR	राणापुर	\N	t
3882	23	639	3882	SONDWA	सोंडवा	\N	t
3883	23	412	3883	THANDLA	थांदला	\N	t
3884	23	639	3884	UDAIGARH	उदयगढ़	\N	t
3885	23	413	3885	BADWARA	बड़वारा	\N	t
3886	23	413	3886	BAHORIBAND	बहोरीबंद	\N	t
3887	23	413	3887	DHEEMERKHEDA	ढीमरखेड़ा	\N	t
3888	23	413	3888	KATNI	कटनी	\N	t
3889	23	413	3889	RITHI	रीठी	\N	t
3890	23	413	3890	VIJAYRAGHAVGARH	विजयराघवगढ़	\N	t
3891	23	414	3891	BARWAH	बड़वाह	\N	t
3892	23	414	3892	BHAGVANPURA	भगवानपुरा	\N	t
3893	23	414	3893	BHIKANGAON	भीकनगांव	\N	t
3894	23	414	3894	GOGAWAN	गोगावां	\N	t
3895	23	414	3895	KASRAWAD	कसरावद	\N	t
3896	23	414	3896	KHARGONE	खरगोन	\N	t
3897	23	414	3897	MAHESHWAR	महेश्वर	\N	t
3898	23	414	3898	SEGAON	सेगांव	\N	t
3899	23	414	3899	ZIRANYA	ज़िरान्या	\N	t
3900	23	415	3900	BICHHIYA	बिछिया	\N	t
3901	23	415	3901	BIJADANDI	बीजाडांडी	\N	t
3902	23	415	3902	GHUGHRI	घुघरी	\N	t
3903	23	415	3903	MANDLA	मंडला	\N	t
3904	23	415	3904	MAWAI	मवई	\N	t
3905	23	415	3905	MOHGAON	मोहगांव	\N	t
3906	23	415	3906	NAINPUR	नैनपुर	\N	t
3907	23	415	3907	NARAYANGANJ	नारायणगंज	\N	t
3908	23	415	3908	NIWAS	निवास	\N	t
3909	23	416	3909	BHANPURA	भानपुरा	\N	t
3910	23	416	3910	GAROTH	गरोठ	\N	t
3911	23	416	3911	MALHARGARH	मल्हारगढ़	\N	t
3912	23	416	3912	MANDSAUR	मन्दसौर	\N	t
3913	23	416	3913	SITAMAU	सीतामऊ	\N	t
3914	23	417	3914	AMBAH	अम्बाह	\N	t
3915	23	417	3915	JOURA	जोउरा	\N	t
3916	23	417	3916	KAILARAS	कैलारस	\N	t
3917	23	417	3917	MORENA	मुरैना	\N	t
3918	23	417	3918	PAHADGARH	पहाडग़ढ़	\N	t
3919	23	417	3919	PORSA	पोरसा	\N	t
3920	23	417	3920	SABALGARH	सबलगढ़	\N	t
3921	23	418	3921	BABAI CHICHALI	बाबाई चीचली	\N	t
3922	23	418	3922	CHAWARPATHA	चांवरपाठा	\N	t
3923	23	418	3923	GOTEGAON	गोटेगांव	\N	t
3924	23	418	3924	KARELI	करेली	\N	t
3925	23	418	3925	NARSIMHAPUR	नरसिंहपुर	\N	t
3926	23	418	3926	SAINKHEDA	साईंखेड़ा	\N	t
3927	23	419	3927	JAWAD	जवाद	\N	t
3928	23	419	3928	MANASA	मनसा	\N	t
3929	23	419	3929	NEEMUCH	नीमच	\N	t
3930	23	420	3930	AJAIGARH	अजयगढ़	\N	t
3931	23	420	3931	GUNOUR	गुनौर	\N	t
3932	23	420	3932	PANNA	पन्ना	\N	t
3933	23	420	3933	PAWAI	पवई	\N	t
3934	23	420	3934	SHAHNAGAR	शाहनगर	\N	t
3935	23	421	3935	BADI	बाड़ी	\N	t
3936	23	421	3936	BEGAMGANJ	बेगमगंज	\N	t
3937	23	421	3937	GAIRATGANJ	गैरतगंज	\N	t
3938	23	421	3938	OBAIDALLAGANJ	औबेदल्लागंज	\N	t
3939	23	421	3939	SANCHI	सांची	\N	t
3940	23	421	3940	SILWANI	सिलवानी	\N	t
3941	23	421	3941	UDAIPURA	उदयपुरा	\N	t
3942	23	422	3942	BIAORA	ब्यावरा	\N	t
3943	23	422	3943	KHILCHIPUR	खिलचीपुर	\N	t
3944	23	422	3944	NARSINGHGARH	नरसिंहगढ़	\N	t
3945	23	422	3945	RAJGARH	राजगढ़	\N	t
3946	23	422	3946	SARANGPUR	सारंगपुर	\N	t
3947	23	422	3947	ZIRAPUR	जीरापुर	\N	t
3948	23	423	3948	ALOT	बहुत	\N	t
3949	23	423	3949	BAJNA	बाजना	\N	t
3950	23	423	3950	JAORA	जावरा	\N	t
3951	23	423	3951	PIPLODA	पिपलौदा	\N	t
3952	23	423	3952	RATLAM	रतलाम	\N	t
3953	23	423	3953	SAILANA	सैलाना	\N	t
3954	23	424	3954	GANGEV	गंगेव	\N	t
3955	23	424	3955	HANUMANA	हनुमान	\N	t
3956	23	424	3956	JAWA	जावा	\N	t
3957	23	424	3957	MAUGANJ	मऊगंज	\N	t
3958	23	424	3958	NAIGARHI	नईगढ़ी	\N	t
3959	23	424	3959	RAIPUR KARCHULIYAN	रायपुर कर्चुलियान	\N	t
3960	23	424	3960	REWA	रीवा	\N	t
3961	23	424	3961	SIRMOUR	सिरमौर	\N	t
3962	23	424	3962	TEONTHAR	त्योंथर	\N	t
3963	23	425	3963	BANDA	बाँदा	\N	t
3964	23	425	3964	BINA	बीना	\N	t
3965	23	425	3965	DEORI	देवरी	\N	t
3966	23	425	3966	JAISINAGAR	जैसीनगर	\N	t
3967	23	425	3967	KESLI	केसली	\N	t
3968	23	425	3968	KHURAI	खुरई	\N	t
3969	23	425	3969	MALTHONE	मालथोन	\N	t
3970	23	425	3970	RAHATGARH	राहतगढ़	\N	t
3971	23	425	3971	REHLI	रहली	\N	t
3972	23	425	3972	SAGAR	सागर	\N	t
3973	23	425	3973	SHAHGARH	शाहगढ़	\N	t
3974	23	426	3974	AMARPATAN	अमरपाटन	\N	t
3975	23	426	3975	MAIHAR	मैहर	\N	t
3976	23	426	3976	MAJHGAWAN	मझगवां	\N	t
3977	23	426	3977	NAGOD	नागोद	\N	t
3978	23	426	3978	RAMNAGAR	रामनगर	\N	t
3979	23	426	3979	RAMPUR BAGHELAN	रामपुर बाघेलन	\N	t
3980	23	426	3980	SOHAWAL	सोहावल	\N	t
3981	23	426	3981	UNCHAHARA	ऊंचाहारा	\N	t
3982	23	427	3982	ASHTA	अष्ट	\N	t
3983	23	427	3983	BUDNI	बुदनी	\N	t
3984	23	427	3984	ICHHAWAR	Ichhawar	\N	t
3985	23	427	3985	NASRULLAGANJ	नसरुल्लागंज	\N	t
3986	23	427	3986	SEHORE	सीहोर	\N	t
3987	23	428	3987	BARGHAT	बरघाट	\N	t
3988	23	428	3988	CHHAPARA	छपारा	\N	t
3989	23	428	3989	DHANAURA	धनौरा	\N	t
3990	23	428	3990	KAHNAPAS(GHANSAUR)	कन्नपास(घंसौर)	\N	t
3991	23	428	3991	KEOLARI	केओलारी	\N	t
3992	23	428	3992	KURAI	कुरई	\N	t
3993	23	428	3993	LAKHNADON	लखनादौन	\N	t
3994	23	428	3994	SEONI	सिवनी	\N	t
3995	23	429	3995	BEOHARI	ब्यौहारी	\N	t
3996	23	429	3996	BURHAR	बुरहर	\N	t
3997	23	429	3997	GOHPARU	गोहपारू	\N	t
3998	23	429	3998	JAISINGHNAGAR	जयसिंहनगर	\N	t
3999	23	429	3999	SOHAGPUR	सोहागपुर	\N	t
4000	23	667	4000	AGAR	आगर	\N	t
4001	23	667	4001	BAROD	बड़ोद	\N	t
4002	23	430	4002	KALAPIPAL	कालापीपल	\N	t
4003	23	430	4003	MOMAN BADODIA	मोमन बड़ोदिया	\N	t
4004	23	667	4004	NALKHEDA	नलखेड़ा	\N	t
4005	23	430	4005	SHAJAPUR	शाजापुर	\N	t
4006	23	430	4006	SHUJALPUR	शुजालपुर	\N	t
4007	23	667	4007	SUSNER	सुसनेर	\N	t
4008	23	431	4008	KARAHAL	कराहल	\N	t
4009	23	431	4009	SHEOPUR	श्योपुर	\N	t
4010	23	431	4010	VIJAYPUR	विजयपुर	\N	t
4011	23	432	4011	BADARWAS	बदरवास	\N	t
4012	23	432	4012	KARERA	करेरा	\N	t
4013	23	432	4013	KHANIADHANA	खनियाधाना	\N	t
4014	23	432	4014	KOLARAS	कोलारस	\N	t
4015	23	432	4015	NARWAR	नरवर	\N	t
4016	23	432	4016	PICHHORE	पिछोर	\N	t
4017	23	432	4017	POHRI	पोहरी	\N	t
4018	23	432	4018	SHIVPURI	शिवपुरी	\N	t
4019	23	638	4019	CHITRANGI	चित्रंगी	\N	t
4020	23	638	4020	DEVSAR	देवसर	\N	t
4021	23	433	4021	KUSMI	कुसमी	\N	t
4022	23	433	4022	MAJHAULI	मझौली	\N	t
4023	23	433	4023	RAMPUR NAIKIN	रामपुर नैकिन	\N	t
4024	23	433	4024	SIDHI	सीधी	\N	t
4025	23	433	4025	SIHAWAL	सिहावल	\N	t
4027	23	434	4027	BALDEOGARH	बल्देवगढ़	\N	t
4028	23	434	4028	JATARA	जतारा	\N	t
4029	23	722	4029	NIWARI	निवाड़ी	\N	t
4030	23	434	4030	PALERA	पलेरा	\N	t
4031	23	722	4031	PRITHVIPUR	पृथ्वीपुर	\N	t
4032	23	434	4032	TIKAMGARH	टीकमगढ़	\N	t
4033	23	435	4033	BADNAGAR	बड़नगर	\N	t
4034	23	435	4034	GHATIYA	घटिया	\N	t
4035	23	435	4035	KHACHAROD	खाचरौद	\N	t
4036	23	435	4036	MAHIDPUR	महिदपुर	\N	t
4037	23	435	4037	TARANA	तराना	\N	t
4038	23	435	4038	UJJAIN	उज्जैन	\N	t
4039	23	436	4039	KARKELI	करकेली	\N	t
4040	23	436	4040	MANPUR	मानपुर	\N	t
4041	23	436	4041	PALI	पाली	\N	t
4042	23	437	4042	BASODA	बासौदा	\N	t
4043	23	437	4043	GYARASPUR	ग्यारसपुर	\N	t
4044	23	437	4044	KURWAI	कुरवाई	\N	t
4045	23	437	4045	LATERI	बाद में मैं	\N	t
4046	23	437	4046	NATERAN	नटेरन	\N	t
4047	23	437	4047	SIRONJ	सिरोंज	\N	t
4048	23	437	4048	VIDISHA	विदिशा	\N	t
4049	24	438	4049	AHMADABAD CITY	अहमदाबाद शहर	અમદાવાદ (સીટી)	t
4050	24	676	4050	BARVALA	बरवाला	બરવાળા	t
4051	24	438	4051	BAVLA	बावला	બાવળા	t
4052	24	438	4052	DASKROI	दस्क्रोई	દસક્રોઇ	t
4053	24	438	4053	DETROJ RAMPURA	डेट्रोज रामपुरा	દેત્રોજ - રામપુરા	t
4054	24	438	4054	DHANDHUKA	Dhandhuka	ધંધુકા	t
4055	24	438	4055	DHOLKA	ढोलका	ધોળકા	t
4056	24	438	4056	MANDAL	मंडल	માંડલ	t
4057	24	676	4057	RANPUR	रानपुर	રાણપુર	t
4058	24	438	4058	SANAND	साणंद	સાણંદ	t
4059	24	438	4059	VIRAMGAM	विरमगाम	વીરમગામ	t
4060	24	439	4060	AMRELI	अमरेली	અમરેલી	t
4061	24	439	4061	BABRA	बाबरा	બાબરા	t
4062	24	439	4062	BAGASARA	बागसरा	બગસરા	t
4063	24	439	4063	DHARI	धरी	ધારી	t
4064	24	439	4064	JAFRABAD	जफराबाद	જાફરાબાદ	t
4065	24	439	4065	KHAMBHA	खंभा	ખાંભા	t
4066	24	439	4066	KUNKAVAV -VADIA	कुंकावव-वाडिया	કુકાવાવ	t
4067	24	439	4067	LATHI	लाठी	લાઠી	t
4068	24	439	4068	LILIA	लिलिया	લીલીયા	t
4069	24	439	4069	RAJULA	राजुला	રાજુલા	t
4070	24	439	4070	SAVERKUNDLA	सावरकुंडला	સાવરકુંડલા	t
4071	24	440	4071	ANAND	आनन्द	આણંદ	t
4072	24	440	4072	ANKLAV	अंकलाव	આંકલાવ	t
4073	24	440	4073	BORSAD	बोरसाद	બોરસદ	t
4074	24	440	4074	KHAMBHAT	खंभात	ખંભાત	t
4075	24	440	4075	PETLAD	पेटलाड	પેેટલાદ	t
4076	24	440	4076	SOJITRA	सोजित्रा	સોજીત્રા	t
4077	24	440	4077	TARAPUR	तारापुर	તારાપુર	t
4078	24	440	4078	UMRETH	उमरेठ	ઉમરેઠ	t
4079	24	441	4079	AMIRGADH	अमीरगढ़	અમીરગઢ	t
4080	24	441	4080	BHABHAR	भाभर	ભાભર	t
4081	24	441	4081	DANTA	दंता	દાંતા	t
4082	24	441	4082	DANTIVADA	दांतीवाड़ा	દાંતીવાડા	t
4083	24	441	4083	DEESA	डीसा	ડીસા	t
4084	24	441	4084	DEODAR	देवदार	દીઓદર	t
4085	24	441	4085	DHANERA	धनेरा	ધાનેરા	t
4086	24	441	4086	KANKREJ	कांकरेज	કાંકરેેેજ	t
4087	24	441	4087	PALANPUR	पालनपुर	પાલનપુર	t
4088	24	441	4088	THARAD	थराद	થરાદ	t
4089	24	441	4089	VADGAM	वडगाम	વડગામ	t
4090	24	441	4090	VAV	वीएवी	વાવ	t
4091	24	442	4091	AMOD	अमोद	આમોદ	t
4092	24	442	4092	ANKLESVAR	अंकलेश्वर	અંકલેશ્વર	t
4093	24	442	4093	BHARUCH	भरूच	ભરૂચ	t
4094	24	442	4094	HANSOT	हंसोत	હાંસોટ	t
4095	24	442	4095	JAMBUSAR	जम्बूसर	જંબુસર	t
4096	24	442	4096	JHAGADIA	झगडिया	ઝગડીઆ	t
4097	24	442	4097	VAGRA	वगरा	વાગરા	t
4098	24	442	4098	VALIA	वालिया	વાલીયા	t
4099	24	443	4099	BHAVNAGAR	भावनगर	ભાવનગર	t
4100	24	676	4100	BOTAD	बोटाड	બોટાદ	t
4101	24	676	4101	GADHADA	गढ़ाडा	ગઢડા	t
4102	24	443	4102	GARIADHAR	गरियाधर	ગારીયાધાર	t
4103	24	443	4103	GHOGHA	घोघा	ઘોઘા	t
4104	24	443	4104	MAHUVA	महुवा	મહુવા	t
4105	24	443	4105	PALITANA	पालिताना	પાલીતાણા	t
4106	24	443	4106	SIHOR	सीहोर	સીહોર	t
4107	24	443	4107	TALAJA	तलाजा	તળાજા	t
4108	24	443	4108	UMRALA	उम्राला	ઉમરાળા	t
4109	24	443	4109	VALLABHIPUR	वल्लभीपुर	વલ્લભીપુર	t
4110	24	444	4110	AHWA	अहवा	આહવા	t
4111	24	445	4111	DAHOD	दाहोद	દાહોદ	t
4112	24	445	4112	DEVGAD BARIYA	देवगढ़ बैरिया	દેવગઢ બારીયા	t
4113	24	445	4113	DHANPUR	धनपुर	ધાનપુર	t
4114	24	445	4114	FATEPURA	फतेपुरा	ફતેપુરા	t
4115	24	445	4115	GARBADA	गरबाडा	ગરબાડા	t
4116	24	445	4116	JHALOD	झालोद	ઝાલોદ	t
4117	24	445	4117	LIMKHEDA	लिमखेड़ा	લીમખેડા	t
4118	24	446	4118	DEHGAM	देहगाम	દેહગામ	t
4119	24	446	4119	GANDHINAGAR	गांधीनगर	ગાંધીનગર	t
4120	24	446	4120	KALOL	कलोल	કલોલ	t
4121	24	446	4121	MANSA	मानसा	માણસા	t
4122	24	674	4122	BHANVAD	भाणवड़	ભાણવડ	t
4123	24	447	4123	DHROL	ध्रोल	ધ્રોલ	t
4124	24	447	4124	JAMJODHPUR	जामजोधपुर	જામજોધપુર	t
4125	24	447	4125	JAMNAGAR	जामनगर	જામનગર	t
4126	24	447	4126	JODIYA	जोड़िया	જોડીયા	t
4127	24	447	4127	KALAVAD	कलावद	કાલાવાડ	t
4128	24	674	4128	KALYANPUR	कल्याणपुर	કલ્યાણપુર	t
4129	24	674	4129	KHAMBHALIA	खंभालिया	ખંભાળીયા	t
4130	24	447	4130	LALPUR	लालपुर	લાલપુર	t
4131	24	674	4131	OKHAMANDAL	ओखामंडल	ઓખામંડળ	t
4132	24	448	4132	BHESAN	भेसन	ભેસાણ	t
4133	24	448	4133	JUNAGADH	जूनागढ़	જુનાગઢ	t
4134	24	448	4134	KESHOD	केशोद	કેશોદ	t
4135	24	675	4135	KODINAR	कोडिनार	કોડીનાર	t
4136	24	448	4136	MALIA	मालिया	માળીયા	t
4137	24	448	4137	MANAVADAR	मनावदर	માણાવદર	t
4138	24	448	4138	MANGROL	मंगरोल	માંગરોળ	t
4139	24	448	4139	MENDARDA	मेन्डार्डा	મેંદરડા	t
4140	24	675	4140	PATAN VERAVAL	पाटन वेरावल	વેરાવળ	t
4141	24	675	4141	SUTRAPADA	सूत्रपाद	સુત્રાપાડા	t
4142	24	675	4142	TALALA	तलाल्ला	તલાલા	t
4143	24	675	4143	UNA	ऊना	ઉના	t
4144	24	448	4144	VANTHALI	वंथली	વંથલી	t
4145	24	448	4145	VISAVADAR	विसावदर	વીસાવદર	t
4146	24	449	4146	ABDASA	अब्दसा	અબડાસા	t
4147	24	449	4147	ANJAR	अंजार	અંજાર	t
4148	24	449	4148	BHACHAU	भचाऊ	ભચાઉ	t
4149	24	449	4149	BHUJ	भुज	ભુજ	t
4150	24	449	4150	GANDHIDHAM	गांधीधाम	ગાંધીધામ	t
4151	24	449	4151	LAKHPAT	लखपत	લખપત	t
4152	24	449	4152	MANDVI	मांडवी	માંડવી	t
4153	24	449	4153	MUNDRA	मुंद्रा	મુંદ્રા	t
4154	24	449	4154	NAKHATRANA	नखत्राणा	નખત્રાણા	t
4155	24	449	4155	RAPAR	रपार	રાપર	t
4156	24	669	4156	BALASINOR	बालासिनोर	બાલાસિનોર	t
4157	24	450	4157	KAPADVANJ	Kapadvanj	કપડવંજ	t
4158	24	450	4158	KATHLAL	कठलाल	કઠલાલ	t
4159	24	450	4159	KHEDA	खेड़ा	ખેડા	t
4160	24	450	4160	MAHUDHA	महुधा	મહુધા	t
4161	24	450	4161	MATAR	मटर	માતર	t
4162	24	450	4162	MEHMEDABAD	महेदाबाद	મહેમદાબાદ	t
4163	24	450	4163	NADIAD	नाडियाड	નડીઆદ	t
4164	24	450	4164	THASRA	थसरा	ઠાસરા	t
4165	24	669	4165	VIRPUR	वीरपुर	વીરપુર	t
4166	24	451	4166	BECHRAJI	बेचराजी	બેચરાજી	t
4167	24	451	4167	KADI	कादी	કડી	t
4168	24	451	4168	KHERALU	खेरालू	ખેરાલુ	t
4169	24	451	4169	MAHESANA	महेसाणा	મહેસાણા	t
4170	24	451	4170	SATLASNA	सतलासना	સતલાસણા	t
4171	24	451	4171	UNJHA	उंझा	ઉંઝા	t
4172	24	451	4172	VADNAGAR	वडनगर	વડનગર	t
4173	24	451	4173	VIJAPUR	विजापुर	વિજાપુર	t
4174	24	451	4174	VISNAGAR	विसनगर	વિસનગર	t
4175	24	452	4175	DEDIYAPADA	देदियापाड़ा	ડેડીયાપાડા	t
4176	24	452	4176	NANDOD	Nandos	નાંદોદ	t
4177	24	452	4177	SAGBARA	सगबरा	સાગરબારા	t
4178	24	452	4178	TILAKWADA	तिलकवाड़ा	તીલકવાડા	t
4179	24	453	4179	CHIKHALI	चिखली	ચીખલી	t
4180	24	453	4180	GANDEVI	गणदेवी	ગણદેવી	t
4181	24	453	4181	JALALPORE	जलालपुर	જલાલપોર	t
4182	24	453	4182	NAVSARI	नवसारी	નવસારી	t
4183	24	453	4183	VANSDA	वंसदा	વાંસદા	t
4184	24	454	4184	GHOGHAMBA	घोघम्बा	ઘોઘંબા	t
4185	24	454	4185	GODHRA	गोधरा	ગોધરા	t
4186	24	454	4186	HALOL	हलोल	હાલોલ	t
4187	24	454	4187	JAMBUGHODA	JAMBUGHODA	જાંબુઘોડા	t
4188	24	669	4188	KADANA	कडाणा	કડાણા	t
4189	24	454	4189	KALOL	कलोल	કાલોલ	t
4190	24	669	4190	KHANPUR	खानपुर	ખાનપુર	t
4191	24	669	4191	LUNAWADA	Lunawada	લુણાવાડા	t
4192	24	454	4192	MORVAHADAF	मोरवाहदाफ	મોરવા હડફ	t
4193	24	669	4193	SANTRAMPUR	संतरामपुर	સંતરામપુર	t
4194	24	454	4194	SHEHERA	शेहेरा	શહેરા	t
4195	24	455	4195	CHANASMA	चनास्मा	ચાણસ્મા	t
4196	24	455	4196	HARIJ	हारिज	હારીજ	t
4197	24	455	4197	PATAN	पाटन	પાટણ	t
4198	24	455	4198	RADHANPUR	राधनपुर	રાધનપુર	t
4199	24	455	4199	SAMI	सामी	સમી	t
4200	24	455	4200	SANTALPUR	संतलपुर	સાંતલપુર	t
4201	24	455	4201	SIDHPUR	सिद्धपुर	સિધ્ધપુર	t
4202	24	456	4202	KUTIYANA	कुतियाना	કુતિયાણા	t
4203	24	456	4203	PORBANDAR	पोरबंदर	પોરબંદર	t
4204	24	456	4204	RANAVAV	राणावाव	રાણાવાવ	t
4205	24	457	4205	DHORAJI	धोराजी	ધોરાજી	t
4206	24	457	4206	GONDAL	गोंडल	ગોંડલ	t
4207	24	457	4207	JAMKANDORNA	जामकंडोर्ना	જામકંડોરણા	t
4208	24	457	4208	JASDAN	जसदान	જસદણ	t
4209	24	457	4209	JETPUR	जेतपुर	જેતપુર	t
4210	24	457	4210	KOTDA SANGANI	कोटडा सांगाणी	કોટડા સાંગાણી	t
4211	24	457	4211	LODHIKA	लोधीका	લોધીકા	t
4212	24	673	4212	MALIYA	मालिया	માળીયા	t
4213	24	673	4213	MORVI	मोरवी	મોરબી	t
4214	24	457	4214	PADDHARI	पद्धरी	પડધરી	t
4215	24	457	4215	RAJKOT	राजकोट	રાજકોટ	t
4216	24	673	4216	TANKARA	टंकारा	ટંકારા	t
4217	24	457	4217	UPLETA	UPLETA	ઉપલેટા	t
4218	24	673	4218	WANKANER	वांकानेर	વાંકાનેર	t
4219	24	672	4219	BAYAD	बयाद	બાયડ	t
4220	24	672	4220	BHILODA	भिलोडा	ભીલોડા	t
4221	24	672	4221	DHANSURA	धनसूरा	ધનસુરા	t
4222	24	458	4222	HIMATNAGAR	हिम्मतनगर	હિંમતનગર	t
4223	24	458	4223	IDAR	आईडीएआर	ઈડર	t
4224	24	458	4224	KHEDBRAHMA	खेडब्रह्मा	ખેડબ્રહ્મા	t
4225	24	672	4225	MALPUR	मालपुर	માલપુર	t
4226	24	672	4226	MEGHRAJ	मेघराज	મેઘરજ	t
4227	24	672	4227	MODASA	मोडासा	મોડાસા	t
4228	24	458	4228	PRANTIJ	Prantij	પ્રાંતિજ	t
4229	24	458	4229	TALOD	तालोद	તલોદ	t
4230	24	458	4230	VADALI	वडाली	વડાલી	t
4231	24	458	4231	VIJAYNAGAR	विजयनगर	વિજયનગર	t
4232	24	459	4232	BARDOLI	बारडोली	બારડોલી	t
4233	24	459	4233	CHORASI	चोरासी	ચોર્યાસી	t
4234	24	459	4234	KAMREJ	कामरेज	કામરેજ	t
4235	24	459	4235	MAHUVA	महुवा	મહુવા	t
4236	24	459	4236	MANDVI	मांडवी	માંડવી	t
4237	24	459	4237	MANGROL	मंगरोल	માંગરોળ	t
4238	24	641	4238	NIZAR	निज़ार	નીઝર	t
4239	24	459	4239	OLPAD	OLPAD	ઓલપાડ	t
4240	24	459	4240	PALSANA	पलसाना	પલસાણા	t
4241	24	641	4241	SONGADH	सोनगढ़	સોનગઢ	t
4242	24	459	4242	SURATCITY	सुरतासिटी	સુરત સીટી	t
4243	24	641	4243	UCHCHHAL	उच्छल	ઉચ્છલ	t
4244	24	459	4244	UMARPADA	उमरपाड़ा	ઉમરપાડા	t
4245	24	641	4245	VALOD	वालोड	વાલોડ	t
4246	24	641	4246	VYARA	व्यारा	વ્યારા	t
4247	24	460	4247	CHOTILA	चोटिला	ચોટીલા	t
4248	24	460	4248	CHUDA	चुडा	ચુડા	t
4249	24	460	4249	DASADA	दासदा	દસાડા	t
4250	24	460	4250	DHRANGADHRA	ध्रांगधरा	ધાંગધ્રા	t
4251	24	673	4251	HALVAD	हलवद	હળવદ	t
4252	24	460	4252	LAKHTAR	लखतर	લખતર	t
4253	24	460	4253	LIMBDI	लिम्बडी	લીમડી	t
4254	24	460	4254	MULI	मुली	મુળી	t
4255	24	460	4255	SAYLA	सायला	સાયલા	t
4256	24	460	4256	WADHWAN	वधावन	વઢવાણ	t
4257	24	668	4257	CHHOTA UDEPUR	छोटा उदयपुर	છોટાઉદેપુર	t
4258	24	461	4258	DABHOI	दाभोई	ડભોઇ	t
4259	24	668	4259	JETPUR PAVI	जेतपुर प्रावि	જેતપુર પાવી	t
4260	24	461	4260	KARJAN	कर्जन	કરજણ	t
4261	24	668	4261	KAWANT	कवंत	કવાંટ	t
4262	24	668	4262	NASWADI	नसवाडी	નસવાડી	t
4263	24	461	4263	PADRA	पड़रा	પાદરા	t
4264	24	668	4264	SANKHEDA	सांखेडा	સંખેડા	t
4265	24	461	4265	SAVLI	सावली	સાવલી	t
4266	24	461	4266	SHINOR	शिनोर	શીનોર	t
4267	24	461	4267	VADODARA(CITY AND RURAL)	वडोदरा (शहर और ग्रामीण)	વડોદરા (સીટી અને રૂરલ)	t
4268	24	461	4268	WAGHODIA	waghodia	વાઘોડીયા	t
4269	24	462	4269	DHARAMPUR	धर्मपुर	ધરમપુર	t
4270	24	462	4270	KAPRADA	कपराडा	કપરાડા	t
4271	24	462	4271	PARDI	पारदी	પારડી	t
4272	24	462	4272	UMBERGAON	Umbergaon	ઉમરગામ	t
4273	24	462	4273	VALSAD	वलसाड	વલસાડ	t
4274	38	463	4274	DAMAN	दमन	\N	t
4275	38	464	4275	DIU	दीव	\N	t
4371	27	475	4371	AHERI	अहेरी	\N	t
4276	38	465	4276	Dadra Nagar Haveli	दादरा नगर हवेली	\N	t
4277	27	466	4277	AKOLE	अकोले	\N	t
4278	27	466	4278	JAMKHED	जामखेड	\N	t
4279	27	466	4279	KARJAT	कर्जत	\N	t
4280	27	466	4280	KOPARGAON	कोपरगांव	\N	t
4281	27	466	4281	NAGAR	नगर	\N	t
4282	27	466	4282	NEVASA	नेवासा	\N	t
4283	27	466	4283	PARNER	पारनर	\N	t
4284	27	466	4284	PATHARDI	पाथर्डी	\N	t
4285	27	466	4285	RAHATA	राहाता	\N	t
4286	27	466	4286	RAHURI	राहुरी	\N	t
4287	27	466	4287	SANGAMNER	संगमनेर	\N	t
4288	27	466	4288	SHEVGAON	शेवगांव	\N	t
4289	27	466	4289	SHRIGONDA	श्रीगोंदा	\N	t
4290	27	466	4290	SHRIRAMPUR	श्रीरामपुर	\N	t
4291	27	467	4291	AKOLA	अकोला	\N	t
4292	27	467	4292	AKOT	अकोट	\N	t
4293	27	467	4293	BALAPUR	बालापुर	\N	t
4294	27	467	4294	BARSHITAKLI	बरशिताकली	\N	t
4295	27	467	4295	MURTIJAPUR	मुर्तिजापुर	\N	t
4296	27	467	4296	PATUR	पातुर	\N	t
4297	27	467	4297	TELHARA	तेलहारा	\N	t
4298	27	468	4298	ACHALPUR	अचलपुर	\N	t
4299	27	468	4299	AMRAVATI	अमरावती	\N	t
4300	27	468	4300	ANJANGAON S	अंजनगांव एस	\N	t
4301	27	468	4301	BHATKULI	भाटकुली	\N	t
4302	27	468	4302	CHANDUR RIL	चंदुर आरआईएल	\N	t
4303	27	468	4303	CHANDUR BZ	चांदूर बी.जे	\N	t
4304	27	468	4304	CHIKHALDARA	Chikhaldara	\N	t
4305	27	468	4305	DARYAPUR	दर्यापुर	\N	t
4306	27	468	4306	DHAMANGAON RIL	धामनगांव आरआईएल	\N	t
4307	27	468	4307	DHARNI	धरनी	\N	t
4308	27	468	4308	MORSHI	मोर्शी	\N	t
4309	27	468	4309	NANDGAON KH	नंदगांव ख	\N	t
4310	27	468	4310	TIWSA	TIWSA	\N	t
4311	27	468	4311	WARUD	वारुद	\N	t
4312	27	469	4312	AURANGABAD	औरंगाबाद	\N	t
4313	27	469	4313	GANGAPUR	गंगापुर	\N	t
4314	27	469	4314	KANAND	कानांद	kanadgaon(kannad)	t
4315	27	469	4315	KHULTABAD	खुलताबाद	\N	t
4316	27	469	4316	PAITHAN	पैठण	\N	t
4317	27	469	4317	PHULAMBRI	फुलम्बरी	\N	t
4318	27	469	4318	SILLOD	सिल्लोड	\N	t
4319	27	469	4319	SOEGAON	सोइगांव	\N	t
4320	27	469	4320	VAIJAPUR	वैजापुर	\N	t
4321	27	470	4321	AMBAJOGAI	अंबाजोगाई	\N	t
4322	27	470	4322	ASHTI	आष्टी	\N	t
4323	27	470	4323	BEED	बीड	\N	t
4324	27	470	4324	DHARUR	धारुर	\N	t
4325	27	470	4325	GEORAI	जिओराई	\N	t
4326	27	470	4326	KAIJ	काइज	\N	t
4327	27	470	4327	MAJALGAON	माजलगांव	\N	t
4328	27	470	4328	PARALI V .	पराली वी.	\N	t
4329	27	470	4329	PATODA	पाटोदा	\N	t
4330	27	470	4330	SHIRUR ( KA )	शिरूर (का)	\N	t
4331	27	470	4331	WADWANI	वाडवानी	\N	t
4332	27	471	4332	BHANDARA	भंडारा	\N	t
4333	27	471	4333	LAKHANDUR	लाखनदूर	\N	t
4334	27	471	4334	LAKHANI	लाखानी	\N	t
4335	27	471	4335	MOHADI	मोहादी	\N	t
4336	27	471	4336	PAUNI	पौनी	\N	t
4337	27	471	4337	SAKOLI	साकोली	\N	t
4338	27	471	4338	TUMSAR	तुमसर	\N	t
4339	27	472	4339	BULDANA	बुलढाणा	\N	t
4340	27	472	4340	CHIKHLI	चिखली	\N	t
4341	27	472	4341	D. RAJA	डी. राजा	\N	t
4342	27	472	4342	JALGAONJAMOD	जलगांवजामोड़	\N	t
4343	27	472	4343	KHAMGAON	खामगांव	\N	t
4344	27	472	4344	LONAR	लोनार	\N	t
4345	27	472	4345	MALKAPUR	मल्कापुर	\N	t
4346	27	472	4346	MEHKAR	Mehkar	\N	t
4347	27	472	4347	MOTALA	मोटाला	\N	t
4348	27	472	4348	NANDURA	नंदूरा	\N	t
4349	27	472	4349	SANGRAMPUR	संग्रामपुर	\N	t
4350	27	472	4350	SHEGAON	शेगाव	\N	t
4351	27	472	4351	SINDKHEDRAJA	सिंदखेडराजा	\N	t
4352	27	473	4352	BALLARPUR	बल्लारपुर	बल्लारपूर	t
4353	27	473	4353	BHADRAWATI	भद्रावती	भद्रावती	t
4354	27	473	4354	BRAHMAPURI	ब्रह्मपुरी	ब्रह्मपुरी	t
4355	27	473	4355	CHANDRAPUR	चंद्रपुर	चंद्रपूर	t
4356	27	473	4356	CHIMUR	चिमुर	चिमूर	t
4357	27	473	4357	GONDPIPRI	गोंदपिपरी	गोंडपिपरी	t
4358	27	473	4358	JIWATI	जिवाती	जिवती	t
4359	27	473	4359	KORPANA	कोर्पना	कोरपना	t
4360	27	473	4360	MUL	एमयूएल	मुल	t
4361	27	473	4361	NAGBHID	नागभीड	नागभीड	t
4362	27	473	4362	POMBHURNA	पोंभुरना	पोम्भूर्णा	t
4363	27	473	4363	RAJURA	राजुरा	राजुरा	t
4364	27	473	4364	SAOLI	साओली	सावली	t
4365	27	473	4365	SINDEWAHI	सिंदेवाही	सिंदेवाही	t
4366	27	473	4366	WARORA	वरोरा	वरोरा	t
4367	27	474	4367	DHULE	धुले	\N	t
4368	27	474	4368	SAKRI	सकरी	\N	t
4369	27	474	4369	SHINDKHEDE	शिन्दखेडे	\N	t
4370	27	474	4370	SHIRPUR	एगी	\N	t
4372	27	475	4372	ARMORI	आर्मोरी	\N	t
4373	27	475	4373	BHAMARAGAD	भामरागढ़	\N	t
4374	27	475	4374	CHAMORSHI	चामोर्शी	\N	t
4375	27	475	4375	DESAIGANJ (WADSA)	देसाईगंज (वाडसा)	\N	t
4376	27	475	4376	DHANORA	धनौरा	\N	t
4377	27	475	4377	ETAPALLI	इटापल्ली	\N	t
4378	27	475	4378	GADCHIROLI	गडचिरोली	\N	t
4379	27	475	4379	KORCHI	कोरची	\N	t
4380	27	475	4380	KURKHEDA	कुरखेड़ा	\N	t
4381	27	475	4381	MULCHERA	मुलचेरा	\N	t
4382	27	475	4382	SIRONCHA	सिरोंचा	\N	t
4383	27	476	4383	AMGAON	आमगांव	\N	t
4384	27	476	4384	ARJUNI MORGAON	अर्जुनी मॉर्गन	\N	t
4385	27	476	4385	DEORI	देवरी	\N	t
4386	27	476	4386	GONDIA	गोंदिया	\N	t
4387	27	476	4387	GOREGAON	गोरेगांव	\N	t
4388	27	476	4388	SADAK ARJUNI	सदक अर्जुनी	\N	t
4389	27	476	4389	SALEKASA	सालेकसा	\N	t
4390	27	476	4390	TIRORA	तिरोरा	\N	t
4391	27	477	4391	AUNDHA NAGNATH	औंधा नागनाथ	\N	t
4392	27	477	4392	BASMAT	बासमात	\N	t
4393	27	477	4393	HINGOLI	हिंगोली	\N	t
4394	27	477	4394	KALAMNURI	कलमनुरी	\N	t
4395	27	477	4395	SENGAON	सेनगांव	\N	t
4396	27	478	4396	AMALNER	अमलनेर	\N	t
4397	27	478	4397	BHADGAON	भड़गांव	\N	t
4398	27	478	4398	BHUSAWAL	भुसावल	\N	t
4399	27	478	4399	BODWAD	बोडवाड	\N	t
4400	27	478	4400	CHALISGAON	चालीसगांव	\N	t
4401	27	478	4401	CHOPDA	चोपड़ा	\N	t
4402	27	478	4402	DHARANGAON	धरणगांव	\N	t
4403	27	478	4403	ERANDOL	एरंडोल	\N	t
4404	27	478	4404	JALGAON	जलगांव	\N	t
4405	27	478	4405	JAMNER	जामनेर	\N	t
4406	27	478	4406	MUKTAINAGAR	मुक्ताईनगर	\N	t
4407	27	478	4407	PACHORA	पचोरा	पाचोरा	t
4408	27	478	4408	PAROLA	परोला	\N	t
4409	27	478	4409	RAVER	रावेर	\N	t
4410	27	478	4410	YAWAL	यावल	\N	t
4411	27	479	4411	AMBAD	अम्बाद	\N	t
4412	27	479	4412	BADNAPUR	बदनापुर	\N	t
4413	27	479	4413	BHOKARDAN	भोकरदन	\N	t
4414	27	479	4414	GHANSAWANGI	घनसावंगी	\N	t
4415	27	479	4415	JAFRABAD	जफराबाद	\N	t
4416	27	479	4416	JALNA	जलना	\N	t
4417	27	479	4417	MANTHA	मंथा	\N	t
4418	27	479	4418	PARTUR	पार्टूर	\N	t
4419	27	480	4419	AJARA	अजारा	\N	t
4420	27	480	4420	GAGAN BAVADA	गगन बावड़ा	\N	t
4421	27	480	4421	BHUDARGAD	भूदरगढ़	\N	t
4422	27	480	4422	CHANDGAD	चांदगढ़	\N	t
4423	27	480	4423	GADHINGLAJ	गढ़िंग्लज	\N	t
4424	27	480	4424	HATKANANGALE	हटकनंगले	\N	t
4425	27	480	4425	KAGAL	कागल	\N	t
4426	27	480	4426	KARVEER	करवीर	\N	t
4427	27	480	4427	PANHALA	पन्हाला	\N	t
4428	27	480	4428	RADHANAGARI	राधानगरी	\N	t
4429	27	480	4429	SHAHUWADI	साहूवाड़ी	\N	t
4430	27	480	4430	SHIROL	शिरोल	\N	t
4431	27	481	4431	AHEMADPUR	अहमदपुर	\N	t
4432	27	481	4432	AUSA	औसा	\N	t
4433	27	481	4433	CHAKUR	चाकुर	\N	t
4434	27	481	4434	DEONI	देवनी	\N	t
4435	27	481	4435	JALKOT	जलकोट	\N	t
4436	27	481	4436	LATUR	लातूर	\N	t
4437	27	481	4437	NILANGA	निलंगा	\N	t
4438	27	481	4438	RENAPUR	रेनापुर	\N	t
4439	27	481	4439	SHIRUR ANANTPAL	शिरूर अनंतपाल	\N	t
4440	27	481	4440	UDGIR	उदगीर	\N	t
4444	27	484	4444	BHIVAPUR	भिवापुर	\N	t
4445	27	484	4445	HINGNA	हिंगना	\N	t
4446	27	484	4446	KALMESHWAR	कलमेश्वर	\N	t
4447	27	484	4447	KAMPTEE	कैम्पटी	\N	t
4448	27	484	4448	KATOL	काटोल	\N	t
4449	27	484	4449	KUHI	कुही	\N	t
4450	27	484	4450	MOUDA	मौदा	\N	t
4451	27	484	4451	NAGPUR	नागपुर	\N	t
4452	27	484	4452	NARKHED	नरखेड	\N	t
4453	27	484	4453	PARSEONI	पारसिवनी	\N	t
4454	27	484	4454	RAMTEK	रामटेक	\N	t
4455	27	484	4455	SAONER	सावनेर	\N	t
4456	27	484	4456	UMRED	उमरेड	\N	t
4457	27	485	4457	ARDHAPUR	अर्धपुर	\N	t
4458	27	485	4458	BHOKAR	भोकर	\N	t
4459	27	485	4459	BILOLI	बिलौली	\N	t
4460	27	485	4460	DEGLUR	DEGLUR	\N	t
4461	27	485	4461	DHARMABAD	धर्माबाद	\N	t
4462	27	485	4462	HADGAON	हदगांव	\N	t
4463	27	485	4463	HIMAYATNAGAR	हिमायतनगर	\N	t
4464	27	485	4464	KANDHAR	कंधार	\N	t
4465	27	485	4465	KINWAT	किंवत	\N	t
4466	27	485	4466	LOHA	लोहा	\N	t
4467	27	485	4467	MAHUR	महुर	\N	t
4468	27	485	4468	MODKHED	मोदखेड	\N	t
4469	27	485	4469	MOKHED	मोखेड	\N	t
4470	27	485	4470	NAIGAON (KH)	नायगांव (KH)	\N	t
4471	27	485	4471	NANDED	नांदेड़	\N	t
4472	27	485	4472	UMRI	उमरी	\N	t
4473	27	486	4473	AKKALKUWA	अक्कलकुवा	\N	t
4474	27	486	4474	AKARANI	अकरानी	\N	t
4475	27	486	4475	NANDURBAR	नंदुरबार	\N	t
4476	27	486	4476	NAVAPUR	नवापुर	\N	t
4477	27	486	4477	SHAHADA	शहादा	\N	t
4478	27	486	4478	TALODA	तालोदा	\N	t
4479	27	487	4479	BAGLAN	बगलान	\N	t
4480	27	487	4480	CHANDWAD	चंदवाड	\N	t
4481	27	487	4481	DEOLA	देवला	\N	t
4482	27	487	4482	DINDORI	डिंडोरी	\N	t
4483	27	487	4483	IGATPURI	इगतपुरी	\N	t
4484	27	487	4484	KALWAN	कालवान	\N	t
4485	27	487	4485	MALEGAON	मालेगांव	\N	t
4486	27	487	4486	NANDGAON	नंदगांव	\N	t
4487	27	487	4487	NASHIK	नासिक	\N	t
4488	27	487	4488	NIPHAD	निफाड	\N	t
4489	27	487	4489	PETH	पेठ	\N	t
4490	27	487	4490	SINNAR	सिन्नर	\N	t
4491	27	487	4491	SURGANA	सुरगना	\N	t
4492	27	487	4492	TRIMBAK	त्रिम्बक	\N	t
4493	27	487	4493	YEOLA	येवला	\N	t
4494	27	488	4494	BHOOM	भौम	\N	t
4495	27	488	4495	KALAMB	कलंब	\N	t
4496	27	488	4496	LOHARA	लोहारा	\N	t
4497	27	488	4497	OMERGA	ओमेगा	\N	t
4498	27	488	4498	OSMANABAD	उस्मानाबाद	\N	t
4499	27	488	4499	PARANDA	परंदा	\N	t
4500	27	488	4500	TULJAPUR	तुलजापुर	\N	t
4501	27	488	4501	WASHI	वॉशी	\N	t
4502	27	489	4502	GANGAKHED	गंगाखेड़	\N	t
4503	27	489	4503	JINTUR	जिंतुर	\N	t
4504	27	489	4504	MANWAT	मनवाट	\N	t
4505	27	489	4505	PALAM	पालम	\N	t
4506	27	489	4506	PARBHANI	परभनी	\N	t
4507	27	489	4507	PATHRI	पथरी	\N	t
4508	27	489	4508	PURNA	पूर्णा	\N	t
4509	27	489	4509	SAILU	सैलु	\N	t
4510	27	489	4510	SONPETH	सोनपेठ	\N	t
4511	27	490	4511	AMBEGAON	अम्बेगांव	\N	t
4512	27	490	4512	BARAMATI	बारामती	\N	t
4513	27	490	4513	BHOR	भोर	\N	t
4514	27	490	4514	DAUND	दौंड	\N	t
4515	27	490	4515	HAVELI	हवेली	\N	t
4516	27	490	4516	INDAPUR	इंदापुर	\N	t
4517	27	490	4517	JUNNAR	जुन्नर	\N	t
4518	27	490	4518	KHED	खेड़	\N	t
4519	27	490	4519	MAVAL	मावल	\N	t
4520	27	490	4520	MULSHI	मुलशी	\N	t
4521	27	490	4521	PUNE CITY	पुणे शहर	\N	t
4522	27	490	4522	PURANDAR	पुरन्दर	\N	t
4523	27	490	4523	SHIRUR	शिरुर	\N	t
4524	27	490	4524	VELHE	वेल्हे	\N	t
4525	27	491	4525	ALIBAG	अलीबाग	\N	t
4526	27	491	4526	KARJAT	कर्जत	\N	t
4527	27	491	4527	KHALAPUR	खालापुर	\N	t
4528	27	491	4528	MAHAD	महाड	\N	t
4529	27	491	4529	MANGAON	मनगांव	\N	t
4530	27	491	4530	MHASALA	म्हासाला	\N	t
4531	27	491	4531	MURUD	मुरुद	\N	t
4532	27	491	4532	PANVEL	पनवेल	\N	t
4533	27	491	4533	PEN	कलम	\N	t
4534	27	491	4534	POLADPUR	पोलादपुर	\N	t
4535	27	491	4535	ROHA	रोहा	\N	t
4536	27	491	4536	SHRIVARDHAN	Shrivardhan	\N	t
4537	27	491	4537	SUDHAGAD	सुधागढ़	\N	t
4538	27	491	4538	TALA	ताला	\N	t
4539	27	491	4539	URAN	उरान	\N	t
4540	27	492	4540	CHIPALUN	चिपलून	\N	t
4541	27	492	4541	DAPOLI	दापोली	दापोली	t
4542	27	492	4542	GUHAGAR	गुहागर	\N	t
4543	27	492	4543	KHED	खेड़	\N	t
4544	27	492	4544	LANJA	लांजा	\N	t
4545	27	492	4545	MANDANGAD	मांडणगढ़	\N	t
4546	27	492	4546	RAJAPUR	राजापुर	\N	t
4547	27	492	4547	RATNAGIRI	रत्नागिरि	\N	t
4548	27	492	4548	SANGMESHWAR	संगमेश्वर	\N	t
4549	27	493	4549	ATPADI	Atpadi	\N	t
4550	27	493	4550	JATH	जाठ	\N	t
4551	27	493	4551	KADEGAON	कडेगांव	\N	t
4552	27	493	4552	KAVATHEMAHANKAL	कवथेमहांकल	\N	t
4553	27	493	4553	KHANAPUR-VITA	खानपुर-वीटा	\N	t
4554	27	493	4554	MIRAJ	मिराज	\N	t
4555	27	493	4555	PALUS	पलस	\N	t
4556	27	493	4556	SHIRALA	शिराला	\N	t
4557	27	493	4557	TASGAON	tasgaon	\N	t
4558	27	493	4558	VALVA-ISLAMPUR	वल्वा-इस्लामपुर	\N	t
4559	27	494	4559	JAWALI	जवाली	\N	t
4560	27	494	4560	KARAD	कराड	\N	t
4561	27	494	4561	KHANDALA	खंडाला	\N	t
4562	27	494	4562	KHATAV	खटाव	\N	t
4563	27	494	4563	KOREGAON	कोरेगांव	\N	t
4564	27	494	4564	MAHABALESHWAR	महाबलेश्वर	\N	t
4565	27	494	4565	MAN	आदमी	\N	t
4566	27	494	4566	PATAN	पाटन	\N	t
4567	27	494	4567	PHALTAN	फलटन	\N	t
4568	27	494	4568	SATARA	सतारा	\N	t
4569	27	494	4569	WAI	WAI	\N	t
4570	27	495	4570	DEOGAD	देवगढ़	\N	t
4571	27	495	4571	DODAMARG	डोडामार्ग	\N	t
4572	27	495	4572	KANKAVALI	कणकवली	\N	t
4573	27	495	4573	KUDAL	कुदाल	\N	t
4574	27	495	4574	MALVAN	मालवन	\N	t
4575	27	495	4575	SAWANTWADI	सावंतवाडी	\N	t
4576	27	495	4576	VAIBHAVAWADI	वैभववाडी	\N	t
4577	27	495	4577	VENGURLA	वेंगुर्ला	\N	t
4578	27	496	4578	AKKALKOT	अक्कलकोट	\N	t
4579	27	496	4579	BARSHI	बरसी	\N	t
4580	27	496	4580	KARMALA	करमाला	\N	t
4581	27	496	4581	MADHA	माढा	\N	t
4582	27	496	4582	MALSHIRAS	मालशिरस	\N	t
4583	27	496	4583	MANGALVEDHE	मंगलवेधे	\N	t
4584	27	496	4584	MOHOL	मोहोल	\N	t
4585	27	496	4585	PANDHARPUR	पंढरपुर	\N	t
4586	27	496	4586	SANGOLA	सांगोला	\N	t
4587	27	496	4587	SOLAPUR NORTH	सोलापुर उत्तर	\N	t
4588	27	496	4588	SOUTH SOLAPUR	दक्षिण सोलापुर	\N	t
4589	27	497	4589	AMBERNATH	अम्बरनाथ	\N	t
4590	27	497	4590	BHIWANDI	भिवंडी	\N	t
4591	27	665	4591	DAHANU	दहानु	\N	t
4592	27	665	4592	JAWHAR	जवाहर	\N	t
4593	27	497	4593	KALYAN	कल्याण	\N	t
4594	27	665	4594	MOKHADA	मोखाडा	\N	t
4595	27	497	4595	MURBAD	मुरबाड	\N	t
4596	27	665	4596	PALGHAR	Palghar	\N	t
4597	27	497	4597	SHAHAPUR	शाहपुर	\N	t
4598	27	665	4598	TALASARI	तलासरी	\N	t
4601	27	665	4601	VASAI	वसई	\N	t
4602	27	665	4602	VIKRAMGAD	विक्रमगढ़	\N	t
4603	27	665	4603	WADA	वडा	\N	t
4604	27	498	4604	ARVI	अरवी	\N	t
4605	27	498	4605	ASHTI	आष्टी	\N	t
4606	27	498	4606	DEOLI	देवली	\N	t
4607	27	498	4607	HINGANGHAT	हिंगणघाट	\N	t
4608	27	498	4608	KARANJA	करंजा	\N	t
4609	27	498	4609	SAMUDRAPUR	समुद्रपुर	\N	t
4610	27	498	4610	SELOO	सेलो	\N	t
4611	27	498	4611	WARDHA	वर्धा	\N	t
4612	27	499	4612	KARANJA	करंजा	\N	t
4613	27	499	4613	MALEGAON	मालेगांव	\N	t
4614	27	499	4614	MANGRULPIR	मंगरुलपीर	\N	t
4615	27	499	4615	MANORA	मनोरा	\N	t
4616	27	499	4616	RISOD	रिसोड	\N	t
4617	27	499	4617	WASHIM	वाशिम	\N	t
4618	27	500	4618	ARNI	अर्नी	\N	t
4619	27	500	4619	BABHULGAON	बाबूलगांव	\N	t
4620	27	500	4620	DARWHA	दारव्हा	\N	t
4621	27	500	4621	DIGRAS	दिग्रस	\N	t
4622	27	500	4622	GHATANJI	घाटंजी	\N	t
4623	27	500	4623	KALAMB	कलंब	\N	t
4624	27	500	4624	KELAPUR	केलापुर	\N	t
4625	27	500	4625	MAHAGAON	महगांव	\N	t
4626	27	500	4626	MAREGAON	मारेगांव	\N	t
4627	27	500	4627	NER	नेर	\N	t
4628	27	500	4628	PUSAD	पुसाद	\N	t
4629	27	500	4629	RALEGAON	रालेगांव	\N	t
4630	27	500	4630	UMARKHED	उमरखेड	\N	t
4631	27	500	4631	WANI	वानी	\N	t
4632	27	500	4632	YAVATMAL	यवतमाल	\N	t
4633	27	500	4633	ZARI JAMNI	जरी जमनी	\N	t
4634	36	501	4634	ADILABAD URBAN	आदिलाबाद शहरी	ఆదిలాబాద్ అర్బన్	t
4635	36	699	4635	ASIFABAD	आसिफाबाद	ఆసిఫాబాద్	t
4636	36	501	4636	BAZARHATNOOR	बाज़ारहाटनूर	బజార్హత్నూర్	t
4637	36	699	4637	BEJJUR	बेजूर	బెజ్జూర్	t
4638	36	501	4638	BELA	बेला	బేలా	t
4639	36	684	4639	BELLAMPALLY	बेल्लमपल्ली	బెల్లంపల్లి	t
4640	36	680	4640	BHAINSA	भैंसा	భైంసా	t
4641	36	684	4641	BHEEMINI	भीमिनी	భీమిని	t
4642	36	501	4642	BOATH	नाव	బోత్	t
4643	36	684	4643	CHENNUR	चेन्नूर	చెన్నూర్	t
4644	36	699	4644	DAHEGAON	दहेगांव	దహెగాం	t
4645	36	684	4645	DANDEPALLY	दांडेपल्ली	దండెపల్లి	t
4646	36	680	4646	DILAWARPUR	दिलावरपुर	దిలావర్ పూర్	t
4647	36	501	4647	GUDIHATNUR	गुड़ीहाटनूर	గుడిహత్నూర్	t
4648	36	501	4648	ICHODA	ICHODA	ఇచ్చోడ	t
4649	36	501	4649	INDERVELLY	इनडरवेली	ఇందర్ వెల్లి	t
4650	36	501	4650	JAINATH	जयनाथ	జైనథ్	t
4651	36	699	4651	JAINOOR	जैनूर	జైనూర్	t
4652	36	684	4652	JAIPUR	जयपुर	జైపూర్	t
4653	36	684	4653	JANNARAM	जन्नाराम	జన్నారం	t
4654	36	680	4654	KADDAM (PEDDUR)	कदमम (पेद्दूर)	కడం పెద్దూర్	t
4655	36	699	4655	KAGAZNAGAR	कागजनगर	కాగజ్ నగర్	t
4656	36	684	4656	KASIPET	कासिपेट	కాసిపేట్	t
4657	36	699	4657	KERAMERI	केरामेरी	కెరమెరి	t
4658	36	680	4658	KHANAPUR	खानपुर	ఖానాపూర్	t
4659	36	684	4659	KOTAPALLY	कोटापल्ली	కోటపల్లి	t
4660	36	699	4660	KOUTHALA	कौथला	కౌటాల	t
4661	36	680	4661	KUBEER	कुबेर	కుబీర్	t
4662	36	680	4662	KUNTALA	कुंतला	కుంటాల	t
4663	36	680	4663	LAXMANCHANDA	लक्ष्मणचंदा	లక్ష్మణ్ చాంద	t
4664	36	680	4664	LOKESWARAM	लोकेश्वरम	లోకేశ్వరం	t
4665	36	684	4665	LUXETTIPET	लक्सेटिपेट	లక్సెట్టిపేట్	t
4666	36	680	4666	MAMDA	माँ	మామడ	t
4667	36	684	4667	MANCHERIAL	Mancherial	మంచిర్యాల్	t
4668	36	684	4668	MANDAMARRI	मंदामरि	మందమర్రి	t
4669	36	680	4669	MUDHOLE	मुधोले	ముధోల్	t
4670	36	501	4670	NARNOOR	नारनूर	నార్నూర్	t
4671	36	684	4671	NENNEL	नेनेल	నెన్నెల్	t
4672	36	501	4672	NERADIGONDA	नेराडिगोंडा	నేరడిగొండ	t
4673	36	680	4673	NIRMAL	निर्मल	నిర్మల్	t
4674	36	699	4674	REBBENA	रेबेना	రెబ్బెన	t
4675	36	680	4675	SARANGAPUR	सारंगापुर	సారంగపూర్	t
4676	36	699	4676	SIRPUR (T)	सिरपुर (टी)	సిర్పూర్ (టి)	t
4677	36	699	4677	SIRPUR (U)	सिरपुर (यू)	సిర్పూర్ ( యు )	t
4678	36	501	4678	TALAMADUGU	तलमदुगु	తలమడుగు	t
4679	36	501	4679	TAMSI	तामसी	తాంసి	t
4680	36	684	4680	TANDUR	तंदूर	తాండూర్	t
4681	36	680	4681	TANUR	तनूर	తానూర్	t
4682	36	699	4682	TIRYANI	तिरयानी	తిర్యాని	t
4683	36	501	4683	UTNOOR	उटनूर	ఉట్నూర్	t
4684	36	684	4684	VEMANPALLY	वेमनपल्ली	వేమన్ పల్లి	t
4685	36	699	4685	WANKIDI	वांकिडी	వాంకిడి	t
4686	28	754	4686	AGALI	अगाली	\N	t
4687	28	754	4687	AMADAGUR	अमादगुर	\N	t
4688	28	754	4688	AMARAPURAM	अमरापुरम	\N	t
4689	28	502	4689	ANANTAPUR	अनंतपुर	\N	t
4690	28	502	4690	ATMAKUR	आत्माकुर	\N	t
4691	28	754	4691	BATHALAPALLE	बाथलापल्ले	\N	t
4692	28	502	4692	BELUGUPPA	बेलुगुप्पा	\N	t
4693	28	502	4693	BOMMANAHAL	बोम्मनहाल	\N	t
4694	28	502	4694	BRAHMASAMUDRAM	ब्रह्मसमुद्रम	\N	t
4695	28	754	4695	BUKKAPATNAM	बुक्कापट्टनम	\N	t
4696	28	502	4696	BUKKARAYASAMUDRAM	बुक्करायसमुद्रम	\N	t
4697	28	754	4697	CHENNEKOTHAPALLE	चेन्नेकोथापल्ले	\N	t
4698	28	754	4698	CHILAMATHUR	चिलमथुर	\N	t
4699	28	502	4699	D.HIREHAL	डी.हिरेहल	\N	t
4700	28	754	4700	DHARMAVARAM	धर्मावरम	\N	t
4701	28	754	4701	GANDLAPENTA	गंडलापेंटा	\N	t
4702	28	502	4702	GARLADINNE	गारलाडिन	\N	t
4703	28	502	4703	GOOTY	गूटी	\N	t
4704	28	754	4704	GORANTLA	गोरंटला	\N	t
4705	28	754	4705	GUDIBANDA	गुड़ीबांदा	\N	t
4706	28	502	4706	GUMMAGATTA	गुम्मागट्टा	\N	t
4707	28	502	4707	GUNTAKAL	गुंतकल	\N	t
4708	28	754	4708	HINDUPUR	हिन्दुपुर	\N	t
4709	28	754	4709	KADIRI	कादिरी	\N	t
4710	28	502	4710	KALYANDRUG	कल्याणद्रुग	\N	t
4711	28	502	4711	KAMBADUR	कंबदुर	\N	t
4712	28	754	4712	KANAGANAPALLE	कनागनापल्ले	\N	t
4713	28	502	4713	KANEKAL	कानेकल	\N	t
4714	28	754	4714	KOTHACHERUVU	कोथाचेरुवु	\N	t
4715	28	502	4715	KUDAIR	कुदैर	\N	t
4716	28	502	4716	KUNDURPI	कुंदुरपी	\N	t
4717	28	754	4717	LEPAKSHI	लेपाक्षी	\N	t
4718	28	754	4718	MADAKASIRA	मदाकासिरा	\N	t
4719	28	754	4719	MUDIGUBBA	मुदिगुब्बा	\N	t
4720	28	754	4720	NALLACHERUVU	नल्लाचेरुवु	\N	t
4721	28	754	4721	NALLAMADA	नल्लामाडा	\N	t
4722	28	754	4722	NAMBULAPULIKUNTA	नंबुलापुलिकुंटा	\N	t
4723	28	502	4723	NARPALA	नरपाला	\N	t
4724	28	754	4724	OBULADEVARECHERUVU	ओबुलाडेवेरेचेरुवु	\N	t
4725	28	502	4725	PAMIDI	पामिडी	\N	t
4726	28	754	4726	PARIGI	परिगी	\N	t
4727	28	502	4727	PEDDAPAPPUR	पेद्दापापुर	\N	t
4728	28	502	4728	PEDDAVADUGUR	पेद्दावदुगुर	\N	t
4729	28	754	4729	PENUKONDA	पेनुकोंडा	\N	t
4730	28	502	4730	PUTLUR	पुतलूर	\N	t
4731	28	754	4731	PUTTAPARTHI	पुट्टपर्ती	\N	t
4732	28	754	4732	RAMAGIRI	रामगिरि	\N	t
4733	28	502	4733	RAPTADU	RAPTADU	\N	t
4734	28	502	4734	RAYADURG	रायदुर्ग	\N	t
4735	28	754	4735	RODDAM	रोड्डम	\N	t
4736	28	754	4736	ROLLA	रोल्ला	\N	t
4737	28	502	4737	SETTUR	सेत्तूर	\N	t
4738	28	502	4738	SINGANAMALA	सिंगनमाला	\N	t
4739	28	754	4739	SOMANDEPALLE	सोमांडेपल्ले	\N	t
4740	28	754	4740	TADIMARRI	ताड़ीमारी	\N	t
4741	28	502	4741	TADIPATRI	ताडिपत्रि	\N	t
4742	28	754	4742	TALUPULA	तालुपुला	\N	t
4743	28	754	4743	TANAKAL	टनाकल	\N	t
4744	28	502	4744	URAVAKONDA	उरावकोंडा	\N	t
4745	28	502	4745	VAJRAKARUR	वज्रकारूर	\N	t
4746	28	502	4746	VIDAPANAKAL	विदापनाकल	\N	t
4747	28	502	4747	YADIKI	यादिकी	\N	t
4748	28	502	4748	YELLANUR	येल्लनूर	\N	t
4749	28	753	4749	B.KOTHAKOTA	बी.कोठाकोटा	\N	t
4750	28	503	4750	BAIREDDIPALLE	बैरेड्डीपल्ले	\N	t
4751	28	503	4751	BANGARUPALEM	बंगारुपलेम	\N	t
4752	28	752	4752	BUCHINADIDU KHANDRIGA	बुचिनादिदु खंड्रिगा	\N	t
4753	28	752	4753	CHANDRAGIRI	चंद्रगिरी	\N	t
4754	28	752	4754	CHINNAGOTTIGALLU	चिन्नागोट्टिगल्लू	\N	t
4755	28	503	4755	CHITTOOR	चित्तूर	\N	t
4756	28	503	4756	CHOWDEPALLE	चौडेपल्ले	\N	t
4757	28	503	4757	GANGADHARA NELLORE	गंगाधर नेल्लोर	\N	t
4758	28	503	4758	GANGAVARAM	गंगावरम	\N	t
4759	28	503	4759	GUDIPALA	गुडीपाला	\N	t
4760	28	503	4760	GUDUPALLE	गुडुपल्ले	\N	t
4761	28	753	4761	GURRAMKONDA	गुर्रमकोंडा	\N	t
4762	28	503	4762	IRALA	IRALA	\N	t
4763	28	752	4763	K.V.B.PURAM	के.वी.बी.पुरम	\N	t
4764	28	753	4764	KALAKADA	कालाकाडा	\N	t
4765	28	753	4765	KALIKIRI	कलिकिरि	\N	t
4766	28	753	4766	KAMBHAMVARIPALLE	कंभमवारीपल्ले	\N	t
4767	28	503	4767	KARVETINAGAR	कार्वेटिनगर	\N	t
4768	28	503	4768	KUPPAM	कुप्पम	\N	t
4769	28	753	4769	KURABALAKOTA	कुराबलाकोटा	\N	t
4770	28	753	4770	MADANAPALLE	मदनपल्ली	\N	t
4771	28	753	4771	MULAKALACHERUVU	मुलकालचेरुवु	\N	t
4772	28	752	4772	NAGALAPURAM	नागालपुरम	\N	t
4773	28	503	4773	NAGARI	नगरी	\N	t
4774	28	752	4774	NARAYANAVANAM	नारायणवनम	\N	t
4775	28	753	4775	NIMMANAPALLE	निम्मानपल्ले	\N	t
4776	28	503	4776	NINDRA	निन्द्रा	\N	t
4777	28	752	4777	PAKALA	पकाला	\N	t
4778	28	503	4778	PALAMANER	पालमनेर	\N	t
4779	28	503	4779	PALASAMUDRAM	पलासमुद्रम	\N	t
4780	28	753	4780	PEDDAMANDYAM	पेद्दामण्ड्यम	\N	t
4781	28	503	4781	PEDDAPANJANI	पेद्दापंजनी	\N	t
4782	28	753	4782	PEDDATHIPPASAMUDRAM	पेद्दाथिप्पासमुद्रम	\N	t
4783	28	503	4783	PENUMURU	पेनुमुरु	\N	t
4784	28	753	4784	PILER	पाइलर	\N	t
4785	28	752	4785	PITCHATUR	पिचचतुर	\N	t
4786	28	503	4786	PULICHERLA H/O REDDIVARIPALLE	पुलिचेरला एच/ओ रेड्डीवारिपल्ले	\N	t
4787	28	503	4787	PUNGANUR	पुंगनूर	\N	t
4788	28	503	4788	PUTHALAPATTU	पुथलापट्टू	\N	t
4789	28	752	4789	PUTTUR	पुत्तूर	\N	t
4790	28	752	4790	RAMACHANDRAPURAM	रामचन्द्रपुरम	\N	t
4791	28	503	4791	RAMAKUPPAM	रामकुप्पम	\N	t
4792	28	753	4792	RAMASAMUDRAM	रामसमुद्रम	\N	t
4793	28	752	4793	RENIGUNTA	रेनिगुंटा	\N	t
4794	28	503	4794	ROMPICHERLA	रोम्पिचेर्ला	\N	t
4795	28	503	4795	SANTHIPURAM HO ARIMUTHANAPALLE	शांतिपुरम हो अरिमुथनपल्ले	\N	t
4796	28	752	4796	SATYAVEDU	सत्यवेदु	\N	t
4797	28	503	4797	SODAM	सोडाम	\N	t
4798	28	503	4798	SOMALA	सोमाला	\N	t
4799	28	752	4799	SRIKALAHASTI	श्रीकालाहस्ती	\N	t
4800	28	503	4800	SRIRANGARAJAPURAM	श्रीरंगराजपुरम	\N	t
4801	28	753	4801	THAMBALLAPALLE	थम्बालापल्ले	\N	t
4802	28	503	4802	THAVANAMPALLE	थावनमपल्ले	\N	t
4803	28	752	4803	THOTTAMBEDU	थोट्टाम्बेदु	\N	t
4804	28	752	4804	TIRUPATI (RURAL)	तिरुपति (ग्रामीण)	\N	t
4806	28	752	4806	VADAMALAPETA	वडामालापेटा	\N	t
4807	28	753	4807	VALMIKIPURAM	वाल्मिकीपुरम	\N	t
4808	28	752	4808	VARADAIAHPALEM	Varadaiahpalem	\N	t
4809	28	503	4809	VEDURUKUPPAM	वेदुरुकुप्पम	\N	t
4810	28	503	4810	VENKATAGIRIKOTA	वेंकटगिरिकोटा	\N	t
4811	28	503	4811	VIJAYAPURAM	विजयपुरम	\N	t
4812	28	503	4812	YADAMARI	यादामारी	\N	t
4813	28	752	4813	YERPEDU	YERPEDU	\N	t
4814	28	752	4814	YERRAVARIPALEM	येर्रावरिपलेम	\N	t
4815	28	504	4815	ATLUR	अटलूर	\N	t
4816	28	504	4816	B.KODUR	बी.कोदुर	\N	t
4817	28	504	4817	BADVEL	बडवेल	\N	t
4818	28	504	4818	BRAHMAMGARIMATHAM.	ब्रह्ममगरीमथम।	\N	t
4819	28	504	4819	CHAKRAYAPET	चक्रायपेट	\N	t
4820	28	504	4820	CHAPADU	चपड़ू	\N	t
4821	28	504	4821	CHENNUR	चेन्नूर	\N	t
4822	28	753	4822	CHINNAMANDEM	चिन्नामंदेम	\N	t
4823	28	504	4823	CHINTAKOMMA DINNE	चिंताकोम्मा दिन्ने	\N	t
4824	28	753	4824	CHITVEL	चितवेल	\N	t
4825	28	504	4825	DUVVUR	दुव्वुर	\N	t
4826	28	753	4826	GALIVEEDU	गैलिविडु	\N	t
4827	28	504	4827	GOPAVARAM	गोपावरम	\N	t
4828	28	504	4828	JAMMALAMADUGU	जम्मालमदुगु	\N	t
4829	28	504	4829	KALASAPADU	कालसापाडु	\N	t
4830	28	504	4830	KAMALAPURAM	कमलापुरम	\N	t
4831	28	504	4831	KHAJIPET	खाजीपेट	\N	t
4832	28	753	4832	KODUR	कोदुर	\N	t
4833	28	504	4833	KONDAPURAM	कोंडापुरम	\N	t
4834	28	753	4834	LAKKIREDDIPALLE	लक्किरेड्डीपल्ले	\N	t
4835	28	504	4835	LINGALA	लिंगाला	\N	t
4836	28	504	4836	MUDDANUR	मुद्दनूर	\N	t
4837	28	504	4837	MYDUKUR	मैदुकूरु	\N	t
4838	28	504	4838	MYLAVARAM	माइलावरम	\N	t
4839	28	753	4839	NANDALUR	नंदलूर	\N	t
4840	28	753	4840	OBULAVARIPALLE	ओबुलावरिपल्ले	\N	t
4841	28	504	4841	PEDDAMUDIUM	पेद्दाम्यूडियम	\N	t
4842	28	753	4842	PENAGALUR	पेनागलूर	\N	t
4843	28	504	4843	PENDLIMARRI	Pendlimarri	\N	t
4844	28	504	4844	PORUMAMILLA	पोरुमामिला	\N	t
4845	28	504	4845	PRODDATUR	प्रोद्दातुर	\N	t
4846	28	504	4846	PULIVENDLA	पुलिवेन्दुला	\N	t
4847	28	753	4847	PULLAMPETA	पुल्लमपेटा	\N	t
4848	28	753	4848	RAJAMPET	राजमपेट	\N	t
4849	28	504	4849	RAJUPALEM	राजुपालेम	\N	t
4850	28	753	4850	RAMAPURAM	रामपुरम	\N	t
4851	28	753	4851	RAYACHOTY	रायचोटी	\N	t
4852	28	753	4852	SAMBEPALLE	संबेपल्ले	\N	t
4853	28	504	4853	SIDHOUT	सिधौट	\N	t
4854	28	504	4854	SIMHADRIPURAM	सिम्हाद्रिपुरम	\N	t
4855	28	504	4855	SRI AVADUTHA KASINAYANA	श्री अवदुथ कासिनायण	\N	t
4856	28	753	4856	T.SUNDUPALLE	टी.सुन्दुपल्ले	\N	t
4857	28	504	4857	THONDUR	थोंडुर	\N	t
4858	28	504	4858	VALLUR	वल्लूर	\N	t
4859	28	753	4859	VEERABALLI	वीरबली	\N	t
4860	28	504	4860	VEERAPANAYANI PALLE	वीरपनायनि पल्ले	\N	t
4861	28	504	4861	VEMPALLE	वेम्पल्ले	\N	t
4862	28	504	4862	VEMULA	वेमुला	\N	t
4863	28	504	4863	VONTIMITTA	वोंटिमिट्टा	\N	t
4864	28	504	4864	YERRAGUNTLA	येरागुंटला	\N	t
4865	28	745	4865	ADDATEEGALA	Addateegala	\N	t
4866	28	747	4866	AINAVILLI	ऐनाविल्ली	\N	t
4867	28	747	4867	ALAMURU	आलमुरु	\N	t
4868	28	747	4868	ALLAVARAM	अल्लवरम्	\N	t
4869	28	747	4869	AMALAPURAM	अमलापुरम	\N	t
4870	28	747	4870	AMBAJIPETA	अम्बाजीपेटा	\N	t
4871	28	505	4871	ANAPARTHY	अनापर्थी	\N	t
4872	28	747	4872	ATREYAPURAM	Atreyapuram	\N	t
4873	28	505	4873	BICCAVOLU	बिक्कावोलू	\N	t
4874	28	745	4874	DEVIPATNAM	देवीपट्नम	\N	t
4875	28	746	4875	GANDEPALLE	गांडेपाले	\N	t
4876	28	745	4876	GANGAVARAM	गंगावरम	\N	t
4877	28	505	4877	GOKAVARAM	गोकवरम	\N	t
4878	28	746	4878	GOLLAPROLU	गोलाप्रोलू	\N	t
4879	28	747	4879	I. POLAVARAM	I. पोलावरम	\N	t
4880	28	746	4880	JAGGAMPETA	जग्गम्पेता	\N	t
4881	28	505	4881	KADIAM	कदियाम	\N	t
4882	28	746	4882	KAJULURU	काजुलुरु	\N	t
4883	28	746	4883	KAKINADA RURAL	काकीनाडा ग्रामीण	\N	t
4884	28	747	4884	KAPILESWARAPURAM	कपिलेश्वरपुरम	\N	t
4885	28	746	4885	KARAPA	करापा	\N	t
4886	28	747	4886	KATRENIKONA	कैटरेनिकोना	\N	t
4887	28	746	4887	KIRLAMPUDI	किरलमपुडी	\N	t
4888	28	505	4888	KORUKONDA	कोरुकोंडा	\N	t
4889	28	746	4889	KOTANANDURU	कोटानंदुरु	\N	t
4890	28	746	4890	U.KOTHAPALLE	यू.कोठापल्ले	\N	t
4891	28	747	4891	KOTHAPETA	कोठापेटा	\N	t
4892	28	747	4892	MALIKIPURAM	मलिकीपुरम	\N	t
4893	28	747	4893	MAMIDIKUDURU	मामिडिकुडुरू	\N	t
4894	28	747	4894	MANDAPETA	मंडपेटा	\N	t
4895	28	745	4895	MAREDUMILLI	मारेडुमिली	\N	t
4896	28	747	4896	MUMMIDIVARAM	मम्मीडिवरम	\N	t
4897	28	747	4897	P.GANNAVARAM	पी.गन्नावरम	\N	t
4898	28	747	4898	PAMARRU	पमारू	\N	t
4899	28	746	4899	PEDAPUDI	पेडापुडी	\N	t
4900	28	746	4900	PEDDAPURAM	पेद्दापुरम	\N	t
4901	28	746	4901	PITHAPURAM	पीथापुरम	\N	t
4902	28	746	4902	PRATHIPADU	Prathipadu	\N	t
4903	28	505	4903	RAJAHMUNDRY RURAL	राजमुंदरी ग्रामीण	\N	t
4904	28	505	4904	RAJANAGARAM	राजनगरम	\N	t
4905	28	745	4905	RAJAVOMMANGI	Rajavommangi	\N	t
4906	28	747	4906	RAMACHANDRAPURAM	रामचन्द्रपुरम	\N	t
4907	28	745	4907	RAMPACHODAVARAM	रामपचोदावरम	\N	t
4908	28	505	4908	RANGAMPETA	रंगमपेटा	\N	t
4909	28	747	4909	RAVULAPALEM	रावुलापालेम	\N	t
4910	28	747	4910	RAYAVARAM	रायवरम	\N	t
4911	28	747	4911	RAZOLE	राजोलु	\N	t
4912	28	747	4912	SAKHINETIPALLE	सखीनेटिपल्ले	\N	t
4913	28	746	4913	SAMALKOTA	सामलकोटा	\N	t
4914	28	746	4914	SANKHAVARAM	संखावरम	\N	t
4915	28	505	4915	SEETHANAGARAM	सीतानगरम	\N	t
4916	28	746	4916	THALLAREVU	थल्लारेवु	\N	t
4917	28	746	4917	THONDANGI	थोंडांगी	\N	t
4918	28	746	4918	TUNI	तुनि	\N	t
4919	28	747	4919	UPPALAGUPTAM	उप्पलगुप्तम	\N	t
4920	28	745	4920	Y. RAMAVARAM	वाई. रामावरम	\N	t
4921	28	746	4921	YELESWARAM	येलेश्वरम	\N	t
4923	28	751	4923	AMARAVATHI	अमरावती	\N	t
4924	28	750	4924	AMRUTHALUR	अमृतलूर	\N	t
4925	28	751	4925	ATCHEMPET	एचेम्पेट	\N	t
4926	28	750	4926	BAPATLA	बापतला	\N	t
4927	28	751	4927	BELLAMKONDA	बेलमकोंडा	\N	t
4928	28	750	4928	BHATTIPROLU	भट्टीप्रोलु	\N	t
4929	28	751	4929	BOLLAPALLE	बोलापल्ले	\N	t
4930	28	506	4930	CHEBROLE	चेब्रोल	\N	t
4931	28	750	4931	CHERUKUPALLE	चेरुकुपल्ले	\N	t
4932	28	751	4932	CHILAKALURIPET	Chilakaluripet	\N	t
4933	28	751	4933	DACHEPALLE	दाचेपल्ले	\N	t
4934	28	506	4934	DUGGIRALA	दुग्गीराला	\N	t
4935	28	751	4935	DURGI	दुर्गी	\N	t
4936	28	751	4936	EDLAPADU	Edlapadu	\N	t
4937	28	506	4937	GUNTUR	गुंटूर	\N	t
4938	28	751	4938	GURAZALA	गुरज़ाला	\N	t
4939	28	751	4939	IPUR	IPUR	\N	t
4940	28	506	4940	KAKUMANU	काकुमनु	\N	t
4941	28	751	4941	KAREMPUDI	करेमपुडी	\N	t
4942	28	750	4942	KARLAPALEM	कार्लापालम	\N	t
4943	28	506	4943	KOLLIPARA	कोलिपारा	\N	t
4944	28	750	4944	KOLLUR	कोल्लूर	\N	t
4945	28	751	4945	KROSURU	क्रोसुरू	\N	t
4946	28	751	4946	MACHAVARAM	माचावरम	\N	t
4947	28	751	4947	MACHERLA	माचेरला	\N	t
4948	28	506	4948	MANGALAGIRI	मंगलगिरी	\N	t
4949	28	506	4949	MEDIKONDURU	मेडिकोंडुरु	\N	t
4950	28	751	4950	MUPPALLA	मुप्पल्ला	\N	t
4951	28	751	4951	NADENDLA	नाडेंडला	\N	t
4952	28	750	4952	NAGARAM	नाग अ राम	\N	t
4953	28	751	4953	NARASARAOPETA	नारासरावपेता	\N	t
4954	28	751	4954	NEKARIKALLU	नेकारिकल्लु	\N	t
4955	28	750	4955	NIZAMPATNAM	निज़ामपट्नम	\N	t
4956	28	751	4956	NUZENDLA	नुजेंडला	\N	t
4957	28	506	4957	PEDAKAKANI	पेदकाकानी	\N	t
4958	28	751	4958	PEDAKURAPADU	Pedakurapadu	\N	t
4959	28	506	4959	PEDANANDIPADU	पेडनंदिपाडु	\N	t
4960	28	506	4960	PHIRANGIPURAM	फिरंगीपुरम	\N	t
4961	28	751	4961	PIDUGURALLA	पिडुगुराला	\N	t
4962	28	750	4962	PITTALAVANIPALEM	पित्तलवनिपालेम	\N	t
4963	28	506	4963	PONNUR	पोन्नूर	\N	t
4964	28	506	4964	PRATHIPADU	Prathipadu	\N	t
4965	28	751	4965	RAJUPALEM	राजुपालेम	\N	t
4966	28	751	4966	RENTACHINTALA	रेंटाचिन्ताला	\N	t
4967	28	750	4967	REPALLE	रेपल्ले	\N	t
4968	28	751	4968	ROMPICHERLA	रोम्पिचेर्ला	\N	t
4969	28	751	4969	SATTENAPALLE	सत्तेनापल्ली	\N	t
4970	28	751	4970	SAVALYAPURAM	सावल्यापुरम	\N	t
4971	28	506	4971	TADEPALLE	ताडेपल्ले	\N	t
4972	28	506	4972	TADIKONDA	ताड़ीकोंडा	\N	t
4973	28	506	4973	TENALI	तेनाली	\N	t
4974	28	506	4974	THULLUR	थुल्लूर	\N	t
4975	28	750	4975	TSUNDUR	TSUNDUR	\N	t
4976	28	506	4976	VATTICHERUKURU	वट्टिचेरुकुरु	\N	t
4977	28	751	4977	VELDURTHY	वेल्डुर्थी	\N	t
4978	28	750	4978	VEMURU	वेमुरू	\N	t
4979	28	751	4979	VINUKONDA	विनुकोंडा	\N	t
4980	36	507	4980	AMBERPET	एम्बरपेट	అంబర్ పేట్	t
4981	36	507	4981	AMEERPET	अमीरपेट	అమీర్ పేట్	t
4982	36	507	4982	ASIFNAGAR	आसिफनगर	ఆసీఫ్ నగర్	t
4983	36	507	4983	BAHADURPURA	bahadurpura	బహదూర్ పుర	t
4984	36	507	4984	BANDLAGUDA	बंडलगुडा	బండ్లగూడ	t
4985	36	507	4985	CHARMINAR	चारमीनार	చార్మినార్	t
4986	36	507	4986	GOLCONDA	गोलकुंडा	గోల్కొండ	t
4987	36	507	4987	HIMAYATHNAGAR	हिमायतनगर	హిమాయత్ నగర్	t
4988	36	507	4988	KHAIRTHABAD	खैरथाबाद	ఖైరతాబాద్	t
4989	36	507	4989	MARREDPALLY	Marredpally	మారెడ్డిపల్లి	t
4990	36	507	4990	MUSHEERABAD	मुशीराबाद	ముషీరాబాద్	t
4991	36	507	4991	NAMPALLY	नामपल्ली	నాంపల్లి	t
4992	36	507	4992	SAIDABAD	सैदाबाद	సైదాబాద్	t
4993	36	507	4993	SECUNDERABAD	सिकंदराबाद	సికింద్రాబాద్	t
4994	36	507	4994	SHAIKPET	शेखपेट	షైక్ పేట్	t
4995	36	507	4995	TIRUMALAGIRY	तिरुमलागिरी	తిరుమలగిరి	t
4996	36	692	4996	BEJJANKI	बेजजानकी	బెజ్జంకి	t
4997	36	686	4997	BHEEMADEVARAPALLI	भीमादेवरापल्ली	భీందేవరపల్లి	t
4998	36	683	4998	BOINPALLI	बोइनपल्ली	బోయినపల్లి	t
4999	36	683	4999	CHANDURTHI	चंदुरथी	చందుర్తి	t
5000	36	508	5000	CHIGURUMAMIDI	चिगुरुमामिडी	చిగురుమామిడి	t
5001	36	508	5001	CHOPPADANDI	चोपडांडी	చొప్పదండి	t
5002	36	681	5002	DHARMAPURI	धर्मपुरी	ధర్మ పూరీ	t
5003	36	682	5003	DHARMARAM	धर्मारम	ధర్మారం	t
5004	36	682	5004	ELIGAID	एलिगाएड	ఎలిగేడు	t
5005	36	686	5005	ELKATHURTHI	एल्काथुर्थी	ఎల్కతుర్తి	t
5006	36	683	5006	ELLANTHAKUNTA	एलांथाकुंटा	ఇల్లంతకుంట	t
5007	36	683	5007	GAMBHIRAOPET	गंभीररावपेट	గంభీరావు పేట	t
5008	36	508	5008	GANGADHARA	गंगाधर	గంగాధర	t
5009	36	681	5009	GOLLAPALLI	गोलापल्ली	గొల్లపల్లి	t
5010	36	692	5010	HUSNABAD	हुस्नाबाद	హుస్నాబాద్	t
5011	36	508	5011	HUZURABAD	हुजूराबाद	హుజురాబాద్	t
5012	36	681	5012	IBRAHIMPATNAM	इब्राहिमपत्तनम	ఇబ్రహీంపట్నం	t
5013	36	681	5013	JAGTIAL	Jagtial	జగిత్యాల	t
5014	36	508	5014	JAMMIKUNTA	जम्मीकुंटा	జమ్మికుంట	t
5015	36	682	5015	JULAPALLI	जुलापल्ली	జూలపల్లి	t
5016	36	686	5016	KAMALAPUR	कमलापुर	కమలాపూర్	t
5017	36	682	5017	KAMANPUR	कमानपुर	కమాన్ పూర్	t
5018	36	508	5018	KARIMNAGAR RURAL	करीमनगर ग्रामीण	కరీంనగర్ రూరల్	t
5019	36	687	5019	KATARAM	कटाराम	కాటారం	t
5020	36	681	5020	KATHALAPUR	कटहलपुर	కథలాపూర్	t
5021	36	681	5021	KODIMIAL	कोडिमियल	కొడిమ్యాల్	t
5022	36	692	5022	KOHEDA	कोहेड़ा	కోహెడ	t
5023	36	683	5023	KONARAOPET	कोनारावपेट	కోనరావు పేట	t
5024	36	681	5024	KORUTLA	कोरुतला	కొరుట్ల	t
5025	36	687	5025	MAHADEVPUR	महादेवपुर	మహదేవ్	t
5026	36	687	5026	MALHAR RAO	मल्हार राव	మల్హార్ రావు	t
5027	36	681	5027	MALLAPUR	मल्लापुर	మల్లాపూర్	t
5028	36	681	5028	MALLIAL	मलियाल	మల్యాల్	t
5029	36	508	5029	MANAKONDUR	माणकोंदुर	మానకొండూర్	t
5030	36	682	5030	MANTHANI	मंथनी	మంథని	t
5031	36	681	5031	MEDIPALLI	मेडिपल्ली	మెడిపల్లి	t
5032	36	681	5032	METPALLI	मेटापल्ली	మెట్ పల్లి	t
5033	36	683	5033	MUSTABAD	मुस्ताबाद	ముస్తాబాద్	t
5034	36	687	5034	MUTHARAM (MAHADEVPUR)	मुथारम (महादेवपुर)	ముత్తారం (మహదేవ్	t
5035	36	682	5035	MUTHARAM (MANTHANI)	मुथारम (मंथनी)	ముత్తారం(మంథని)	t
5036	36	682	5036	ODELA	ओडेला	ఓదెల	t
5037	36	682	5037	PEDDAPALLI	पेद्दापल्ली	పెద్దపల్లి	t
5038	36	681	5038	PEGADAPALLI	पेगाडापल्ली	పెగడపల్లి	t
5039	36	681	5039	RAIKAL	रायकाल	రాయికల్	t
5040	36	508	5040	RAMADUGU	रामाडुगु	రామడుగు	t
5041	36	682	5041	RAMAGUNDAM	रामगुंडम	రామగుండం	t
5042	36	508	5042	V. SAIDAPUR	वि. सैदापुर	వి.సైదాపూర్	t
5043	36	681	5043	SARANGAPUR	सारंगापुर	సారంగపూర్	t
5044	36	508	5044	SHANKARAPATNAM	शंकरपट्टनम	శంకరపట్నం	t
5045	36	683	5045	SIRCILLA	sircilla	సిరిసిల్ల	t
5046	36	682	5046	SRIRAMPUR	श्रीरामपुर	శ్రీ రాంపూర్	t
5047	36	682	5047	SULTHANABAD	सुलतानाबाद	సుల్తానాబాద్	t
5048	36	508	5048	THIMMAPUR (L.M.D.)	थिम्मापुर (एल.एम.डी.)	తిమ్మాపూర్(L.M.D)	t
5049	36	508	5049	VEENAVANKA	वीणावंका	వీణవంక	t
5050	36	681	5050	VELGATOOR	वेलगेटूर	వెల్గటూర్	t
5051	36	683	5051	VEMULAWADA	वेमुलावाड़ा	వేములవాడ	t
5052	36	683	5052	YELLAREDDIPET	YELLAREDDIPET	యెల్లరెడ్డి పేట్	t
5053	36	690	5053	ASWAPURAM	Aswapuram	అశ్వపురం	t
5054	36	690	5054	ASWARAOPETA	अश्वरावपेटा	అశ్వరావుపేట	t
5055	36	688	5055	BAYYARAM	बय्याराम	బయ్యారం	t
5056	36	690	5056	BHADRACHALAM	भद्राचलम	భద్రాచలం	t
5057	36	509	5057	BONAKAL	बोनकल	బోనకల్	t
5058	36	690	5058	BURGAMPAHAD	बर्गमपहाड़	బూర్గం పహాడ్	t
5059	36	690	5059	CHANDRUGONDA	चंद्रगोंडा	చంద్రుగోండ	t
5060	36	690	5060	CHERLA	चेर्ला	చెర్లా	t
5061	36	509	5061	CHINTHAKANI	चिंताकानि	చింతకాని	t
5062	28	745	5062	CHINTOOR	चिंतूर	\N	t
5063	36	690	5063	DAMMAPETA	दम्मापेटा	దమ్మపేట	t
5064	36	690	5064	DUMMUGUDEM	डुम्मुगुडेम	దుమ్ముగుడెం	t
5065	36	509	5065	ENKOOR	एनकूर	ఏనుకూరు	t
5066	36	688	5066	GARLA	गरला	గార్ల	t
5067	36	690	5067	GUNDALA	गुंडाला	గుండాల	t
5068	36	690	5068	JULURUPADU	जुलुरुपाडु	జూలూరుపాడు	t
5069	36	509	5069	KALLUR	कल्लूर	కల్లూరు	t
5070	36	509	5070	KAMEPALLY	कामपल्ली	కామేపల్లి	t
5071	36	509	5071	KHAMMAM (RURAL)	खम्मम (ग्रामीण)	ఖమ్మం రూరల్	t
5072	36	509	5072	KHAMMAM (URBAN)	खम्मम (शहरी)	ఖమ్మం అర్బన్	t
5073	36	509	5073	KONIJERLA	कोनिजेरला	కొణిజర్ల	t
5074	36	690	5074	KOTHAGUDEM	कोठागुडम	కొత్తగూడెం	t
5075	28	748	5075	KUKKUNUR	कुक्कुन्नूर	\N	t
5076	28	745	5076	KUNAVARAM	कुनावरम	\N	t
5077	36	509	5077	KUSUMANCHI	कुसुमंची	కూసుమంచి	t
5078	36	509	5078	MADHIRA	माधिरा	మధిర	t
5079	36	690	5079	MANUGUR	मनुगुर	మణుగూరు	t
5080	36	509	5080	MUDIGONDA	मुदिगोंडा	ముదిగొండ	t
5081	36	690	5081	MULAKALAPALLY	मुलकलापल्ली	ముల్కలపల్లి	t
5082	36	509	5082	NELAKONDAPALLY	नेलाकोंडापल्ली	నేలకొండపల్లి	t
5083	36	690	5083	PALWANCHA	पलवांचा	పాల్వంచ	t
5084	36	509	5084	PENUBALLY	पेनुबली	పెనుబల్లి	t
5085	36	690	5085	PINAPAKA	पिनापाका	పినపాక	t
5086	36	509	5086	SATHUPALLY	सैथुपल्ली	సత్తుపల్లి	t
5087	36	509	5087	SINGARENI	सिंगरेनी	సింగరేణి	t
5088	36	690	5088	TEKULAPALLY	तेकुलापल्ली	టేకులపల్లి	t
5089	36	509	5089	THALLADA	थल्लाडा	తల్లాడ	t
5090	36	509	5090	THIRUMALAYAPALEM	तिरुमलयपालेम	తిరుమలాయపాలెం	t
5091	28	745	5091	VARARAMACHANDRAPURAM	वररामचंद्रपुरम	\N	t
5092	28	748	5092	VELAIRPAD	वेलाइरपाद	\N	t
5093	36	509	5093	VEMSOOR	वेमसूर	వేంసూరు	t
5094	36	720	5094	VENKATAPURAM	Venkatapuram	వెంకటాపురం	t
5095	36	720	5095	WAZEED	वज़ीद	వాజేడు	t
5096	36	509	5096	WYRA	WYRA	వైరా	t
5097	36	690	5097	YELLANDU	YELLANDU	యెల్లందు	t
5098	36	509	5098	YERRUPALEM	येरुपालेम	ఎర్రుపాలెం	t
5099	28	749	5099	A.KONDURU	ए.कोंडुरु	\N	t
5100	28	748	5100	AGIRIPALLI	अगिरिपल्ली	\N	t
5101	28	510	5101	AVANIGADDA	अवनिगड्डा	\N	t
5102	28	510	5102	BANTUMILLI	बंटुमिली	\N	t
5103	28	510	5103	BAPULAPADU	बापुलापाडु	\N	t
5104	28	510	5104	CHALLAPALLI	चल्लापल्ली	\N	t
5105	28	749	5105	CHANDARLAPADU	चंद्रलापाडु	\N	t
5106	28	748	5106	CHATRAI	छत्राई	\N	t
5107	28	749	5107	G.KONDURU	जी.कोंडुरु	\N	t
5108	28	749	5108	GAMPALAGUDEM	गमपालगुडेम	\N	t
5109	28	510	5109	GANNAVARAM	Gannavaram	\N	t
5110	28	510	5110	GHANTASALA	घंतसाला	\N	t
5111	28	510	5111	GUDIVADA	गुड़ीवाड़ा	\N	t
5112	28	510	5112	GUDLAVALLERU	गुद्लावेल्लेरू	\N	t
5113	28	510	5113	GUDURU	गुडुरु	\N	t
5114	28	749	5114	IBRAHIMPATNAM	इब्राहिमपत्तनम	\N	t
5115	28	749	5115	JAGGAYYAPETA	जग्गय्यापेटा	\N	t
5116	28	748	5116	KAIKALUR	कैकलूर	\N	t
5117	28	748	5117	KALIDINDI	कालीदिंडी	\N	t
5118	28	749	5118	KANCHIKACHERLA	Kanchikacherla	\N	t
5119	28	510	5119	KANKIPADU	कनकीपदु	\N	t
5120	28	510	5120	KODURU	कोडुरू	\N	t
5121	28	510	5121	KRUTTIVENNU	कृतिवेणु	\N	t
5122	28	510	5122	MACHILIPATNAM	मछलीपट्टनम	\N	t
5123	28	748	5123	MANDAVALLI	मंडावली	\N	t
5124	28	510	5124	MOPIDEVI	मोपिडेवी	\N	t
5125	28	510	5125	MOVVA	MOVVA	\N	t
5126	28	748	5126	MUDINEPALLE	मुदिनेपल्ले	\N	t
5127	28	748	5127	MUSUNURU	मुसुनुरु	\N	t
5128	28	749	5128	MYLAVARAM	माइलावरम	\N	t
5129	28	510	5129	NAGAYALANKA	नागयालंका	\N	t
5130	28	749	5130	NANDIGAMA	नंदीगाम	\N	t
5131	28	510	5131	NANDIVADA	नंदीवाड़ा	\N	t
5132	28	748	5132	NUZVID	नुज्विद	\N	t
5133	28	510	5133	PAMARRU	पमारू	\N	t
5134	28	510	5134	PAMIDIMUKKALA	पमिडीमुक्काला	\N	t
5135	28	510	5135	PEDANA	पेडाना	\N	t
5136	28	510	5136	PEDAPARUPUDI	पेदापरुपुदी	\N	t
5137	28	510	5137	PENAMALURU	पेनामालुरू	\N	t
5138	28	749	5138	PENUGANCHIPROLU	पेनुगन्चिप्रोलू	\N	t
5139	28	749	5139	REDDIGUDEM	रेडीगुडेम	\N	t
5140	28	510	5140	THOTLAVALLURU	थोट्लावल्लुरु	\N	t
5141	28	749	5141	TIRUVURU	तिरुवुरु	\N	t
5142	28	510	5142	UNGUTURU	उंगुटुरू	\N	t
5143	28	749	5143	VATSAVAI	वत्सवई	\N	t
5144	28	749	5144	VEERULLAPADU	वीरुल्लापाडु	\N	t
5145	28	749	5145	VIJAYAWADA RURAL	विजयवाड़ा ग्रामीण	\N	t
5146	28	749	5146	VIJAYAWADA URBAN	विजयवाड़ा शहरी	\N	t
5147	28	749	5147	VISSANNAPET	विसन्नापेट	\N	t
5148	28	510	5148	VUYYURU	वुय्युरु	\N	t
5149	28	511	5149	ADONI	अदोनी	\N	t
5150	28	755	5150	ALLAGADDA	अल्लागड्डा	\N	t
5151	28	511	5151	ALUR	ALUR	\N	t
5152	28	511	5152	ASPARI	ASPARI	\N	t
5153	28	755	5153	ATMAKUR	आत्माकुर	\N	t
5154	28	755	5154	BANAGANAPALLE	बनगानपल्ले	\N	t
5155	28	755	5155	BANDI ATMAKUR	बंदी आत्माकुर	\N	t
5156	28	755	5156	BETHAMCHERLA	बेथमचेरला	\N	t
5157	28	511	5157	C.BELAGAL	सी.बेलागल	\N	t
5158	28	755	5158	CHAGALAMARRI	चागलामारि	\N	t
5159	28	511	5159	CHIPPAGIRI	छिपागिरी	\N	t
5160	28	511	5160	DEVANAKONDA	देवनकोंडा	\N	t
5161	28	755	5161	DHONE ALIAS DRONACHALAM	धोने उर्फ	\N	t
5162	28	755	5162	DORNIPADU	दोर्निपाडु	\N	t
5163	28	755	5163	GADIVEMULA	गदिवेमुला	\N	t
5164	28	511	5164	GONEGANDLA	गोनेगंडला	\N	t
5165	28	755	5165	GOSPADU	गोस्पाडु	\N	t
5166	28	511	5166	GUDUR	गुडूर	\N	t
5167	28	511	5167	HALAHARVI	हलाहरवी	\N	t
5168	28	511	5168	HOLAGUNDA	होलागुंडा	\N	t
5169	28	755	5169	JUPADU BUNGALOW	जुपाडू बंगला	\N	t
5170	28	511	5170	KALLUR	कल्लूर	\N	t
5171	28	511	5171	KODUMUR	कोडुमुर	\N	t
5172	28	755	5172	KOILAKUNTLA	कोइलाकुंटला	\N	t
5173	28	755	5173	KOLIMIGUNDLA	कोलिमीगुंडला	\N	t
5174	28	511	5174	KOSIGI	कोसिगी	\N	t
5175	28	755	5175	KOTHAPALLE	कोठापल्ले	\N	t
5176	28	511	5176	KOWTHALAM	कोथलम	\N	t
5177	28	511	5177	KRISHNAGIRI	कृष्णागिरी	\N	t
5178	28	511	5178	KURNOOL	कुरनूल	\N	t
5179	28	511	5179	MADDIKERA (EAST)	मद्दिकेरा (पूर्व)	\N	t
5180	28	755	5180	MAHANANDI	महानंदी	\N	t
5181	28	511	5181	MANTRALAYAM	Mantralayam	\N	t
5182	28	755	5182	MIDTHUR	मिडथुर	\N	t
5183	28	511	5183	NANDAVARAM	नंदवरम	\N	t
5184	28	755	5184	NANDIKOTKUR	नंदीकोटकुर	\N	t
5185	28	755	5185	NANDYAL	नांदयाल	\N	t
5186	28	511	5186	ORVAKAL	ओर्वाकल	\N	t
5187	28	755	5187	OWK	ठीक है	\N	t
5188	28	755	5188	PAGIDYALA	पगिडयाला	\N	t
5189	28	755	5189	PAMULAPADU	पामुलापाडु	\N	t
5190	28	755	5190	PANYAM	पन्यम	\N	t
5191	28	511	5191	PATTIKONDA	पट्टीकोंडा	\N	t
5192	28	755	5192	PEAPULLY	पीपली	\N	t
5193	28	511	5193	PEDDAKADABUR	पेद्दाकदाबुर	\N	t
5194	28	755	5194	RUDRAVARAM	रुद्रावरम	\N	t
5195	28	755	5195	SANJAMALA	संजमाला	\N	t
5196	28	755	5196	SIRIVEL	सिरिवेल	\N	t
5197	28	755	5197	SRISAILAM	श्रीशैलम	\N	t
5198	28	511	5198	TUGGALI	तुग्गली	\N	t
5199	28	755	5199	UYYALAWADA	उय्यलावाडा	\N	t
5200	28	511	5200	VELDURTHI	वेल्डुर्थी	\N	t
5201	28	755	5201	VELUGODU	वेलुगोडु	\N	t
5202	28	511	5202	YEMMIGANUR	येम्मिगनूर	\N	t
5203	36	694	5203	ACHAMPETA	अचम्पेटा	అచ్చం పేట	t
5204	36	512	5204	ADDAKAL	Addakal	అడ్డాకల్	t
5205	36	695	5205	IEEJA	IEEJA	ఐజ	t
5206	36	695	5206	ALAMPUR	आलमपुर	అలంపూర్	t
5207	36	518	5207	AMANGAL	अमंगल	అమంగల్	t
5208	36	694	5208	AMRABAD	अम्राबाद	అమ్రాబాద్	t
5209	36	693	5209	ATMAKUR	आत्माकुर	ఆత్మకూర్	t
5210	36	512	5210	BALANAGAR	बालानगर	బాలానగర్	t
5211	36	694	5211	BALMOOR	बालमूर	బల్మూర్	t
5212	36	512	5212	BHOOTHPUR	भूतपुर	బూత్పూర్	t
5213	36	694	5213	BIJINAPALLE	बिजिनापल्ले	బిజినేపల్లి	t
5214	36	698	5214	BOMRASPETA	बोमरसपेटा	బోంరాస్ పేట్	t
5215	36	512	5215	CHINNACHINTAKUNTA	चिन्नाचिंतकुंटा	చిన్నచింతకుంట	t
5216	36	721	5216	DAMARAGIDDA	दमरागिड्डा	దామర్ గిద్ద	t
5217	36	512	5217	DEVARAKADARA	देवराकादरा	దేవరకద్ర	t
5218	36	721	5218	DHANWADA	धनवाड़ा	దన్వాడ	t
5219	36	695	5219	DHARUR	धारुर	ధరూర్	t
5220	36	698	5220	DOULATABAD	दौलताबाद	దౌలతాబాద్	t
5221	36	518	5221	FAROOQNAGAR	शादनगर	ఫరూఖ్ నగర్	t
5222	36	695	5222	GADWAL	गढ़वाल	గద్వాల్	t
5223	36	693	5223	GHANPUR	घनपुर	ఘనపూర్	t
5224	36	695	5224	GHATTU	घट्टू	గట్టు	t
5225	36	693	5225	GOPALPETA	गोपालपेटा	గోపాల్ పేట	t
5226	36	512	5226	HANWADA	हानवाडा	హన్వాడ	t
5227	36	695	5227	ITIKYAL	इतिक्याल	ఇటిక్యాల	t
5228	36	512	5228	JADCHERLA	Jadcherla	జడ్చర్ల	t
5229	36	694	5229	KALWAKURTHY	कलवाकुरति	కల్వకుర్తి	t
5230	36	518	5230	KESHAMPETA	केशमपेटा	కేశంపేట	t
5231	36	694	5231	KODAIR	कोडेयर	కోడేరు	t
5232	36	698	5232	KODANGAL	कोडंगल	కోడంగల్	t
5233	36	512	5233	KOILKONDA	कोइलकोंडा	కోయిల్ కోండ	t
5234	36	694	5234	KOLLAPUR	कोल्लापूर	కొల్లాపూర్	t
5235	36	518	5235	KONDURG	कोंडुर्ग	కోందుర్గు	t
5236	36	721	5236	KOSGI	कोस्गी	కోస్గి	t
5237	36	693	5237	KOTHAKOTA	कोठाकोटा	కోత్తకోట	t
5238	36	518	5238	KOTHUR	कोथुर	కోత్తూర్	t
5239	36	694	5239	LINGAL	लिंगल	లింగాల్	t
5240	36	721	5240	MADDUR	मद्दूर	మద్దూర్	t
5241	36	518	5241	MADGUL	मैडगुल	మాడ్గుల	t
5242	36	721	5242	MAGANOOR	मगनूर	మాగనూరు	t
5243	36	512	5243	MAHBUBNAGAR RURAL	महबुबनगर ग्रामीण	మహబూబ్ నగర్ (రూరల్)	t
5244	36	721	5244	MAKTHAL	मकथल	మఖ్తల్	t
5245	36	695	5245	MALDAKAL	मालदाकल	మల్దాకల్	t
5246	36	695	5246	MANOPADU	मनोपाडु	మానోపాడు	t
5247	36	512	5247	MIDJIL	मिडजिल	మిడ్జిల్	t
5248	36	694	5248	NAGARKURNOOL	नगरकुरनूल	నాగర్ కర్నూల్	t
5249	36	721	5249	NARAYANPET	नारायणपेट	నారయణ పేట్	t
5250	36	721	5250	NARVA	नार्वा	నర్వ	t
5251	36	512	5251	NAWABPET	नवाबपेट	నవాబ్ పేట	t
5252	36	693	5252	PANGAL	पांगल	పన్ గల్	t
5253	36	693	5253	PEBBAIR	पेबैर	పెబ్బెర్	t
5254	36	694	5254	PEDDAKOTHAPALLE	पेद्दाकोथपल्ले	పెద్దకొత్తపల్లి	t
5255	36	693	5255	PEDDAMANDADI	पेद्दामंदाडी	పెద్ద మందడి	t
5256	36	694	5256	TADOOR	तदूर	తాడూరు	t
5257	36	518	5257	TALAKONDAPALLE	तालकोंडापल्ले	తలకోండపల్లి	t
5258	36	694	5258	TELKAPALLE	तेलकापल्ले	తెల్కపల్లి	t
5259	36	694	5259	THIMMAJIPETA	थिम्माजिपेटा	తిమ్మాజీపేట్	t
5260	36	694	5260	UPPUNUNTHALA	उप्पुनथला	ఉప్పునూతల	t
5261	36	721	5261	UTKOOR	उटकूर	ఉట్కురు	t
5262	36	694	5262	VANGOOR	वंगूर	వంగూరు	t
5263	36	693	5263	WEEPANGANDLA	Weepangandla	వీపన్ గండ్ల	t
5264	36	694	5264	VELDANDA	वेलडांडा	వేల్దండ	t
5265	36	695	5265	WADDEPALLE	वाडेपल्ले	వడ్డెపల్లి	t
5266	36	693	5266	WANAPARTHY	वानापर्थी	వనపర్తి	t
5267	36	513	5267	ALLADURG	अल्लादुर्ग	అల్లాదుర్గ్	t
5268	36	691	5268	ANDOLE	एन्डोल	ఆందోల్	t
5269	36	513	5269	CHEGUNTA	चेगुंटा	చేగుంట	t
5270	36	692	5270	CHINNAKODUR	चिन्नकोदुर	చిన్నకోడూర్	t
5271	36	692	5271	DOULTABAD	दौलताबाद	దౌల్తాబాద్	t
5272	36	692	5272	DUBBAK	डबक	దుబ్బాక	t
5273	36	692	5273	GAJWEL	गजवेल	గజ్వెల్	t
5274	36	691	5274	HATHNOORA	हथनूरा	హత్నూర	t
5275	36	692	5275	JAGDEVPUR	जगदेवपुर	జగదేవ్ పూర్	t
5276	36	691	5276	JHARASANGAM	झारसंगम	ఝరాసంఘం	t
5277	36	691	5277	JINNARAM	जिन्नाराम	జిన్నారం	t
5278	36	691	5278	KALHER	काल्हेर	కల్హేర్	t
5279	36	691	5279	KANGTI	कांगती	కంగ్టి	t
5280	36	691	5280	KOHIR	कोहिर	కోహిర్	t
5281	36	692	5281	KONDAPAK	कोंडापाक	కొండపాక	t
5282	36	691	5282	KONDAPUR	कोंडापुर	కొండాపూర్	t
5283	36	513	5283	KOWDIPALLI	कौडिपल्ली	కౌడిపల్లి	t
5284	36	513	5284	KULCHARAM	कुलचरम	కుల్చారం	t
5285	36	691	5285	MANOOR	मनूर	మనూర్	t
5286	36	513	5286	MEDAK	मेडक	మెదక్	t
5287	36	692	5287	MIRDODDI	मिरदोड्डी	మిర్ దొడ్డి	t
5288	36	692	5288	MULUG	मुलुग	ములుగు	t
5289	36	691	5289	MUNIPALLY	मुनिपल्ली	మునిపల్లి	t
5290	36	692	5290	NANGANOOR	नांगनूर	నంగునూరు	t
5291	36	691	5291	NARAYANKHED	नारायणखेड	నారాయణఖేడ్	t
5292	36	513	5292	NARSAPUR	नरसापुर	నర్సాపూర్	t
5293	36	691	5293	NYALKAL	न्यालकाल	న్యాల్ కల్	t
5294	36	513	5294	PAPANNAPET	पापन्नापेट	పాపన్నపేట్	t
5295	36	691	5295	PATANCHERU	Patancheru	పటాన్ చెరు	t
5296	36	691	5296	PULKAL	पुलकल	పుల్కల్	t
5297	36	691	5297	RAIKODE	रायकोड	రాయకోడ్	t
5298	36	513	5298	RAMAYAMPET	रामायमपेट	రామాయంపేట	t
5299	36	691	5299	RAMCHANDRAPURAM	रामचन्द्रपुरम	రామచంద్రాపురం	t
5300	36	513	5300	REGODE	REGODE	రేగోడు	t
5301	36	691	5301	SADASIVPET	Sadasivpet	సదాశివపేట్	t
5302	36	691	5302	SANGAREDDY	संगारेड्डी	సంగారెడ్డి	t
5303	36	513	5303	SHANKARAMPET[A]	शंकरमपेट[ए]	శంకరంపేట్ (ఎ)	t
5304	36	513	5304	SHANKARAMPET[R]	शंकरमपेट[आर]	శంకరంపేట(ఆర్)	t
5305	36	513	5305	SHIVAMPET	शिवमपेट	శివంపేట్	t
5306	36	692	5306	SIDDIPET RURAL	सिद्दीपेट ग्रामीण	సిద్దిపేట (రూరల్)	t
5307	36	513	5307	TEKMAL	टेकमल	టేక్మాల్	t
5308	36	692	5308	THOGUTA	थोगुटा	తొగుట	t
5309	36	513	5309	TUPRAN	टुप्रान	తూప్రాన్	t
5310	36	692	5310	WARGAL	वारगल	వర్గల్	t
5311	36	513	5311	YELDURTHY	येल्दुरथी	ఎల్దుర్తి	t
5312	36	691	5312	ZAHIRABAD	जहीराबाद	జహీరాబాద్	t
5313	36	697	5313	ALAIR	अलायर	ఆలేరు	t
5314	36	514	5314	ANUMULA	अनुमुला	అనుముల	t
5315	36	697	5315	ATMAKUR(M)	अत्माकुर(एम)	ఆత్మకూరు (M)	t
5316	36	696	5316	ATMAKUR(S)	अत्माकुर(एस)	ఆత్మకూరు (S)	t
5317	36	697	5317	Bhongir	भोंगीर	భువనగిరి	t
5318	36	697	5318	BIBINAGAR	बीबीनगर	బీబినగర్	t
5319	36	697	5319	BOMMALA RAMARAM	बोम्मला रामाराम	బొమ్మలరామారం	t
5320	36	514	5320	CHANDAMPET	चांदमपेट	చందంపేట	t
5321	36	514	5321	CHANDUR	चांदूर	చందూర్	t
5322	36	696	5322	CHILKUR	चिलकुर	చిలుకూరు	t
5397	28	515	5397	MARRIPADU	मर्रिपाडु	\N	t
5323	36	514	5323	CHINTHA PALLY	चिंता पल्ली	చింతపల్లి	t
5324	36	514	5324	CHITYALA	चिटियाला	చిట్యాల	t
5325	36	696	5325	CHIVVEMLA	चिव्वेमला	చివ్వేంల	t
5326	36	697	5326	CHOUTUPPAL	चौटुप्पल	చౌట్టుప్పల్	t
5327	36	514	5327	DAMERACHERLA	डेमरेचेरला	దామెరచర్ల	t
5328	36	514	5328	DEVARAKONDA	देवरकोंडा	దేవరకొండ	t
5329	36	696	5329	GARIDE PALLY	गरिदे पल्ली	గరిడేపల్లి	t
5330	36	697	5330	GUNDALA	गुंडाला	గుండాల	t
5331	36	514	5331	GUNDLAPALLY (DINDI)	गुंडलापल्ली (दिंडी)	గుండ్లపల్లి	t
5332	36	514	5332	GURRAMPODE	गुर्रमपोडे	గుర్రంపూడ్	t
5333	36	696	5333	HUZURNAGAR	हुजूरनगर	హుజుర్ నగర్	t
5413	28	515	5413	VARIKUNTAPADU	वारिकुंटापाडु	\N	t
5334	36	696	5334	JAJI REDDI GUDEM (ARVAPALLY)	जजी रेड्डी गुडेम (अरवापल्ली)	జాజిరెడ్డిగూడెం	t
5335	36	514	5335	KANAGAL	कनागल	కనగల్	t
5336	36	514	5336	KATTANGOOR	कट्टनगूर	కట్టంగూర్	t
5337	36	514	5337	KETHE PALLY	केथे पल्ली	కేతేపల్లి	t
5338	36	696	5338	KODAD	कोडाद	కోదాడ్	t
5339	36	697	5339	THURKAPALLY	थुरकापल्ली	తుర్కపల్లి	t
5340	36	514	5340	MARRIGUDA	मैरीगुडा	మర్రిగూడ	t
5341	36	696	5341	MATTAM PALLY	मैटम पल्ली	మట్టంపల్లి	t
5342	36	696	5342	MELLA CHERVU	मेला चेरवु	మేళ్ళచెరువు	t
5343	36	514	5343	MIRYALAGUDA	मिर्यालागुदा	మిర్యాలగూడ	t
5344	36	696	5344	MOTHEY	मोथी	మోతె	t
5345	36	697	5345	MOTHKUR	मोथकुर	మోతుకూరు	t
5346	36	696	5346	MUNAGALA	मुनागला	మునగాల	t
5347	36	514	5347	MUNUGODE	मुनुगोडे	మునుగోడు	t
5348	36	696	5348	NADIGUDEM	नादिगुडेम	నడిగూడెం	t
5349	36	514	5349	NAKREKAL	नकरेकल	నకిరేకల్	t
5350	36	514	5350	NALGONDA	नलगोंडा	నల్లగొండ	t
5351	36	514	5351	NAMPALLY	नामपल्ली	నాంపల్లి	t
5352	36	697	5352	NARAYANAPUR	नारायणपुर	నారాయణపూర్	t
5353	36	514	5353	NARKETPALLY	नरकटपल्ली	నార్కెట్ పల్లి	t
5354	36	696	5354	NEREDUCHERLA	नेरेडुचेरला	నేరేడ్ చర్ల	t
5355	36	514	5355	NIDAMANOOR	निदामनूर	నిడమనూరు	t
5356	36	696	5356	NUTHANKAL	नथांकल	నూతనకల్లు	t
5357	36	514	5357	PEDDA ADISERLAPALLY	पेद्दा अदिसरलापल्ली	పెద్ద అడిశర్లపల్లి	t
5358	36	514	5358	PEDDAVOORA	पेद्दावूरा	పెద్దవూర	t
5359	36	696	5359	PENPAHAD	पेनपहाड़	పెన్ పహాడ్	t
5360	36	697	5360	B.POCHAMPALLY	बी.पोचमपल्ली	బి.పోచంపల్లి	t
5361	36	697	5361	RAJAPET	राजापेट	రాజాపేట	t
5362	36	697	5362	RAMANNAPETA	रमन्नापेटा	రామన్నపేట	t
5363	36	514	5363	SHALI GOURARAM	शाली गौराराम	శాలిగౌరారం	t
5364	36	696	5364	SURYAPET	सूर्यापेट	సూర్యాపేట	t
5365	36	514	5365	THIPPARTHI	थिप्पार्थी	తిప్పర్తి	t
5366	36	696	5366	THIRUMALAGIRI	तिरुमलागिरि	తిరుమలగిరి	t
5367	36	514	5367	TRIPURARAM	त्रिपुराम्	త్రిపురారం	t
5368	36	696	5368	THUNGATHURTHI	थुंगथुर्थी	తుంగతుర్తి	t
5369	36	697	5369	VALIGONDA	वैलीगोंडा	వలిగొండ	t
5370	36	514	5370	VEMULA PALLY	वेमुला पल्ली	వేములపల్లి	t
5371	36	697	5371	YADAGIRIGUTTA	यादगिरिगुट्टा	యాదగిరి గుట్ట	t
5372	28	515	5372	ALLUR	ALLUR	\N	t
5373	28	515	5373	ANANTHASAGARAM	अनंतसागरम	\N	t
5374	28	515	5374	ANUMASAMUDRAMPETA	अनुमासमुद्रमपेटा	\N	t
5375	28	515	5375	ATMAKUR	आत्माकुर	\N	t
5376	28	752	5376	BALAYAPALLE	बलायपल्ले	\N	t
5377	28	515	5377	BOGOLE	बोगोल	\N	t
5378	28	515	5378	BUTCHIREDDIPALEM	कसाईरेड्डीपालेम	\N	t
5379	28	515	5379	CHEJERLA	चेजेर्ला	\N	t
5380	28	752	5380	CHILLAKUR	चिल्लाकुर	\N	t
5381	28	752	5381	CHITTAMUR	चित्तूर	\N	t
5382	28	515	5382	DAGADARTHI	दगादरथी	\N	t
5383	28	752	5383	DAKKILI	दक्किली	\N	t
5384	28	752	5384	DORAVARISATRAM	दोरावरिसत्रम	\N	t
5385	28	515	5385	DUTTALUR	दत्तलूर	\N	t
5386	28	752	5386	GUDUR	गुडूर	\N	t
5387	28	515	5387	INDUKURPET	इंदुकुरपेट	\N	t
5388	28	515	5388	JALADANKI	जलाडंकी	\N	t
5389	28	515	5389	KALIGIRI	कालीगिरी	\N	t
5390	28	515	5390	KALUVOYA	कलुवोया	\N	t
5391	28	515	5391	KAVALI	कवाली	\N	t
5392	28	515	5392	KODAVALUR	कोडावलूर	\N	t
5393	28	515	5393	KONDAPURAM	कोंडापुरम	\N	t
5394	28	752	5394	KOTA	कोटा	\N	t
5395	28	515	5395	KOVUR	कोवूर	\N	t
5396	28	515	5396	MANUBOLU	मनुबोलू	\N	t
5398	28	515	5398	MUTHUKUR	मुथुकुर	\N	t
5399	28	752	5399	NAIDUPETA	नायडूपेटा	\N	t
5400	28	515	5400	NELLORE RURAL	नेल्लोर ग्रामीण	\N	t
5401	28	752	5401	OZILI	ओज़िली	\N	t
5402	28	752	5402	PELLAKUR	पेल्लाकुर	\N	t
5403	28	515	5403	PODALAKUR	पोडालाकुर	\N	t
5404	28	515	5404	RAPUR	RAPUR	\N	t
5405	28	515	5405	SANGAM	संगम	\N	t
5406	28	515	5406	SEETHARAMAPURAM	सीतरामपुरम	\N	t
5407	28	752	5407	SULLURPETA	सुल्लुरपेटा	\N	t
5408	28	515	5408	SYDAPURAM	सैयदापुरम	\N	t
5409	28	752	5409	TADA	टाडा	\N	t
5410	28	515	5410	THOTAPALLIGUDUR	Thotapalligudur	\N	t
5411	28	515	5411	UDAYAGIRI	उदयगिरि	\N	t
5412	28	752	5412	VAKADU	वकादु	\N	t
5414	28	515	5414	VENKATACHALAM	वेंकटचलम	\N	t
5415	28	752	5415	VENKATAGIRI	वेंकटगिरी	\N	t
5416	28	515	5416	VIDAVALUR	विदावलूर	\N	t
5417	28	515	5417	VINJAMUR	विंजमुर	\N	t
5418	36	516	5418	ARMUR	कवच	ఆర్మూర్	t
5419	36	516	5419	BALKONDA	बालकोंडा	బాల్కోండ	t
5420	36	685	5420	BANSWADA	बांसवाड़ा	బాన్సువాడ	t
5421	36	516	5421	BHEEMGAL	भीमगल	భీంగల్	t
5422	36	685	5422	BHIKNUR	भिकनूर	బిక్నూర్	t
5423	36	685	5423	BICHKUNDA	बिछकुंडा	బిచ్కుంద	t
5424	36	685	5424	BIRKOOR	बिरकूर	బీర్కూర్	t
5425	36	516	5425	BODHAN	बोधन	బోధన్	t
5426	36	516	5426	DHARPALLE	धारपल्ली	ధర్ పల్లి	t
5427	36	516	5427	DICHPALLE	डिचपैले	డిచ్ పల్లి	t
5428	36	685	5428	DOMAKONDA	डोमकोंडा	దోమకొండ	t
5429	36	685	5429	GANDHARI	गांधारी	గాందారి	t
5430	36	516	5430	JAKRANPALLE	जक्रानपल्ले	జక్రాన్ పల్లి	t
5431	36	685	5431	JUKKAL	जुक्कल	జుక్కల్	t
5432	36	685	5432	KAMAREDDY	कामारेड्डी	కామారెడ్డి	t
5433	36	516	5433	KAMMARAPALLE	कम्मारापल्ली	కమ్మర్ పల్లి	t
5434	36	516	5434	KOTGIRI	कोटगिरि	కోటగిరి	t
5435	36	685	5435	LINGAMPET	लिंगमपेट	లింగంపేట్	t
5436	36	685	5436	MACHAREDDY	मैकरेड्डी	మాచారెడ్డి	t
5437	36	685	5437	MADNUR	मदनूर	మద్నూర్	t
5438	36	516	5438	MAKLOOR	मकलूर	మక్లూర్	t
5439	36	516	5439	MORTAD	मोर्ताड	మోర్తాడ్	t
5440	36	685	5440	NAGIREDDYPET	नागिरेड्डीपेट	నాగిరెడ్డిపెట్	t
5441	36	516	5441	NANDIPET	नंदीपेट	నందిపేట్	t
5442	36	516	5442	NAVIPET	नाविपेट	నవీపేట్	t
5443	36	516	5443	NIZAMABAD RURAL	निज़ामाबाद ग्रामीण	నిజామాబాదు రూరల్	t
5444	36	685	5444	NIZAMSAGAR	निज़ामसागर	నిజాంసాగర్	t
5445	36	685	5445	PITLAM	पीतलम	పిట్లం	t
5446	36	516	5446	RENJAL	रेन्जाल	రేంజల్	t
5447	36	685	5447	SADASIVANAGAR	सदाशिवनगर	సదాశివ్ నగర్	t
5448	36	516	5448	SIRKONDA	सिरकोंडा	సిరికోండ	t
5449	36	685	5449	TADWAI	ताड़वई	తాడ్వాయి	t
5450	36	516	5450	VARNI	वर्णी	వర్ని	t
5451	36	516	5451	VELPUR	वेलपुर	వేల్పూర్	t
5452	36	516	5452	YEDAPALLE	येडापल्ले	ఎడపల్లి	t
5453	36	685	5453	YELLAREDDY	येल्लारेड्डी	ఎల్లారెడ్డి	t
5454	28	750	5454	ADDANKI	Addanki	\N	t
5455	28	517	5455	ARDHAVEEDU	अर्धविदु	\N	t
5456	28	750	5456	BALLIKURAVA	बल्लीकुरवा	\N	t
5457	28	517	5457	BESTAVARIPETA	बेस्टवेरिपेटा	\N	t
5458	28	517	5458	CHANDRA SEKHARA PURAM	चन्द्र शेखर पुरम	\N	t
5459	28	517	5459	CHIMAKURTHI	चिमाकुर्थी	\N	t
5460	28	750	5460	CHINAGANJAM	चिनगंजम	\N	t
5461	28	750	5461	CHIRALA	चिराला	\N	t
5462	28	517	5462	CUMBUM	कम्बम	\N	t
5463	28	517	5463	DARSI	दरसी	\N	t
5464	28	517	5464	DONAKONDA	डोनाकोंडा	\N	t
5465	28	517	5465	DORNALA	डोरनाला	\N	t
5466	28	517	5466	GIDDALURU	गिद्दलुरू	\N	t
5467	28	515	5467	GUDLURU	गुडलुरू	\N	t
5468	28	517	5468	HANUMANTHUNI PADU	हनुमंथुनि पाडु	\N	t
5469	28	750	5469	INKOLLU	इंकोलू	\N	t
5470	28	750	5470	JANAKAVARAM PONGULURU	जनकवरम पोंगुलुरु	\N	t
5471	28	515	5471	KANDUKUR	कन्दुकुर	\N	t
5472	28	517	5472	KANIGIRI	कनिगिरि	\N	t
5473	28	750	5473	KARAMCHEDU	कारम्चेडू	\N	t
5474	28	517	5474	KOMAROLU	कोमारोलू	\N	t
5475	28	517	5475	KONAKANAMITTLA	कोनकानामित्तला	\N	t
5476	28	517	5476	KONDAPI	कोंडापी	\N	t
5477	28	750	5477	KORISAPADU	कोरीसापाडु	\N	t
5478	28	517	5478	KOTHA PATNAM	कोठापट्नम	\N	t
5479	28	517	5479	KURICHEDU	कुरिचेदु	\N	t
5480	28	515	5480	LINGASAMUDRAM	लिंगसमुद्रम	\N	t
5481	28	517	5481	MADDIPADU	मद्दीपाडु	\N	t
5482	28	517	5482	MARKAPUR	मरकापुर	\N	t
5483	28	517	5483	MARRIPUDI	मर्रिपुडी	\N	t
5484	28	750	5484	MARTUR	मार्टुर	\N	t
5485	28	517	5485	MUNDLAMURU	मुंडलामुरु	\N	t
5486	28	517	5486	NAGULUPPALA PADU	नागुलुप्पला पाडु	\N	t
5487	28	517	5487	ONGOLE	ओंगोल	\N	t
5488	28	517	5488	PAMUR	पामूर	\N	t
5489	28	750	5489	PARCHUR	परचुर	\N	t
5490	28	517	5490	PEDA ARAVEEDU	पेडा अरविदु	\N	t
5491	28	517	5491	PEDACHERLO PALLE	पेडाचेरलो पाले	\N	t
5492	28	517	5492	PODILI	पोडिली	\N	t
5493	28	517	5493	PONNALURU	पोन्नलुरू	\N	t
5494	28	517	5494	PULLALACHERUVU	पुलालाचेरुवु	\N	t
5495	28	517	5495	RACHERLA	राचेरला	\N	t
5496	28	750	5496	SANTHAMAGULURU	संथामागुलुरु	\N	t
5497	28	517	5497	SANTHANUTHALA PADU	संथनुथला पाडु	\N	t
5498	28	517	5498	SINGARAYAKONDA	सिंगरायकोंडा	\N	t
5499	28	517	5499	TANGUTUR	तंगुतुर	\N	t
5500	28	517	5500	TARLUPADU	तारलुपाडु	\N	t
5501	28	517	5501	TALLUR	तल्लूर	\N	t
5502	28	517	5502	TRIPURANTHAKAM	त्रिपुरान्थम	\N	t
5503	28	515	5503	ULAVAPADU	उलवापाडु	\N	t
5504	28	517	5504	VELIGANDLA	वेलिगंडला	\N	t
5505	28	750	5505	VETAPALEM	वेतापलेम	\N	t
5506	28	515	5506	VOLETIVARI PALEM	वोलेटिवारी पालेम	\N	t
5507	28	750	5507	YDDANA PUDI	यद्दना पुडी	\N	t
5508	28	517	5508	YERRAGONDAPALEM	येरागोंडापलेम	\N	t
5509	28	517	5509	ZARUGUMILLI	ज़रुगुमिली	\N	t
5510	36	698	5510	BANTWARAM	बंटवाराम	బంట్వారం	t
5511	36	698	5511	BASHEERABAD	बशीराबाद	బషీరాబాద్	t
5512	36	518	5512	CHEVELLA	शेवेल्ला	చేవెళ్ళ	t
5513	36	698	5513	DHARUR	धारुर	ధరూర్	t
5514	36	698	5514	DOMA	डोमा	దోమ	t
5515	36	512	5515	GANDEED	गांडीड	గండీడ్	t
5516	36	700	5516	GHATKESAR	Ghatkesar	ఘట్కేసర్	t
5517	36	518	5517	HAYATHNAGAR	हयातनगर	హయత్ నగర్	t
5518	36	518	5518	IBRAHIMPATNAM	इब्राहिमपत्तनम	ఇబ్రహీంపట్నం	t
5519	36	518	5519	KANDUKUR	कन्दुकुर	కందుకూరు	t
5520	36	700	5520	KEESARA	कीसरा	కీసర	t
5521	36	698	5521	KULKACHARLA	कुलकचर्ला	కుల్కచర్ల	t
5522	36	518	5522	MAHESHWARAM	महेश्वरम	మహేశ్వరం	t
5523	36	518	5523	MANCHAL	मनचल	మంచాల్	t
5524	36	698	5524	MARPALLY	मार्पल्ली	మర్పల్లి	t
5525	36	700	5525	MEDCHAL	मेडचाल	మేడ్చల్	t
5526	36	518	5526	MOINABAD	मोइनाबाद	మోయినా బాద్	t
5527	36	698	5527	MOMINPET	मोमिनपेट	మోమిన్ పేట్	t
5528	36	698	5528	NAWABPET	नवाबपेट	నవాబ్ పేట్	t
5529	36	698	5529	PARGI	पारगी	పరిగి	t
5530	36	698	5530	PEDDEMUL	पेडेमुल	పెద్దముల్	t
5531	36	698	5531	PUDUR	पुदुर	పూడూర్	t
5532	36	700	5532	QUTHBULLAPUR	कुथबुल्लापुर	ఖుతుబుల్లాపూర్	t
5533	36	518	5533	RAJENDRANAGAR	राजेंद्रनगर	రాజేంద్ర నగర్	t
5534	36	518	5534	SAROORNAGAR	सरूरनगर	సరూర్ నగర్	t
5535	36	518	5535	SHABAD	शबद	షాబాద్	t
5536	36	700	5536	SHAMIRPET	शमिर्पेट	షామీర్ పేట్	t
5537	36	518	5537	SHAMSHABAD	शमशाबाद	శంషాబాద్	t
5538	36	518	5538	SHANKARPALLY	शंकरपल्ली	శంకర్ పల్లి	t
5539	36	698	5539	TANDUR	तंदूर	తాండూర్	t
5540	36	698	5540	VIKARABAD	विकाराबाद	వికారాబాద్	t
5541	36	518	5541	YACHARAM	याचाराम	యాచారం	t
5542	36	698	5542	YALAL	यालाल	యాలాల్	t
5543	28	519	5543	AMADALAVALASA	अमुदलवलासा	\N	t
5544	28	743	5544	BHAMINI	भामिनी	\N	t
5545	28	519	5545	BURJA	बुर्जा	\N	t
5546	28	519	5546	ETCHERLA	ETCHERLA	\N	t
5547	28	519	5547	GANGUVARISIGADAM	गंगुवारिसिगदम	\N	t
5548	28	519	5548	GARA	गारा	\N	t
5549	28	519	5549	HIRAMANDALAM	हीरमंडलम	\N	t
5550	28	519	5550	ICHAPURAM	इच्छापुरम	\N	t
5551	28	519	5551	JALUMURU	जालुमुरू	\N	t
5552	28	519	5552	KANCHILI	कांचिली	\N	t
5553	28	519	5553	KAVITI	कविता	\N	t
5554	28	519	5554	KOTABOMMILI	कोटाबोम्मिली	\N	t
5555	28	519	5555	KOTTURU	कोट्टूरू	\N	t
5556	28	519	5556	L.N PETA	एल.एन पेटा	\N	t
5557	28	519	5557	LAVERU	लावेरू	\N	t
5558	28	519	5558	MANDASA	मंदासा	\N	t
5559	28	519	5559	MELIAPUTTI	मेलियापुट्टी	\N	t
5560	28	519	5560	NANDIGAM	नंदीगाम	\N	t
5561	28	519	5561	NARASANNAPETA	नरसन्नापेटा	\N	t
5562	28	743	5562	PALAKONDA	पालकोंडा	\N	t
5563	28	519	5563	PALASA	पलासा	\N	t
5564	28	519	5564	PATHAPATNAM	Pathapatnam	\N	t
5565	28	519	5565	POLAKI	पोलाकी	\N	t
5566	28	519	5566	PONDURU	पांडुरु	\N	t
5567	28	521	5567	RAJAM	राजम	\N	t
5568	28	519	5568	RANASTALAM	रणस्तलम	\N	t
5569	28	521	5569	REGIDI AMADALAVALASA	रेजीडी अमादलवलासा	\N	t
5570	28	519	5570	SANTHABOMMALI	संथाबोम्मली	\N	t
5571	28	521	5571	SANTHAKAVATI	सांथाकवटी	\N	t
5572	28	519	5572	SARAVAKOTA	सारावाकोटा	\N	t
5573	28	519	5573	SARUBUJJILI	सरुबुज्जिली	\N	t
5574	28	743	5574	SEETHAMPETA	सीथमपेटा	\N	t
5575	28	519	5575	SOMPETA	सोम्पेता	\N	t
5576	28	519	5576	SRIKAKULAM	श्रीकाकुलम	\N	t
5577	28	519	5577	TEKKALI	तेक्कली	\N	t
5578	28	519	5578	VAJRAPUKOTTURU	वज्रपुकोटुरु	\N	t
5579	28	521	5579	VANGARA	वंगारा	\N	t
5580	28	743	5580	VEERAGHATTAM	वीरघट्टम	\N	t
5581	28	744	5581	ACHUTAPURAM	Atchutapuram	\N	t
5582	28	744	5582	ANAKAPALLE	अनकापल्ली	\N	t
5583	28	520	5583	ANANDAPURAM	Anandapuram	\N	t
5584	28	745	5584	ANANTHAGIRI	Ananthagiri	\N	t
5585	28	745	5585	ARAKU VALLEY	अराकू घाटी	\N	t
5586	28	520	5586	BHEEMUNIPATNAM	भीमुनिपट्नम	\N	t
5587	28	744	5587	BUTCHAYYAPETA	बुचय्यापेटा	\N	t
5588	28	744	5588	CHEEDIKADA	चीडिकाडा	\N	t
5589	28	745	5589	CHINTAPALLE	चिंतापल्ले	\N	t
5590	28	744	5590	CHODAVARAM	चोदावरम	\N	t
5591	28	744	5591	DEVARAPALLE	देवरापल्ली	\N	t
5592	28	745	5592	DUMBRIGUDA	डुम्ब्रीगुडा	\N	t
5593	28	745	5593	G.MADUGULA	जी.मदुगुला	\N	t
5594	28	520	5594	GAJUWAKA	गजुवाका	\N	t
5595	28	744	5595	GOLUGONDA	गोलुगोंडा	\N	t
5596	28	745	5596	GUDEM KOTHA VEEDHI	गुडेम कोठा विधि	\N	t
5597	28	745	5597	HUKUMPETA	हुकुमपेटा	\N	t
5598	28	744	5598	K.KOTAPADU	के.कोटपाडु	\N	t
5599	28	744	5599	KASIMKOTA	कासिमकोटा	\N	t
5600	28	744	5600	KOTAURATLA	कोटौराटला	\N	t
5601	28	745	5601	KOYYURU	कोय्युरू	\N	t
5602	28	744	5602	MADUGULA	मदुगुला	\N	t
5603	28	744	5603	MAKAVARAPALEM	मकावरपालेम	\N	t
5604	28	744	5604	MUNAGAPAKA	मुनागापाका	\N	t
5605	28	745	5605	MUNCHINGI PUTTU	मुन्चिंगी पुट्टू	\N	t
5606	28	744	5606	NAKKAPALLE	नक्कापल्ले	\N	t
5607	28	744	5607	NARSIPATNAM	Narsipatnam	\N	t
5608	28	744	5608	NATHAVARAM	नाथावरम	\N	t
5609	28	745	5609	PADERU	पडेरू	\N	t
5610	28	520	5610	PADMANABHAM	Padmanabham	\N	t
5611	28	744	5611	PARAVADA	परावदा	\N	t
5612	28	744	5612	PAYAKARAOPETA	Payakaraopeta	\N	t
5613	28	745	5613	PEDA BAYALU	पेडा बयालू	\N	t
5614	28	520	5614	PEDAGANTYADA	पेदागन्त्यदा	\N	t
5615	28	520	5615	PENDURTHI	पेंडुर्थी	\N	t
5616	28	744	5616	RAMBILLI	रामबिल्ली	\N	t
5617	28	744	5617	RAVIKAMATHAM	रविकमथम	\N	t
5618	28	744	5618	ROLUGUNTA	रोलुगुंटा	\N	t
5619	28	744	5619	S.RAYAVARAM	एस.रायवरम	\N	t
5620	28	744	5620	SABBAVARAM	सब्बावरम	\N	t
5621	28	520	5621	VISAKHAPATNAM(RURAL)	विशाखापत्तनम (ग्रामीण)	\N	t
5622	28	744	5622	YELAMANCHILI	येलमंचिली	\N	t
5623	28	521	5623	BADANGI	बदंगी	\N	t
5624	28	743	5624	BALIJIPETA	बालिजिपेटा	\N	t
5625	28	521	5625	BHOGHAPURAM	भोगापुरम	\N	t
5626	28	521	5626	BOBBILI	बोब्बिली	\N	t
5627	28	521	5627	BONDAPALLE	बॉन्डापल्ले	\N	t
5628	28	521	5628	CHEEPURUPALLE	चीपुरपल्ले	\N	t
5629	28	521	5629	DATTIRAJERU	दत्तिरजेरू	\N	t
5630	28	521	5630	DENKADA	डेनकाडा	\N	t
5631	28	521	5631	GAJAPATHINAGARAM	गजपतिनगरम	\N	t
5632	28	521	5632	GANTYADA	गंटयाडा	\N	t
5633	28	521	5633	GARIVIDI	गरिविदि	\N	t
5634	28	743	5634	GARUGUBILLI	गरुगुबिली	\N	t
5635	28	743	5635	GUMMALAKSHMIPURAM	गुम्मालक्ष्मीपुरम	\N	t
5636	28	521	5636	GURLA	गुरला	\N	t
5637	28	521	5637	JAMI	जामी	\N	t
5638	28	743	5638	JIYYAMMAVALASA	जियाम्मावलासा	\N	t
5639	28	743	5639	KOMARADA	कोमरदा	\N	t
5640	28	521	5640	KOTHAVALASA	कोठावलसा	\N	t
5641	28	743	5641	KURUPAM	कुरुपम	\N	t
5642	28	521	5642	LAKKAVARAPUKOTA	लक्कवारापुकोटा	\N	t
5643	28	743	5643	MAKKUVA	मक्कुवा	\N	t
5644	28	521	5644	MENTADA	मेंटाडा	\N	t
5645	28	521	5645	MERAKAMUDIDAM	मेराकामुदिदाम	\N	t
5646	28	521	5646	NELLIMARLA	नेल्लीमर्ला	\N	t
5647	28	743	5647	PACHIPENTA	पचीपेंटा	\N	t
5648	28	743	5648	PARVATHIPURAM	पार्वतीपुरम	\N	t
5649	28	521	5649	PUSAPATIREGA	पुसापतिरेगा	\N	t
5650	28	521	5650	RAMABHADRAPURAM	रामभद्रपुरम	\N	t
5651	28	743	5651	SALUR	सलूर	\N	t
7437	8	97	7437	BASWA	बसवा	\N	t
5652	28	743	5652	SEETHANAGARAM	सीतानगरम	\N	t
5653	28	521	5653	SRUNGAVARAPUKOTA	श्रुंगावरपुकोटा	\N	t
5654	28	521	5654	THERLAM	थेरलम	\N	t
5655	28	521	5655	VEPADA	वेपाडा	\N	t
5656	28	521	5656	VIZIANAGARAM	विजयनगरम	\N	t
5657	36	686	5657	ATMAKUR	आत्माकुर	ఆత్మాకూర్	t
5658	36	689	5658	BACHANNAPETA	बचन्नापेटा	బచ్చన్న పేట	t
5659	36	687	5659	BHUPALPALLE	भूपालपल्ली	భూపాల పల్లి	t
5660	36	522	5660	CHENNARAOPET	चेन्नराओपेट	చెన్నారావుపేట	t
5661	36	692	5661	CHERIYAL	चेरियाल	చేర్యాల	t
5662	36	687	5662	CHITYAL	चित्याल	చిట్యాల	t
5663	36	689	5663	DEVARUPPULA	देवरुप्पुला	దేవరుప్పుల	t
5664	36	686	5664	DHARMASAGAR	धर्मसागर	ధర్మసాగర్	t
5665	36	688	5665	DORNAKAL	दोर्नाकल	డోర్నకల్	t
5666	36	522	5666	DUGGONDI	डुगगोंडी	దుగ్గొండి	t
5667	36	720	5667	ETURNAGARAM	इटुनगरम	ఏటూర్ నాగారం	t
5668	36	522	5668	GEESUGONDA	गीसुगोंडा	గీసుగొండ	t
5669	36	687	5669	GHANAPUR (MULUG)	घनापुर (मुलुग)	ఘనపూర్ (ములుగు)	t
5670	36	689	5670	GHANPUR(STATION)	घनपुर(स्टेशन)	ఘన్ పూర్ (స్టేషన్)	t
5671	36	720	5671	GOVINDARAOPET	गोविंदरावपेट	గోవిందరావుపేట	t
5672	36	688	5672	GUDUR	गुडूर	గూడూర్	t
5673	36	686	5673	HANAMKONDA	Hanamkonda	హన్మకొండ	t
5674	36	686	5674	HASANPARTHY	हसनपर्थी	హసన్ పర్తి	t
5675	36	689	5675	JANGAON	जनगांव	జనగాం	t
5676	36	688	5676	KESAMUDRAM	केसमुद्रम	కేసముద్రం	t
5677	36	522	5677	KHANAPUR	खानपुर	ఖానాపూర్	t
5678	36	689	5678	KODAKANDLA	कोड़ाकांडला	కోడకండ్ల	t
5679	36	688	5679	KOTHAGUDEM	कोठागुडम	కొత్తగూడ	t
5680	36	688	5680	KURAVI	कुरावी	కురవి	t
5681	36	689	5681	LINGALAGHANPUR	लिंगलाघनपुर	లింగాల ఘనపూర్	t
5682	36	692	5682	MADDUR	मद्दूर	మద్దూరు	t
5683	36	688	5683	MAHBUBABAD	महबुबाबाद	మహబూబాబాద్	t
5684	36	720	5684	MANGAPET	मंगपेट	మంగపేట	t
5685	36	688	5685	MARIPEDA	मारिपेडा	మరిపెడ	t
5686	36	687	5686	MOGULLAPALLE	मोगुल्लापल्ले	మొగుళ్ళ పల్లి	t
5687	36	720	5687	MULUG	मुलुग	ములుగు	t
5688	36	522	5688	NALLA BELLI	नल्ला बेली	నల్లబెల్లి	t
5689	36	688	5689	NALLIKUDUR	नल्लीकुदुर	నెల్లికుదురు	t
5690	36	689	5690	NARMETTA	नरमेटा	నర్మెట్ట	t
5691	36	522	5691	NARSAMPET	Narsampet	నర్సంపేట	t
5692	36	688	5692	NARSIMHULAPET	नरसिम्हुलापेट	నర్సింహులపేట	t
5693	36	522	5693	NEKKONDA	नेक्कोंडा	నెక్కొండ	t
5694	36	689	5694	PALAKURTHI	पालकुर्थी	పాలకుర్తి	t
5695	36	686	5695	PARKAL	पार्कल	పర్కాల	t
5696	36	522	5696	PARVATHAGIRI	पर्वतगिरि	పర్వతగిరి	t
5697	36	689	5697	RAGHUNATHPALLE	राघुनाथपल्ले	రఘునాథ పల్లి	t
5698	36	522	5698	RAIPARTHY	रायपर्थी	రాయపర్తి	t
5699	36	687	5699	REGONDA	रेगोंडा	రేగొండ	t
5700	36	522	5700	SANGEM	संगेम	సంగెం	t
5701	36	686	5701	Shayampet	श्यामपेट	శాయంపేట్	t
5702	36	720	5702	TADVAI	ताड़वई	తాడ్వాయి (సమ్మక్క సారక్క)	t
5703	36	688	5703	THORRUR	थोरूर	తొర్రూర్	t
5704	36	720	5704	VENKATAPUR	वेंकटपुर	వెంకటాపూర్	t
5705	36	522	5705	WARDHANNA PET	वर्धन्ना पीईटी	వర్దన్నపేట	t
5706	36	689	5706	ZAFFERGADH	जफरगढ़	జాఫర్	t
5707	28	523	5707	ACHANTA	अचंता	\N	t
5708	28	523	5708	AKIVIDU	अकिविडु	\N	t
5709	28	523	5709	ATTILI	अत्तिली	\N	t
5710	28	748	5710	BHIMADOLE	भीमाडोल	\N	t
5711	28	523	5711	BHIMAVARAM	भीमावरम	\N	t
5712	28	748	5712	BUTTAYAGUDEM	बुट्टयागुडेम	\N	t
5713	28	505	5713	CHAGALLU	चागल्लु	\N	t
5714	28	748	5714	CHINTALAPUDI	चिंतालापुडी	\N	t
5715	28	748	5715	DENDULURU	डेंडुलुरु	\N	t
5716	28	505	5716	DEVARAPALLE	देवरापल्ली	\N	t
5717	28	748	5717	DWARAKATIRUMALA	द्वारकातिरुमाला	\N	t
5718	28	523	5718	ELAMANCHILI	एलामंचिली	\N	t
5719	28	748	5719	ELURU	एलुरु	\N	t
5720	28	748	5720	GANAPAVARAM	गनापवरम	\N	t
5721	28	505	5721	GOPALAPURAM	गोपालपुरम	\N	t
5722	28	523	5722	IRAGAVARAM	इरगावरम	\N	t
5723	28	748	5723	JANGAREDDIGUDEM	जंगारेड्डीगुडेम	\N	t
5724	28	748	5724	JEELUGUMILLI	जीलुगुमिलि	\N	t
5725	28	523	5725	KALLA	कल्ला	\N	t
5726	28	748	5726	KAMAVARAPUKOTA	कामवरपुकोटा	\N	t
5727	28	505	5727	KOVVUR	कोव्वुर	\N	t
5728	28	748	5728	KOYYALAGUDEM	कोय्यलागुडेम	\N	t
5729	28	748	5729	LINGAPALEM	लिंगपालेम	\N	t
5730	28	523	5730	MOGALTHUR	मोगलथुर	\N	t
5731	28	505	5731	NALLAJERLA	नल्लाजेरला	\N	t
5732	28	523	5732	NARSAPUR	नरसापुर	\N	t
5733	28	505	5733	NIDADAVOLE	निदादावोले	\N	t
5734	28	748	5734	NIDAMARRU	निदामारू	\N	t
5735	28	523	5735	PALACOLE	पलाकोले	\N	t
5736	28	523	5736	PALAKODERU	पलाकोडेरू	\N	t
5737	28	748	5737	PEDAPADU	पेडापाडु	\N	t
5738	28	748	5738	PEDAVEGI	पेडावेगी	\N	t
5739	28	523	5739	PENTAPADU	पेंटापाडु	\N	t
5740	28	523	5740	PENUGONDA	पेनुगोंडा	\N	t
5741	28	523	5741	PENUMANTRA	पेनुमन्त्र	\N	t
5742	28	505	5742	PERAVALI	पेरावली	\N	t
5743	28	523	5743	PODURU	पोडुरू	\N	t
5744	28	748	5744	POLAVARAM	पोलावरम	\N	t
5745	28	748	5745	T.NARASAPURAM	टी.नरसापुरम	\N	t
5746	28	523	5746	TADEPALLIGUDEM	ताडेपल्लीगुडेम	\N	t
5747	28	523	5747	TANUKU	टनुकु	\N	t
5748	28	505	5748	THALLAPUDI	थल्लापुडी	\N	t
5749	28	523	5749	UNDI	UNDI	\N	t
5750	28	505	5750	UNDRAJAVARAM	उंद्रजवरम	\N	t
5751	28	748	5751	UNGUTURU	उंगुटुरू	\N	t
5752	28	523	5752	VEERAVASARAM	वीरवसराम	\N	t
5753	29	524	5753	BADAMI	बादामी	\N	t
5754	29	524	5754	BAGALKOT	बागलकोट	\N	t
5755	29	524	5755	BILAGI	बिलागी	\N	t
5756	29	524	5756	HUNGUND	हुनगुंड	\N	t
5757	29	524	5757	JAMKHANDI	जामखंडी	\N	t
5758	29	524	5758	MUDHOL	मुधोल	\N	t
5759	29	525	5759	ANEKAL	अनेकाल	\N	t
5760	29	525	5760	BENGALURU EAST	बेंगलुरु पूर्व	\N	t
5761	29	525	5761	BENGALURU NORTH	बेंगलुरु उत्तर	\N	t
5762	29	525	5762	BENGALURU SOUTH	बेंगलुरु दक्षिण	\N	t
5763	29	631	5763	CHANNAPATNA	चन्नापटना	\N	t
5764	29	526	5764	DEVANHALLI	देवनहल्ली	\N	t
5765	29	526	5765	DODBALLAPUR	डोडबल्लापुर	\N	t
5766	29	526	5766	HOSKOTE	होसकोटे	\N	t
5767	29	631	5767	KANAKAPURA	कनकपुरा	\N	t
5768	29	631	5768	MAGADI	मगदी	\N	t
5769	29	526	5769	NELAMANGALA	नेलमंगला	\N	t
5770	29	631	5770	RAMANAGARA	रामनगर	\N	t
5771	29	527	5771	ATHNI	अथनी	\N	t
5772	29	527	5772	BELAGAVI	बेलगावी	\N	t
5773	29	527	5773	BYLAHONGAL	ब्यालाहोंगल	\N	t
5774	29	527	5774	CHIKODI	चिकोडी	\N	t
5775	29	527	5775	GOKAK	गोकक	\N	t
5776	29	527	5776	HUKERI	हुकेरी	\N	t
5777	29	527	5777	KHANAPUR	खानपुर	\N	t
5778	29	527	5778	SAVADATHI	सवदाथी	SAVADATHI	t
5779	29	527	5779	RAMDURG	रामदुर्ग	\N	t
5780	29	527	5780	RAYBAG	रायबाग	\N	t
5781	29	528	5781	BALLARI	बल्लारी	BALLARI	t
5782	29	738	5782	HADAGALLI	हदगल्ली	\N	t
5783	29	738	5783	HAGARIBOMMANAHALLI	हगारिबोम्मनहल्ली	\N	t
5784	29	738	5784	HOSAPETE	होसपेटे	\N	t
5785	29	738	5785	KUDLIGI	कुडलिगी	\N	t
5786	29	528	5786	SANDUR	संदूर	\N	t
5787	29	528	5787	SIRUGUPPA	Siruguppa	\N	t
5788	29	529	5788	AURAD	औराद	\N	t
5789	29	529	5789	BASAVAKALYAN	बसवकल्याण	\N	t
5790	29	529	5790	BHALKI	भालकी	\N	t
5791	29	529	5791	BIDAR	बीदर	\N	t
5792	29	529	5792	HUMNABAD	Humnabad	\N	t
5793	29	530	5793	BASAVANA BAGEWADI	बसवना बागवाड़ी	\N	t
5794	29	530	5794	VIJAYAPURA	विजयपुरा	\N	t
5795	29	530	5795	INDI	भारतीयों	\N	t
5796	29	530	5796	MUDDEBIHAL	मुड़ेबिहाल	\N	t
5797	29	530	5797	SINDAGI	सिंदगी	\N	t
5798	29	531	5798	CHAMARAJANAGAR	चामराजनगर	\N	t
5799	29	531	5799	GUNDLUPET	गुंदलुपेट	\N	t
5800	29	531	5800	KOLLEGALA	कोल्लेगला	\N	t
5801	29	531	5801	YELANDUR	येलंडूर	\N	t
5802	29	532	5802	CHIKKAMAGALURU	चिक्कामगलुरु	\N	t
5803	29	532	5803	KADUR	कडुर	\N	t
5804	29	532	5804	KOPPA	कोप्पा	\N	t
5805	29	532	5805	MUDIGERE	मुदिगेरे	\N	t
5806	29	532	5806	NARASIMHARAJAPURA	नरसिम्हराजपुरा	\N	t
5807	29	532	5807	SRINGERI	श्रृंगेरी	\N	t
5808	29	532	5808	TARIKERE	तरिकेर	\N	t
5809	29	533	5809	CHALLAKERE	छल्लाकेरे	\N	t
5810	29	533	5810	CHITRADURGA	चित्रदुर्ग	\N	t
5811	29	533	5811	HIRIYUR	हिरियुर	\N	t
5812	29	533	5812	HOLALKERE	होलकेरे	\N	t
5813	29	533	5813	HOSDURGA	होसदुर्गा	\N	t
5814	29	533	5814	MOLAKALMURU	मोलकालमुरु	\N	t
5815	29	534	5815	BANTVAL	बंटवाल	\N	t
5816	29	534	5816	BELTANGADI	बेल्तांगढी	\N	t
5817	29	534	5817	MANGALURU	मंगलुरु	\N	t
5818	29	534	5818	PUTTUR	पुत्तूर	\N	t
5819	29	534	5819	SULYA	सुलिया	\N	t
5820	29	535	5820	CHANNAGIRI	चन्नागिरी	\N	t
5821	29	535	5821	DAVANAGERE	दावनगेरे	\N	t
5822	29	738	5822	HARAPPANAHALLI	हड़प्पनहल्ली	\N	t
5823	29	535	5823	HARIHARA	हरिहर	\N	t
5824	29	535	5824	HONNALI	होन्नाली	\N	t
5825	29	535	5825	JAGALUR	जगलूर	\N	t
5826	29	536	5826	DHARWAD	धारवाड़	\N	t
5827	29	536	5827	HUBBALLI	हुबली	\N	t
5828	29	536	5828	KALGHATGI	कलघाटगी	\N	t
5829	29	536	5829	KUNDGOL	कुंडगोल	\N	t
5830	29	536	5830	NAVALGUND	नवलगुंड	\N	t
5831	29	537	5831	GADAG	गदग	\N	t
5832	29	537	5832	MUNDARAGI	मुंडारागी	\N	t
5833	29	537	5833	NARAGUND	नारगुंड	\N	t
5834	29	537	5834	RON	रॉन	\N	t
5835	29	537	5835	SHIRAHATTI	शिराहट्टी	\N	t
5836	29	538	5836	AFZALPUR	अफजलपुर	\N	t
5838	29	538	5838	CHINCHOLI	चिंचोली	\N	t
5839	29	538	5839	CHITAPUR	चितपुर	\N	t
5840	29	538	5840	KALABURAGI	कलबुर्गी	\N	t
5841	29	538	5841	JEVARGI	जेवर्गी	\N	t
5842	29	538	5842	SEDAM	सेदम	\N	t
5843	29	635	5843	SHAHAPUR	शाहपुर	\N	t
5844	29	635	5844	SHORAPUR	शोरापुर	\N	t
5845	29	635	5845	YADGIR	यादगीर	\N	t
5846	29	539	5846	ALUR	ALUR	\N	t
5847	29	539	5847	ARKALGUD	अरकलागुद	\N	t
5848	29	539	5848	ARSIKERE	अर्सिकेरे	\N	t
5849	29	539	5849	BELUR	बेलूर	\N	t
5850	29	539	5850	CHANNARAYAPATNA	चन्नारायपत्ना	\N	t
5851	29	539	5851	HASSAN	हसन	\N	t
5852	29	539	5852	HOLENARSIPUR	होलेनार्सिपुर	\N	t
5853	29	539	5853	SAKALESHPUR	सक्लेश्पुर	\N	t
5854	29	540	5854	BYADGI	Byadgi	\N	t
5855	29	540	5855	HANAGAL	हनागल	\N	t
5856	29	540	5856	HAVERI	हावेरी	\N	t
5857	29	540	5857	HIREKERUR	हिरेकेरूर	\N	t
5858	29	540	5858	RANEBENNUR	रानीबेन्नूर	\N	t
5859	29	540	5859	SAVANUR	सवनूर	\N	t
5860	29	540	5860	SHIGGAON	शिगांव	\N	t
5861	29	541	5861	MADIKERI	Madikeri	\N	t
5862	29	541	5862	SOMVARPET	सोमवरपेट	\N	t
5863	29	541	5863	VIRAJPET	विराजपेट	\N	t
5864	29	630	5864	BAGEPALLI	बागेपल्ली	\N	t
5865	29	542	5865	BANGARAPET	बंगारपेट	\N	t
5866	29	630	5866	CHIKBALLAPUR	चिकबल्लपुर	\N	t
5867	29	630	5867	CHINTAMANI	चिंतामणि	\N	t
5868	29	630	5868	GAURIBIDANUR	गौरीबिदानुर	\N	t
5869	29	630	5869	GUDIBANDA	गुड़ीबांदा	\N	t
5870	29	542	5870	KOLAR	कोलार	\N	t
5871	29	542	5871	MALUR	मालूर	\N	t
5872	29	542	5872	MULBAGAL	मुल्बगल	\N	t
5873	29	630	5873	SIDLAGHATTA	सिदलघट्टा	\N	t
5874	29	542	5874	SRINIVASPUR	Srinivaspur	\N	t
5875	29	543	5875	GANGAVATHI	गंगावती	\N	t
5876	29	543	5876	KOPPAL	कोप्पल	\N	t
5877	29	543	5877	KUSHTAGI	कुश्तगी	\N	t
5878	29	543	5878	YELBURGA	येलबुर्गा	\N	t
5879	29	544	5879	KRISHNARAJPET	कृष्णराजपेट	\N	t
5880	29	544	5880	MADDUR	मद्दूर	\N	t
5881	29	544	5881	MALVALLI	मालवल्ली	\N	t
5882	29	544	5882	MANDYA	मंड्या	\N	t
5883	29	544	5883	NAGAMANGALA	नागमंगला	\N	t
5884	29	544	5884	PANDAVAPURA	पांडवपुरा	\N	t
5885	29	544	5885	SHRIRANGAPATTANA	श्रीरंगपट्टण	\N	t
5886	29	545	5886	HEGGADADEVANKOTE	हेग्गाडादेवनकोटे	\N	t
5887	29	545	5887	HUNSUR	हुन्सुर	\N	t
5888	29	545	5888	KRISHNARAJANAGARA	कृष्णाराजनगर	\N	t
5889	29	545	5889	MYSURU	मैसूर	\N	t
5890	29	545	5890	NANJANGUD	नंजनगुड	\N	t
5891	29	545	5891	PIRIYAPATNA	पिरियापटना	\N	t
5892	29	545	5892	TIRUMAKUDAL-NARSIPUR	तिरुमकुडल-नरसीपुर	\N	t
5893	29	546	5893	DEVADURGA	देवदुर्गा	\N	t
5894	29	546	5894	LINGSUGUR	लिंगसुगुर	\N	t
5895	29	546	5895	MANVI	मानवी	\N	t
5896	29	546	5896	RAICHUR	रायचुर	\N	t
5897	29	546	5897	SINDHANUR	Sindhanur	\N	t
5898	29	547	5898	BHADRAVATI	भद्रावती	\N	t
5899	29	547	5899	HOSANAGARA	होसानगर	\N	t
5900	29	547	5900	SAGAR	सागर	\N	t
5901	29	547	5901	SHIKARPUR	शिकारपुर	\N	t
5902	29	547	5902	SHIVAMOGGA	शिवमोगा	\N	t
5903	29	547	5903	SORAB	सोराब	\N	t
5904	29	547	5904	TIRTHAHALLI	तीर्थहल्ली	\N	t
5905	29	548	5905	CHIKNAYAKANHALLI	चिक्कानायाकनाहल्ली	\N	t
5906	29	548	5906	GUBBI	गुब्बी	\N	t
5907	29	548	5907	KORATAGERE	कोराटागेरे	\N	t
5908	29	548	5908	KUNIGAL	कुनिगल	\N	t
5909	29	548	5909	MADHUGIRI	मधुगिरी	\N	t
5910	29	548	5910	PAVAGADA	पवागडा	\N	t
5911	29	548	5911	SIRA	सिरा	\N	t
5912	29	548	5912	TIPTUR	तिप्तूर	\N	t
5913	29	548	5913	TUMAKURU	तुमकुरु	\N	t
5914	29	548	5914	TURUVEKERE	तुरुवेकेरे	\N	t
5915	29	549	5915	KARKAL	कर्कल	\N	t
5916	29	549	5916	KUNDAPURA	कुन्दपुरा	\N	t
5917	29	549	5917	UDUPI	उडुपी	\N	t
5918	29	550	5918	ANKOLA	अंकोला	\N	t
5919	29	550	5919	BHATKAL	भटकल	\N	t
5920	29	550	5920	HALIYAL	हलियाल	\N	t
5921	29	550	5921	HONAVAR	होनावर	\N	t
5922	29	550	5922	KARWAR	कारवार	\N	t
5923	29	550	5923	KUMTA	कुमटा	\N	t
5924	29	550	5924	MUNDGOD	मुंडगोड	\N	t
5925	29	550	5925	SIDDAPUR	सिद्दपुर	\N	t
5926	29	550	5926	SIRSI	सिरसी	\N	t
5927	29	550	5927	SUPA	सुपा	\N	t
5928	29	550	5928	YELLAPUR	Yellapur	\N	t
5929	30	551	5929	BARDEZ	बर्देज़	\N	t
5930	30	551	5930	BICHOLIM	बिचोलिम	\N	t
5931	30	551	5931	PERNEM	पेरनेम	\N	t
5932	30	552	5932	PONDA	पोंडा	\N	t
5933	30	551	5933	SATARI	सतारी	\N	t
5934	30	551	5934	TISWADI	तिस्वाड़ी	\N	t
5935	30	552	5935	CANACONA	कानाकोना	\N	t
5936	30	552	5936	MORMUGAO	मोरमुगाओ	\N	t
5937	30	552	5937	QUEPEM	क्यूपेम	\N	t
5938	30	552	5938	SALCETE	साष्टी	\N	t
5939	30	552	5939	SANGUEM	संगुएम	\N	t
5940	31	553	5940	AGATTI	अगाती	AGATTI	t
5941	31	553	5941	AMINI	अमीनी	AMINI	t
5942	31	553	5942	ANDROTT	एंड्रोट	ANDROTT	t
5943	31	553	5943	CHETLAT	चेटलाट	CHETLAT	t
5944	31	553	5944	KADMAT	कदमत	KADMAT	t
5945	31	553	5945	KALPENI	कलपेनी	KALPENI	t
5946	31	553	5946	KAVARATTI	कावारत्ती	KAVARATTI	t
5947	31	553	5947	KILTAN	किल्टान	KILTAN	t
5948	31	553	5948	MINICOY	मिनीकॉय	MINICOY	t
5949	32	554	5949	AMBALAPPUZHA	अम्बालप्पुज़्हा	\N	t
5950	32	554	5950	ARYAD	आर्यद	\N	t
5951	32	554	5951	BHARANICAVU	भरणिकावु	\N	t
5952	32	554	5952	CHAMPAKULAM	चंपाकुलम	\N	t
5953	32	554	5953	CHENGANNUR	Chengannur	\N	t
5954	32	554	5954	HARIPPAD	हरीपाद	\N	t
5955	32	554	5955	KANJIKKUZHY	कंजिक्कुझी	\N	t
5956	32	554	5956	MAVELIKKARA	मवेलिक्कारा	\N	t
5957	32	554	5957	MUTHUKULAM	मुथुकुलम	\N	t
5958	32	554	5958	PATTANAKKAD	पट्टनक्कड	\N	t
5959	32	554	5959	THYCATTUSSERY	Thycattussery	\N	t
5960	32	554	5960	VELIYANAD	वेलियानाड	\N	t
5961	32	555	5961	ALANGAD	अलंगड़	\N	t
5962	32	555	5962	ANGAMALI	अंगमाली	\N	t
5963	32	555	5963	EDAPPALLY	Edappally	\N	t
5964	32	555	5964	KOOVAPPADY	कूवप्पाडी	\N	t
5965	32	555	5965	KOTHAMANGALAM	कोठामंगलम	\N	t
5966	32	555	5966	MULANTHURUTHY	Mulanthuruthy	\N	t
5967	32	555	5967	MUVATTUPUZHA	मुवात्तुपूजा	\N	t
5968	32	555	5968	PALLURUTHY	पल्लुरुथी	\N	t
5969	32	555	5969	PAMPAKUDA	पंपाकुड़ा	\N	t
5970	32	555	5970	PARAKKADAV	परक्कडव	\N	t
5971	32	555	5971	PARAVUR	पारावुर	\N	t
5972	32	555	5972	VADAVUCODE	वडावुकोडे	\N	t
5973	32	555	5973	VAZHAKKULAM	वज़हक्कुलम	\N	t
5974	32	555	5974	VYPEEN	वाइपीन	\N	t
5976	32	556	5976	ADIMALY	आदिमालिया	\N	t
5977	32	556	5977	AZHUTHA	अज़ुथा	\N	t
5978	32	556	5978	DEVIKULAM	देवीकुलम	\N	t
5979	32	556	5979	ELEMDESAM	एलेमेडेसम	\N	t
5980	32	556	5980	IDUKKI	इडुक्की	\N	t
5981	32	556	5981	KATTAPPANA	कट्टाप्पना	\N	t
5982	32	556	5982	NEDUMKANDOM	NEDUMKANDOM	\N	t
5983	32	556	5983	THODUPUZHA	Thodupuzha	\N	t
5984	32	557	5984	EDAKKAD	एडक्कड	\N	t
5985	32	557	5985	IRIKKUR	इरिक्कुर	\N	t
5986	32	557	5986	IRITTY	चिड़चिड़ापन	\N	t
5987	32	557	5987	KANNUR	कन्नूर	\N	t
5988	32	557	5988	KUTHUPARAMBA	कुथुपरम्बा	\N	t
5989	32	557	5989	PAYYANNUR	पय्यान्नूर	\N	t
5990	32	557	5990	PERAVOOR	पेरावूर	\N	t
5991	32	557	5991	TALIPARAMBA	Taliparamba	\N	t
5992	32	557	5992	THALASSERY	थालास्सेरी	\N	t
5993	32	558	5993	KANHANGAD	कन्हानगढ़	\N	t
5994	32	558	5994	KASARGOD	कासरगोड	\N	t
5995	32	558	5995	MANJESHWAR	मंजेश्वर	\N	t
5996	32	558	5996	NILESHWAR	नीलेश्वर	\N	t
5997	32	559	5997	ANCHAL	आँचल	അഞ്ചല്	t
5999	32	559	5999	CHADAYAMANGALAM	चदयामंगलम	ചടയമംഗലം	t
6000	32	559	6000	CHAVARA	चावरा	ചവറ	t
6001	32	559	6001	CHITTUMALA	चित्तुमला	ചിറ്റുമല	t
6002	32	559	6002	ITHIKKARA	इथिक्करा	ഇത്തിക്കര	t
6004	32	559	6004	KOTTARAKKARA	कोट्टाराक्कारा	കൊട്ടാരക്കര	t
6005	32	559	6005	MUKHATHALA	मुखथला	മുഖത്തല	t
6006	32	559	6006	OACHIRA	ओचिरा	ഓച്ചിറ	t
6007	32	559	6007	PATHANAPURAM	पथनापुरम	പത്തനാപുരം	t
6008	32	559	6008	SASTHAMCOTTAH	सस्थमकोट्टा	ശാസ്താംകോട്ട	t
6009	32	559	6009	VETTIKKAVALA	वेट्टिक्कवला	വെട്ടിക്കവല	t
6010	32	560	6010	ERATTUPETTA	Erattupetta	\N	t
6011	32	560	6011	ETTUMANOOR	एट्टुमानूर	\N	t
6012	32	560	6012	KADUTHURUTHY	Kaduthuruthy	\N	t
6013	32	560	6013	KANJIRAPPALLY	कन्जिराप्पल्ली	\N	t
6014	32	560	6014	LALAM	ललाम	\N	t
6015	32	560	6015	MADAPPALLY	Madappally	\N	t
6016	32	560	6016	PALLOM	पल्लोम	\N	t
6017	32	560	6017	PAMPADY	पंपडी	\N	t
6018	32	560	6018	UZHAVOOR	उझावूर	\N	t
6019	32	560	6019	VAIKOM	वाईकॉम	\N	t
6020	32	560	6020	VAZHOOR	वलूर	\N	t
6021	32	561	6021	BALUSSERI	बालूसेरी	\N	t
6022	32	561	6022	CHELANNUR	चेलन्नूर	\N	t
6023	32	561	6023	KODUVALLY	कोडुवल्ली	\N	t
6024	32	561	6024	KOZHIKODE	कोझिकोड	\N	t
6025	32	561	6025	KUNNAMANGALAM	कुन्नामंगलम	\N	t
6026	32	561	6026	KUNNUMMAL	कुन्नुम्मल	\N	t
6027	32	561	6027	MELDAY	मेल्डे	\N	t
6028	32	561	6028	PANTHALAYANI	पंथालयानी	\N	t
6029	32	561	6029	PERAMBRA	पेरम्बरा	\N	t
6030	32	561	6030	THODANNUR	थोडनूर	\N	t
6031	32	561	6031	THUNERI	थुनेरी	\N	t
6032	32	561	6032	VADAKARA	vadakara	\N	t
6033	32	562	6033	AREAKODE	एरियाकोडे	\N	t
6034	32	562	6034	KONDOTTY	कोंडोटी	\N	t
6035	32	562	6035	KUTTIPPURAM	कुट्टीपुरम	\N	t
6036	32	562	6036	MALAPPURAM	मलप्पुरम	\N	t
6037	32	562	6037	MANKADA	मनकडा	\N	t
6038	32	562	6038	NILAMBUR	निलाम्बुर	\N	t
6039	32	562	6039	PERINTHALMANNA	पेरिन्तल्मन्न	\N	t
6040	32	562	6040	PERUMPADAPPU	पेरुमपाडाप्पु	\N	t
6041	32	562	6041	PONNANI	पोन्नानी	\N	t
6042	32	562	6042	TANUR	तनूर	\N	t
6043	32	562	6043	TIRUR	तिरूर	\N	t
6044	32	562	6044	TIRURANGADI	तिरुरंगडी	\N	t
6045	32	562	6045	VENGARA	वेंगारा	\N	t
6046	32	562	6046	WANDOOR	वंदूर	\N	t
6047	32	563	6047	ALATHUR	अलाथुर	\N	t
6048	32	563	6048	ATTAPPADI	अट्टापडी	\N	t
6049	32	563	6049	CHITTUR	चित्तूर	\N	t
6050	32	563	6050	KOLLENGODE	कोलेंगोड़े	\N	t
6051	32	563	6051	KUZHALMANNAM	कुझलमन्नम	\N	t
6052	32	563	6052	MALAMPUZHA	मलमपुझा	\N	t
6053	32	563	6053	MANNARKAD	मन्नारकाड	\N	t
6054	32	563	6054	NEMMARA	नेम्मारा	\N	t
6055	32	563	6055	OTTAPPALAM	ओट्टाप्पलम	\N	t
6056	32	563	6056	PALAKKAD	पलक्कड़	\N	t
6057	32	563	6057	PATTAMBI	पट्टाम्बि	\N	t
6058	32	563	6058	SREEKRISHNAPURAM	श्रीकृष्णपुरम	\N	t
6059	32	563	6059	TRITHALA	त्रिथला	\N	t
6060	32	564	6060	ELANTHOOR	एलेन्थूर	\N	t
6061	32	564	6061	KOIPURAM	कोइपुरम	\N	t
6062	32	564	6062	KONNI	कोनी	\N	t
6064	32	564	6064	MALLAPPALLY	मल्लापल्ली	\N	t
6065	32	564	6065	PANDLAM	पंडलम	\N	t
6066	32	564	6066	PARAKODE	परकोडे	\N	t
6067	32	564	6067	PULIKEEZHU	पुलिकेझु	\N	t
6068	32	564	6068	RANNI	रानी	\N	t
6069	32	565	6069	ATHIYANNOOR	अथियानूर	\N	t
6070	32	565	6070	CHIRAYINKEEZHU	चिरायिनकीझु	\N	t
6071	32	565	6071	POTHENCODE	पोथेनकोड	\N	t
6072	32	565	6072	KILIMANOOR	किळिमानूर	\N	t
6073	32	565	6073	NEDUMANGAD	नेदुमनगड	\N	t
6074	32	565	6074	NEMOM	निमोम	\N	t
6075	32	565	6075	PARASSALA	परस्सला	\N	t
6076	32	565	6076	PERUMKADAVILA	पेरुमकदाविला	\N	t
6078	32	565	6078	VAMANAPURAM	वामनपुरम	\N	t
6079	32	565	6079	VARKALA	वर्कला	\N	t
6080	32	565	6080	VELLANAD	वेल्लानाड	\N	t
6081	32	566	6081	ANTHIKKAD	एन्थिक्कड	\N	t
6082	32	566	6082	CHALAKKUDY	चलाकुडी	\N	t
6083	32	566	6083	CHAVAKKAD	चवक्कड़	\N	t
6084	32	566	6084	CHERPU	चेरपु	\N	t
6085	32	566	6085	CHOWANNUR	चौवन्नूर	\N	t
6086	32	566	6086	IRINJALAKKUDA	Irinjalakuda	\N	t
6087	32	566	6087	KODAKARA	कोडकारा	\N	t
6089	32	566	6089	MALA	माला	\N	t
6090	32	566	6090	MATHILAKAM	मथिलाक्कम	\N	t
6091	32	566	6091	MULLASSERY	मुल्लासेरी	\N	t
6092	32	566	6092	OLLUKKARA	ओलुक्कारा	\N	t
6093	32	566	6093	PAZHAYANNUR	पझायन्नूर	\N	t
6094	32	566	6094	PUZHAKKAL	पुझक्कल	\N	t
6095	32	566	6095	THALIKKULAM	थालिकुलम	\N	t
6096	32	566	6096	VELLANGALLUR	वेल्लांगल्लूर	\N	t
6097	32	566	6097	WADAKKANCHERY	वडक्कान्चेरी	\N	t
6098	32	567	6098	KALPETTA	कलपेट्टा	\N	t
6099	32	567	6099	MANANTHAVADY	Mananthavady	\N	t
6100	32	567	6100	SULTHAN BATHERY	सुल्तान बाथेरी	\N	t
6101	33	569	6101	ANAMALAI	अन्नामलाई	\N	t
6102	33	569	6102	ANNUR	अन्नूर	\N	t
6103	33	634	6103	AVANASHI	अवनाशी	\N	t
6104	33	634	6104	GUDIMANGALAM	गुडिमंगलम	\N	t
6105	33	569	6105	KARAMADAI	करामदाई	\N	t
6106	33	569	6106	KINATHUKADAVU	किनाथुकदावु	\N	t
6107	33	634	6107	MADATHUKULAM	मदाथुकुलम	\N	t
6108	33	569	6108	MADUKKARAI	मदुक्कराई	\N	t
6109	33	634	6109	PALLADAM	पल्लादम	\N	t
6110	33	569	6110	PERIYANAYAKKANPALAYAM	पेरियानायकनपालयम	\N	t
6111	33	569	6111	POLLACHI NORTH	पोलाची उत्तर	\N	t
6112	33	569	6112	POLLACHI SOUTH	पोलाची दक्षिण	\N	t
6113	33	634	6113	PONGALUR	पोंगालूर	\N	t
6114	33	569	6114	SARCARSAMAKULAM	सरकारसामकुलम	\N	t
6115	33	569	6115	SULTANPET	सुल्तानपेट	\N	t
6116	33	569	6116	SULUR	सुलुर	\N	t
6117	33	569	6117	THONDAMUTHUR	थोंडामुथुर	\N	t
6118	33	634	6118	TIRUPPUR	तिरुपूर	\N	t
6119	33	634	6119	UDUMALPET	उदुमलपेट	\N	t
6120	33	570	6120	ANNAGRAMAM	अन्नाग्रामम्	\N	t
6121	33	570	6121	CUDDALORE	कुड्डालोर	\N	t
6122	33	570	6122	KAMMAPURAM	कम्मापुरम	\N	t
6123	33	570	6123	KATTUMANNARKOIL	Kattumannarkoil	\N	t
6124	33	570	6124	KEERAPALAYAM	कीरापालयम	\N	t
6125	33	570	6125	KOMARATCHI	कोमाराची	\N	t
6126	33	570	6126	KURINJIPADI	कुरिन्जिपदी	\N	t
6127	33	570	6127	MANGALUR	मंगलुरु	\N	t
6128	33	570	6128	MELBHUVANAGIRI	मेलभुवनगिरि	\N	t
6129	33	570	6129	NALLUR	नल्लूर	\N	t
6130	33	570	6130	PANRUTI	Panruti	\N	t
6131	33	570	6131	PARANGIPETTAI	Parangipettai	\N	t
6132	33	570	6132	VRIDDHACHALAM	वृद्धाचलम	\N	t
6133	33	571	6133	DHARMAPURI	धर्मपुरी	\N	t
6134	33	571	6134	HARUR	हरूर	\N	t
6135	33	571	6135	KARIMANGALAM	करीमंगलम	\N	t
6136	33	571	6136	MORAPPUR	मोरप्पुर	\N	t
6137	33	571	6137	NALLAMPALLI	नल्लमपल्ली	\N	t
6138	33	571	6138	PALAKKODU	पलककोडु	\N	t
6139	33	571	6139	PAPPIREDDIPATTY	पप्पिरेड्डीपट्टी	\N	t
6140	33	571	6140	PENNAGARAM	पेन्नाग्राम	\N	t
6141	33	572	6141	ATHOOR	अथूर	\N	t
6142	33	572	6142	DINDIGUL	डिंडीगुल	\N	t
6143	33	572	6143	GUZILIAMPARAI	गुज़िलियमपराई	\N	t
6144	33	572	6144	KODAIKANAL	कोडईकनाल	\N	t
6145	33	572	6145	NATTAM	नट्टम	\N	t
6146	33	572	6146	NILAKOTTAI	नीलाकोट्टई	\N	t
6147	33	572	6147	ODDANCHATRAM	Oddanchatram	\N	t
6148	33	572	6148	PALANI	पलानी	\N	t
6149	33	572	6149	REDDIYARCHATIRAM	रेड्डीयारचतिराम	\N	t
6150	33	572	6150	SHANARPATTI	शनारपट्टी	\N	t
6151	33	572	6151	THOPPAMPATTI	थोप्पमपट्टी	\N	t
6152	33	572	6152	VADAMADURAI	वडामदुरै	\N	t
6153	33	572	6153	VATTALKUNDU	वट्टलकुंडु	\N	t
6154	33	572	6154	VEDASANDUR	वेदसंदूर	\N	t
6155	33	573	6155	AMMAPET	अम्मापेट	\N	t
6156	33	573	6156	ANDIYUR	अंडियूर	\N	t
6157	33	573	6157	BHAVANI	भवानी	\N	t
6158	33	573	6158	BHAVANISAGAR	भवानीसागर	\N	t
6159	33	573	6159	CHENNIMALAI	Chennimalai	\N	t
6160	33	634	6160	DHARAPURAM	धारापुरम	\N	t
6161	33	573	6161	ERODE	इरोड	\N	t
6162	33	573	6162	GOPICHETTIPALAIYAM	गोपीचेट्टीपलायम	\N	t
6163	33	634	6163	KANGAYAM	कंगायम	\N	t
6164	33	573	6164	KODUMUDI	कोडुमुडी	\N	t
6165	33	634	6165	KUNDADAM	कुंडदाम	\N	t
6166	33	573	6166	MODAKURICHI	मोदाकुरिची	\N	t
6167	33	634	6167	MULANUR	मुलानुर	\N	t
6168	33	573	6168	NAMBIYUR	नांबियुर	\N	t
6169	33	573	6169	PERUNDURAI	पेरुंदुरई	\N	t
6170	33	573	6170	SATYAMANGALAM	सत्यमंगलम	\N	t
6171	33	573	6171	TALAVADI	तलावडी	\N	t
6172	33	573	6172	THOOCKANAICKENPALAIYAM	थुक्कानैक्कनपालयम	\N	t
6173	33	634	6173	UTTUKKULI	उत्तुक्कुली	\N	t
6174	33	634	6174	VELLAKOIL	वेल्लाकोइल	\N	t
6175	33	730	6175	ACHARAPAKKAM	अचरपक्कम	\N	t
6176	33	730	6176	CHITHAMUR	चिथामुर	\N	t
6177	33	574	6177	KANCHIPURAM	कांचीपुरम	\N	t
6178	33	730	6178	KATTANKOLATHUR	कट्टनकोलाथुर	\N	t
6179	33	574	6179	KUNNATTUR	कुन्नत्तूर	\N	t
6180	33	730	6180	LATHUR	लातूर	\N	t
6181	33	730	6181	MADURANTAKAM	मदुरन्थकम	\N	t
6182	33	574	6182	SRIPERUMBUDUR	श्रीपेरुमबुदुर	\N	t
6183	33	730	6183	ST.THOMAS MOUNT	सेंट थॉमस माउंट	\N	t
6184	33	730	6184	THIRUPORUR	Thiruporur	\N	t
6185	33	730	6185	TIRUKKALUKUNRAM	तिरुक्कलकुन्राम	\N	t
6186	33	574	6186	UTTIRAMERUR	उत्तरामेरूर	\N	t
6187	33	574	6187	WALAJABAD	वालाजाबाद	\N	t
6188	33	575	6188	AGASTISWARAM	अगस्तिस्वरम	\N	t
6189	33	575	6189	KILLIYOOR	किल्लियूर	\N	t
6190	33	575	6190	KURUNTHANCODE	कुरुन्थनकोडे	\N	t
6191	33	575	6191	MELPURAM	मेलपुरम	\N	t
6192	33	575	6192	MUNCHIRA	मुन्चिरा	\N	t
6193	33	575	6193	RAJAKKAMANGALAM	राजक्कमंगलम	\N	t
6194	33	575	6194	THACKALAI	थाकलाई	\N	t
6195	33	575	6195	THIRUVATTAR	थिरुवत्तार	\N	t
6196	33	575	6196	THOVALA	थोवला	\N	t
6197	33	576	6197	ARAVAKURICHI	अरवाकुरिची	\N	t
6198	33	576	6198	K.PARAMATHY	के.परमथी	\N	t
6199	33	576	6199	KADAVUR	कदावूर	\N	t
6200	33	576	6200	KARUR	करूर	\N	t
6201	33	576	6201	KRISHNARAYAPURAM	कृष्णारायपुरम	\N	t
6202	33	576	6202	KULITTALAI	कुलित्टलाई	\N	t
6203	33	576	6203	THANTHONI	थन्थोनी	\N	t
6204	33	576	6204	THOGAIMALAI	थोगैमलै	\N	t
6205	33	577	6205	BARGUR	बरगुर	\N	t
6206	33	577	6206	HOSUR	होसुर	\N	t
6207	33	577	6207	KAVERIPATTINAM	Kaveripattinam	\N	t
6208	33	577	6208	KELAMANGALAM	केलमंगलम	\N	t
6209	33	577	6209	KRISHNAGIRI	कृष्णागिरी	\N	t
6210	33	577	6210	MATHUR	माथुर	\N	t
6211	33	577	6211	SHOOLAGIRI	शूलागिरी	\N	t
6212	33	577	6212	THALLY	थल्ली	\N	t
6213	33	577	6213	UTHANGARAI	उथंगराई	\N	t
6214	33	577	6214	VEPPANAPALLI	वेप्पनपल्ली	\N	t
6215	33	578	6215	ALANGANALLUR	अलंगनाल्लूर	\N	t
6216	33	578	6216	CHELLAMPATTI	चेल्लमपट्टी	\N	t
6217	33	578	6217	KALLIKUDI	कल्लिकुडी	\N	t
6218	33	578	6218	KOTTAMPATTI	कोट्टमपट्टी	\N	t
6219	33	578	6219	MADURAI EAST	मदुरै पूर्व	\N	t
6220	33	578	6220	MADURAI WEST	मदुरै पश्चिम	\N	t
6221	33	578	6221	MELUR	मेलुर	\N	t
6222	33	578	6222	SEDAPATTI	सेदापट्टी	\N	t
6223	33	578	6223	T.KALLUPATTI	टी.कल्लुपट्टी	\N	t
6224	33	578	6224	TIRUMANGALAM	तिरुमंगलम	\N	t
6225	33	578	6225	TIRUPPARANGUNRAM	तिरुप्परंगुन्राम	\N	t
6226	33	578	6226	USILAMPATTI	Usilampatti	\N	t
6227	33	578	6227	VADIPATTI	वाडीपट्टी	\N	t
6228	33	579	6228	KEELAIYUR	कीलैयुर	\N	t
6229	33	579	6229	KILVELUR	किलवेलूर	\N	t
6230	33	735	6230	KOLLIDAM	कोलिदम	\N	t
6231	33	735	6231	KUTTALAM	कुट्टलम	\N	t
6232	33	735	6232	MAYILADUTHURAI	माइलादुत्रयी	\N	t
6233	33	579	6233	NAGAPPATTINAM	नागपट्टिनम	\N	t
6234	33	735	6234	SEMBANAR KOIL	सेम्बनार कोइल	\N	t
6235	33	735	6235	SIRKAZHI	सिरकाज़ी	\N	t
6236	33	579	6236	THALANAYAR	थलनयार	\N	t
6237	33	579	6237	THIRUMARUGAL	तिरुमरुगल	\N	t
6238	33	579	6238	VEDARANYAM	Vedaranyam	\N	t
6239	33	580	6239	ELACIPALAYAM	एलासीपालयम	\N	t
6240	33	580	6240	ERUMAPATTY	एरुमापट्टी	\N	t
6241	33	580	6241	KABILAMALAI	कबिलामलाई	\N	t
6242	33	580	6242	KOLLI HILLS	कोल्ली हिल्स	\N	t
6243	33	580	6243	MALLASAMUDRAM	मल्लासमुद्रम	\N	t
6244	33	580	6244	MOHANUR	मोहनूर	\N	t
6245	33	580	6245	NAMAGIRIPET	नामगिरिपेट	\N	t
6246	33	580	6246	NAMAKKAL	नमक्कल	\N	t
6247	33	580	6247	PALLIPALAYAM	पल्लीपलायम	\N	t
6248	33	580	6248	PARAMATHY	परमथी	\N	t
6249	33	580	6249	PUDUCHATRAM	पुडुचत्रम	\N	t
6250	33	580	6250	RASIPURAM	रासीपुरम	\N	t
6251	33	580	6251	SENDAMANGALAM	सेंदमंगलम	\N	t
6252	33	580	6252	TIRUCHENGODU	तिरुचेंगोडु	\N	t
6253	33	580	6253	VENNANDUR	वेन्नंदुर	\N	t
6254	33	581	6254	ALATHUR	अलाथुर	\N	t
6255	33	610	6255	ANDIMADAM	अंदिमादम	\N	t
6256	33	610	6256	ARIYALUR	अरियालूर	\N	t
6257	33	610	6257	JAYAMKONDAM	जयमकोंडम	\N	t
6258	33	581	6258	PERAMBALUR	पेरम्बलुर	\N	t
6259	33	610	6259	SENDURAI	सेंदुरई	\N	t
6260	33	610	6260	T. PALUR	टी. पालुर	\N	t
6261	33	610	6261	THIRUMANUR	तिरुमनूर	\N	t
6262	33	581	6262	VEPPANTHATTAI	वेप्पनथट्टई	\N	t
6263	33	581	6263	VEPPUR	VEPPUR	\N	t
6264	33	582	6264	ANNAVASAL	अनावासल	\N	t
6265	33	582	6265	ARANTANGI	Aranthangi	\N	t
6266	33	582	6266	ARIMALAM	अरिमलम	\N	t
6267	33	582	6267	AVADAIYARKOVIL	अवडैयारकोविल	\N	t
6268	33	582	6268	GANDARAVAKOTTAI	गंडारावकोट्टई	\N	t
6269	33	582	6269	KARAMBAKUDI	करमबाकुडी	\N	t
6270	33	582	6270	KUNNANDARKOIL	कुन्नंदरकोइल	\N	t
6271	33	582	6271	MANALMELKUDI	मनालमेलकुडी	\N	t
6272	33	582	6272	PONNAMARAVATI	पोन्नमरावती	\N	t
6273	33	582	6273	PUDUKKOTTAI	पुदुक्कोट्टई	\N	t
6274	33	582	6274	THIRUVARANKULAM	तिरुवरनकुलम	\N	t
6275	33	582	6275	TIRUMAYAM	तिरुमायम	\N	t
6276	33	582	6276	VIRALIMALAI	Viralimalai	\N	t
6277	33	583	6277	BOGALUR	बोगलूर	\N	t
6278	33	583	6278	KADALADI	कडालाडी	\N	t
6279	33	583	6279	KAMUDI	कामुडी	\N	t
6280	33	583	6280	MANDAPAM	मंडपम	\N	t
6281	33	583	6281	MUDUKULATHUR	मुदुकुलथुर	\N	t
6282	33	583	6282	NAINARKOIL	नैनारकोइल	\N	t
6283	33	583	6283	PARAMAKKUDI	परमाकुदी	\N	t
6284	33	583	6284	RAJASINGAMANGALAM	राजसिंगमंगलम	\N	t
6285	33	583	6285	RAMANATHAPURAM	रामनाथपुरम	\N	t
6286	33	583	6286	TIRUPPULLANI	तिरुप्पुल्लनी	\N	t
6287	33	583	6287	TIRUVADANAI	तिरुवदनई	\N	t
6288	33	584	6288	ATTUR	अत्तूर	\N	t
6289	33	584	6289	AYODHIYAPATTINAM	अयोध्यापट्टिनम	\N	t
6290	33	584	6290	GANGAVALLI	गंगावल्ली	\N	t
6291	33	584	6291	IDAPPADI	इदप्पाडी	\N	t
6292	33	584	6292	KADAIYAMPATTY	कडैयामपट्टी	\N	t
6293	33	584	6293	KOLATHUR	Kolathur	\N	t
6294	33	584	6294	KONGANAPURAM	कोंगनापुरम	\N	t
6295	33	584	6295	MACDONALDS CHOULTRY	मैक्डोनाल्ड्स कुक्ट्री	\N	t
6296	33	584	6296	MECHERI	मेचेरी	\N	t
6297	33	584	6297	NANGAVALLI	नंगावल्ली	\N	t
6298	33	584	6298	OMALUR	ओमलुर	\N	t
6299	33	584	6299	PANAMARATHUPATTI	पनामाराथुपट्टी	\N	t
6300	33	584	6300	PEDDANAICKENPALAYAM	पेद्दानाइकनपालयम	\N	t
6301	33	584	6301	SALEM	सलेम	\N	t
6302	33	584	6302	SANKARI	सांकरी	\N	t
6303	33	584	6303	TALAVASAL	तलावासल	\N	t
6304	33	584	6304	TARAMANGALAM	तारामंगलम	\N	t
6305	33	584	6305	VALAPADY	वलापडी	\N	t
6306	33	584	6306	VEERAPANDI	वीरापांडी	\N	t
6307	33	584	6307	YERCAUD	Yercaud	\N	t
6308	33	585	6308	DEVAKOTTAI	देवाकोत्तई	\N	t
6309	33	585	6309	ILAYANKUDI	इलयानकुडी	\N	t
6310	33	585	6310	KALAIYARKOIL	कलैयारकोइल	\N	t
6311	33	585	6311	KALLAL	कल्लाल	\N	t
6312	33	585	6312	KANNANKUDI	कन्ननकुडी	\N	t
6313	33	585	6313	MANAMADURAI	मनमदुरै	\N	t
6314	33	585	6314	S. PUDUR	एस पुदुर	\N	t
6315	33	585	6315	SAKKOTTAI	सक्कोट्टई	\N	t
6316	33	585	6316	SINGAMPUNARI	सिंगम पुनारी	\N	t
6317	33	585	6317	SIVAGANGA	शिवगंगा	\N	t
6318	33	585	6318	TIRUPPATHUR	तिरुप्पत्तूर	\N	t
6319	33	585	6319	TIRUPPUVANAM	तिरुप्पुवनम	\N	t
6320	33	586	6320	AMMAPETTAI	अम्मापेट्टई	\N	t
6321	33	586	6321	BUDALUR	बुदलूर	\N	t
6322	33	586	6322	KUMBAKONAM	कुंभकोणम	\N	t
6323	33	586	6323	MADUKKUR	मदुक्कुर	\N	t
6324	33	586	6324	ORATTANADU	ओरट्टनाडु	\N	t
6325	33	586	6325	PAPANASAM	पापनासम	\N	t
6326	33	586	6326	PATTUKKOTTAI	पत्तुकोत्तई	\N	t
6327	33	586	6327	PERAVURANI	पेरावुरानी	\N	t
6328	33	586	6328	SETHUBHAVACHATRAM	सेतुभवचत्रम्	\N	t
6329	33	586	6329	THANJAVUR	तंजावुर	\N	t
6330	33	586	6330	THIRUPPANANDAL	Thiruppanandal	\N	t
6331	33	586	6331	THIRUVAIYARU	थिरुवैयारु	\N	t
6332	33	586	6332	THIRUVONAM	तिरुवोनम	\N	t
6333	33	586	6333	TIRUVIDAIMARUDUR	तिरुविदाईमरुदुर	\N	t
6334	33	587	6334	COONOOR	कुन्नूर	\N	t
6335	33	587	6335	GUDALUR	गुडलूर	\N	t
6336	33	587	6336	KOTAGIRI	कोटागिरी	\N	t
6337	33	587	6337	UDHAGAMANDALAM	उधगमंडलम	\N	t
6338	33	588	6338	ANDIPATTI	अंडीपट्टी	\N	t
6339	33	588	6339	BODINAYAKKANUR	बोडिनायक्कनूर	\N	t
6340	33	588	6340	CHINNAMANUR	चिन्नामनूर	\N	t
6341	33	588	6341	KADAMALAIKUNDRU MYLADUMPARAI	कदमलाईकुंदरू मायलादुमपराई	\N	t
6342	33	588	6342	KAMBAM	कम्बम	\N	t
6343	33	588	6343	PERIYAKULAM	पेरियाकुलम	\N	t
6344	33	588	6344	THENI	तब मैं	\N	t
6345	33	588	6345	UTTAMAPALAIYAM	उत्तमपालयम	\N	t
6346	33	589	6346	ELLAPURAM	एलापुरम	\N	t
6347	33	589	6347	GUMMIDIPUNDI	गुम्मिडिपुंडी	\N	t
6348	33	589	6348	KADAMBATHUR	कदम्बथुर	\N	t
6349	33	589	6349	MINJUR	मिंजूर	\N	t
6350	33	589	6350	PALLIPATTU	पल्लीपट्टू	\N	t
6351	33	589	6351	POONAMALLEE	Poonamallee	\N	t
6352	33	589	6352	POONDI	पूंडी	\N	t
6353	33	589	6353	PUZHAL	पुझल	\N	t
6354	33	589	6354	R.K.PET	आर.के.पीईटी	\N	t
6355	33	589	6355	SHOLAVARAM	शोलावरम	\N	t
6356	33	589	6356	TIRUTTANI	तिरुत्तानी	\N	t
6357	33	589	6357	TIRUVALLUR	तिरुवल्लुर	\N	t
6358	33	589	6358	TIRUVELANGADU	तिरुवेलंगाडु	\N	t
6359	33	589	6359	VILLIVAKKAM	Villivakkam	\N	t
6360	33	590	6360	KODAVASAL	कोडवासल	\N	t
6361	33	590	6361	KORADACHERRY	कोराडाचेरी	\N	t
6362	33	590	6362	KOTTUR	कोत्तूर	\N	t
6363	33	590	6363	MANNARGUDI	मन्नारगुडी	\N	t
6364	33	590	6364	MUTHUPETTAI	मुथुपेट्टई	\N	t
6365	33	590	6365	NANNILAM	नन्निलम	\N	t
6366	33	590	6366	NIDAMANGALAM	निदामंगलम	\N	t
6367	33	590	6367	THIRUVARUR	थिरुवरुर	\N	t
6368	33	590	6368	TIRUTTURAIPPUNDI	तिरुत्तुराइपुंडी	\N	t
6369	33	590	6369	VALANGAIMAN	वलंगइमन	\N	t
6370	33	591	6370	ANDANALLUR	अंडानल्लूर	\N	t
6371	33	591	6371	LALGUDI	लालगुडी	\N	t
6372	33	591	6372	MANACHANELLUR	मनचनेल्लूर	\N	t
6373	33	591	6373	MANAPPARAI	मन्नापरई	\N	t
6374	33	591	6374	MANIKANDAM	मणिकंदम	\N	t
6375	33	591	6375	MARUNGAPURI	मारुंगापुरी	\N	t
6376	33	591	6376	MUSIRI	मुसिरी	\N	t
6377	33	591	6377	PULLAMBADI	पुल्लमबाड़ी	\N	t
6378	33	591	6378	TATTAYYANGARPETTAI	ताट्टयंगारपेट्टई	\N	t
6379	33	591	6379	THIRUVERAMBUR	तिरुवेरम्बुर	\N	t
6380	33	591	6380	THOTTIAM	थोट्टियम	\N	t
6381	33	591	6381	TURAIYUR	तुरैयुर	\N	t
6382	33	591	6382	UPPILIAPURAM	उप्पिलियापुरम	\N	t
6383	33	591	6383	VAIYAMPATTI	वैयामपट्टी	\N	t
6384	33	733	6384	ALANGULAM	आलंगुलम	\N	t
6385	33	592	6385	AMBASAMUDRAM	अम्बसमुद्रम	\N	t
6386	33	592	6386	CHERANMAHADEVI	चेरणमहादेवी	\N	t
6387	33	733	6387	KADAIYANALLUR	कडैयानल्लूर	\N	t
6388	33	733	6388	KADAYAM	कदयम	\N	t
6389	33	592	6389	KALAKADU	कालकाडु	\N	t
6390	33	733	6390	KEELAPAVOOR	कीलापावूर	\N	t
6391	33	733	6391	KURUVIKULAM	कुरुविकुलम	\N	t
6392	33	592	6392	MANUR	मनूर	\N	t
6393	33	733	6393	MELANEELITHANALLUR	मेलानीलिथानल्लूर	\N	t
6394	33	592	6394	NANGUNERI	नांगुनेरी	\N	t
6395	33	592	6395	PALAYAMKOTTAI	Palayamkottai	\N	t
6396	33	592	6396	PAPPAKUDI	पप्पाकुडी	\N	t
6397	33	592	6397	RADHAPURAM	राधापुरम	\N	t
6398	33	733	6398	SANKARANKOVIL	शंकरनकोविल	\N	t
6399	33	733	6399	SHENCOTTAH	शेनकोट्टा	\N	t
6400	33	733	6400	TENKASI	तेनकासी	\N	t
6401	33	592	6401	VALLIYOOR	वल्लियूर	\N	t
6402	33	733	6402	VASUDEVANALLUR	वासुदेवानल्लुर	\N	t
6403	33	593	6403	ANAKKAVUR	अनक्कावुर	\N	t
6404	33	593	6404	ARANI	अरणि	\N	t
6405	33	593	6405	CHENGAM	चंगम	\N	t
6406	33	593	6406	CHETPUT	चेटपुट	\N	t
6407	33	593	6407	CHEYYAR	चेय्यार	\N	t
6408	33	593	6408	JAWATHU HILLS	जवाथु पहाड़ियाँ	\N	t
6409	33	593	6409	KALASAPAKKAM	कलासपाक्कम	\N	t
6410	33	593	6410	KEELPENNATHUR	कीलपेन्नाथुर	\N	t
6411	33	593	6411	PERNAMALLUR	पेरनामल्लूर	\N	t
6412	33	593	6412	POLUR	पोलूर	\N	t
6413	33	593	6413	PUDUPALAYAM	पुडुपलयम	\N	t
6414	33	593	6414	THANDRAMPET	थंडरमपेट	\N	t
6415	33	593	6415	THELLAR	थेल्लर	\N	t
6416	33	593	6416	THURINJAPURAM	थुरिंजापुरम	\N	t
6417	33	593	6417	TIRUVANNAMALAI	तिरुवन्नामलाई	\N	t
6418	33	593	6418	VANDAVASI	वंदावासी	\N	t
6419	33	593	6419	VEMBAKKAM	वेम्बक्कम	\N	t
6420	33	593	6420	WEST ARANI	पश्चिम अरनी	\N	t
6421	33	594	6421	ALWARTHIRUNAGARI	अलवरथिरुनगरी	\N	t
6422	33	594	6422	KARUNGULAM	करुंगुलम	\N	t
6423	33	594	6423	KAYATHAR	कायथर	\N	t
6424	33	594	6424	KOVILPATTI	कोविलपट्टी	\N	t
6425	33	594	6425	OTTAPIDARAM	ओट्टापीडारम	\N	t
6426	33	594	6426	PUDUR	पुदुर	\N	t
6427	33	594	6427	SATTANKULAM	सत्तनकुलम	\N	t
6428	33	594	6428	SRIVAIKUNDAM	श्रीवैकुंठम	\N	t
6429	33	594	6429	THOOTHUKKUDI	Thoothukudi	\N	t
6430	33	594	6430	TIRUCHENDUR	तिरुचेन्डुर	\N	t
6431	33	594	6431	UDANGUDI	Udangudi	\N	t
6432	33	594	6432	VILATHIKULAM	विलाथिकुलम	\N	t
6433	33	732	6433	ALANGAYAN	अलंगयान	\N	t
6434	33	595	6434	ANAICUT	एनीकट	\N	t
6435	33	731	6435	ARAKKONAM	अराकोणम	\N	t
6436	33	731	6436	ARCOT	अर्काट	\N	t
6437	33	595	6437	GUDIYATTAM	गुडियाट्टम	\N	t
6438	33	732	6438	JOLARPET	जोलारपेट	\N	t
6439	33	595	6439	K.V.KUPPAM	के.वी.कुप्पम	\N	t
6440	33	732	6440	KANDILI	कांदिली	\N	t
6441	33	595	6441	KANIYAMBADI	कनियाम्बडी	\N	t
6442	33	595	6442	KATPADI	कट्पडी	\N	t
6443	33	731	6443	KAVERIPAKKAM	कावेरीपक्कम	\N	t
6444	33	732	6444	MADHANUR	मदनूर	\N	t
6445	33	732	6445	NATRAMPALLI	नटरामपल्ली	\N	t
6446	33	731	6446	NEMILI	नेमिली	\N	t
6447	33	595	6447	PERANAMBATTU	पेरनामबट्टू	\N	t
6448	33	731	6448	SHOLINGHUR	शोलिंघुर	\N	t
6449	33	731	6449	TIMIRI	तिमिरि	\N	t
6450	33	732	6450	TIRUPPATTUR	तिरुप्पत्तूर	\N	t
6451	33	595	6451	VELLORE	वेल्लोर	\N	t
6452	33	731	6452	WALAJAPET	वालाजापेट	\N	t
6453	33	729	6453	CHINNASALEM	चिन्नासलेम	\N	t
6454	33	596	6454	GINGEE	गिंगी	\N	t
6455	33	729	6455	KALLAKKURICHI	कल्लाकुरिची	\N	t
6456	33	729	6456	KALRAYANHILLS	कालरायनहिल्स	\N	t
6457	33	596	6457	KANAI	कनाई	\N	t
6458	33	596	6458	KANDAMANGALAM	कंडमंगलम	\N	t
6459	33	596	6459	KOLIYANUR	कोलियानूर	\N	t
6460	33	596	6460	MAILAM	मैलम	\N	t
6461	33	596	6461	MARAKKANAM	मरक्कनम	\N	t
6462	33	596	6462	MELMALAYANUR	मेलमलयनूर	\N	t
6463	33	596	6463	MUGAIYUR	मुगैयुर	\N	t
6464	33	596	6464	OLAKKUR	ओलक्कुर	\N	t
6465	33	729	6465	RISHIVANDIAM	ऋषिवन्दियम	\N	t
6466	33	729	6466	SANKARAPURAM	शंकरपुरम	\N	t
6467	33	729	6467	THIAGADURGAM	त्यागदुर्गम	\N	t
6468	33	596	6468	THIRUVENNAINALLUR	तिरुवेन्नैनल्लूर	\N	t
6469	33	729	6469	TIRUKKOYILUR	तिरुक्कोयिलुर	\N	t
6470	33	729	6470	TIRUNAVALUR	तिरुनवलूर	\N	t
6471	33	729	6471	ULUNDURPET	उलुन्दुरपेट	\N	t
6472	33	596	6472	VALLAM	वल्लम	\N	t
6473	33	596	6473	VANUR	वनूर	\N	t
6474	33	596	6474	VIKRAVANDI	विक्रवंडी	\N	t
6475	33	597	6475	ARUPPUKOTTAI	Aruppukottai	\N	t
6476	33	597	6476	KARIAPATTI	करियापट्टी	\N	t
6477	33	597	6477	NARIKUDI	नारिकुडी	\N	t
6478	33	597	6478	RAJAPALAIYAM	राजपालयम	\N	t
6479	33	597	6479	SATTUR	सत्तूर	\N	t
6480	33	597	6480	SIVAKASI	शिवकाशी	\N	t
6481	33	597	6481	SRIVILLIPUTTUR	श्रीविल्लीपुत्तूर	\N	t
6482	33	597	6482	TIRUCHULI	तिरुचुली	\N	t
6483	33	597	6483	VEMBAKOTTAI	वेम्बाकोट्टई	\N	t
6484	33	597	6484	VIRUDHUNAGAR	विरुधुनगर	\N	t
6485	33	597	6485	WATRAP	वॉटरैप	\N	t
6486	34	598	6486	KARAIKAL	कराईकल	\N	t
6487	34	599	6487	MAHE	माहे	\N	t
6488	34	600	6488	ARIANKUPPAM	अरियानकुप्पम	\N	t
6489	34	600	6489	OZHUKARAI	ओझुकराई	\N	t
6490	34	600	6490	VILLIANUR	Villianur	\N	t
6491	34	601	6491	YANAM	यानम	\N	t
6492	35	632	6492	DIGLIPUR	दिगलिपुर	\N	t
6493	35	602	6493	FERRARGUNJ	फ़रारगंज	\N	t
6494	35	602	6494	LITTLE ANDAMAN	छोटा अंडमान	\N	t
6495	35	632	6495	MAYABUNDER	मायाबंदर	\N	t
6496	35	602	6496	PROTHRAPUR	प्रोथ्रापुर	\N	t
6497	35	632	6497	RANGAT	रंगत	\N	t
6498	35	603	6498	CAMPBELL BAY	कैम्पबेल खाड़ी	\N	t
6499	35	603	6499	CAR NICOBAR	कार निकोबार	\N	t
6500	35	603	6500	NANCOWRIE	ननकोवायर	\N	t
6501	28	746	6501	Routhulapudi	रौथुलापुडी	\N	t
6502	28	505	6502	RAJAHMUNDRY URBAN	राजमुंदरी शहरी	\N	t
6503	28	746	6503	KAKINADA URBAN	काकीनाडा शहरी	\N	t
6504	2	18	6504	DHARAMSHALA	धर्मशाला	\N	t
6505	10	611	6505	ARWAL	अरवल	अरवल	t
6506	10	611	6506	KALER	कलेर	कलेर	t
6507	10	611	6507	KAPRI	कापरी	करपी	t
6508	10	611	6508	SONBHADRA-BANSI-SURAJPUR	सोनभद्र-बांसी-सूरजपुर	सोनभद्र बंशी सुर्यापूर	t
6509	10	611	6509	KURTHA	कुर्था	कुर्था	t
6510	13	251	6510	SURUHOTO	सुरुहोतो	\N	t
6511	13	614	6511	KIPHIRE	किफायर	\N	t
6512	13	614	6512	PUNGRO	पुंगरो	\N	t
6513	13	614	6513	SITIMI	सिटीमी	\N	t
6514	13	615	6514	LONGLENG	लम्बाई	\N	t
6515	13	615	6515	TAMLU	तमलू	\N	t
6516	15	268	6516	Serchhip	सेरछिप	\N	t
6519	15	268	6519	East Lungdar	पूर्वी लुंगदार	\N	t
6520	15	262	6520	CHAMPHAI	चम्फाई	\N	t
6521	15	263	6521	BILKHAWTHLIR	बिल्खावथ्लिर	\N	t
6522	11	226	6522	Passingdang	पासिंगडांग	\N	t
6523	11	226	6523	KABI TINGDA	काबी टिंगडा	\N	t
6524	11	227	6524	TEMI	विषयों	\N	t
6525	11	227	6525	Wok	कडाई	Sikip	t
6526	11	227	6526	YANGANG	यांगंग	\N	t
6527	11	227	6527	SUMBUK	सुम्बुक	\N	t
6528	11	228	6528	YUKSOM	युकसोम	\N	t
6529	11	228	6529	DENTAM	डेंटम	\N	t
6530	11	742	6530	KALUK	कलुक	\N	t
6531	11	742	6531	DARAMDIN	DARAMDIN	\N	t
6532	11	225	6532	KHAMDONG	खामदोंग	\N	t
6533	11	741	6533	DUGA	दुगा	\N	t
6534	11	225	6534	RAKDONG TINTEK	राकडोंग टिनटेक	\N	t
6535	11	225	6535	RANKA	रांका	\N	t
6536	11	741	6536	RHENOCK	रिनाक	\N	t
6537	11	741	6537	REGHU	रघु	\N	t
6538	2	23	6538	NANKHARI	ननखड़ी	\N	t
6539	1	12	6539	THANA MANDI	थाना मंडी	\N	t
6540	37	6	6540	GM PORA (TRESPONE)	जीएम पोरा (ट्रेस्पोन)	\N	t
6541	37	6	6541	LUNGNAK	लुंगनाक	\N	t
6542	37	9	6542	Saspol	ससपोल	\N	t
6543	37	9	6543	Chuchot	चुचोट	\N	t
6544	37	9	6544	Panamic	पनामिक	\N	t
6545	1	623	6545	TULAIL	तुलैल	\N	t
6546	1	626	6546	WAKOORA	वकूरा	\N	t
6548	18	617	6548	ODALGURI	ओडालगुरी	\N	t
6549	18	617	6549	BHERGAON	भेरगांव	\N	t
6550	18	617	6550	MAZBAT	मज़बत	\N	t
6551	18	617	6551	ROWTA	रौता	\N	t
6552	18	617	6552	KALAIGAON	कलाईगांव	\N	t
6553	18	617	6553	KHOIRABARI	खोइराबारी	\N	t
6554	18	617	6554	BORSOLA	बोरसोला	\N	t
6555	18	617	6555	BECHIMARI	बेचिमारी	\N	t
6556	18	617	6556	DALGAON-SIALMARI	दलगांव-सियालमारी	\N	t
6557	18	617	6557	PUB-MANGALDAI	पब-मंगलदाई	\N	t
6558	18	617	6558	PASCHIM-MANGALDAI	पश्चिम-मंगलदै	\N	t
6559	18	285	6559	HATIDHURA	हाथीधुरा	\N	t
6560	18	618	6560	RANI (PT)	रानी (पीटी)	\N	t
6561	18	618	6561	BEZERA (PT)	बेज़ेरा (पीटी)	\N	t
6562	11	225	6562	MARTAM	मार्तम	\N	t
6563	11	227	6563	JORETHANG	जोरेथांग	\N	t
6564	11	227	6564	NAMTHANG	नामथांग	\N	t
6565	14	254	6565	Henglep	हेंगलेप	\N	t
6566	18	294	6566	Chapor-Salkocha-BTC	चपोर-सलकोचा-बीटीसी	\N	t
6567	18	294	6567	Bilashipara-BTC	बिलाशीपारा-बीटीसी	\N	t
6568	18	294	6568	Mahamaya-BTC	महामाया-बीटीसी	\N	t
6569	18	294	6569	Golakganj-BTC	गोलकगंज-बीटीसी	\N	t
6570	18	294	6570	Rupshi-BTC	रूपशी-बीटीसी	\N	t
6571	14	254	6571	Lamka	लमका	\N	t
6572	14	254	6572	Saikot	सैकोट	\N	t
6573	14	254	6573	Samulamlan	समुलामलान	\N	t
6574	14	254	6574	Sangaikot	संगाईकोट	\N	t
6575	14	254	6575	Singngat	सिंगनगाट	\N	t
6576	14	715	6576	Thanlon	थानलॉन	\N	t
6578	14	254	6578	Tuibong	तुईबोंग	\N	t
6580	14	253	6580	KHENGJOY	खेंजोय	\N	t
6581	14	714	6581	KHOUPUM	ख़ौपुम	\N	t
6595	18	294	6595	Debitola-BTC	डेबिटोला-बीटीसी	\N	t
6606	8	88	6606	CHHOTI SARWAN	छोटी सरवन	\N	t
6607	14	260	6607	LUNGCHONG MEIPHAI	लंगचोंग मेइफाई	\N	t
6608	20	343	6608	HATGAMHARIA	हाटगम्हरिया	\N	t
6609	20	343	6609	ANANDPUR	आनंदपुर	\N	t
6610	20	343	6610	GUDRI	गुदरी	\N	t
6611	20	342	6611	PAKARTANR	पकर्तन	\N	t
6612	20	342	6612	KERSAI	केरसई	\N	t
6613	20	342	6613	BANSJORE	बांसजोर	\N	t
6614	8	101	6614	PILIBANGA	पीलीबंगा	\N	t
6615	8	101	6615	SANGARIA	संगरिया	\N	t
6616	8	101	6616	TIBBI	टिब्बी	\N	t
6617	8	101	6617	RAWATSAR	रावतसर	\N	t
6620	8	117	6620	LASADIYA	लसाडिया	\N	t
6621	3	27	6621	ATTARI	अटारी	\N	t
6623	20	324	6623	SONARAITHARI	सोनारायठारी	\N	t
6624	20	324	6624	MARGOMUNDA	मार्गोमुंडा	\N	t
6625	20	331	6625	ALBERT EKKA	अल्बर्ट एक्का	\N	t
6626	20	322	6626	CHANDRAPURA	चंद्रपुर	\N	t
6627	20	328	6627	KETAR	केतार	\N	t
6628	20	328	6628	DANDA	डंडा	\N	t
6629	20	328	6629	BISHUNPURA	बिशुनपुरा	\N	t
6630	20	328	6630	BARDIHA	बरडीहा	\N	t
6631	20	328	6631	SAGMA	SAGMA	\N	t
6632	20	327	6632	BORAM	बोरम	\N	t
6633	20	327	6633	GURABANDA	गुड़ाबांदा	\N	t
6634	20	335	6634	BARIYATU	बरिअतु	\N	t
6635	20	335	6635	HERHANJ	हेरहंज	\N	t
6636	20	339	6636	NAGRI	नगरी	\N	t
6637	20	339	6637	ITKI	इटकी	\N	t
6638	20	339	6638	RAHE	रहे	\N	t
6639	20	339	6639	KHELARI	खेलारी	\N	t
6641	20	330	6641	BASANTRAY	बसंतराय	\N	t
6642	20	325	6642	PURVI TUNDI	पूर्वी टुंडी	\N	t
6643	20	329	6643	SURIYA	सुरिया	\N	t
6644	20	338	6644	MOHAMADGANJ	मोहम्मदगंज	\N	t
6645	20	338	6645	PIPRA	पिपरा	\N	t
6646	20	338	6646	NAWDIHA BAZAR	नवडीहा बाजार	\N	t
6647	20	338	6647	UNTARI ROAD	उंटारी रोड	\N	t
6648	20	338	6648	NAWA BAZAR	नावा बाजार	\N	t
6649	20	338	6649	PADWA	पड़वा	\N	t
6650	20	338	6650	TARHASI	तरहसी	\N	t
6651	20	334	6651	DOMCHANCH	डोमचांच	\N	t
6652	20	341	6652	KUKRU	कुकरू	\N	t
6653	20	333	6653	FATEHPUR	फ़तेहपुर	\N	t
6654	20	333	6654	KARMATANR VIDYASAGAR	कर्मातंर विद्यासागर	\N	t
6690	20	323	6690	KANHACHATTI	कान्हाचट्टी	\N	t
6691	20	323	6691	MAYURHAND	मयूरहंड	\N	t
6692	32	562	6692	KALIKAVU	कालिकावु	\N	t
6693	32	567	6693	PANAMARAM	पनामारम	\N	t
6694	32	557	6694	PANOOR	पनूर	\N	t
6695	32	557	6695	KALLIASSERI	कालियास्सेरी	\N	t
6696	32	558	6696	PARAPPA	परप्पा	\N	t
6697	32	558	6697	KARADKA	कराडका	\N	t
6698	20	336	6698	KAIRO	कैरो	\N	t
6699	20	336	6699	PESHRAR	पेशरार	\N	t
6701	1	12	6701	DOONGI	डोंगी	\N	t
6707	20	332	6707	DARU	दारु	\N	t
6708	20	332	6708	KATKAMDAG	कटकमदाग	\N	t
6709	20	332	6709	DADI	दादी	\N	t
6710	20	332	6710	TATIJHARIYA	टाटीझरिया	\N	t
6711	20	332	6711	CHALKUSHA	चलकुशा	\N	t
6712	1	1	6712	QAZIGUND (PARTLY)	काजीगुंड (आंशिक रूप से)	\N	t
6714	9	185	6714	KARAUDIKALA	करौदीकला	\N	t
6715	8	93	6715	KHAJUWALA	खाजूवाला	\N	t
6716	20	607	6716	CHITARPUR	चितरपुर	\N	t
6717	20	607	6717	DULMI	डुलमी	\N	t
6718	8	107	6718	BAWADI	बावड़ी	\N	t
6719	8	100	6719	GHARSANA	घड़साना	\N	t
6721	16	272	6721	Lefunga	लेफुंगा	লেফুঙ্গা	t
6723	16	271	6723	Jolaibari	जोलाइबारी	জোলাইবাড়ি	t
6725	16	654	6725	Silachari	सिलाचारी	শিলাছড়ি	t
6727	16	270	6727	Jubarajnagar	जुबराजनगर	যুবরাজনগর	t
6729	16	269	6729	Durgachowmuhani	दुर्गाचौमुहानी	দূর্গা চৌমূহনি	t
6731	6	69	6731	SIHMA	सिहमा	\N	t
6732	8	104	6732	CHITALWANA	चितलवाना	\N	t
6733	6	68	6733	ISMAILABAD	इस्माइलाबाद	\N	t
6734	6	619	6734	PRITHLA	पृथला	\N	t
6735	3	651	6735	Arniwala Shiekh Subhan	अरनीवाला शेख सुभान	ਅਰਨੀਵਾਲਾ ਸ਼ੇਖ ਸੁਭਾਨ	t
6736	3	43	6736	DIRBA	दिर्बा	ਦਿੜ੍ਹਬਾ	t
6737	13	245	6737	Sechu Zubza	सेचु ज़ुब्ज़ा	Sechu Zubza	t
6738	13	245	6738	Botsa	बोत्सा	Botsa	t
6739	13	245	6739	Chunlikha	चुनलिखा	Chunlikha	t
6740	13	246	6740	Chuchuyimlang	Chuchuyimlang	Chuchuyimlang	t
6741	13	246	6741	Tuli	तुली	Tuli	t
6742	13	246	6742	Tsurangkong	त्सुरंगकोंग	Tsurangkong	t
6743	13	250	6743	Changpang	चांगपांग	Changpang	t
6744	13	250	6744	Ralan	रालन	Ralan	t
6745	13	251	6745	Akuhaito	अकुहैतो	Akuhaito	t
6746	13	251	6746	Satoi	सतोई	Satoi	t
6747	13	615	6747	Sakshi	साक्षी	Sakshi	t
6748	13	244	6748	CHUMUKEDIMA	चुमुकेदिमा	CHUMUKEDIMA	t
6749	13	244	6749	AGHUNAQA	अघुनाका	AGHUNAQA	t
6750	13	247	6750	Aboi	अबोई	Aboi	t
6751	13	247	6751	ANGJANGYANG	आंगजंगयांग	ANGJANGYANG	t
6752	13	249	6752	PANSO	PANSO	PANSO	t
6753	13	248	6753	WEZIHO	वेज़िहो	WEZIHO	t
6754	13	248	6754	CHETHEBA	चेथेबा	CHETHEBA	t
6755	13	248	6755	CHIZAMI	चिज़ामी	CHIZAMI	t
6756	13	613	6756	ATHIBUNG	एथिबंग	ATHIBUNG	t
6757	13	614	6757	LONGMATRA	लोंगमात्रा	LONGMATRA	t
6758	13	614	6758	KHONSA	खोंसा	KHONSA	t
6776	6	69	6776	NIZAMPUR	निज़ामपुर	NIZAMPUR	t
6777	6	69	6777	SATNALI	सतनाली	\N	t
6778	6	75	6778	MURTHAL	मुरथल	\N	t
6779	3	662	6779	GHAROTA	घरोटा	\N	t
6780	16	269	6780	Raishyabari	रायश्याबारी	রইস্যাবাড়ি	t
6781	16	269	6781	Ganganagar	गंगानगर	গঙ্গানগর	t
6782	16	654	6782	Tepania	तेपनिया	টেপানিয়া	t
6783	16	270	6783	Kalacherra	कालचेर्रा	কালাছেড়া	t
6784	16	270	6784	Laljuri	लालजुरी	লালজুড়ি	t
6785	16	655	6785	Chandipur	चांदीपुर	চন্ডিপুর	t
6786	16	653	6786	Charilam	चारिलम	চড়িলাম	t
6787	16	653	6787	Mohanbhog	मोहनभोग	মোহনভোগ	t
6788	16	271	6788	Poangbari	पोंगबारी	পোআংবাড়ি	t
6789	16	271	6789	Bharat Chandra Nagar	भरत चंद्र नगर	ভারত চন্দ্র নগর	t
6790	16	272	6790	Old Agartala	पुराना अगरतला	পুরাতন আগরতলা	t
6791	16	272	6791	Bamutia	बमुटिया	বামুটিয়া	t
6792	16	272	6792	Belbari	बेलबाड़ी	বেলবাড়ি	t
6794	12	666	6794	PONGCHAU	पोंगचौ	PONGCHAU	t
6796	12	666	6796	NIAUSA	एनआईएयूएसए	NIAUSA	t
6798	12	241	6798	LIMEKING	चूना लगाना	\N	t
6799	12	241	6799	PAYENG	Payeng	\N	t
6800	12	241	6800	CHETAM	चेतम	\N	t
6801	12	241	6801	BARIRIJO	बैरिरिजो	\N	t
6802	12	718	6802	PUCHI GEKO	पुची गेको	\N	t
6803	12	241	6803	Siyum	सियुम	\N	t
6804	12	242	6804	Nafra	नफरा	\N	t
6805	12	242	6805	Singchung	सिंगचुंग	\N	t
6806	12	238	6806	KITPI	KITPI	\N	t
6807	12	238	6807	ZEMITHANG DUDUNGHAR	ज़ेमिथांग डुडुन्घर	\N	t
6808	12	238	6808	MUKTO BONGKHAR	मुक्तो बोंगखार	\N	t
6810	12	237	6810	MENGIO	मेंगियो	\N	t
6811	12	237	6811	BORUM	बोरम	\N	t
6812	12	237	6812	BALIJAN	बलियाजन	\N	t
6813	12	237	6813	KIMIN	किमिन	\N	t
6814	12	229	6814	Khimiyang	खिमियांग	\N	t
6815	12	229	6815	Manmao	मनमाओ	\N	t
6816	12	229	6816	Diyun	दियूं	Diyun	t
6817	12	229	6817	Vijoynagar	विजयनगर	\N	t
6819	8	92	6819	BIJOLIYA	बिजोलिया	BIJOLIYA	t
6820	8	102	6820	Jalsu	जालसू	Jalsu	t
6821	8	102	6821	PAOTA	पाओटा	\N	t
6822	8	88	6822	GANGAR TALAI	गांगर तलाई	GANGAR TALAI	t
6823	8	97	6823	LAWAN	लॉन	LAWAN	t
6824	8	113	6824	Chauth Ka Barwara	चौथ का बरवाड़ा	Chauth Ka Barwara	t
6825	8	90	6825	KALYANPUR	कल्याणपुर	KALYANPUR	t
6826	8	99	6826	JOTHARI	जोथारी	JHOTHARI	t
6827	8	88	6827	ARTHUNA	अर्थुना	ARTHUNA	t
6828	8	88	6828	TALWARA	तलवाड़ा	TALWARA	t
6829	28	745	6829	NELLIPAKA	नेलिपाका	NELLIPAKA	t
6830	8	90	6830	Patodi	पाटोदी	\N	t
6831	8	107	6831	SEKHALA	सेखाला	SEKHALA	t
6832	8	107	6832	DECHU	देचु	\N	t
6833	8	90	6833	SAMDARI	समदड़ी	\N	t
6834	8	90	6834	GADRA ROAD	गडरा रोड	\N	t
6835	8	99	6835	SABLA	सबला	SABLA	t
6836	8	99	6836	CHIKHALI	चिखली	CHIKHALI	t
6837	8	99	6837	GALIYAKOAT	गलियाकोट	GALIYAKOAT	t
6838	8	99	6838	DOVADA	डोवाडा	DOVADA	t
6839	8	90	6839	GIRA	गिरा	GIRA	t
6840	8	90	6840	SEDWA	सेड़वा	SEDWA	t
6841	30	552	6841	Dharbandora	धारबंदोरा	\N	t
6842	8	90	6842	GUDHAMALANI	गुढ़ामालानी	GUDHAMALANI	t
6843	8	90	6843	RAMSAR	रामसर	RAMSAR	t
6844	8	90	6844	DHANAU	धनौ	DHANAU	t
6845	8	105	6845	BHAWANI MANDI	भवानीमंडी	\N	t
6846	8	107	6846	LOHAWAT	लोहावट	\N	t
6847	8	107	6847	BAPINI	बापिनी	\N	t
6848	8	117	6848	SEMARI	सेमरी	SEMARI	t
6849	8	117	6849	SAYRA	सायरा	SAYRA	t
6850	8	117	6850	PHALASIYA	फलासिया	PHALASIYA	t
6851	8	117	6851	RISHBHDEO	ऋषभदेव	RISHBHDEO	t
6852	8	107	6852	PEEPAD SAHAR	पीपाड़शहर	\N	t
6853	8	105	6853	AKLERA	अकलेरा	\N	t
6854	8	110	6854	NAWA	नवा	NAWA	t
6855	8	107	6855	TINWARI	तिंवरी	\N	t
6856	8	114	6856	PATAN	पाटन	PATAN	t
6857	8	110	6857	KHINVSAR	खींवसर	KHINVSAR	t
6858	8	96	6858	BIDASAR	बीदासर	Bidasar	t
6859	8	110	6859	MOLASAR	मोलसर	MOLASAR	t
6860	8	86	6860	SARWAR	सरवर	SARWAR	t
6861	1	1	6861	Anantnag	अनंतनाग	Anantnag	t
6862	1	5	6862	Arnia	अरनिया	Arnia	t
6863	1	5	6863	Bhalwal Brahmana	भलवाल ब्राह्मणा	Bhalwal Brahmana	t
6864	1	5	6864	Maira Mandrian	मायरा मैंड्रियन	Maira Mandrian	t
6865	1	5	6865	Chowki Choura	चौकी चौरा	Chowki Choura	t
6866	1	5	6866	Samwan	सामवां	Samwan	t
6867	1	5	6867	Nagrota	नगरोटा	Nagrota	t
6868	1	5	6868	Mandal Phallain	मंडल फालैन	Mandal Phallain	t
6869	8	100	6869	VIJAINAGAR	विजयनगर	VIJAINAGAR	t
6871	8	98	6871	SAIPAU	सैपऊ	SAIPAU	t
6875	1	13	6875	Harwan Rural Area Dara	हरवन ग्रामीण क्षेत्र दारा	Harwan Rural Area Dara	t
6876	1	13	6876	Khanmoh	खानमोह	Khanmoh	t
6877	1	625	6877	Keller	केलर	Keller	t
6878	1	625	6878	Kanji Ullar	कांजी उल्लार	Kanji Ullar	t
6879	1	625	6879	Ramnagri	रामनगरी	Ramnagri	t
6880	1	625	6880	Imamsahib	इमामसाहब	Imamsahib	t
6881	1	625	6881	Kaprin	काप्रिन	Kaprin	t
6882	1	625	6882	Chitragam	चित्रगाम	Chitragam	t
6883	1	625	6883	Zainpora	ज़ैनपोरा	Zainpora	t
6884	1	625	6884	Harman	harman	Harman	t
6885	1	626	6885	Sherpathri	शेरपथरी	Sherpathri	t
6886	1	626	6886	Safapora	सफापोरा	Safapora	t
6887	1	626	6887	Gund	गुंड	Gund	t
6889	1	622	6889	Kund	कुंड	Kund	t
6890	1	622	6890	Manzgam	मंज़गाम	Manzgam	t
6891	1	622	6891	Frisal	फ्रिसल	Frisal	t
6892	1	622	6892	Pombay	पोम्बे	Pombay	t
6893	1	622	6893	Behibag	बेहीबाग	Behibag	t
6894	1	622	6894	D K Marg	डी के मार्ग	D K Marg	t
6895	1	11	6895	Awantipora	अवंतिपुरा	Awantipora	t
6896	1	11	6896	Newa	नया	Newa	t
6897	1	11	6897	Litter	कूड़ा	Litter	t
6898	1	11	6898	Aripal	अरिपाल	Aripal	t
6899	1	11	6899	Dadsara	ददसरा	Dadsara	t
6900	1	11	6900	Shadimarg	शादीमार्ग	Shadimarg	t
6901	1	620	6901	Palmar	हथेली का	Palmar	t
6902	1	620	6902	Trigam	त्रिगाम	Trigam	t
6903	1	620	6903	Thakraie	ठाकराई	Thakraie	t
6904	1	620	6904	Bunjwah	बंजवाह	Bunjwah	t
6905	1	620	6905	Mughalmaidan	मुगलमैदान	Mughalmaidan	t
6906	3	34	6906	MEHATPUR	मेहतपुर	MEHATPUR	t
6907	8	94	6907	BUNDI	बूंदी	BUNDI	t
6908	1	623	6908	Aloosa	आलूसा	Aloosa	t
6909	1	623	6909	Bonkoot	बोनकूट	Bonkoot	t
6910	1	623	6910	Arin	अरिन	Arin	t
6911	1	623	6911	Naidkhay	नाइदखाय	Naidkhay	t
6912	1	623	6912	Ganstan	गणस्तान	Ganstan	t
6913	1	623	6913	Nowgam	नौगाम	Nowgam	t
6914	1	623	6914	Baktoor	बक्तूर	Baktoor	t
6915	1	2	6915	Parnewa	परनेवा	Parnewa	t
6916	1	2	6916	Sukhnag Hard Panzoo	सुखनाग हार्ड पंजू	Sukhnag Hard Panzoo	t
6917	1	2	6917	Waterhail	वाटरहेल	Waterhail	t
6918	1	2	6918	Pakherpora	पखेरपोरा	Pakherpora	t
6919	1	2	6919	Charisharief	चैरीशरीफ़	Charisharief	t
6920	1	2	6920	Surasyar	सुरस्यार	Surasyar	t
6921	1	2	6921	Soibugh	सोइबुघ	Soibugh	t
6922	1	2	6922	Rathsun	रथसुन	Rathsun	t
6923	1	2	6923	S K Pora	एस के पोरा	S K Pora	t
6924	1	14	6924	Jaganoo	जगानू	Jaganoo	t
6925	1	14	6925	Khoon	खून	Khoon	t
6926	1	14	6926	Kulwanta	कुलवंता	Kulwanta	t
6927	1	14	6927	Latti	लाटी	Latti	t
6928	1	14	6928	Moungri	मौंगरी	Moungri	t
6929	1	14	6929	Narsoo	नरसू	Narsoo	t
6930	1	14	6930	Chanunta Dalsar	चनुनता दलसर	Chanunta  Dalsar	t
6931	1	14	6931	Parli Dhar	पारली धार	Parli Dhar	t
6932	1	14	6932	Sewna	सेवना	Sewna	t
6933	1	14	6933	Tikri	टिकारी	Tikri	t
6934	1	624	6934	Nud	नग्न	Nud	t
6935	1	624	6935	Sumb	सुम्ब	Sumb	t
6936	1	624	6936	Rajpura	राजपुरा	Rajpura	t
6937	1	624	6937	Ramgarh	रामगढ़	Ramgarh	t
6938	1	627	6938	Bamagh	बामाघ	Bamagh	t
6939	1	627	6939	Katra	कटरा	Katra	t
6940	1	627	6940	Panthal	पंथाल	Panthal	t
6941	1	627	6941	Thuroo	थुरू	Thuroo	t
6942	1	627	6942	Jig Bagli	जिग बागली	Jig bagli	t
6943	1	627	6943	Thakrakote	ठकराकोट	Thakrakote	t
6944	1	627	6944	Gulab Garh	गुलाब गढ़	Gulab Garh	t
6945	1	627	6945	Chassana	चौसाना	Chassana	t
6946	1	621	6946	Batote	बटोटे	Batote	t
6947	1	621	6947	Rajgarh	राजगढ़	Rajgarh	t
6948	1	621	6948	Ukhral	उखराल	Ukhral	t
6949	1	621	6949	Sangaldan	संगलदान	Sangaldan	t
6950	1	621	6950	Gundi Dharam	गुंडी धरम	Gundi Dharam	t
6951	1	621	6951	Gandhri	गांधारी	Gandhri	t
6952	1	621	6952	Khari	खारी	Khari	t
6953	1	12	6953	Budhal New	बुद्धल नया	Budhal New	t
6954	1	12	6954	Khawas	खवास	Khawas	t
6955	1	12	6955	Panjgrian	पंजग्रियां	Panjgrian	t
6956	1	12	6956	Qila Darhal	किला दरहाल	Qila Darhal	t
6957	1	12	6957	Moughla	मुग़ला	Moughla	t
6958	1	12	6958	Seri	सेरी	Seri	t
6959	1	12	6959	Dhangri	ढांगरी	Dhangri	t
6960	1	12	6960	Siot	सियोट	Siot	t
6961	1	12	6961	Lamberi	लम्बेरी	Lamberi	t
6962	1	12	6962	Planger	प्लांजर	Planger	t
6963	1	10	6963	Nangali Sahib Sain Baba	नंगाली साहिब सैन बाबा	Nangali Sahib Sain Baba	t
6964	1	10	6964	Sathra	सथरा	Sathra	t
6965	1	10	6965	Loran	लोरन	Loran	t
6966	1	10	6966	Mankote	मनकोट	Mankote	t
6967	1	10	6967	Lassana	लसाना	Lassana	t
6968	1	7	6968	Duggain	डुग्गैन	Duggain	t
6969	1	7	6969	Baggan	बग्गन	Baggan	t
6970	1	7	6970	Bhoond	भूण्ड	Bhoond	t
6971	1	7	6971	Mahanpur	महानपुर	Mahanpur	t
6972	1	7	6972	Dhar Mahanpur	धार महानपुर	Dhar Mahanpur	t
6973	1	7	6973	Mandli	मंदली	Mandli	t
6974	1	7	6974	Nagrota Gujroo	नगरोटा गुजरू	Nagrota Gujroo	t
6975	1	7	6975	Keerian Gangyal	कीरियन गंग्याल	Keerian Gangyal	t
6976	1	7	6976	Nagri	नगरी	Nagri	t
6977	1	7	6977	Dinga Amb	डिंगा अंब	Dinga Amb	t
6978	1	7	6978	Marheen	मरहीं	Marheen	t
6979	1	5	6979	Kharah Balli	खराह बल्ली	Kharah Bhalli	t
6980	1	5	6980	Pragwal	प्रगवाल	Pragwal	t
6981	1	5	6981	Mathwar	मथवार	Mathwar	t
6982	1	5	6982	Suchetgarh	सुचेतगढ़	Suchetgarh	t
6983	1	4	6983	Kastigarh	कास्तीगढ़	Kastigarh	t
6984	1	4	6984	Khellani	खेलानी	Khellani	t
6985	1	4	6985	Chiralla	चिरल्ला	Chiralla	t
6986	1	4	6986	Kahara	कहारा	Kahara	t
6987	1	4	6987	Bhalla	भल्ला	Bhalla	t
6988	1	4	6988	Dali Udhyanpur	डाली उधयनपुर	Dali Udhyanpur	t
6989	1	4	6989	Changa	चांगा	Changa	t
6990	1	4	6990	Jakyas	जक्यास	Jakyas	t
6991	1	4	6991	Chilli Pingal	मिर्च पिंगल	Chilli Pingal	t
6992	1	8	6992	Keran	केरन	Keran	t
6993	1	8	6993	Meliyal	मेलियाल	Meliyal	t
6994	1	8	6994	Reddi Chowkibal	रेड्डी चौकीबल	Reddi Chowkibal	t
6995	1	8	6995	Qadirabad	कादिराबाद	Qadirabad	t
6996	1	8	6996	Drugmulla	द्रुगमुल्ला	Drugmulla	t
6997	1	8	6997	Nutnoosa	नटनोसा	Nutnoosa	t
6998	1	8	6998	Hayhama	हाहामा	Hayhama	t
6999	1	8	6999	Machil	माचिल	Machil	t
7000	1	8	7000	Tarathpora	ताराथपोरा	Tarathpora	t
7001	1	8	7001	Magam	मागम	Magam	t
7002	1	8	7002	Handwara	हंदवाड़ा	Handwara	t
7003	1	8	7003	Mawar Kalamabad	मावर कलामाबाद	Mawar Kalamabad	t
7004	1	8	7004	Qaziabad SUPERNAGAMA	क़ाज़ियाबाद सुपरनगामा	Qaziabad SUPERNAGAMA	t
7006	1	3	7006	Bijhama	बिझामा	Bijhama	t
7007	1	3	7007	Chandil Wangam	चांडिल वांगम	Chandil Wangam	t
7008	1	3	7008	Hardaboora	हरदाबूरा	Hardaboora	t
7009	1	3	7009	Kandi Rafiabad	कंडी रफियाबाद	Kandi Rafiabad	t
7010	1	3	7010	Khaipora	खाईपोरा	Khaipora	t
7011	1	3	7011	Lalpora	लालपोरा	Lalpora	t
7012	1	3	7012	Nadihal	नदिहाल	Nadihal	t
7013	1	3	7013	Narwah	नरवा	Narwah	t
7014	1	3	7014	Noorkah	नूरका	Noorkah	t
7015	1	3	7015	Paranpeela	परनपीला	Paranpeela	t
7016	1	3	7016	Sangrama	संग्राम	Sangrama	t
7017	1	3	7017	Sherabad Khore	शेराबाद खोर	Sherabad Khore	t
7018	1	3	7018	Tujjar Sharief	तुज्जर शरीफ	Tujjar Sharief	t
7019	1	3	7019	Wailoo	वेलू	Wailoo	t
7020	1	1	7020	Bijibehara	बिजिबहरा	Bijibehara	t
7021	1	1	7021	Chathergul	चैथरगुल	Chathergul	t
7022	1	1	7022	Hiller Shahabad	हिलेर शाहाबाद	Hiller Shahabad	t
7023	6	71	7023	SANAULI KHURD	सनौली खुर्द	SANAULI KHURD	t
7024	8	91	7024	PAHARI	पहाड़ी	PAHARI	t
7025	12	678	7025	LEKANG	लेकांग	\N	t
7027	12	230	7027	Anelih Arzu	एनेलिह आरज़ू	Anelih Arzu	t
7028	12	230	7028	ETALIN MALINYE	एतालिन मालिनी	ETALIN MALINYE	t
7029	12	666	7029	KANUBARI	कनुबारी	\N	t
7030	12	666	7030	WAKKA	वक्का	\N	t
7031	1	1	7031	Quimoh Anantnag District Part	क्विमोह अनंतनाग जिला भाग	Quimoh Anantnag District Part	t
7032	1	1	7032	Vessu	वेसु	Vessu	t
7033	1	1	7033	Verinag	वेरीनाग	Verinag	t
7034	1	1	7034	Pahalgam	पहलगाम	Pahalgam	t
7035	1	1	7035	Larnoo	लारनू	Larnoo	t
7036	1	1	7036	Sagam	सगम	Sagam	t
7037	1	5	7037	Miran Sahib	मीरां साहिब	Miran Sahib	t
7038	37	6	7038	Soudh	सौंध	Soudh	t
7039	37	6	7039	Bhimbat	भीमबट	Bhimbat	t
7040	37	6	7040	Pashkum	पशकुम	Pashkum	t
7041	37	6	7041	Lotsum	लोट्सम	Lotsum	t
7042	37	6	7042	Barsoo	बरसू	Barsoo	t
7043	37	6	7043	Karsha	करशा	Karsha	t
7044	37	9	7044	Thiksay	थिकसे	Thiksay	t
7045	37	9	7045	Nimoo	निम्मो	Nimoo	t
7046	37	9	7046	Rong	रोंग	Rong	t
7047	37	9	7047	Rupsho	रूपशो	Rupsho	t
7048	37	9	7048	Turtuk	तुरतुक	Turtuk	t
7049	37	9	7049	Sukerbachan	सुकरबचन	Sukerbachan	t
7050	37	9	7050	Singay Lalok WANLA	सिंगे ललोक वानला	Singay Lalok Wanla	t
7051	1	624	7051	Bari Brahmana	बाड़ी ब्राह्मणा	Bari Brahmana	t
7052	12	235	7052	DAMBUK	दमबुक	DAMBUK	t
7053	12	232	7053	Pasighat	पासीघाट	\N	t
7054	12	232	7054	Ruksin	रुक्सिन	\N	t
7055	12	679	7055	Riga	रीगा	\N	t
7056	12	719	7056	Ramle Bango	रामले बांगो	\N	t
7058	12	243	7058	Along East	पूर्व के साथ	\N	t
7059	12	725	7059	Manigoan	मनिगांव	\N	t
7060	12	719	7060	Likabali	लीकाबाली	\N	t
7061	12	243	7061	Darak	दराक	\N	t
7062	12	724	7062	Daring	साहसी	\N	t
7063	8	93	7063	PANCHOO	पंचू	PANCHOO	t
7064	8	108	7064	Mandrayal	मंडरायल	Mandrayal	t
7066	12	240	7066	GEKU	गेकु	\N	t
7067	12	240	7067	SINGA GELLING	सिंगा गेलिंग	\N	t
7068	12	240	7068	JENGGING	जेंगिंग	\N	t
7069	12	628	7069	CHAGLAGAM	चागलागम	\N	t
7070	12	628	7070	MANCHAL	मनचल	\N	t
7071	12	231	7071	Bana	बाना	\N	t
7072	12	231	7072	Pipu	पीपू	\N	t
7073	12	231	7073	Khenewa	खेनेवा	\N	t
7074	12	723	7074	Seijosa	सीजोसा	\N	t
7075	12	236	7075	PISTANA	पिस्ताना	PISTANA	t
7076	12	239	7076	Namsang	नामसांग	\N	t
7077	12	239	7077	Khonsa	खोंसा	\N	t
7078	12	239	7078	Lazu	लाज़ू	\N	t
7079	12	233	7079	SANGRAM	संग्राम	\N	t
7080	12	233	7080	SARLI	सरली	\N	t
7081	12	677	7081	PIPSORANG	पिप्सोरंग	\N	t
7082	12	233	7082	PARSIPARLO	पार्सिपार्लो	\N	t
7083	12	677	7083	YANGTE	यांग्ते	\N	t
7084	12	677	7084	GANGTE	गंगटे	\N	t
7085	3	36	7085	Maloud	मलौद	\N	t
7086	1	13	7086	EIDGAH	ईदगाह	EIDGAH	t
7087	1	13	7087	Qamarwari	क़मरवारी	Qamarwari	t
7088	1	11	7088	ICHEGOZA	इचेगोज़ा	\N	t
7089	2	15	7089	Shree Naina Devi	श्री नैना देवी	\N	t
7090	12	724	7090	TIRBIN	तिरबिन	TIRBIN	t
7091	3	29	7091	Jaitu	जैतू	ਜੈਤੋ	t
7092	6	701	7092	CHARKHI DADRI	चरखी दादरी	\N	t
7093	6	60	7093	TIGAON	तिगांव	\N	t
7094	6	61	7094	NAGPUR	नागपुर	\N	t
7095	6	64	7095	BADLI	बादली	\N	t
7096	6	65	7096	UJHANA	उझाना	\N	t
7097	6	66	7097	DHAND	ढांड	\N	t
7098	6	67	7098	MUNAK	मुनक	\N	t
7099	6	67	7099	KUNJPURA	कुंजपुरा	\N	t
7100	6	68	7100	PIPLI	पिपली	\N	t
7101	6	604	7101	INDRI	इंद्री	\N	t
7102	6	604	7102	PINGWAN	पिनगवां	\N	t
7103	6	619	7103	BADOLI	बड़ौली	\N	t
7104	6	72	7104	DAHINA	दाहिना	\N	t
7105	6	76	7105	PARTAP NAGAR	प्रताप नगर	\N	t
7106	6	701	7106	BAUND	बाउंड	\N	t
7107	6	701	7107	JHOJHU	झोझू	\N	t
7108	24	444	7108	Waghai	वाघई	વધઈ	t
7109	24	444	7109	Subir	सुबीर	સુબીર	t
7110	9	160	7110	KUBERNATH	कुबेरनाथ	KUBERNATH	t
7111	20	325	7111	KALIASOL	कलियासोल	\N	t
7112	20	325	7112	Egarkund	एगरकुंड	\N	t
7113	8	117	7113	JHALLARA	झल्लारा	झालरा	t
7114	8	117	7114	KURABAD	कुराबड़	\N	t
7115	19	320	7115	KALYANI	कल्याणी	KALYANI	t
7116	24	453	7116	KHERGAM	खेरगाम	ખેરગામ	t
7117	24	443	7117	JESAR	जेसर	જેસર	t
7118	24	451	7118	JOTANA	जोताना	જોટાણા	t
7119	24	441	7119	LAKHANI	लाखानी	લાખણી	t
7120	24	455	7120	SANKHESHWAR	शंखेश्वर	શંખેશ્વર	t
7121	24	455	7121	SARASWATI	सरस्वती	સરસ્વતી	t
7123	24	462	7123	VAPI	वापी	વાપી	t
7124	24	445	7124	SINGVAD	सिंगवाड	સીંગવડ	t
7126	24	461	7126	DESAR	देसर	ડેસર	t
7127	24	641	7127	DOLVAN	डोल्वन	ડોલવણ	t
7128	24	450	7128	GALTESHWAR	गलतेश्वर	ગલતેશ્વર	t
7129	24	452	7129	GARUDESHWAR	गरुड़ेश्वर	ગરૂડેશ્વર	t
7130	24	641	7130	KUKARMUNDA	कुकरमुंडा	કુકરમુંડા	t
7131	24	450	7131	VASO	वासो	વસો	t
7132	24	445	7132	SANJELI	संजेली	સંજેલી	t
7133	24	457	7133	VINCHHIYA	विंछिया	વીંછીયા	t
7134	24	458	7134	POSHINA	पॉशिना	પોશીના	t
7135	24	441	7135	SUIGAM	सुइगाम	સુઇગામ	t
7136	24	460	7136	THANGADH	थानगढ़	થાનગઢ	t
7137	11	741	7137	PARKHA	पारखा	PARKHA	t
7138	11	228	7138	ARITHANG CHONGRANG	अरिथांग चोंगरंग	ARITHANG CHONGRANG	t
7139	11	228	7139	HEE MARTAM	हाय मार्टम	HEE MARTAM	t
7140	11	742	7140	CHUMBONG CHAKUNG	चुम्बोंग चाकुंग	CHUMBONG CHAKUNG	t
7141	11	742	7141	MANGALBAREY	मंगलाबरी	MANGALBAREY	t
7142	36	501	7142	ADILABAD RURAL	आदिलाबाद ग्रामीण	ఆదిలాబాద్ రూరల్	t
7143	36	501	7143	MAVALA	मावला	మావల	t
7144	22	384	7144	BAIKUNTHPUR	बैकुंठपुर	बैकुंठपुर	t
7145	12	239	7145	DADAM	दादा	DADAM	t
7146	12	239	7146	BORDURIA	बोर्डुरिया	BORDURIA	t
7149	12	678	7149	NAMSAI	नामसाई	NAMSAI	t
7150	12	678	7150	CHOWKHAM	चौखम	CHOWKHAM	t
7151	18	612	7151	MANIKPUR PART	मानिकपुर भाग	\N	t
7152	14	256	7152	PATSOI	पटसोई	PATSOI	t
7153	14	256	7153	HIYANGTHANg	हियांगथांग	HIYANGTHANG	t
7154	14	252	7154	Nambol	नम्बोल	Nambol	t
7155	24	438	7155	Dholera	धोलेरा	ધોલેરા	t
7156	24	668	7156	Bodeli	बोडेली	બોડેલી	t
7157	24	442	7157	Netrang	नेत्रंग	નેત્રંગ	t
7158	24	675	7158	GirGadhda	गिरगढ़ड़ा	ગીર ગઢડા	t
7159	14	259	7159	LILONG CD BLOCK	लिलॉन्ग सीडी ब्लॉक	\N	t
7160	14	259	7160	WANGJING CD BLOCK	वांगजिंग सीडी ब्लॉक	\N	t
7161	14	255	7161	KSHETRIGAO CD BLOCK	क्षेत्रिगाओ सीडी ब्लॉक	\N	t
7162	14	255	7162	KEIRAO CD BLOCK	केइराओ सीडी ब्लॉक	\N	t
7164	14	713	7164	BOROBEKRA CD BLOCK	बोरोबेक्रा सीडी ब्लॉक	\N	t
7178	14	711	7178	LANGMEIDONG	लैंगमीडोंग	\N	t
7179	12	229	7179	YATDAM	यतदाम	YATDAM	t
7180	17	663	7180	RERAPARA	रेरापारा	RERAPARA	t
7181	17	278	7181	DEMDEMA	डेमडेमा	DEMDEMA	t
7182	17	276	7182	BHOIRYMBONG	भोइरीम्बोंग	BHOIRYMBONG	t
7183	17	274	7183	SOHIONG	सोहियोंग	SOHIONG	t
7184	17	656	7184	BAJENGDOBA	बजेंगडोबा	BAJENGDOBA	t
7185	17	274	7185	MAWLAI	मावली	MAWLAI	t
7186	17	274	7186	MAWPAT	मावपाट	MAWPAT	t
7187	14	255	7187	Heingang CD Block	हिंगांग सीडी ब्लॉक	\N	t
7188	14	255	7188	Sawombung CD Block	सावोमबुंग सीडी ब्लॉक	\N	t
7189	36	501	7189	Bheempur	भीमपुर	భీంపూర్	t
7190	36	501	7190	Sirikonda	सिरिकोंडा	సిరికొండ	t
7191	36	501	7191	Gadiguda	गादीगुड़ा	గడిగూడ	t
7192	36	684	7192	Bheemaram	भीमाराम	భీమారం	t
7193	36	684	7193	Naspur	नासपुर	నస్పూరు	t
7194	36	684	7194	Hajipur	हाजीपुर	హజిపూర్	t
7195	36	684	7195	Kannepally	कन्नेपल्ली	కన్నేపల్లి	t
7196	36	680	7196	Soan	सोन	సోన్	t
7197	36	680	7197	Narsapur G	नरसापुर जी	నర్సాపూర్ (జి)	t
7198	36	680	7198	Dasturabad	दस्तूराबाद	దస్తూరబాద్	t
7199	36	680	7199	Pembi	पेम्बी	పెంబి	t
7200	36	680	7200	Basar	बसर	బాసర	t
7201	36	699	7201	Lingapur	लिंगपुर	లింగాపూర్	t
7202	36	699	7202	Penchicalpet	पेंचिकलपेट	పెంచికల్ పేట్	t
7203	36	699	7203	Chintalamanepally	चिंतालमनेपल्ली	చింతాల మానెపల్లి	t
7204	36	508	7204	Kothapally	कोथापल्ली	కొత్తపల్లి	t
7205	36	508	7205	Ganneruvaram	गन्नेरुवरम	గన్నేరువరం	t
7206	36	508	7206	Ellandakunta	एल्लांडाकुंटा	ఇల్లంతకుంట	t
7207	36	681	7207	Beerpur	बीरपुर	బీర్ పూర్	t
7208	36	681	7208	Jagitial Rural	जगितियाल ग्रामीण	జగిత్యాల రూరల్	t
7209	36	681	7209	Buggaram	बुग्गाराम	బుగ్గారం	t
7210	36	687	7210	Palimela	पालीमेला	పలిమెల	t
7211	36	695	7211	Rajoli	रजौली	రాజోలి	t
7212	36	685	7212	Bibipet	बिबिपेट	బీబీపేట్	t
7438	8	98	7438	SARMATHURA	सरमथुरा	\N	t
7213	36	685	7213	Nasurullabad	नसरुल्लाबाद	నసురుల్లాబాద్	t
7214	36	685	7214	Rajampet	राजमपेट	రాజంపేట	t
7215	36	508	7215	Karimnagar Rural I	करीमनगर ग्रामीण I	కరీంనగర్ రూరల్-I	t
7216	36	688	7216	Gangaram	गंगाराम	గంగారం	t
7217	36	688	7217	Peddavangara	पेद्दावंगारा	పెద్దవంగర	t
7218	36	721	7218	Krishna	कृष्णा	కృష్ణ	t
7219	36	512	7219	Moosapet	मूसापेट	మూసాపేట్	t
7220	36	700	7220	Dundigal Gandimaisamma	डंडीगल गांडीमैसम्मा	దుండిగల్ గండిమైసమ్మ	t
7221	36	700	7221	Medipally	मेडिपल्ली	మేడిపల్లి	t
7222	36	514	7222	Madugulapally	मदुगुलापल्ली	మడుగులపల్లి	t
7223	36	514	7223	Tirumalagiri Sagar	तिरुमलागिरि सागर	తిరుమలగిరి సాగర్	t
7224	36	516	7224	Mugpal	मुगपाल	ముగ్పాల్	t
7225	36	518	7225	Kadthal	कड़थल	కడ్తాల్	t
7226	36	696	7226	Ananthagiri	Ananthagiri	అనంతగిరి	t
7228	36	693	7228	Srirangapur	श्रीरंगपुर	శ్రీరంగాపూర్	t
7229	36	686	7229	Khazipet	खाजीपेट	ఖాజీపేట్	t
7230	36	522	7230	Khila Warangal	खिला वारंगल	ఖిలా వరంగల్	t
7231	36	522	7231	Warangal	वारंगल	వరంగల్	t
7232	36	690	7232	Chunchupalli	चुंचुपल्ली	చుంచుపల్లి	t
7233	36	690	7233	Laxmidevipalli	लक्ष्मीदेवीपल्ली	లక్ష్మిదేవిపల్లి	t
7234	36	690	7234	Sujathanagar	सुजातानगर	సుజాతనగర్	t
7235	36	682	7235	Anthergaon	अंथेरगांव	అంతర్ గాం	t
7236	36	682	7236	Palakurthy	पालकुर्थी	పాలకుర్తి	t
7237	36	682	7237	Ramagiri	रामगिरी	రామగిరి	t
7238	36	683	7238	Thangallapalli	थंगल्लापल्ली	తంగళ్ల పల్లి	t
7239	36	683	7239	Vemulawada Rural	वेमुलावाड़ा ग्रामीण	వేములవాడ రూరల్	t
7240	36	683	7240	Rudrangi	रुद्रांगी	రుద్రంగి	t
7241	36	683	7241	Veernapalli	वीरनापल्ली	వీర్న పల్లి	t
7242	36	516	7242	Nizamabad North	निज़ामाबाद उत्तर	నిజామాబాదు నార్త్	t
7243	36	516	7243	Indalwai	इंदलवाई	ఇందల్ వాయి	t
7244	36	516	7244	Mendora	मेंडोरा	మెండొర	t
7245	36	516	7245	Mupkal	मुपकल	ముప్ కాల్	t
7246	36	516	7246	Yergatla	Yergatla	ఎర్ గట్ల	t
7247	36	516	7247	Rudrur	रुद्रुर	రుద్రూర్	t
7248	36	685	7248	Ramareddy	रामारेड्डी	రామారెడ్డి	t
7249	36	685	7249	Pedda Kodapgal	पेद्दा कोडापगल	పెద్ద కోడపగల్	t
7250	36	686	7250	Velair	वेलेयर	వేలేరు	t
7251	36	686	7251	Inavole	इनवोल	ఐనవోలు	t
7252	36	687	7252	Tekumatla	तेकुमातला	టేకుమట్ల	t
7253	36	720	7253	Kannaigudem	कन्नैगुडेम	కన్నాయిగూడెం	t
7254	36	689	7254	Tharigoppula	थारिगोप्पुला	తరిగొప్పుల	t
7255	36	689	7255	Chilpur	चीलपुर	చిల్పూర్	t
7256	36	688	7256	Chinnagudur	चिन्नागुडुर	చిన్నగూడూర్	t
7257	36	688	7257	Danthalapalle	दंथलापल्ले	దంతాలపల్లి	t
7258	36	509	7258	Raghunadhapalem	रघुनाधपालेम	రఘునాథపాలెం	t
7259	36	690	7259	Allapalli	अल्लापल्ली	అల్లపల్లి	t
7260	36	690	7260	Annapureddypalli	अन्नपुरेड्डीपल्ली	అన్నపురెడ్డిపల్లి	t
7261	36	690	7261	Karakagudem	कराकागुडेम	కర్కగూడెం	t
7262	36	513	7262	Havelighanapur	हवेलीघनापुर	హవెలి ఘనాపూర్	t
7263	36	513	7263	Nizampet	निज़ामपेट	నిజాంపేట్	t
7264	36	513	7264	Narsingi	Narsingi	నర్సింగి	t
7265	36	513	7265	Manoharabad	मनोहराबाद	మనోహరాబాద్	t
7266	36	513	7266	Chilpched	चिल्प्चेड	చిలపు చెడు	t
7267	36	691	7267	Kandi	कंडी	కంది	t
7268	36	691	7268	Ameenpur	अमीनपुर	అమిన్ పూర్	t
7269	36	691	7269	Gummadidala	गुम्मडिडाला	గుమ్మడిదల	t
7270	36	691	7270	Mogudampally	मोगुदमपल्ली	మొగుడంపల్లి	t
7271	36	691	7271	Sirgapoor	सिरगापुर	సిర్గాపూర్	t
7272	36	691	7272	Nagalgidda	नागलगिड्डा	నాగల్ గిద్ద	t
7273	36	692	7273	Komuravelli	कोमुरावेल्ली	కొమురవెల్లి	t
7274	36	692	7274	Markook	मार्कूक	మర్కుక్	t
7275	36	692	7275	Raipole	रायपोल	రాయపోల్	t
7276	36	512	7276	Rajapur	राजापुर	రాజాపూర్	t
7277	36	721	7277	Marikal	मैरिकल	మరికల్	t
7278	36	693	7278	Revally	वास्तव में	రేవల్లి	t
7279	36	693	7279	Chinnambavi	चिन्नामबवि	చిన్నంబావి	t
7280	36	693	7280	Madanapur	मदनापुर	మదనాపురం	t
7281	36	693	7281	Amarachintha	अमरचिंता	అమరచింత	t
7282	36	694	7282	Pentlavelli	पेंटलवेल्ली	పెంట్లవెల్లి	t
7283	36	694	7283	Charakonda	चरकोंडा	చారకోండ	t
7284	36	694	7284	Padara	पड़रा	పదర	t
7285	36	695	7285	Undavelly	Undavelly	ఉండవెల్లి	t
7286	36	695	7286	Kaloor Thimmandoddi	कलूर थिम्मंडोड्डी	కలూర్ తిమ్మనదొడ్డి	t
7287	36	514	7287	Adavidevulapalli	अदाविदेवुलापल्ली	అడవిదేవులపల్లి	t
7288	36	514	7288	Konda Mallepally	कोंडा मल्लेपल्ली	కౌండమల్లెపల్లి	t
7289	36	514	7289	Neredugommu	नेरेदुगोम्मु	నేరెడుగొమ్ము	t
7290	36	696	7290	Nagaram	नाग अ राम	నాగారం	t
7291	36	696	7291	Maddirala	मद्दीराला	మద్దిరాల	t
7292	36	696	7292	Palakeedu	पालकीदु	పాలకీడు	t
7293	36	696	7293	Chinthalapalem Mallareddygudem	चिंथलापलेम मल्लारेड्डीगुडेम	చింతలపాలెం (మల్లారెడ్డి గూడెం)	t
7294	36	697	7294	Motakonduru	मोटाकोंडुरू	మూటకొండూరు	t
7295	36	697	7295	Addaguduru	Addaguduru	అడ్డగూడూరు	t
7296	36	698	7296	Kotepally	कोटेपल्ली	కోటెపల్లి	t
7297	36	700	7297	Kapra	कपरा	కాప్రా	t
7298	36	700	7298	Bachupally	Bachupally	బాచుపల్లి	t
7299	36	518	7299	Abdullapurmet	अब्दुल्लापुरमेट	అబ్దుల్లాపూర్మెట్	t
7300	36	518	7300	Gandipet	गांडीपेट	గండిపెట్	t
7301	36	518	7301	Nandigama	नंदीगाम	నందిగామ	t
7302	36	518	7302	Serilingampally	Serilingampally	శేరిలింగంపల్లి	t
7303	36	694	7303	Urkonda	उरकोंडा	ఊర్కొండ	t
7304	36	691	7304	Vatpally	वटपल्ली	వట్ పల్లి	t
7305	36	518	7305	Balapur	बालापुर	బాలాపూర్	t
7306	14	260	7306	JESSAMI TD	जेसामी टीडी	\N	t
7307	14	713	7307	JIRIBAM C D BLOCK	जिरिबाम सी डी ब्लॉक	\N	t
7308	14	717	7308	SAHAMPHUNG TD BLOCK	साहमफुंग टीडी ब्लॉक	\N	t
7309	14	714	7309	Longmai	लोंगमाई	Noney	t
7310	14	716	7310	MOREH	मोरेह	MOREH	t
7311	14	714	7311	Haochong	हाओचोंग	Haochong	t
7312	14	254	7312	KANGVAI	कांगवई	\N	t
7313	14	254	7313	SUANGDOH	सुंगदोह	\N	t
7314	14	254	7314	MUALNUAM	मुलनुअम	\N	t
7315	14	254	7315	LANVA	LANVA	\N	t
7316	14	254	7316	LAMKA SOUTH	लम्का साउथ	\N	t
7317	14	253	7317	Khangbarol	खंगबरोल	\N	t
7318	14	712	7318	BUNGTE CHIRU	बंगटे चिरु	\N	t
7319	14	712	7319	KANGCHUP GELJANG	कंगचुप गेलजंग	\N	t
7320	14	712	7320	CHAMPHAI	चम्फाई	\N	t
7321	14	712	7321	LHUNGTIN	लुंगटिन	\N	t
7322	14	712	7322	ISLAND	द्वीप	\N	t
7323	14	712	7323	T VAICHONG	टी वाइचोंग	\N	t
7324	14	257	7324	WILLONG	विलॉन्ग	\N	t
7325	14	257	7325	SONG SONG	गीत गाना	\N	t
7326	14	715	7326	TIPAIMUKH	तिपाईमुख	\N	t
7327	14	715	7327	VANGAI RANGE	वंगई रेंज	\N	t
7328	14	257	7328	PHAIBUNG KHULLEN	फाईबुंग खुल्लेन	\N	t
7329	36	512	7329	Mahabubnagar Urban	महबूबनगर शहरी	మహబూబ్ నగర్ (అర్బన్)	t
7330	36	516	7330	Nizamabad South	निज़ामाबाद दक्षिण	నిజామాబాదు సౌత్	t
7331	36	692	7331	Siddipet urban	सिद्दीपेट शहरी	సిద్దిపేట (అర్బన్)	t
7332	36	692	7332	Akkannapet	अक्कन्नापेट	అక్కన్నపేట	t
7333	3	28	7333	GONIANA	गोनियाना	ਗੋਨਿਆਣਾ	t
7334	36	686	7334	Damera	दमेरा	దామెర	t
7335	36	518	7335	Jilled Chowdergudem	जिल्ड चौडरगुडेम	జిల్లెడ్ చౌదెర్గూడెం	t
7336	36	680	7336	Nirmal Rural	निर्मल ग्रामीण	నిర్మల్ రూరల్	t
7337	3	41	7337	Shambu Kalan	शंभू कलां	\N	t
7338	36	700	7338	Alwal	अलवाल	అల్వాల్	t
7339	36	700	7339	Balanagar	बालानगर	బాలానగర్	t
7340	36	700	7340	Malkajgiri	मल्काजगिरि लोक सभा निर्वाचन क्षेत्र	మల్కాజగిరి	t
7341	36	700	7341	Kukatpally	कुकटपल्ली	కూకట్ పల్లి	t
7342	36	700	7342	Uppal	उप्पल	ఉప్పల్	t
7343	36	686	7343	Nadikuda	नदीकुड़ा	నడికుడ	t
7344	28	504	7344	Kadapa	कडपा	Kadapa	t
7345	12	231	7345	Sawa	सावा	Sawa	t
7346	12	679	7346	Rebo Parging	रेबो पार्गिंग	Rebo Parging	t
7347	12	679	7347	Boleng	बोलेंग	Boleng	t
7348	2	23	7348	KUPVI	कुपवी	\N	t
7349	2	22	7349	BALI CHOWKI	बाली चौकी	\N	t
7350	36	516	7350	Mosara	मोसरा	మోస్రా	t
7351	36	516	7351	Chandur	चांदूर	చందూర్	t
7352	36	692	7352	Narayanaraopet	नारायणरावपेट	నారాయణరావు పేట్	t
7439	8	97	7439	SIKANDARA	सिकन्दरा	\N	t
7353	36	700	7353	Muduchinthalapally	मुदुचिंथलापल्ली	ముడుచింతలపల్లి	t
7355	19	702	7355	Pedong	पेडोंग	\N	t
7356	31	553	7356	BITRA	बिटरा	BITRA	t
7357	6	64	7357	MACHHRAULI	माछरौली	\N	t
7358	6	72	7358	DHARUHERA	धारूहेड़ा	\N	t
7359	9	120	7359	BHAGWATPUR	भागवतपुर	\N	t
7360	9	120	7360	SAHSON	सहसों	\N	t
7361	9	120	7361	SRINGVERPUR DHAM	श्रृंगवेरपुर धाम	\N	t
7363	29	542	7363	K G F	के जी एफ	\N	t
7364	29	527	7364	KITTUR	कित्तूर	ಕಿತ್ತೂರು	t
7365	20	335	7365	saryu	सरयू	सरयू	t
7366	20	328	7366	BARGAD	बरगद	\N	t
7367	20	338	7367	RAMGARH	रामगढ़	\N	t
7368	29	524	7368	GULEDAGUDDA	गुलेदागुड्डा	ಗುಳೇದಗುಡ್ಡ	t
7369	29	524	7369	ILKAL	इलकल	ಇಲಕಲ್	t
7370	29	524	7370	RABAKAVI BANAHATTI	रबाकवि बनहट्टी	ರಬಕವಿ-ಬನಹಟ್ಟಿ	t
7371	29	525	7371	YELAHANKA	येलाहंका	ಯಲಹಂಕ	t
7372	29	527	7372	KAGAWADA	कागवाड़ा	ಕಾಗವಾಡ	t
7373	29	527	7373	MUDALAGI	मुदालगी	ಮೂಡಲಗಿ	t
7374	29	527	7374	NIPPANI	निप्पनी	ನಿಪ್ಪಾಣಿ	t
7375	29	528	7375	KAMPLI	काम्पली	ಕಂಪ್ಲಿ	t
7376	29	738	7376	KOTTUR	कोत्तूर	ಕೊಟ್ಟೂರು	t
7377	29	528	7377	KURUGODU	कुरुगोडु	ಕುರುಗೋಡು	t
7378	29	531	7378	Hanuru	हनुरू	ಹನೂರು	t
7379	29	532	7379	AJJAMPURA	अजमपुरा	ಅಜ್ಜಂಪುರ	t
7380	9	184	7380	KONE	कोने	KONE	t
7381	9	184	7381	KARMA	कर्म	KARMA	t
7382	8	86	7382	Ajmer Rural	अजमेर ग्रामीण	\N	t
7383	8	110	7383	BHERUNDA	भेरूण्डा	\N	t
7384	8	86	7384	SAWAR	सावर	\N	t
7385	8	117	7385	JAISAMAND	जयसमंद	\N	t
7386	8	117	7386	NAYAGAON	नयागांव	\N	t
7387	8	117	7387	VALLABHNAGAR	वल्लभनगर	\N	t
7388	29	635	7388	GURUMITKAL	गुरुमित्कल	ಗುರುಮಿಟ್ಕಲ್	t
7389	29	635	7389	WADAGERA	वडगेरा	ವಡಗೇರಾ	t
7390	29	635	7390	HUNASAGI	हुनासागी	ಹುಣಸಗಿ	t
7391	8	87	7391	MALKHEDA	मान्यखेट	\N	t
7392	29	530	7392	BABALESHWAR	बबलेश्वर	ಬಬಲೇಶ್ವರ	t
7393	29	530	7393	CHADACHAN	चडचन	ಚಡಚಣ	t
7394	29	530	7394	DEVARA HIPPARAGI	देवरा हिप्पारागी	ದೇವರಹಿಪ್ಪರಗಿ	t
7395	29	530	7395	KOLHAR	कोल्हार	ಕೊಲ್ಹಾರ್	t
7396	29	530	7396	NIDAGUNDI	निदागुंडी	ನಿಡಗುಂದಿ	t
7397	8	87	7397	GOVINDGARH	गोविन्दगढ़	\N	t
7398	29	530	7398	THALIKOTI	थलीकोटी	ತಾಳಿಕೋಟಿ	t
7399	29	530	7399	THIKOTA	थिकोटा	ತಿಕೋಟ	t
7400	29	550	7400	DANDELI	डंडेली	ದಾಂಡೇಲಿ	t
7401	8	89	7401	MANGROL	मंगरोल	\N	t
7402	8	91	7402	UCHAIN	उच्चैन	\N	t
7403	8	108	7403	Masalpur	मासलपुर	\N	t
7404	8	91	7404	BHUSAWAR	भुसावर	\N	t
7405	8	108	7405	SRI MAHAVEER JI	श्री महावीर जी	\N	t
7406	29	538	7406	KALAGI	कलगी	ಕಾಳಗಿ	t
7407	29	538	7407	KAMALAPUR	कमलापुर	ಕಮಲಾಪುರ	t
7408	29	538	7408	SHABAD	शबद	ಶಹಬಾದ್	t
7409	29	538	7409	YADRAMI	यादरामि	ಯಾಡ್ರಮಿ	t
7410	29	543	7410	KANAKAGIRI	कनकगिरि	ಕನಕಗಿರಿ	t
7411	29	543	7411	KARATAGI	कराटागी	ಕಾರಟಗಿ	t
7412	29	543	7412	KUKUNOOR	कुकुनूर	ಕುಕನೂರು	t
7413	29	545	7413	SARAGURU	सारगुरू	ಸರಗೂರು	t
7414	29	546	7414	MASKI	मस्की	ಮಸ್ಕಿ	t
7415	29	546	7415	SIRAWARA	सिरवारा	ಸಿರವಾರ	t
7416	29	549	7416	BRAHMAVARA	ब्रह्मवर	ಬ್ರಹ್ಮಾವರ	t
7417	29	549	7417	BAINDURU	बैंदुरु	ಬೈಂದೂರು	t
7418	8	92	7418	KAREDA	करेड़ा	KAREDA	t
7419	8	92	7419	BADNOR	बदनोर	BADNOR	t
7420	29	540	7420	RATTIHALLI	रत्तीहल्ली	ರಟ್ಟಿಹಳ್ಳಿ	t
7421	29	537	7421	GAJENDRAGAD	गजेन्द्रगढ़	ಗಜೇಂದ್ರಗಡ	t
7422	29	537	7422	LAXMESHWAR	लक्ष्मेश्वर	ಲಕ್ಷ್ಮೇಶ್ವರ	t
7423	29	536	7423	ALNAVAR	अलनावर	\N	t
7424	8	93	7424	BAJJU KHALSA	बज्जू खालसा	\N	t
7425	29	536	7425	ANNIGERI	अन्निगेरी	ಅಣ್ಣಿಗೇರಿ	t
7426	29	535	7426	NYAMATHI	न्यामथी	ನ್ಯಾಮತಿ	t
7427	29	534	7427	KADABA	कदबा	ಕಡಬ	t
7428	29	534	7428	MUDUBIDARE	मुदुबिदारे	ಮೂಡುಬಿದರೆ	t
7429	8	113	7429	Malarna Doongar	मलारना डूंगर	\N	t
7430	29	529	7430	CHITTAGUPPA	चटगुप्पा	ಚಿಟ್ಟಗುಪ್ಪ	t
7431	29	529	7431	HULASURU	हुलासुरु	ಹುಲಸೂರು	t
7432	29	529	7432	KAMALANAGARA	कमलानगर	ಕಮಲನಗರ	t
7433	29	549	7433	HEBRI	हेबरी	ಹೆಬ್ರಿ	t
7434	29	549	7434	KAPU	कापू	ಕಾಪು	t
7435	8	93	7435	POOGAL	पूगल	\N	t
7436	8	97	7436	BAIJUPADA	बैजूपाड़ा	\N	t
7441	8	97	7441	NANGAL RAJAWATAN	नांगल राजावतान	\N	t
7442	8	102	7442	JOBNER	जोबनेर	\N	t
7443	8	102	7443	MAUZAMABAD	मौजमाबाद	\N	t
7444	8	97	7444	RAMGARH PACHWARA	रामगढ पचवारा	\N	t
7445	8	102	7445	KOTKHAWDA	कोटखावदा	\N	t
7446	8	102	7446	TUNGA	तुंगा	\N	t
7447	8	102	7447	MADHORAJPURA	माधोराजपुरा	\N	t
7448	8	102	7448	KISHANGARH RENWAL	किशनगढ़ रेनवाल	\N	t
7449	8	103	7449	BHANIYANA	भणियाणा	\N	t
7450	8	103	7450	FATEHGARH	फ़तेहगढ़	\N	t
7451	8	103	7451	MOHANGARH	मोहनगढ़	\N	t
7452	8	103	7452	NACHANA	नाचना	\N	t
7453	8	104	7453	BAGODA	बागोड़ा	\N	t
7454	8	104	7454	SARNAU	सरनाऊ	\N	t
7455	8	106	7455	MANDAWA	मंडावा	MANDAWA	t
7456	8	106	7456	PILANI	पिलानी	\N	t
7457	8	106	7457	SINGHANA	सिंघाना	\N	t
7458	8	107	7458	AAU	एएयू	\N	t
7459	8	107	7459	CHAMU	चामू	\N	t
7460	8	107	7460	DHAWA	धावा	\N	t
7461	8	107	7461	GHANTIYALI	घंटियाली	\N	t
7462	8	107	7462	KERU	केरू	KERU	t
7463	8	112	7463	DELWADA	देलवाड़ा	DELWARA	t
7464	8	116	7464	PEEPLU	पीपलू	PEEPLU	t
7465	29	536	7465	HUBALI URBAN	हुबली शहरी	\N	t
7466	8	629	7466	DALOT	दलोट	\N	t
7467	8	629	7467	DHAMOTAR	धमोतर	DHAMOTAR	t
7468	8	629	7468	SUHAGPURA	सुहागपुरा	\N	t
7469	8	114	7469	AJEETGARH	अजीतगढ़	\N	t
7470	8	114	7470	NECHWA	नेछवा	\N	t
7471	8	114	7471	PALSANA	पलसाना	\N	t
7472	8	90	7472	PANYLA KLA	पन्याला कला	\N	t
7473	8	90	7473	FAGLIYA	फागलिया	\N	t
7474	8	90	7474	AADEL	आडेल	\N	t
7475	8	90	7475	BARMER RURAL	बाड़मेर ग्रामीण	\N	t
7476	33	570	7476	SRIMUSHNAM	श्रीमुश्नाम	\N	t
7477	33	571	7477	ERIYUR	एरियुर	\N	t
7478	33	571	7478	KADATHUR	कदाथुर	\N	t
7479	3	41	7479	PATIALA RURAL	पटियाला ग्रामीण	\N	t
7480	9	148	7480	BHAROHIYA	भरोहिया	\N	t
7481	2	23	7481	TOTU	TOTU	\N	t
7482	18	707	7482	SOUTH SALMARA PART	दक्षिण सलमारा भाग	SOUTH SALMARA PART	t
7483	19	314	7483	BANARHAT	बानरहाट	BANARHAT	t
7484	19	314	7484	KRANTI	क्रांति	KRANTI	t
7485	29	530	7485	ALMEL	अलमेल	\N	t
7486	3	608	7486	MOHALI	मोहाली	\N	t
7487	3	737	7487	Ahmedgarh	अहमदगढ़	\N	t
7488	29	541	7488	KUSHALANAGAR	कुशलनगर	KUSHALANAGAR	t
7489	29	541	7489	PONNAMPET	पोन्नमपेट	PONNAMPET	t
7490	2	22	7490	Dhanotu	धनोटू	\N	t
7491	2	22	7491	Nihri	निहरी	\N	t
7492	2	23	7492	Kotkhai	कोटखाई	\N	t
7493	2	24	7493	Tilordhar	तिलोरधार	\N	t
7494	2	22	7494	CHURAG	चुराग	\N	t
7495	6	67	7495	CHIRAO	चिरौ	CHIRAO	t
7496	2	18	7496	BADOH	बडोह	\N	t
7497	29	532	7497	KALASA	कलसा	ಕಳಸ	t
7498	29	534	7498	MULKI	मुल्की	ಮುಲ್ಕಿ	t
7499	29	534	7499	ULLALA	उल्लाला	ಉಳ್ಳಾಲ	t
7500	29	545	7500	SALIGRAMA	शालिग्राम	ಸಾಲಿಗ್ರಾಮ	t
7501	11	742	7501	Baiguney	बैगुनी	Baiguney	t
7502	36	691	7502	Chowtakur	चौटाकुर	\N	t
7503	36	692	7503	Dhoolmitta	धूलमिट्टा	\N	t
7504	36	513	7504	Masaipet	मसाईपेट	\N	t
7505	36	512	7505	Mohammadabad	मोहम्मदाबाद	\N	t
7506	36	698	7506	Chowdapur	चौड़ापुर	\N	t
7507	2	20	7507	Bhunter	भुंतर	\N	t
7508	2	18	7508	KHUNDIYA	खुंडिया	\N	t
7509	2	21	7509	UDAIPUR	उदयपुर	\N	t
7510	2	25	7510	PATTA	पत्ता	\N	t
7511	2	18	7511	DADASIBA	दादासिबा	\N	t
7512	8	111	7512	BAGARI	बागरी	\N	t
7513	22	760	3676	KHADGAWANA	खड़गवां	खडगवां	t
\.


--
-- Data for Name: districts_master; Type: TABLE DATA; Schema: public; Owner: postgres
--

COPY public.districts_master (id, state_code, district_code, name, hindi_name, local_name, is_active) FROM stdin;
1	1	1	ANANTNAG	अनंतनाग		t
2	1	2	Budgam	बडगाम		t
3	1	3	BARAMULLA	बारामूला		t
4	1	4	DODA	डोडा		t
5	1	5	JAMMU	जम्मू		t
6	37	6	KARGIL	कारगिल		t
7	1	7	KATHUA	कठुआ		t
8	1	8	KUPWARA	कुपवाड़ा		t
9	37	9	LEH LADAKH	लेह लद्दाख		t
10	1	10	POONCH	पूंछ		t
11	1	11	PULWAMA	पुलवामा		t
12	1	12	RAJOURI	राजौरी		t
13	1	13	SRINAGAR	श्रीनगर		t
14	1	14	UDHAMPUR	उधमपुर		t
15	2	15	BILASPUR	बिलासपुर		t
16	2	16	CHAMBA	चंबा		t
17	2	17	HAMIRPUR	हमीरपुर		t
18	2	18	KANGRA	कांगड़ा		t
19	2	19	KINNAUR	किन्नौर		t
20	2	20	KULLU	कुल्लू		t
21	2	21	LAHUL AND SPITI	लाहुल एवं स्पीति		t
22	2	22	MANDI	मंडी		t
23	2	23	SHIMLA	शिमला		t
24	2	24	SIRMAUR	सिरमौर		t
25	2	25	SOLAN	एक प्रकार का हंस		t
26	2	26	UNA	ऊना		t
27	3	27	AMRITSAR	अमृतसर		t
28	3	28	BATHINDA	बठिंडा		t
29	3	29	FARIDKOT	फरीदकोट		t
30	3	30	FATEHGARH SAHIB	फ़तेहगढ़ साहिब		t
31	3	31	FEROZEPUR	फिरोजपुर		t
32	3	32	GURDASPUR	गुरदासपुर		t
33	3	33	HOSHIARPUR	होशियारपुर		t
34	3	34	JALANDHAR	जालंधर		t
35	3	35	KAPURTHALA	कपूरथला		t
36	3	36	LUDHIANA	लुधियाना		t
37	3	37	MANSA	मानसा		t
38	3	38	MOGA	मोगा		t
39	3	39	SRI MUKTSAR SAHIB	श्री मुक्तसर साहिब		t
40	3	40	Shahid Bhagat Singh Nagar	शहीद भगत सिंह नगर		t
41	3	41	PATIALA	पटियाला		t
42	3	42	RUPNAGAR	रूपनगर		t
43	3	43	SANGRUR	Sangrur		t
44	4	44	CHANDIGARH	चंडीगढ़		t
45	5	45	ALMORA	अल्मोडा		t
46	5	46	BAGESHWAR	बागेश्वर		t
47	5	47	CHAMOLI	चमोली		t
48	5	48	CHAMPAWAT	चम्पावत		t
49	5	49	DEHRADUN	देहरादून		t
50	5	50	HARIDWAR	हरिद्वार		t
51	5	51	NAINITAL	नैनीताल		t
52	5	52	PAURI GARHWAL	पौडी गढ़वाल		t
53	5	53	PITHORAGARH	पिथोरागढ़		t
54	5	54	RUDRA PRAYAG	रूद्र प्रयाग		t
55	5	55	TEHRI GARHWAL	टिहरी गढ़वाल		t
56	5	56	UDAM SINGH NAGAR	उधम सिंह नगर		t
57	5	57	UTTAR KASHI	उत्तर काशी		t
58	6	58	AMBALA	अंबाला		t
59	6	59	BHIWANI	भिवानी		t
60	6	60	FARIDABAD	फरीदाबाद		t
61	6	61	FATEHABAD	फ़तेहाबाद		t
62	6	62	GURUGRAM	गुरूग्राम		t
63	6	63	HISAR	हिसार		t
64	6	64	JHAJJAR	झज्जर		t
65	6	65	JIND	जींद		t
66	6	66	KAITHAL	कैथल		t
67	6	67	KARNAL	करनाल		t
68	6	68	KURUKSHETRA	कुरूक्षेत्र		t
69	6	69	MAHENDRAGARH	महेंद्रगढ़		t
70	6	70	PANCHKULA	पंचकुला		t
71	6	71	PANIPAT	पानीपत		t
72	6	72	REWARI	रेवाड़ी		t
73	6	73	ROHTAK	रोहतक		t
74	6	74	SIRSA	सिरसा		t
75	6	75	SONIPAT	सोनीपत		t
76	6	76	YAMUNANAGAR	यमुनानगर		t
77	7	77	CENTRAL	केंद्रीय		t
78	7	78	EAST	पूर्व		t
79	7	79	NEW DELHI	नई दिल्ली		t
80	7	80	NORTH	उत्तर		t
81	7	81	NORTH EAST	ईशान कोण		t
82	7	82	NORTH WEST	उत्तर पश्चिम		t
83	7	83	SOUTH	दक्षिण		t
84	7	84	SOUTH WEST	दक्षिण पश्चिम		t
85	7	85	WEST	पश्चिम		t
86	8	86	AJMER	अजमेर		t
87	8	87	ALWAR	अलवर		t
88	8	88	BANSWARA	बांसवाड़ा		t
89	8	89	BARAN	बारां		t
90	8	90	BARMER	बाड़मेर		t
91	8	91	BHARATPUR	भरतपुर		t
92	8	92	BHILWARA	भीलवाड़ा		t
93	8	93	BIKANER	बीकानेर		t
94	8	94	BUNDI	बूंदी		t
95	8	95	CHITTORGARH	चित्तौड़गढ़		t
96	8	96	CHURU	चुरू		t
97	8	97	DAUSA	दौसा		t
98	8	98	DHOLPUR	धौलपुर		t
99	8	99	DUNGARPUR	डूंगरपुर		t
100	8	100	GANGANAGAR	गंगानगर		t
101	8	101	HANUMANGARH	हनुमानगढ़		t
102	8	102	JAIPUR	जयपुर		t
103	8	103	JAISALMER	जैसलमेर		t
104	8	104	JALORE	जालौर		t
105	8	105	JHALAWAR	झालावाड़		t
106	8	106	JHUNJHUNU	झुंझुनूं		t
107	8	107	JODHPUR	जोधपुर		t
108	8	108	KARAULI	करौली		t
109	8	109	KOTA	कोटा		t
110	8	110	NAGAUR	नागौर		t
111	8	111	PALI	पाली		t
112	8	112	RAJSAMAND	राजसमंद		t
113	8	113	SAWAI MADHOPUR	सवाई माधोपुर		t
114	8	114	SIKAR	सीकर		t
115	8	115	SIROHI	सिरोही		t
116	8	116	TONK	टोंक		t
117	8	117	UDAIPUR	उदयपुर		t
118	9	118	AGRA	आगरा		t
119	9	119	ALIGARH	अलीगढ		t
120	9	120	PRAYAGRAJ	प्रयागराज		t
121	9	121	AMBEDKAR NAGAR	अम्बेडकरनगर		t
122	9	122	AURAIYA	औरैया		t
123	9	123	AZAMGARH	आजमगढ़		t
124	9	124	BAGHPAT	बागपत		t
125	9	125	BAHRAICH	बहराइच		t
126	9	126	BALLIA	बलिया		t
127	9	127	BALRAMPUR	बलरामपुर		t
128	9	128	BANDA	बाँदा		t
129	9	129	BARABANKI	बाराबंकी		t
130	9	130	BAREILLY	बरेली		t
131	9	131	BASTI	बस्ती		t
132	9	132	BIJNOR	बिजनौर		t
133	9	133	BUDAUN	शाहजहांपुर		t
134	9	134	BULANDSHAHR	बुलन्दशहर		t
135	9	135	CHANDAULI	चंदौली		t
136	9	136	CHITRAKOOT	चित्रकूट		t
137	9	137	DEORIA	देवरिया		t
138	9	138	ETAH	एटा		t
139	9	139	ETAWAH	इटावा		t
140	9	140	AYODHYA	अयोध्या		t
141	9	141	FARRUKHABAD	फर्रुखाबाद		t
142	9	142	FATEHPUR	फ़तेहपुर		t
143	9	143	FIROZABAD	फिरोजाबाद		t
144	9	144	GAUTAM BUDDHA NAGAR	गौतम बुद्ध नगर		t
145	9	145	GHAZIABAD	गाज़ियाबाद		t
146	9	146	GHAZIPUR	गाजीपुर		t
147	9	147	GONDA	गोंडा		t
148	9	148	GORAKHPUR	गोरखपुर		t
149	9	149	HAMIRPUR	हमीरपुर		t
150	9	150	HARDOI	हरदोई		t
151	9	151	JALAUN	जालौन		t
152	9	152	JAUNPUR	जौनपुर		t
153	9	153	JHANSI	झांसी		t
154	9	154	AMROHA	अमरोहा		t
155	9	155	KANNAUJ	कन्नौज		t
156	9	156	KANPUR DEHAT	कानपुर देहात		t
157	9	157	KANPUR NAGAR	कानपुर नगर		t
158	9	158	KAUSHAMBI	कौशांबी		t
159	9	159	KHERI	खेरी		t
160	9	160	KUSHI NAGAR	कुशीनगर		t
161	9	161	LALITPUR	Lalitpur		t
162	9	162	LUCKNOW	लखनऊ		t
163	9	163	HATHRAS	हाथरस		t
164	9	164	MAHARAJGANJ	महाराजगंज		t
165	9	165	MAHOBA	महोबा		t
166	9	166	MAINPURI	मैनपुरी		t
167	9	167	MATHURA	मथुरा		t
168	9	168	MAU	मऊ		t
169	9	169	MEERUT	मेरठ		t
170	9	170	MIRZAPUR	मिर्जापुर		t
171	9	171	MORADABAD	मुरादाबाद		t
172	9	172	MUZAFFARNAGAR	मुजफ्फरनगर		t
173	9	173	PILIBHIT	पीलीभीत		t
174	9	174	PRATAPGARH	प्रतापगढ़		t
175	9	175	RAE BARELI	रायबरेली		t
176	9	176	RAMPUR	रामपुर		t
177	9	177	SAHARANPUR	सहारनपुर		t
178	9	178	SANT KABEER NAGAR	संतकबीरनगर		t
179	9	179	BHADOHI	भदोही		t
180	9	180	SHAHJAHANPUR	शाहजहांपुर		t
181	9	181	SHRAVASTI	श्रावस्ती		t
182	9	182	SIDDHARTH NAGAR	सिद्धार्थनगर		t
183	9	183	SITAPUR	सीतापुर		t
184	9	184	SONBHADRA	सोनभद्र		t
185	9	185	SULTANPUR	सुल्तानपुर		t
186	9	186	UNNAO	उन्नाव		t
187	9	187	VARANASI	वाराणसी		t
188	10	188	ARARIA	अररिया		t
189	10	189	AURANGABAD	औरंगाबाद		t
190	10	190	BANKA	बांका		t
191	10	191	BEGUSARAI	बेगूसराय		t
192	10	192	BHAGALPUR	भागलपुर		t
193	10	193	BHOJPUR	भोजपुर		t
194	10	194	BUXAR	बक्सर		t
195	10	195	DARBHANGA	दरभंगा		t
196	10	196	GAYA	गया		t
197	10	197	GOPALGANJ	गोपालगंज		t
198	10	198	JAMUI	जमुई		t
199	10	199	JEHANABAD	जहानाबाद		t
200	10	200	KAIMUR (BHABUA)	कैमूर (भभुआ)		t
201	10	201	KATIHAR	कटिहार		t
202	10	202	KHAGARIA	खगरिया		t
203	10	203	KISHANGANJ	किशनगंज		t
204	10	204	LAKHISARAI	लखीसराय		t
205	10	205	MADHEPURA	मधेपुरा		t
206	10	206	MADHUBANI	मधुबनी		t
207	10	207	MUNGER	मुंगेर		t
208	10	208	MUZAFFARPUR	मुजफ्फरपुर		t
209	10	209	NALANDA	नालन्दा		t
210	10	210	NAWADA	नवादा		t
211	10	211	PASHCHIM CHAMPARAN	पश्चिम चंपारण		t
212	10	212	PATNA	पटना		t
213	10	213	PURBI CHAMPARAN	पूर्वी चंपारण		t
214	10	214	PURNIA	पूर्णिया		t
215	10	215	ROHTAS	रोहतास		t
216	10	216	SAHARSA	सहरसा		t
217	10	217	SAMASTIPUR	समस्तीपुर		t
218	10	218	SARAN	सारण		t
219	10	219	SHEIKHPURA	शेखपुरा		t
220	10	220	SHEOHAR	शिवहर		t
221	10	221	SITAMARHI	सीतामढ़ी		t
222	10	222	SIWAN	सिवान		t
223	10	223	SUPAUL	सुपौल		t
224	10	224	VAISHALI	वैशाली		t
225	11	225	Gangtok	गंगटोक		t
226	11	226	Mangan	मंगन		t
227	11	227	Namchi	नामची		t
228	11	228	Gyalshing	गेजिंग		t
229	12	229	CHANGLANG	चांगलांग		t
230	12	230	DIBANG VALLEY	दिबांग घाटी		t
231	12	231	EAST KAMENG	पूर्वी कामेंग		t
232	12	232	EAST SIANG	पूर्वी सियांग		t
233	12	233	KURUNG KUMEY	कुरुंग कुमेय		t
234	12	234	LOHIT	लोहित		t
235	12	235	LOWER DIBANG VALLEY	निचली दिबांग घाटी		t
236	12	236	LOWER SUBANSIRI	निचला सुबनसिरी		t
237	12	237	PAPUM PARE	पापम पारे		t
238	12	238	TAWANG	तवांग		t
239	12	239	TIRAP	तिराप		t
240	12	240	UPPER SIANG	अपर सियांग		t
241	12	241	UPPER SUBANSIRI	अपर सुबनसिरी		t
242	12	242	WEST KAMENG	पश्चिम कामेंग		t
243	12	243	WEST SIANG	पश्चिम सियांग		t
244	13	244	DIMAPUR	दीमापुर		t
245	13	245	KOHIMA	कोहिमा		t
246	13	246	MOKOKCHUNG	मोकोकचुंग		t
247	13	247	MON	सोमवार		t
248	13	248	PHEK	PHEK		t
249	13	249	TUENSANG	तुएनसांग		t
250	13	250	WOKHA	वोखा		t
251	13	251	ZUNHEBOTO	जुन्हेबोटो		t
252	14	252	BISHNUPUR	बिश्नुपुर		t
253	14	253	CHANDEL	चंदेल		t
254	14	254	CHURACHANDPUR	छुरछंदपुर		t
255	14	255	IMPHAL EAST	इंफाल पूर्व		t
256	14	256	IMPHAL WEST	इंफाल पश्चिम		t
257	14	257	SENAPATI	सेनापति		t
258	14	258	TAMENGLONG	तामेंगलांग		t
259	14	259	THOUBAL	थौबल		t
260	14	260	UKHRUL	उखरूल		t
261	15	261	AIZAWL	आइजोल		t
262	15	262	CHAMPHAI	चम्फाई		t
263	15	263	KOLASIB	कोलासिब		t
264	15	264	LAWNGTLAI	लॉन्गत्लाई		t
265	15	265	LUNGLEI	लुंगलेई		t
266	15	266	MAMIT	मामित		t
267	15	267	SAIHA	सैहा		t
268	15	268	SERCHHIP	सेरछिप		t
269	16	269	Dhalai	धलाई		t
270	16	270	North Tripura	उत्तरी त्रिपुरा		t
271	16	271	South Tripura	दक्षिण त्रिपुरा		t
272	16	272	West Tripura	पश्चिम त्रिपुरा		t
273	17	273	EAST GARO HILLS	पूर्वी गारो पहाड़ियाँ		t
274	17	274	EAST KHASI HILLS	पूर्वी खासी पहाड़ियाँ		t
275	17	275	WEST JAINTIA HILLS	वेस्ट जैंतिया हिल्स		t
276	17	276	RI BHOI	आरआई भोई		t
277	17	277	SOUTH GARO HILLS	दक्षिण गारो हिल्स		t
278	17	278	WEST GARO HILLS	वेस्ट गारो हिल्स		t
279	17	279	WEST KHASI HILLS	पश्चिमी खासी पहाड़ियाँ		t
280	18	280	BARPETA	बारपेटा		t
281	18	281	BONGAIGAON	बोंगईगांव		t
282	18	282	CACHAR	कछार		t
283	18	283	DARRANG	दरांग		t
284	18	284	DHEMAJI	धेमाजी		t
285	18	285	DHUBRI	धुबरी		t
286	18	286	DIBRUGARH	डिब्रूगढ़		t
287	18	287	GOALPARA	गोलपाड़ा		t
288	18	288	GOLAGHAT	गोलाघाट		t
289	18	289	HAILAKANDI	हैलाकांडी		t
290	18	290	JORHAT	जोरहाट		t
291	18	291	KAMRUP	कामरूप		t
292	18	292	KARBI ANGLONG	कार्बी आंगलोंग		t
293	18	293	KARIMGANJ	करीमगंज		t
294	18	294	KOKRAJHAR	कोकराझार		t
295	18	295	LAKHIMPUR	लखीमपुर		t
296	18	296	MARIGAON	मैरीगांव		t
297	18	297	NAGAON	नगांव		t
298	18	298	NALBARI	नलबाड़ी		t
299	18	299	DIMA HASAO	दिमा हसाओ		t
300	18	300	SIVASAGAR	शिवसागर		t
301	18	301	SONITPUR	सोनितपुर		t
302	18	302	TINSUKIA	तिनसुकिया		t
303	19	303	24 PARAGANAS NORTH	24 परगना उत्तर		t
304	19	304	24 PARAGANAS SOUTH	24 परगना दक्षिण		t
305	19	305	BANKURA	बांकुड़ा		t
306	19	306	PURBA BARDHAMAN	पूर्ब बर्धमान		t
307	19	307	BIRBHUM	बीरभूम		t
308	19	308	COOCHBEHAR	कूचबिहार		t
309	19	309	DARJEELING	दार्जिलिंग		t
310	19	310	DINAJPUR DAKSHIN	दिनाजपुर दक्षिण		t
311	19	311	DINAJPUR UTTAR	दिनाजपुर उत्तर		t
312	19	312	HOOGHLY	हुगली		t
313	19	313	HOWRAH	हावड़ा		t
314	19	314	JALPAIGURI	जलपाईगुड़ी		t
315	19	315	KOLKATA	कोलकाता		t
316	19	316	MALDAH	मालदह		t
317	19	317	MEDINIPUR EAST	मेदिनीपुर पूर्व		t
318	19	318	MEDINIPUR WEST	मेदिनीपुर पश्चिम		t
319	19	319	MURSHIDABAD	मुर्शिदाबाद		t
320	19	320	NADIA	नादिया		t
321	19	321	PURULIA	पुरुलिया		t
322	20	322	BOKARO	बोकारो		t
323	20	323	CHATRA	चतरा		t
324	20	324	DEOGHAR	देवघर		t
325	20	325	DHANBAD	धनबाद		t
326	20	326	DUMKA	दुमका		t
327	20	327	EAST SINGHBUM	पूर्वी सिंहभूम		t
328	20	328	GARHWA	गढ़वा		t
329	20	329	GIRIDIH	गिरिडीह		t
330	20	330	GODDA	गोड्डा		t
331	20	331	GUMLA	गुमला		t
332	20	332	HAZARIBAGH	हजारीबाग		t
333	20	333	JAMTARA	जामताड़ा		t
334	20	334	KODERMA	कोडरमा		t
335	20	335	LATEHAR	लातेहार		t
336	20	336	LOHARDAGA	लोहरदगा		t
337	20	337	PAKUR	पाकुर		t
338	20	338	PALAMU	पलामू		t
339	20	339	RANCHI	रांची		t
340	20	340	SAHEBGANJ	साहेबगंज		t
341	20	341	SARAIKELA KHARSAWAN	सरायकेला खरसावां		t
342	20	342	SIMDEGA	सिमडेगा		t
343	20	343	WEST SINGHBHUM	पश्चिमी सिंहभूम		t
344	21	344	ANUGUL	अनुगुल		t
345	21	345	BALANGIR	बलांगीर		t
346	21	346	BALESHWAR	बालेश्वर		t
347	21	347	BARGARH	बारगढ़		t
348	21	348	BHADRAK	भद्रक		t
349	21	349	BOUDH	बौध		t
350	21	350	CUTTACK	कटक		t
351	21	351	DEOGARH	देवगढ़		t
352	21	352	DHENKANAL	ढेंकनाल		t
353	21	353	GAJAPATI	गजपति		t
354	21	354	GANJAM	गंजम		t
355	21	355	JAGATSINGHAPUR	जगतसिंहपुर		t
356	21	356	JAJAPUR	जाजापुर		t
357	21	357	JHARSUGUDA	झारसुगुडा		t
358	21	358	KALAHANDI	कालाहांडी		t
359	21	359	KANDHAMAL	कंधमाल		t
360	21	360	KENDRAPARA	केंद्रपाड़ा		t
361	21	361	KENDUJHAR	केंदुझर		t
362	21	362	KHORDHA	खोरधा		t
363	21	363	KORAPUT	कोरापुट		t
364	21	364	MALKANGIRI	मल्कानगिरी		t
365	21	365	MAYURBHANJ	मयूरभंज		t
366	21	366	NABARANGPUR	नबरंगपुर		t
367	21	367	NAYAGARH	नयागढ़		t
368	21	368	NUAPADA	नुआपाड़ा		t
369	21	369	PURI	पुरी		t
370	21	370	RAYAGADA	रायगढ़		t
371	21	371	SAMBALPUR	संबलपुर		t
372	21	372	SONEPUR	सोनेपुर		t
373	21	373	SUNDARGARH	सुंदरगढ़		t
374	22	374	BASTAR	बस्तर		t
375	22	375	BILASPUR	बिलासपुर		t
376	22	376	DANTEWADA	दंतेवाड़ा		t
377	22	377	DHAMTARI	धमतरी		t
378	22	378	DURG	दुर्ग		t
379	22	379	JANJGIR-CHAMPA	जांजगीर-चंपा		t
380	22	380	JASHPUR	जशपुर		t
381	22	381	KANKER	कांकेर		t
382	22	382	KABIRDHAM	कबीरधाम		t
383	22	383	KORBA	कोरबा		t
384	22	384	KOREA	कोरिया		t
385	22	385	MAHASAMUND	महासमुंद		t
386	22	386	RAIGARH	रायगढ़		t
387	22	387	RAIPUR	रायपुर		t
388	22	388	RAJNANDGAON	राजनंदगांव		t
389	22	389	SURGUJA	सरगुजा		t
390	23	390	ANUPPUR	अनुपपुर		t
391	23	391	ASHOKNAGAR	अशोकनगर		t
392	23	392	BALAGHAT	बालाघाट		t
393	23	393	BARWANI	बड़वानी		t
394	23	394	BETUL	बेतुल		t
395	23	395	BHIND	भिंड		t
396	23	396	BHOPAL	भोपाल		t
397	23	397	BURHANPUR	बुरहानपुर		t
398	23	398	CHHATARPUR	छतरपुर		t
399	23	399	CHHINDWARA	छिंदवाड़ा		t
400	23	400	DAMOH	दमोह		t
401	23	401	DATIA	दतिया		t
402	23	402	DEWAS	देवास		t
403	23	403	DHAR	धार		t
404	23	404	DINDORI	डिंडोरी		t
405	23	405	EAST NIMAR	पूर्वी निमाड़		t
406	23	406	GUNA	गुना		t
407	23	407	GWALIOR	ग्वालियर		t
408	23	408	HARDA	हरदा		t
409	23	409	NARMADAPURAM	नर्मदापुरम		t
410	23	410	INDORE	इंदौर		t
411	23	411	JABALPUR	जबलपुर		t
412	23	412	JHABUA	झाबुआ		t
413	23	413	KATNI	कटनी		t
414	23	414	KHARGONE	खरगोन		t
415	23	415	MANDLA	मंडला		t
416	23	416	MANDSAUR	मन्दसौर		t
417	23	417	MORENA	मुरैना		t
418	23	418	NARSINGHPUR	नरसिंहपुर		t
419	23	419	NEEMUCH	नीमच		t
420	23	420	PANNA	पन्ना		t
421	23	421	RAISEN	रायसेन		t
422	23	422	RAJGARH	राजगढ़		t
423	23	423	RATLAM	रतलाम		t
424	23	424	REWA	रीवा		t
425	23	425	SAGAR	सागर		t
426	23	426	SATNA	सतना		t
427	23	427	SEHORE	सीहोर		t
428	23	428	SEONI	सिवनी		t
429	23	429	SHAHDOL	शाहडोल		t
430	23	430	SHAJAPUR	शाजापुर		t
431	23	431	SHEOPUR	श्योपुर		t
432	23	432	SHIVPURI	शिवपुरी		t
433	23	433	SIDHI	सीधी		t
434	23	434	TIKAMGARH	टीकमगढ़		t
435	23	435	UJJAIN	उज्जैन		t
436	23	436	UMARIA	उमरिया		t
437	23	437	VIDISHA	विदिशा		t
438	24	438	AHMADABAD	अहमदाबाद		t
439	24	439	AMRELI	अमरेली		t
440	24	440	ANAND	आनन्द		t
441	24	441	BANAS KANTHA	बनास काँथा		t
442	24	442	BHARUCH	भरूच		t
443	24	443	BHAVNAGAR	भावनगर		t
444	24	444	DANG	डांग		t
445	24	445	DAHOD	दाहोद		t
446	24	446	GANDHINAGAR	गांधीनगर		t
447	24	447	JAMNAGAR	जामनगर		t
448	24	448	JUNAGADH	जूनागढ़		t
449	24	449	KACHCHH	कच्छ		t
450	24	450	KHEDA	खेड़ा		t
451	24	451	MAHESANA	महेसाणा		t
452	24	452	NARMADA	नर्मदा		t
453	24	453	NAVSARI	नवसारी		t
454	24	454	PANCH MAHALS	पंच महल		t
455	24	455	PATAN	पाटन		t
456	24	456	PORBANDAR	पोरबंदर		t
457	24	457	RAJKOT	राजकोट		t
458	24	458	SABAR KANTHA	साबर कंथा		t
459	24	459	SURAT	सूरत		t
460	24	460	SURENDRANAGAR	सुरेंद्रनगर		t
461	24	461	VADODARA	वडोदरा		t
462	24	462	VALSAD	वलसाड		t
463	38	463	DAMAN	दमन		t
464	38	464	DIU	दीव		t
465	38	465	DADRA AND NAGAR HAVELI	दादरा और नगर हवेली		t
466	27	466	AHMEDNAGAR	अहमदनगर		t
467	27	467	AKOLA	अकोला		t
468	27	468	AMRAVATI	अमरावती		t
469	27	469	AURANGABAD	औरंगाबाद		t
470	27	470	BEED	बीड		t
471	27	471	BHANDARA	भंडारा		t
472	27	472	BULDHANA	बुलढाना		t
473	27	473	CHANDRAPUR	चंद्रपुर		t
474	27	474	DHULE	धुले		t
475	27	475	GADCHIROLI	गडचिरोली		t
476	27	476	GONDIA	गोंदिया		t
477	27	477	HINGOLI	हिंगोली		t
478	27	478	JALGAON	जलगांव		t
479	27	479	JALNA	जलना		t
480	27	480	KOLHAPUR	कोल्हापुर		t
481	27	481	LATUR	लातूर		t
482	27	482	MUMBAI	मुंबई		t
483	27	483	MUMBAI SUBURBAN	मुंबई उपनगर		t
484	27	484	NAGPUR	नागपुर		t
485	27	485	NANDED	नांदेड़		t
486	27	486	NANDURBAR	नंदुरबार		t
487	27	487	NASHIK	नासिक		t
488	27	488	OSMANABAD	उस्मानाबाद		t
489	27	489	PARBHANI	परभनी		t
490	27	490	PUNE	पुणे		t
491	27	491	RAIGAD	रायगढ़		t
492	27	492	RATNAGIRI	रत्नागिरि		t
493	27	493	SANGLI	सांगली		t
494	27	494	SATARA	सतारा		t
495	27	495	SINDHUDURG	सिंधुदुर्ग		t
496	27	496	SOLAPUR	सोलापुर		t
497	27	497	THANE	ठाणे		t
498	27	498	WARDHA	वर्धा		t
499	27	499	WASHIM	वाशिम		t
500	27	500	YAVATMAL	यवतमाल		t
501	36	501	ADILABAD	आदिलाबाद		t
502	28	502	ANANTAPUR	अनंतपुर		t
503	28	503	CHITTOOR	चित्तूर		t
504	28	504	Y.S.R.	वाई.एस.आर.		t
505	28	505	EAST GODAVARI	पूर्वी गोदावरी		t
506	28	506	GUNTUR	गुंटूर		t
507	36	507	HYDERABAD	हैदराबाद		t
508	36	508	KARIMNAGAR	करीमनगर		t
509	36	509	KHAMMAM	खम्मम		t
510	28	510	KRISHNA	कृष्णा		t
511	28	511	KURNOOL	कुरनूल		t
512	36	512	MAHABUBNAGAR	महबूबनगर		t
513	36	513	MEDAK	मेडक		t
514	36	514	NALGONDA	नलगोंडा		t
515	28	515	SPSR NELLORE	एसपीएसआर नेल्लोर		t
516	36	516	NIZAMABAD	निजामाबाद		t
517	28	517	PRAKASAM	प्रकाशम		t
518	36	518	RANGA REDDY	रंगा रेड्डी		t
519	28	519	SRIKAKULAM	श्रीकाकुलम		t
520	28	520	VISAKHAPATANAM	विशाखापत्तनम		t
521	28	521	VIZIANAGARAM	विजयनगरम		t
522	36	522	WARANGAL	वारंगल		t
523	28	523	WEST GODAVARI	पश्चिम गोदावरी		t
524	29	524	BAGALKOTE	बागलकोट		t
525	29	525	BENGALURU URBAN	बेंगलुरु शहरी		t
526	29	526	BENGALURU RURAL	बेंगलुरु ग्रामीण		t
527	29	527	BELAGAVI	बेलगावी		t
528	29	528	BALLARI	बल्लारी		t
529	29	529	BIDAR	बीदर		t
530	29	530	VIJAYAPURA	विजयपुरा		t
531	29	531	CHAMARAJANAGARA	चामराजनगर		t
532	29	532	CHIKKAMAGALURU	चिक्कामगलुरु		t
533	29	533	CHITRADURGA	चित्रदुर्ग		t
534	29	534	DAKSHINA KANNADA	दक्षिण कन्नड़		t
535	29	535	DAVANGERE	दावणगेरे		t
536	29	536	DHARWAD	धारवाड़		t
537	29	537	GADAG	गदग		t
538	29	538	KALABURAGI	कलबुर्गी		t
539	29	539	HASSAN	हसन		t
540	29	540	HAVERI	हावेरी		t
541	29	541	KODAGU	कोडागू		t
542	29	542	KOLAR	कोलार		t
543	29	543	KOPPAL	कोप्पल		t
544	29	544	MANDYA	मंड्या		t
545	29	545	MYSURU	मैसूर		t
546	29	546	RAICHUR	रायचुर		t
547	29	547	SHIVAMOGGA	शिवमोगा		t
548	29	548	TUMAKURU	तुमकुरु		t
549	29	549	UDUPI	उडुपी		t
550	29	550	UTTARA KANNADA	उत्तर कन्नड़		t
551	30	551	NORTH GOA	उत्तर गोवा		t
552	30	552	SOUTH GOA	दक्षिण गोवा		t
553	31	553	LAKSHADWEEP DISTRICT	लक्षद्वीप जिला		t
554	32	554	ALAPPUZHA	अलपुझा		t
555	32	555	ERNAKULAM	एर्नाकुलम		t
556	32	556	IDUKKI	इडुक्की		t
557	32	557	KANNUR	कन्नूर		t
558	32	558	KASARAGOD	कासरगोड		t
559	32	559	KOLLAM	कोल्लम		t
560	32	560	KOTTAYAM	कोट्टायम		t
561	32	561	KOZHIKODE	कोझिकोड		t
562	32	562	MALAPPURAM	मलप्पुरम		t
563	32	563	PALAKKAD	पलक्कड़		t
564	32	564	PATHANAMTHITTA	पथानामथिट्टा		t
565	32	565	THIRUVANANTHAPURAM	तिरुवनंतपुरम		t
566	32	566	THRISSUR	त्रिशूर		t
567	32	567	WAYANAD	वायनाड		t
568	33	568	CHENNAI	चेन्नई		t
569	33	569	COIMBATORE	कोयंबत्तूर		t
570	33	570	CUDDALORE	कुड्डालोर		t
571	33	571	DHARMAPURI	धर्मपुरी		t
572	33	572	DINDIGUL	डिंडीगुल		t
573	33	573	ERODE	इरोड		t
574	33	574	KANCHIPURAM	कांचीपुरम		t
575	33	575	KANNIYAKUMARI	कन्नियाकुमारी		t
576	33	576	KARUR	करूर		t
577	33	577	KRISHNAGIRI	कृष्णागिरी		t
578	33	578	MADURAI	मदुरै		t
579	33	579	NAGAPATTINAM	नागपट्टिनम		t
580	33	580	NAMAKKAL	नमक्कल		t
581	33	581	PERAMBALUR	पेरम्बलुर		t
582	33	582	PUDUKKOTTAI	पुदुक्कोट्टई		t
583	33	583	RAMANATHAPURAM	रामनाथपुरम		t
584	33	584	SALEM	सलेम		t
585	33	585	SIVAGANGA	शिवगंगा		t
586	33	586	THANJAVUR	तंजावुर		t
587	33	587	THE NILGIRIS	नीलगिरी		t
588	33	588	THENI	तब मैं		t
589	33	589	THIRUVALLUR	तिरुवल्लुर		t
590	33	590	THIRUVARUR	थिरुवरुर		t
591	33	591	TIRUCHIRAPPALLI	तिरुचिरापल्ली		t
592	33	592	TIRUNELVELI	तिरुनेलवेली		t
593	33	593	TIRUVANNAMALAI	तिरुवन्नामलाई		t
594	33	594	TUTICORIN	तूतीकोरिन		t
595	33	595	VELLORE	वेल्लोर		t
596	33	596	VILLUPURAM	विल्लुपुरम		t
597	33	597	VIRUDHUNAGAR	विरुधुनगर		t
598	34	598	KARAIKAL	कराईकल		t
599	34	599	MAHE	माहे		t
600	34	600	PONDICHERRY	पांडिचेरी		t
601	34	601	YANAM	यानम		t
602	35	602	SOUTH ANDAMANS	दक्षिण अंडमान		t
603	35	603	NICOBARS	निकोबार		t
604	6	604	NUH	नूह		t
605	3	605	BARNALA	बरनाला		t
606	20	606	KHUNTI	खूंटी		t
607	20	607	RAMGARH	रामगढ़		t
608	3	608	S.A.S Nagar	एस.ए.एस नगर		t
609	3	609	Tarn Taran	तरनतारन		t
610	33	610	Ariyalur	अरियालूर		t
611	10	611	ARWAL	अरवल		t
612	18	612	CHIRANG	चिरांग		t
613	13	613	PEREN	पेरेन		t
614	13	614	KIPHIRE	किफायर		t
615	13	615	LONGLENG	लम्बाई		t
616	18	616	BAKSA	बक्सा		t
617	18	617	UDALGURI	उदलगुड़ी		t
618	18	618	KAMRUP METRO	कामरूप मेट्रो		t
619	6	619	PALWAL	पलवल		t
620	1	620	KISHTWAR	किश्तवाड़		t
621	1	621	RAMBAN	रामबन		t
622	1	622	KULGAM	कुलगाम		t
623	1	623	BANDIPORA	बांदीपुरा		t
624	1	624	SAMBA	सांबा		t
625	1	625	SHOPIAN	शोपियां		t
626	1	626	GANDERBAL	गांदरबल		t
627	1	627	REASI	रियासी		t
628	12	628	ANJAW	अंजाव		t
629	8	629	PRATAPGARH	प्रतापगढ़		t
630	29	630	CHIKKABALLAPURA	चिक्कबल्लपुर		t
631	29	631	RAMANAGARA	रामनगर		t
632	35	632	NORTH AND MIDDLE ANDAMAN	उत्तर और मध्य अंडमान		t
633	9	633	Kasganj	कासगंज		t
634	33	634	TIRUPPUR	तिरुपूर		t
635	29	635	YADGIR	यादगीर		t
636	22	636	BIJAPUR	बीजापुर		t
637	22	637	NARAYANPUR	नारायणपुर		t
638	23	638	SINGRAULI	सिंगरौली		t
639	23	639	ALIRAJPUR	अलीराजपुर		t
640	9	640	Amethi	अमेठी		t
641	24	641	TAPI	तापी		t
642	22	642	SUKMA	सुकमा		t
643	22	643	KONDAGAON	कोंडागांव		t
644	22	644	BALODA BAZAR	बलौदाबाजार		t
645	22	645	GARIYABAND	गरियाबंद		t
646	22	646	BALOD	बालोद		t
647	22	647	MUNGELI	मुंगेली		t
648	22	648	SURAJPUR	Surajpur		t
649	22	649	BALRAMPUR	बलरामपुर		t
650	22	650	BEMETARA	बेमेतरा		t
651	3	651	FAZILKA	फाजिल्का		t
652	16	652	Khowai	खोवाई		t
653	16	653	Sepahijala	सिपाहीजला		t
654	16	654	Gomati	गोमती		t
655	16	655	Unakoti	Unakoti		t
656	17	656	NORTH GARO HILLS	उत्तरी गारो पहाड़ियाँ		t
657	17	657	EAST JAINTIA HILLS	पूर्वी जैंतिया हिल्स		t
658	17	658	SOUTH WEST KHASI HILLS	दक्षिण पश्चिम खासी पहाड़ियाँ		t
659	9	659	SAMBHAL	संभल		t
660	9	660	SHAMLI	शामली		t
661	9	661	HAPUR	हापुड़		t
662	3	662	PATHANKOT	पठानकोट		t
663	17	663	SOUTH WEST GARO HILLS	दक्षिण पश्चिम गारो हिल्स		t
664	19	664	Alipurduar	अलीपुरद्वार		t
665	27	665	PALGHAR	Palghar		t
666	12	666	LONGDING	लालसा		t
667	23	667	AGAR MALWA	आगर मालवा		t
668	24	668	CHHOTAUDEPUR	छोटाउदेपुर		t
669	24	669	Mahisagar	Mahisagar		t
670	7	670	South East	दक्षिण पूर्व		t
671	7	671	SHAHDARA	शाहदरा		t
672	24	672	ARVALLI	अरवल्ली		t
673	24	673	MORBI	मोरबी		t
674	24	674	DEVBHUMI DWARKA	देवभूमि द्वारिका		t
675	24	675	GIR SOMNATH	गिर सोमनाथ		t
676	24	676	BOTAD	बोटाड		t
677	12	677	KRA DAADI	क्र दादी		t
678	12	678	NAMSAI	नामसाई		t
679	12	679	SIANG	सियांग		t
680	36	680	Nirmal	निर्मल		t
681	36	681	Jagitial	Jagtial		t
682	36	682	PEDDAPALLI	पेद्दापल्ली		t
683	36	683	RAJANNA SIRCILLA	राजन्ना सिरसिला		t
684	36	684	MANCHERIAL	Mancherial		t
685	36	685	KAMAREDDY	कामारेड्डी		t
686	36	686	HANUMAKONDA	हनुमाकोंडा		t
687	36	687	JAYASHANKAR BHUPALAPALLY	जयशंकर भूपालपल्ली		t
688	36	688	MAHABUBABAD	महबुबाबाद		t
689	36	689	JANGOAN	जनगांव		t
690	36	690	BHADRADRI KOTHAGUDEM	भद्राद्रि कोठागुडेम		t
691	36	691	SANGAREDDY	संगारेड्डी		t
692	36	692	SIDDIPET	सिद्दीपेट		t
693	36	693	WANAPARTHY	वानापर्थी		t
694	36	694	NAGARKURNOOL	नगरकुरनूल		t
695	36	695	JOGULAMBA GADWAL	जोगुलाम्बा गडवाल		t
696	36	696	SURYAPET	सूर्यापेट		t
697	36	697	YADADRI BHUVANAGIRI	यदाद्रि भुवनगिरि		t
698	36	698	VIKARABAD	विकाराबाद		t
699	36	699	KUMURAM BHEEM ASIFABAD	कुमुराम भीम आसिफाबाद		t
700	36	700	MEDCHAL MALKAJGIRI	मेडचल मल्काजगिरी		t
701	6	701	CHARKI DADRI	चरखी दादरी		t
702	19	702	KALIMPONG	कलिम्पोंग		t
703	19	703	Jhargram	झारग्राम		t
704	19	704	PASCHIM BARDHAMAN	पश्चिम बर्धमान		t
705	18	705	Biswanath	बिश्वनाथ		t
706	18	706	MAJULI	माजुली		t
707	18	707	SOUTH SALMARA MANCACHAR	दक्षिण सलमारा मंचाचर		t
708	18	708	CHARAIDEO	चराइदेव		t
709	18	709	HOJAI	होजाई		t
710	18	710	WEST KARBI ANGLONG	वेस्ट कार्बी आंगलोंग		t
711	14	711	KAKCHING	कचिंग		t
712	14	712	KANGPOKPI	कांगपोकपी		t
713	14	713	JIRIBAM	जिरीबाम		t
714	14	714	NONEY	कोई नहीं		t
715	14	715	PHERZAWL	PHERZAWL		t
716	14	716	TENGNOUPAL	टेंग्नोउपल		t
717	14	717	KAMJONG	कामजोंग		t
718	12	718	KAMLE	कामले		t
719	12	719	LOWER SIANG	निचला सियांग		t
720	36	720	Mulugu	मुलुगु		t
721	36	721	Narayanpet	नारायणपेट		t
722	23	722	Niwari	निवाड़ी		t
723	12	723	PAKKE KESSANG	पक्के केसंग		t
724	12	724	LEPARADA	लेपाराडा		t
725	12	725	SHI YOMI	शि योमी		t
726	15	726	Hnahthial	हनाथियाल		t
727	15	727	SAITUAL	सैटुअल		t
728	15	728	KHAWZAWL	ख्वाज़वल		t
729	33	729	KALLAKURICHI	कल्लाकुरिची		t
730	33	730	CHENGALPATTU	चेंगलपट्टू		t
731	33	731	Ranipet	रानीपेट		t
732	33	732	Tirupathur	तिरुपथुर		t
733	33	733	TENKASI	तेनकासी		t
734	22	734	Gaurella Pendra Marwahi	गौरेला पेंड्रा मरवाही		t
735	33	735	Mayiladuthurai	माइलादुत्रयी		t
736	13	736	Noklak	नोक्लाक		t
737	3	737	MALERKOTLA	मलेरकोटला		t
738	29	738	VIJAYANAGAR	विजयनगर		t
739	18	739	BAJALI	बाजाली		t
740	17	740	EASTERN WEST KHASI HILLS	पूर्वी पश्चिमी खासी पहाड़ियाँ		t
741	11	741	Pakyong	पाक्योंग		t
742	11	742	Soreng	सोरेंग		t
743	28	743	Parvathipuram Manyam	पार्वतीपुरम मान्यम		t
744	28	744	Anakapalli	अनकापल्ली		t
745	28	745	Alluri Sitharama Raju	अल्लूरी सीतारमा राजू		t
746	28	746	Kakinada	काकीनाडा		t
747	28	747	Konaseema	कोनासीमा		t
748	28	748	Eluru	एलुरु		t
749	28	749	NTR	एनटीआर		t
750	28	750	Bapatla	बापतला		t
751	28	751	Palnadu	Palnadu		t
752	28	752	Tirupati	तिरुपति		t
753	28	753	Annamayya	अन्नमय्या		t
754	28	754	Sri Sathya Sai	श्री सत्य साई		t
755	28	755	Nandyal	नांदयाल		t
756	18	756	TAMULPUR	तामुलपुर		t
757	13	757	Tseminyu	त्सेमिन्यु		t
758	13	758	Chumoukedima	चुमौकेदिमा		t
759	22	759	KHAIRGARH CHHUIKHADAN GANDAI	खैरागढ़ छुईखदान गंडई		t
760	22	760	MANENDRAGARH CHIRIMIRI BHARATPUR	मनेन्द्रगढ़ चिरमिरी भरतपुर		t
761	22	761	MOHLA MANPUR AMBAGARH CHOUKI	मोहला मानपुर अंबागढ़ चौकी		t
762	22	762	SAKTI	सक्ती		t
763	22	763	SARANGARH BILAIGARH	सारंगढ़ बिलाईगढ़		t
764	13	764	Niuland	न्यूलैंड		t
765	13	765	Shamator	शमाटर		t
766	8	776	ANOOPGARH	अनूपगढ़		t
767	8	775	BALOTRA	बालोतरा		t
768	8	767	DEEG	डीग		t
769	8	768	DIDWANA KUCHAMAN	डीडवाना कुचामन		t
770	8	769	DUDU	डूडू		t
771	8	771	GANGAPURCITY	गंगापुरसिटी		t
772	8	783	JAIPUR GRAMIN	जयपुर ग्रामीण		t
773	8	778	JODHPUR GRAMIN	जोधपुर ग्रामीण		t
774	8	781	KEKRI	केकड़ी		t
775	8	770	KHAIRTHAL-TIJARA	खैरथल-तिजारा		t
776	8	782	KOTPUTLI-BEHROR	कोटपूतली-बहरोड़		t
777	8	773	NEEM KA THANA	नीम का थाना		t
778	8	772	PHALODI	फलौदी		t
779	8	777	SALUMBAR	सलूम्बर		t
780	8	779	SANCHOR	सांचोर		t
781	8	780	SHAHPURA	शाहपुरा		t
782	8	774	BEAWAR	ब्यावर		t
\.


--
-- Data for Name: login_sessions; Type: TABLE DATA; Schema: public; Owner: postgres
--

COPY public.login_sessions (id, user_id, target, ip_address, login_time, logout_time, is_active, jwt_token, login_attempt_count, last_attempt_time, created_at) FROM stdin;
\.


--
-- Data for Name: permissions; Type: TABLE DATA; Schema: public; Owner: postgres
--

COPY public.permissions (id, permission_key, description) FROM stdin;
\.


--
-- Data for Name: refresh_tokens; Type: TABLE DATA; Schema: public; Owner: postgres
--

COPY public.refresh_tokens (id, user_id, token, jwt_id, expires_at, is_revoked, created_at, created_by_ip) FROM stdin;
\.


--
-- Data for Name: role_permissions; Type: TABLE DATA; Schema: public; Owner: postgres
--

COPY public.role_permissions (role_id, permission_id) FROM stdin;
\.


--
-- Data for Name: roles; Type: TABLE DATA; Schema: public; Owner: postgres
--

COPY public.roles (id, role_name, role_key, hierarchy_level, category, scope_level, description, created_at, updated_at) FROM stdin;
1	System Administrator	admin	1	system	country	Full system access, no location restriction	2026-02-20 00:00:00	2026-02-20 00:00:00
2	Registrar of Coop Societies	rcs	2	state	state	State-level head of department	2026-02-20 00:00:00	2026-02-20 00:00:00
3	Additional Commissioner	acs	3	state	state	State-level additional commissioner	2026-02-20 00:00:00	2026-02-20 00:00:00
4	Joint Registrar	jr	4	division	division	Manages one or more divisions	2026-02-20 00:00:00	2026-02-20 00:00:00
5	Deputy Registrar	dr	5	district	district	Manages one or more districts	2026-02-20 00:00:00	2026-02-20 00:00:00
6	Assistant Registrar	ar	6	block	block	Manages one or more blocks	2026-02-20 00:00:00	2026-02-20 00:00:00
7	Inspector	inspector	7	circle	circle	Field-level officer assigned to circles	2026-02-20 00:00:00	2026-02-20 00:00:00
8	Society User	society_user	8	society	society	Co-op society applicant / member	2026-02-20 00:00:00	2026-02-20 00:00:00
\.


--
-- Data for Name: division_master; Type: TABLE DATA; Schema: public; Owner: postgres
--

COPY public.division_master (id, state_code, division_code, name, hindi_name, is_active) FROM stdin;
1	3	1	Amritsar	अमृतसर	t
2	3	2	Jalandhar	जालंधर	t
3	3	3	Ludhiana	लुधियाना	t
4	3	4	Ferozepur	फ़िरोज़पुर	t
5	3	5	Patiala	पटियाला	t
\.


--
-- Data for Name: circle_master; Type: TABLE DATA; Schema: public; Owner: postgres
--

COPY public.circle_master (id, state_code, district_code, block_code, circle_code, name, hindi_name, is_active) FROM stdin;
\.


--
-- Data for Name: otps; Type: TABLE DATA; Schema: public; Owner: postgres
--

COPY public.otps (id, target, channel, otp_code, ip_address, is_used, expires_at, created_at) FROM stdin;
\.


--
-- Data for Name: session_events; Type: TABLE DATA; Schema: public; Owner: postgres
--

COPY public.session_events (id, event_type, actor_user_id, target_user_id, ip_address, reason, created_at) FROM stdin;
\.


--
-- Data for Name: states_master; Type: TABLE DATA; Schema: public; Owner: postgres
--

COPY public.states_master (id, state_code, name, hindi_name, local_name, state_or_ut, is_active) FROM stdin;
1	1	JAMMU AND KASHMIR	जम्	JAMMU AND KASHMIR	U	t
2	2	HIMACHAL PRADESH	हिमाचल प्रदेश	HIMACHAL PRADESH	S	t
3	3	PUNJAB	पंजाब	PUNJAB	S	t
4	4	CHANDIGARH	चण्	CHANDIGARH	U	t
5	5	UTTARAKHAND	उत्तराखंड	UTTARAKHAND	S	t
6	6	HARYANA	हरियाणा	HARYANA	S	t
7	7	DELHI	राष्ट्रीय राजधानी क्षेत्र दिल्	DELHI	U	t
8	8	RAJASTHAN	राजस्थान	RAJASTHAN	S	t
9	9	UTTAR PRADESH	उत्	UTTAR PRADESH	S	t
10	10	BIHAR	बिहार	BIHAR	S	t
11	11	SIKKIM	सिक्किम	SIKKIM	S	t
12	12	ARUNACHAL PRADESH	अरुणाचल प्रदेश	ARUNACHAL PRADESH	S	t
13	13	NAGALAND	नागालैंड	NAGALAND	S	t
14	14	MANIPUR	मणिपुर	MANIPUR	S	t
15	15	MIZORAM	मिज़ोरम	MIZORAM	S	t
16	16	TRIPURA	त्रिपुरा	TRIPURA	S	t
17	17	MEGHALAYA	मेघालय	MEGHALAYA	S	t
18	18	ASSAM	असम	ASSAM	S	t
19	19	WEST BENGAL	पश्चिम बंगाल	WEST BENGAL	S	t
20	20	JHARKHAND	झारखंड	JHARKHAND	S	t
21	21	ODISHA	ओड़ीशा	ODISHA	S	t
22	22	CHHATTISGARH	छत्तीसगढ़	CHHATTISGARH	S	t
23	23	MADHYA PRADESH	मध्	MADHYA PRADESH	S	t
24	24	GUJARAT	गुजरात	GUJARAT	S	t
27	27	MAHARASHTRA	महाराष्	MAHARASHTRA	S	t
28	28	ANDHRA PRADESH	आंध्र प्रदेश	ANDHRA PRADESH	S	t
29	29	KARNATAKA	कर्नाटक	KARNATAKA	S	t
30	30	GOA	गोवा	GOA	S	t
31	31	LAKSHADWEEP	लक्षद्वीप	LAKSHADWEEP	U	t
32	32	KERALA	केरल	KERALA	S	t
33	33	TAMIL NADU	तमिलनाडु	TAMIL NADU	S	t
34	34	PUDUCHERRY	पुडुचेरी	PUDUCHERRY	U	t
35	35	ANDAMAN AND NICOBAR ISLANDS	अंडमान एवं निकोबार द्वीपसमूह	ANDAMAN AND NICOBAR ISLANDS	U	t
36	36	TELANGANA	तेलंगाना	TELANGANA	S	t
37	37	LADAKH	लद्दाख	LADAKH	U	t
38	38	THE DADRA AND NAGAR HAVELI AND DAMAN AND DIU	दादरा तथा नगर हवेली और दमन एवं दीव	THE DADRA AND NAGAR HAVELI AND DAMAN AND DIU	U	t
\.


--
-- Data for Name: user_change_log; Type: TABLE DATA; Schema: public; Owner: postgres
--

COPY public.user_change_log (id, user_id, change_type, changed_by, changed_at, old_values, new_values) FROM stdin;
\.


--
-- Data for Name: user_roles; Type: TABLE DATA; Schema: public; Owner: postgres
--

COPY public.user_roles (user_id, role_id) FROM stdin;
\.


--
-- Data for Name: users; Type: TABLE DATA; Schema: public; Owner: postgres
--

COPY public.users (id, name, email, mobile, password, aadhaar_number, country, state, district, block, is_active, is_deleted, created_by, updated_by, deleted_by, created_at, updated_at, deleted_at) FROM stdin;
\.


--
-- Name: application_registration_number_seq; Type: SEQUENCE SET; Schema: public; Owner: postgres
--

SELECT pg_catalog.setval('public.application_registration_number_seq', 100000, false);


--
-- Name: audit_logs_id_seq; Type: SEQUENCE SET; Schema: public; Owner: postgres
--

SELECT pg_catalog.setval('public.audit_logs_id_seq', 1, false);


--
-- Name: role_permissions_role_id_seq; Type: SEQUENCE SET; Schema: public; Owner: postgres
--

SELECT pg_catalog.setval('public.role_permissions_role_id_seq', 1, false);


--
-- Name: roles_id_seq; Type: SEQUENCE SET; Schema: public; Owner: postgres
--

SELECT pg_catalog.setval('public.roles_id_seq', 1, false);


--
-- Name: states_master_state_id_seq; Type: SEQUENCE SET; Schema: public; Owner: postgres
--

SELECT pg_catalog.setval('public.states_master_state_id_seq', 2, true);


--
-- Name: user_change_log_id_seq; Type: SEQUENCE SET; Schema: public; Owner: postgres
--

SELECT pg_catalog.setval('public.user_change_log_id_seq', 1, false);


--
-- Name: user_roles_role_id_seq; Type: SEQUENCE SET; Schema: public; Owner: postgres
--

SELECT pg_catalog.setval('public.user_roles_role_id_seq', 1, false);


--
-- Name: audit_logs audit_logs_pkey; Type: CONSTRAINT; Schema: public; Owner: postgres
--

ALTER TABLE ONLY public.audit_logs
    ADD CONSTRAINT audit_logs_pkey PRIMARY KEY (id);


--
-- Name: districts_master districts_master_district_code_key; Type: CONSTRAINT; Schema: public; Owner: postgres
--

ALTER TABLE ONLY public.districts_master
    ADD CONSTRAINT districts_master_district_code_key UNIQUE (district_code);


--
-- Name: login_sessions login_sessions_pkey; Type: CONSTRAINT; Schema: public; Owner: postgres
--

ALTER TABLE ONLY public.login_sessions
    ADD CONSTRAINT login_sessions_pkey PRIMARY KEY (id);


--
-- Name: permissions permissions_permission_key_key; Type: CONSTRAINT; Schema: public; Owner: postgres
--

ALTER TABLE ONLY public.permissions
    ADD CONSTRAINT permissions_permission_key_key UNIQUE (permission_key);


--
-- Name: permissions permissions_pkey; Type: CONSTRAINT; Schema: public; Owner: postgres
--

ALTER TABLE ONLY public.permissions
    ADD CONSTRAINT permissions_pkey PRIMARY KEY (id);


--
-- Name: refresh_tokens refresh_tokens_pkey; Type: CONSTRAINT; Schema: public; Owner: postgres
--

ALTER TABLE ONLY public.refresh_tokens
    ADD CONSTRAINT refresh_tokens_pkey PRIMARY KEY (id);


--
-- Name: role_permissions role_permissions_pkey; Type: CONSTRAINT; Schema: public; Owner: postgres
--

ALTER TABLE ONLY public.role_permissions
    ADD CONSTRAINT role_permissions_pkey PRIMARY KEY (role_id, permission_id);


--
-- Name: roles roles_pkey; Type: CONSTRAINT; Schema: public; Owner: postgres
--

ALTER TABLE ONLY public.roles
    ADD CONSTRAINT roles_pkey PRIMARY KEY (id);


--
-- Name: roles roles_role_key_key; Type: CONSTRAINT; Schema: public; Owner: postgres
--

ALTER TABLE ONLY public.roles
    ADD CONSTRAINT roles_role_key_key UNIQUE (role_key);


--
-- Name: roles roles_role_name_key; Type: CONSTRAINT; Schema: public; Owner: postgres
--

ALTER TABLE ONLY public.roles
    ADD CONSTRAINT roles_role_name_key UNIQUE (role_name);


--
-- Name: session_events session_events_pkey; Type: CONSTRAINT; Schema: public; Owner: postgres
--

ALTER TABLE ONLY public.session_events
    ADD CONSTRAINT session_events_pkey PRIMARY KEY (id);


--
-- Name: states_master states_master_pkey; Type: CONSTRAINT; Schema: public; Owner: postgres
--

ALTER TABLE ONLY public.states_master
    ADD CONSTRAINT states_master_pkey PRIMARY KEY (id);


--
-- Name: states_master states_master_state_code_key; Type: CONSTRAINT; Schema: public; Owner: postgres
--

ALTER TABLE ONLY public.states_master
    ADD CONSTRAINT states_master_state_code_key UNIQUE (state_code);


--
-- Name: user_change_log user_change_log_pkey; Type: CONSTRAINT; Schema: public; Owner: postgres
--

ALTER TABLE ONLY public.user_change_log
    ADD CONSTRAINT user_change_log_pkey PRIMARY KEY (id);


--
-- Name: user_roles user_roles_pkey; Type: CONSTRAINT; Schema: public; Owner: postgres
--

ALTER TABLE ONLY public.user_roles
    ADD CONSTRAINT user_roles_pkey PRIMARY KEY (user_id, role_id);


--
-- Name: users users_email_key; Type: CONSTRAINT; Schema: public; Owner: postgres
--

ALTER TABLE ONLY public.users
    ADD CONSTRAINT users_email_key UNIQUE (email);


--
-- Name: users users_mobile_key; Type: CONSTRAINT; Schema: public; Owner: postgres
--

ALTER TABLE ONLY public.users
    ADD CONSTRAINT users_mobile_key UNIQUE (mobile);


--
-- Name: users users_pkey; Type: CONSTRAINT; Schema: public; Owner: postgres
--

ALTER TABLE ONLY public.users
    ADD CONSTRAINT users_pkey PRIMARY KEY (id);


--
-- Name: idx_login_sessions_active; Type: INDEX; Schema: public; Owner: postgres
--

CREATE INDEX idx_login_sessions_active ON public.login_sessions USING btree (is_active);


--
-- Name: idx_login_sessions_device; Type: INDEX; Schema: public; Owner: postgres
--

CREATE INDEX idx_login_sessions_device ON public.login_sessions USING btree (target);


--
-- Name: idx_login_sessions_user; Type: INDEX; Schema: public; Owner: postgres
--

CREATE INDEX idx_login_sessions_user ON public.login_sessions USING btree (user_id);


--
-- Name: idx_session_events_type; Type: INDEX; Schema: public; Owner: postgres
--

CREATE INDEX idx_session_events_type ON public.session_events USING btree (event_type);


--
-- Name: idx_session_events_user; Type: INDEX; Schema: public; Owner: postgres
--

CREATE INDEX idx_session_events_user ON public.session_events USING btree (actor_user_id);


--
-- Name: idx_users_email_unique; Type: INDEX; Schema: public; Owner: postgres
--

CREATE UNIQUE INDEX idx_users_email_unique ON public.users USING btree (email) WHERE (email IS NOT NULL);


--
-- Name: idx_users_mobile_unique; Type: INDEX; Schema: public; Owner: postgres
--

CREATE UNIQUE INDEX idx_users_mobile_unique ON public.users USING btree (mobile) WHERE (mobile IS NOT NULL);


--
-- Name: login_sessions trg_audit_login_sessions; Type: TRIGGER; Schema: public; Owner: postgres
--

CREATE TRIGGER trg_audit_login_sessions AFTER INSERT OR DELETE OR UPDATE ON public.login_sessions FOR EACH ROW EXECUTE FUNCTION public.log_audit_changes();


--
-- Name: permissions trg_audit_permissions; Type: TRIGGER; Schema: public; Owner: postgres
--

CREATE TRIGGER trg_audit_permissions AFTER INSERT OR DELETE OR UPDATE ON public.permissions FOR EACH ROW EXECUTE FUNCTION public.log_audit_changes();


--
-- Name: refresh_tokens trg_audit_refresh_tokens; Type: TRIGGER; Schema: public; Owner: postgres
--

CREATE TRIGGER trg_audit_refresh_tokens AFTER INSERT OR DELETE OR UPDATE ON public.refresh_tokens FOR EACH ROW EXECUTE FUNCTION public.log_audit_changes();


--
-- Name: role_permissions trg_audit_role_permissions; Type: TRIGGER; Schema: public; Owner: postgres
--

CREATE TRIGGER trg_audit_role_permissions AFTER INSERT OR DELETE OR UPDATE ON public.role_permissions FOR EACH ROW EXECUTE FUNCTION public.log_audit_changes();


--
-- Name: roles trg_audit_roles; Type: TRIGGER; Schema: public; Owner: postgres
--

CREATE TRIGGER trg_audit_roles AFTER INSERT OR DELETE OR UPDATE ON public.roles FOR EACH ROW EXECUTE FUNCTION public.log_audit_changes();


--
-- Name: session_events trg_audit_session_events; Type: TRIGGER; Schema: public; Owner: postgres
--

CREATE TRIGGER trg_audit_session_events AFTER INSERT OR DELETE OR UPDATE ON public.session_events FOR EACH ROW EXECUTE FUNCTION public.log_audit_changes();


--
-- Name: user_roles trg_audit_user_roles; Type: TRIGGER; Schema: public; Owner: postgres
--

CREATE TRIGGER trg_audit_user_roles AFTER INSERT OR DELETE OR UPDATE ON public.user_roles FOR EACH ROW EXECUTE FUNCTION public.log_audit_changes();


--
-- Name: users trg_audit_users; Type: TRIGGER; Schema: public; Owner: postgres
--

CREATE TRIGGER trg_audit_users AFTER INSERT OR DELETE OR UPDATE ON public.users FOR EACH ROW EXECUTE FUNCTION public.log_audit_changes();


--
-- Name: roles trg_roles_updated_at; Type: TRIGGER; Schema: public; Owner: postgres
--

CREATE TRIGGER trg_roles_updated_at BEFORE UPDATE ON public.roles FOR EACH ROW EXECUTE FUNCTION public.set_roles_updated_at();


--
-- Name: users trg_users_updated_at; Type: TRIGGER; Schema: public; Owner: postgres
--

CREATE TRIGGER trg_users_updated_at BEFORE UPDATE ON public.users FOR EACH ROW EXECUTE FUNCTION public.set_users_updated_at();


--
-- Name: login_sessions login_sessions_user_id_fkey; Type: FK CONSTRAINT; Schema: public; Owner: postgres
--

ALTER TABLE ONLY public.login_sessions
    ADD CONSTRAINT login_sessions_user_id_fkey FOREIGN KEY (user_id) REFERENCES public.users(id);


--
-- Name: role_permissions role_permissions_permission_id_fkey; Type: FK CONSTRAINT; Schema: public; Owner: postgres
--

ALTER TABLE ONLY public.role_permissions
    ADD CONSTRAINT role_permissions_permission_id_fkey FOREIGN KEY (permission_id) REFERENCES public.permissions(id);


--
-- Name: role_permissions role_permissions_role_id_fkey; Type: FK CONSTRAINT; Schema: public; Owner: postgres
--

ALTER TABLE ONLY public.role_permissions
    ADD CONSTRAINT role_permissions_role_id_fkey FOREIGN KEY (role_id) REFERENCES public.roles(id);


--
-- Name: session_events session_events_actor_user_id_fkey; Type: FK CONSTRAINT; Schema: public; Owner: postgres
--

ALTER TABLE ONLY public.session_events
    ADD CONSTRAINT session_events_actor_user_id_fkey FOREIGN KEY (actor_user_id) REFERENCES public.users(id);


--
-- Name: session_events session_events_target_user_id_fkey; Type: FK CONSTRAINT; Schema: public; Owner: postgres
--

ALTER TABLE ONLY public.session_events
    ADD CONSTRAINT session_events_target_user_id_fkey FOREIGN KEY (target_user_id) REFERENCES public.users(id);


--
-- Name: user_change_log user_change_log_user_id_fkey; Type: FK CONSTRAINT; Schema: public; Owner: postgres
--

ALTER TABLE ONLY public.user_change_log
    ADD CONSTRAINT user_change_log_user_id_fkey FOREIGN KEY (user_id) REFERENCES public.users(id) ON DELETE CASCADE;


--
-- Name: user_roles user_roles_role_id_fkey; Type: FK CONSTRAINT; Schema: public; Owner: postgres
--

ALTER TABLE ONLY public.user_roles
    ADD CONSTRAINT user_roles_role_id_fkey FOREIGN KEY (role_id) REFERENCES public.roles(id);


--
-- Name: user_roles user_roles_user_id_fkey; Type: FK CONSTRAINT; Schema: public; Owner: postgres
--

ALTER TABLE ONLY public.user_roles
    ADD CONSTRAINT user_roles_user_id_fkey FOREIGN KEY (user_id) REFERENCES public.users(id);


--
-- PostgreSQL database dump complete
--

\unrestrict Q9dotvqh168c8BgVqFTe4h7LV5yjA8kCrAzRp8pZKvEtr9oxE8G9uxpJXD6tfCi

