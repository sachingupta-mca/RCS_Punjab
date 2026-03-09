-- Table: water_body_types_master
CREATE TABLE IF NOT EXISTS public.water_body_types_master (
    id integer PRIMARY KEY,
    name character varying(255),
    hindi_name character varying(255),
    local_name character varying(255)
);
TRUNCATE TABLE public.water_body_types_master;
INSERT INTO public.water_body_types_master (id, name, hindi_name, local_name) VALUES (1, 'Coastal Area', 'तटीय क्षेत्र', '');
INSERT INTO public.water_body_types_master (id, name, hindi_name, local_name) VALUES (2, 'Brackish Water', 'खारा जल', '');
INSERT INTO public.water_body_types_master (id, name, hindi_name, local_name) VALUES (3, 'River', 'नदी', '');
INSERT INTO public.water_body_types_master (id, name, hindi_name, local_name) VALUES (4, 'Back Water', 'पिछला पानी', '');
INSERT INTO public.water_body_types_master (id, name, hindi_name, local_name) VALUES (5, 'Lake', 'झील', '');
INSERT INTO public.water_body_types_master (id, name, hindi_name, local_name) VALUES (6, 'Pond', 'तालाब', '');
INSERT INTO public.water_body_types_master (id, name, hindi_name, local_name) VALUES (7, 'Other', 'अन्य', '');


-- Table: office_building_types_master
CREATE TABLE IF NOT EXISTS public.office_building_types_master (
    id integer PRIMARY KEY,
    name character varying(255),
    hindi_name character varying(255),
    local_name character varying(255)
);
TRUNCATE TABLE public.office_building_types_master;
INSERT INTO public.office_building_types_master (id, name, hindi_name, local_name) VALUES (1, 'Own Building', 'स्वयं का भवन', '');
INSERT INTO public.office_building_types_master (id, name, hindi_name, local_name) VALUES (2, 'Rented Building', 'किराये की बिल्डिंग', '');
INSERT INTO public.office_building_types_master (id, name, hindi_name, local_name) VALUES (3, 'Rent Free Building', 'निःशुल्क भवन किराया', '');
INSERT INTO public.office_building_types_master (id, name, hindi_name, local_name) VALUES (4, 'Leased Building', 'पट्टे पर दी गई इमारत', '');
INSERT INTO public.office_building_types_master (id, name, hindi_name, local_name) VALUES (5, 'Building Provided by the Government', 'भवन सरकार द्वारा उपलब्ध कराया गया', '');


-- Table: tourism_society_types_master
CREATE TABLE IF NOT EXISTS public.tourism_society_types_master (
    id integer PRIMARY KEY,
    name character varying(255),
    hindi_name character varying(255),
    local_name character varying(255)
);
TRUNCATE TABLE public.tourism_society_types_master;
INSERT INTO public.tourism_society_types_master (id, name, hindi_name, local_name) VALUES (1, 'Tourist Transport Cooperative Society', 'पर्यटक परिवहन सहकारी समिति', '');
INSERT INTO public.tourism_society_types_master (id, name, hindi_name, local_name) VALUES (2, 'Tourist Boarding & Lodging Cooperative Society', 'पर्यटक बोर्डिंग एवं लॉजिंग सहकारी समिति', '');
INSERT INTO public.tourism_society_types_master (id, name, hindi_name, local_name) VALUES (3, 'Tourist Guides/Information Cooperative Society', 'पर्यटक गाइड/सूचना सहकारी समिति', '');
INSERT INTO public.tourism_society_types_master (id, name, hindi_name, local_name) VALUES (4, 'Cultural, Amusement & Recreation Cooperative Society', 'सांस्कृतिक, मनोरंजन एवं मनोरंजन सहकारी समिति', '');
INSERT INTO public.tourism_society_types_master (id, name, hindi_name, local_name) VALUES (5, 'Sales of local products(handicrafts etc.) Cooperative Society', 'स्थानीय उत्पादों (हस्तशिल्प आदि) की बिक्री सहकारी समिति', '');
INSERT INTO public.tourism_society_types_master (id, name, hindi_name, local_name) VALUES (6, 'Any Other (Please Specify)', 'कोई अन्य (कृपया निर्दिष्ट करें)', '');


