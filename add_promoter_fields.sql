-- Migration to add new promoter member fields

ALTER TABLE public.members_details
ADD COLUMN fathers_name character varying(256),
ADD COLUMN age integer,
ADD COLUMN occupation character varying(256),
ADD COLUMN gender character varying(50);
