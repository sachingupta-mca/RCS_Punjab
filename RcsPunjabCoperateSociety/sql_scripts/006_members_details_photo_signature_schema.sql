ALTER TABLE public.members_details ALTER COLUMN aadhaar DROP NOT NULL;
ALTER TABLE public.members_details ADD COLUMN IF NOT EXISTS photo_url character varying(1024);
ALTER TABLE public.members_details ADD COLUMN IF NOT EXISTS signature_url character varying(1024);