-- Table: transport_society_types_master
CREATE TABLE IF NOT EXISTS public.transport_society_types_master (
    id integer PRIMARY KEY,
    name character varying(255),
    hindi_name character varying(255),
    local_name character varying(255)
);
TRUNCATE TABLE public.transport_society_types_master;
INSERT INTO public.transport_society_types_master (id, name, hindi_name, local_name) VALUES (1, 'Passenger Transport Cooperative Society', 'यात्री परिवहन सहकारी समिति', '');
INSERT INTO public.transport_society_types_master (id, name, hindi_name, local_name) VALUES (2, 'Goods Transport Cooperative Society', 'माल परिवहन सहकारी समिति', '');


-- Table: type_of_memberships_master
CREATE TABLE IF NOT EXISTS public.type_of_memberships_master (
    id integer PRIMARY KEY,
    name character varying(255),
    hindi_name character varying(255),
    local_name character varying(255)
);
TRUNCATE TABLE public.type_of_memberships_master;
INSERT INTO public.type_of_memberships_master (id, name, hindi_name, local_name) VALUES (1, 'Institutional Membership', 'संस्थागत सदस्यता', '');
INSERT INTO public.type_of_memberships_master (id, name, hindi_name, local_name) VALUES (2, 'Individual Member', 'व्यक्तिगत सदस्य', '');
INSERT INTO public.type_of_memberships_master (id, name, hindi_name, local_name) VALUES (3, 'Any Other', 'कोई और', '');
INSERT INTO public.type_of_memberships_master (id, name, hindi_name, local_name) VALUES (4, 'Multi-State Cooperative Society', 'बहु-राज्य सहकारी समिति', '');
INSERT INTO public.type_of_memberships_master (id, name, hindi_name, local_name) VALUES (5, 'Primary Cooperative Societies', 'प्राथमिक सहकारी समितियाँ', '');
INSERT INTO public.type_of_memberships_master (id, name, hindi_name, local_name) VALUES (6, 'Regional Union', 'क्षेत्रीय संघ', '');
INSERT INTO public.type_of_memberships_master (id, name, hindi_name, local_name) VALUES (8, 'Cooperative Banks', 'सहकारी बैंक', '');
INSERT INTO public.type_of_memberships_master (id, name, hindi_name, local_name) VALUES (12, 'Government of India/Corporation owned by Govt. or Govt. companies', 'भारत सरकार/सरकार के स्वामित्व वाला निगम। या सरकार. कंपनियों', '');
INSERT INTO public.type_of_memberships_master (id, name, hindi_name, local_name) VALUES (13, 'District Union/Federations/Cooperative Society', 'जिला संघ/संघ/सहकारी समिति', '');
INSERT INTO public.type_of_memberships_master (id, name, hindi_name, local_name) VALUES (14, 'State Federations / State Corporation', 'राज्य संघ/राज्य निगम', '');


-- Table: bee_beehive_types_master
CREATE TABLE IF NOT EXISTS public.bee_beehive_types_master (
    id integer PRIMARY KEY,
    name character varying(255),
    hindi_name character varying(255),
    type integer,
    local_name character varying(255)
);
TRUNCATE TABLE public.bee_beehive_types_master;
INSERT INTO public.bee_beehive_types_master (id, name, hindi_name, type, local_name) VALUES (1, 'Queen Bee', 'रानी मधुमक्खी', 1, '');
INSERT INTO public.bee_beehive_types_master (id, name, hindi_name, type, local_name) VALUES (2, 'Drones Bee', 'ड्रोन मधुमक्खी', 1, '');
INSERT INTO public.bee_beehive_types_master (id, name, hindi_name, type, local_name) VALUES (3, 'Workers Bees', 'श्रमिक मधुमक्खियाँ', 1, '');
INSERT INTO public.bee_beehive_types_master (id, name, hindi_name, type, local_name) VALUES (4, 'Langstroth', 'लैंगस्ट्रॉथ', 2, '');
INSERT INTO public.bee_beehive_types_master (id, name, hindi_name, type, local_name) VALUES (5, 'Warre', 'वॉरे', 2, '');
INSERT INTO public.bee_beehive_types_master (id, name, hindi_name, type, local_name) VALUES (6, 'Top Bar', 'शीश पट्टी', 2, '');


