CREATE TABLE public.area_of_operation_master (
    id integer PRIMARY KEY,
    name character varying(255) NOT NULL,
    location_type character varying(50) NOT NULL
);

INSERT INTO public.area_of_operation_master (id, name, location_type) VALUES
(1, 'Village', 'Rural'),
(2, 'Gram Panchayat', 'Rural'),
(3, 'District', 'Rural'),
(6, 'Block or Mandal or Town', 'Rural'),
(7, 'District', 'Urban'),
(9, 'Urban Local Body', 'Urban'),
(10, 'Locality or Ward', 'Urban');