-- Table: secondary_activities_master
CREATE TABLE IF NOT EXISTS public.secondary_activities_master (
    id integer PRIMARY KEY,
    name character varying(255),
    hindi_name character varying(255),
    sector_of_operation integer,
    local_name character varying(255)
);
TRUNCATE TABLE public.secondary_activities_master;
INSERT INTO public.secondary_activities_master (id, name, hindi_name, sector_of_operation, local_name) VALUES (1, 'PACS', 'पीएसीएस', 2, '');
INSERT INTO public.secondary_activities_master (id, name, hindi_name, sector_of_operation, local_name) VALUES (2, 'Credit & thrift(other than PACS)', 'क्रेडिट एवं थ्रिफ्ट (पैक्स के अलावा)', 2, '');
INSERT INTO public.secondary_activities_master (id, name, hindi_name, sector_of_operation, local_name) VALUES (3, 'Agriculture & Allied', 'कृषि एवं संबद्ध', 2, '');
INSERT INTO public.secondary_activities_master (id, name, hindi_name, sector_of_operation, local_name) VALUES (4, 'Dairy', 'डेरी', 2, '');
INSERT INTO public.secondary_activities_master (id, name, hindi_name, sector_of_operation, local_name) VALUES (7, 'Fisheries & Allied', 'मत्स्य पालन एवं संबद्ध', 2, '');
INSERT INTO public.secondary_activities_master (id, name, hindi_name, sector_of_operation, local_name) VALUES (8, 'Sugar', 'चीनी', 2, '');
INSERT INTO public.secondary_activities_master (id, name, hindi_name, sector_of_operation, local_name) VALUES (9, 'Housing', 'आवास', 2, '');
INSERT INTO public.secondary_activities_master (id, name, hindi_name, sector_of_operation, local_name) VALUES (10, 'Marketing', 'विपणन', 2, '');
INSERT INTO public.secondary_activities_master (id, name, hindi_name, sector_of_operation, local_name) VALUES (11, 'Consumer', 'उपभोक्ता', 2, '');
INSERT INTO public.secondary_activities_master (id, name, hindi_name, sector_of_operation, local_name) VALUES (12, 'Labour', 'श्रम', 2, '');
INSERT INTO public.secondary_activities_master (id, name, hindi_name, sector_of_operation, local_name) VALUES (13, 'Handloom & Weaver', 'हथकरघा एवं बुनकर', 2, '');
INSERT INTO public.secondary_activities_master (id, name, hindi_name, sector_of_operation, local_name) VALUES (20, 'Handicraft', 'हस्तशिल्प', 2, '');
INSERT INTO public.secondary_activities_master (id, name, hindi_name, sector_of_operation, local_name) VALUES (21, 'Women', 'औरत', 2, '');
INSERT INTO public.secondary_activities_master (id, name, hindi_name, sector_of_operation, local_name) VALUES (22, 'SC/Tribal', 'अनुसूचित जाति/जनजाति', 2, '');
INSERT INTO public.secondary_activities_master (id, name, hindi_name, sector_of_operation, local_name) VALUES (23, 'Jute & Coir', 'जूट और कॉयर', 2, '');
INSERT INTO public.secondary_activities_master (id, name, hindi_name, sector_of_operation, local_name) VALUES (24, 'Transport', 'परिवहन', 2, '');
INSERT INTO public.secondary_activities_master (id, name, hindi_name, sector_of_operation, local_name) VALUES (25, 'Retail Trade', 'खुदरा व्यापार', 2, '');
INSERT INTO public.secondary_activities_master (id, name, hindi_name, sector_of_operation, local_name) VALUES (26, 'Processing/Industrial', 'प्रसंस्करण/औद्योगिक', 2, '');
INSERT INTO public.secondary_activities_master (id, name, hindi_name, sector_of_operation, local_name) VALUES (27, 'Livestock & Poultry', 'पशुधन एवं मुर्गीपालन', 2, '');
INSERT INTO public.secondary_activities_master (id, name, hindi_name, sector_of_operation, local_name) VALUES (28, 'Tourism', 'पर्यटन', 2, '');
INSERT INTO public.secondary_activities_master (id, name, hindi_name, sector_of_operation, local_name) VALUES (29, 'Sericulture', 'रेशम के कीड़ों का पालन', 2, '');
INSERT INTO public.secondary_activities_master (id, name, hindi_name, sector_of_operation, local_name) VALUES (30, 'Social Welfare', 'समाज कल्याण', 2, '');
INSERT INTO public.secondary_activities_master (id, name, hindi_name, sector_of_operation, local_name) VALUES (31, 'Information Technology', 'सूचान प्रौद्योगिकी', 2, '');
INSERT INTO public.secondary_activities_master (id, name, hindi_name, sector_of_operation, local_name) VALUES (32, 'Education & Trainings', 'शिक्षा एवं प्रशिक्षण', 2, '');


-- Table: primary_activities_master
CREATE TABLE IF NOT EXISTS public.primary_activities_master (
    id integer PRIMARY KEY,
    name character varying(255),
    hindi_name character varying(255),
    local_name character varying(255),
    sector_of_operation integer
);
TRUNCATE TABLE public.primary_activities_master;
INSERT INTO public.primary_activities_master (id, name, hindi_name, local_name, sector_of_operation) VALUES (1, 'Primary Agricultural Credit Society (PACS)', 'प्राथमिक कृषि क्रेडिट', '', 1);
INSERT INTO public.primary_activities_master (id, name, hindi_name, local_name, sector_of_operation) VALUES (7, 'Urban Cooperative Bank (UCB)', 'शहरी सहकारी बैंक (UCB)', '', 1);
INSERT INTO public.primary_activities_master (id, name, hindi_name, local_name, sector_of_operation) VALUES (9, 'Dairy Cooperative', 'डेयरी सहकारी', '', 2);
INSERT INTO public.primary_activities_master (id, name, hindi_name, local_name, sector_of_operation) VALUES (10, 'Fishery Cooperative', 'मात्स्यिकी', '', 2);
INSERT INTO public.primary_activities_master (id, name, hindi_name, local_name, sector_of_operation) VALUES (11, 'Sugar Mills Cooperative', 'चीनी मिलें', '', 2);
INSERT INTO public.primary_activities_master (id, name, hindi_name, local_name, sector_of_operation) VALUES (13, 'Handloom Textile & Weavers Cooperative', 'हथकरघा और कपड़ा', '', 2);
INSERT INTO public.primary_activities_master (id, name, hindi_name, local_name, sector_of_operation) VALUES (14, 'Handicraft Cooperative', 'हस्तशिल्प', '', 2);
INSERT INTO public.primary_activities_master (id, name, hindi_name, local_name, sector_of_operation) VALUES (15, 'Women Welfare Cooperative Society', 'महिला कल्याण', '', 2);
INSERT INTO public.primary_activities_master (id, name, hindi_name, local_name, sector_of_operation) VALUES (16, 'Multipurpose Cooperative', 'बहुउद्देशीय', '', 2);
INSERT INTO public.primary_activities_master (id, name, hindi_name, local_name, sector_of_operation) VALUES (18, 'Credit & Thrift Society', 'क्रेडिट और थ्रिफ्ट', '', 1);
INSERT INTO public.primary_activities_master (id, name, hindi_name, local_name, sector_of_operation) VALUES (20, 'Farmers Service Societies (FSS)', 'किसान सेवा सोसायटी', '', 1);
INSERT INTO public.primary_activities_master (id, name, hindi_name, local_name, sector_of_operation) VALUES (22, 'Large Area Multipurpose Society (LAMPS)', 'वृहत क्षेत्र बहुउद्देशीय सोसायटी', '', 1);
INSERT INTO public.primary_activities_master (id, name, hindi_name, local_name, sector_of_operation) VALUES (29, 'Miscellaneous Non Credit', 'विविध', '', 2);
INSERT INTO public.primary_activities_master (id, name, hindi_name, local_name, sector_of_operation) VALUES (31, 'Agro Processing / Industrial Cooperative', 'कृषि प्रसंस्करण', '', 2);
INSERT INTO public.primary_activities_master (id, name, hindi_name, local_name, sector_of_operation) VALUES (35, 'Miscellaneous Credit Cooperative Society', 'विविध क्रेडिट', '', 1);
INSERT INTO public.primary_activities_master (id, name, hindi_name, local_name, sector_of_operation) VALUES (47, 'Housing Cooperative Society', 'आवासन', '', 2);
INSERT INTO public.primary_activities_master (id, name, hindi_name, local_name, sector_of_operation) VALUES (51, 'Labour Cooperative', 'श्रम', '', 2);
INSERT INTO public.primary_activities_master (id, name, hindi_name, local_name, sector_of_operation) VALUES (54, 'Livestock & Poultry Cooperative', 'पशुधन और पोल्ट्री', '', 2);
INSERT INTO public.primary_activities_master (id, name, hindi_name, local_name, sector_of_operation) VALUES (68, 'Transport Cooperative', 'परिवहन', '', 2);
INSERT INTO public.primary_activities_master (id, name, hindi_name, local_name, sector_of_operation) VALUES (77, 'Agriculture & Allied Cooperative', 'कृषि और संबद्ध', '', 2);
INSERT INTO public.primary_activities_master (id, name, hindi_name, local_name, sector_of_operation) VALUES (79, 'Bee Farming Cooperative', 'मधुमक्खी', '', 2);
INSERT INTO public.primary_activities_master (id, name, hindi_name, local_name, sector_of_operation) VALUES (80, 'Consumer Cooperative', 'उपभोक्ता', '', 2);
INSERT INTO public.primary_activities_master (id, name, hindi_name, local_name, sector_of_operation) VALUES (82, 'Marketing Cooperative Society', 'विपणन', '', 2);
INSERT INTO public.primary_activities_master (id, name, hindi_name, local_name, sector_of_operation) VALUES (84, 'Educational & Training Cooperatives', 'शिक्षा और प्रशिक्षण', '', 2);
INSERT INTO public.primary_activities_master (id, name, hindi_name, local_name, sector_of_operation) VALUES (90, 'Jute and Coir Cooperative', 'जूट और कोएर', '', 2);
INSERT INTO public.primary_activities_master (id, name, hindi_name, local_name, sector_of_operation) VALUES (96, 'Sericulture Cooperative', 'रेशम उत्पाद', '', 2);
INSERT INTO public.primary_activities_master (id, name, hindi_name, local_name, sector_of_operation) VALUES (98, 'Social Welfare & Cultural Cooperative', 'समाज कल्याण', '', 2);
INSERT INTO public.primary_activities_master (id, name, hindi_name, local_name, sector_of_operation) VALUES (99, 'Tourism Cooperative', 'पर्यटन', '', 2);
INSERT INTO public.primary_activities_master (id, name, hindi_name, local_name, sector_of_operation) VALUES (102, 'Tribal-SC/ST Cooperative', 'जनजातीय', '', 2);


-- Table: present_functional_status_master
CREATE TABLE IF NOT EXISTS public.present_functional_status_master (
    id integer PRIMARY KEY,
    name character varying(255),
    hindi_name character varying(255),
    local_name character varying(255)
);
TRUNCATE TABLE public.present_functional_status_master;
INSERT INTO public.present_functional_status_master (id, name, hindi_name, local_name) VALUES (1, 'Functional', 'कार्यात्मक', '');
INSERT INTO public.present_functional_status_master (id, name, hindi_name, local_name) VALUES (2, 'Under Liquidation', 'परिसमापन के तहत', '');
INSERT INTO public.present_functional_status_master (id, name, hindi_name, local_name) VALUES (3, 'Non-Functional / Dormant', 'अक्रियाशील/सुप्त', '');


-- Table: audit_types_master
CREATE TABLE IF NOT EXISTS public.audit_types_master (
    id integer PRIMARY KEY,
    name character varying(255),
    hindi_name character varying(255),
    local_name character varying(255)
);
TRUNCATE TABLE public.audit_types_master;
INSERT INTO public.audit_types_master (id, name, hindi_name, local_name) VALUES (1, 'A: Score more than 70', 'A: 70 से अधिक अंक', '');
INSERT INTO public.audit_types_master (id, name, hindi_name, local_name) VALUES (2, 'B: Score between 50 to 70', 'B: 50 से 70 के बीच स्कोर', '');
INSERT INTO public.audit_types_master (id, name, hindi_name, local_name) VALUES (3, 'C: Score between 35 and 50', 'C: 35 और 50 के बीच स्कोर', '');
INSERT INTO public.audit_types_master (id, name, hindi_name, local_name) VALUES (4, 'D: Score less than 35', 'D: 35 से कम स्कोर', '');
INSERT INTO public.audit_types_master (id, name, hindi_name, local_name) VALUES (5, 'Audit has not given any Score', 'ऑडिट ने कोई स्कोर नहीं दिया है', '');


