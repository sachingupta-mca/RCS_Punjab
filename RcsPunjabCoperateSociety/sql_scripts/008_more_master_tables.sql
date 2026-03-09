-- Table: housing_society_types_master
CREATE TABLE IF NOT EXISTS public.housing_society_types_master (
    id integer PRIMARY KEY,
    name character varying(255),
    hindi_name character varying(255),
    local_name character varying(255)
);
TRUNCATE TABLE public.housing_society_types_master;
INSERT INTO public.housing_society_types_master (id, name, hindi_name, local_name) VALUES (1, 'House construction or House building societies', 'गृह निर्माण या गृह निर्माण समितियाँ', '');
INSERT INTO public.housing_society_types_master (id, name, hindi_name, local_name) VALUES (2, 'Group Housing Societies', 'समूह आवास समितियाँ', '');
INSERT INTO public.housing_society_types_master (id, name, hindi_name, local_name) VALUES (3, 'Tenant ownership housing societies', 'किरायेदार स्वामित्व हाउसिंग सोसायटी', '');
INSERT INTO public.housing_society_types_master (id, name, hindi_name, local_name) VALUES (4, 'Tenant co-partnership housing societies', 'किरायेदार सह-भागीदारी आवास समितियाँ', '');
INSERT INTO public.housing_society_types_master (id, name, hindi_name, local_name) VALUES (5, 'Housing mortgage societies', 'आवास बंधक समितियाँ', '');
INSERT INTO public.housing_society_types_master (id, name, hindi_name, local_name) VALUES (6, 'Housing Service Cooperative Societies', 'आवास सेवा सहकारी समितियाँ', '');
INSERT INTO public.housing_society_types_master (id, name, hindi_name, local_name) VALUES (7, 'Cooperative Housing Maintenance Societies', 'सहकारी आवास रखरखाव समितियाँ', '');
INSERT INTO public.housing_society_types_master (id, name, hindi_name, local_name) VALUES (8, 'Cooperative Housing Societies', 'सहकारी आवास समितियाँ', '');
INSERT INTO public.housing_society_types_master (id, name, hindi_name, local_name) VALUES (9, 'Cooperative Building Societies', 'सहकारी भवन समितियाँ', '');
INSERT INTO public.housing_society_types_master (id, name, hindi_name, local_name) VALUES (10, 'Cooperative House Building Societies', 'सहकारी गृह निर्माण समितियाँ', '');
INSERT INTO public.housing_society_types_master (id, name, hindi_name, local_name) VALUES (11, 'Cooperative Construction Societies', 'सहकारी निर्माण समितियाँ', '');
INSERT INTO public.housing_society_types_master (id, name, hindi_name, local_name) VALUES (12, 'Cooperative House site Societies', 'सहकारी हाउस साइट सोसायटी', '');
INSERT INTO public.housing_society_types_master (id, name, hindi_name, local_name) VALUES (13, 'Taluk Cooperative Housing Societies', 'तालुक सहकारी आवास समितियाँ', '');


-- Table: registration_authorities_master
CREATE TABLE IF NOT EXISTS public.registration_authorities_master (
    id integer PRIMARY KEY,
    name character varying(255),
    hindi_name character varying(255),
    local_name character varying(255),
    primary_activity_id integer
);
TRUNCATE TABLE public.registration_authorities_master;
INSERT INTO public.registration_authorities_master (id, name, hindi_name, local_name, primary_activity_id) VALUES (1, 'Registrar Cooperative Society', 'रजिस्ट्रार सहकारी समिति', '', 0);
INSERT INTO public.registration_authorities_master (id, name, hindi_name, local_name, primary_activity_id) VALUES (2, 'Director Dairy / Milk Commissioner', 'निदेशक डेयरी/दुग्ध आयुक्त', '', 9);
INSERT INTO public.registration_authorities_master (id, name, hindi_name, local_name, primary_activity_id) VALUES (4, 'Functional Registrar', 'कार्यात्मक रजिस्ट्रार', '', 0);
INSERT INTO public.registration_authorities_master (id, name, hindi_name, local_name, primary_activity_id) VALUES (6, 'Director / Commissioner Fisheries', 'निदेशक/आयुक्त मत्स्य पालन', '', 10);
INSERT INTO public.registration_authorities_master (id, name, hindi_name, local_name, primary_activity_id) VALUES (7, 'Housing Commissioner', 'आवास आयुक्त', '', 47);
INSERT INTO public.registration_authorities_master (id, name, hindi_name, local_name, primary_activity_id) VALUES (9, 'Processing/Industry Commissioner', 'प्रसंस्करण/उद्योग आयुक्त', '', 31);
INSERT INTO public.registration_authorities_master (id, name, hindi_name, local_name, primary_activity_id) VALUES (10, 'Transport Commissioner', 'परिवहन आयुक्त', '', 68);
INSERT INTO public.registration_authorities_master (id, name, hindi_name, local_name, primary_activity_id) VALUES (11, 'Handicraft Commissioner', 'हस्तशिल्प आयुक्त', '', 14);
INSERT INTO public.registration_authorities_master (id, name, hindi_name, local_name, primary_activity_id) VALUES (12, 'Educational Commissioner/Functional Registrar', 'शैक्षिक आयुक्त/कार्यात्मक रजिस्ट्रार', '', 84);
INSERT INTO public.registration_authorities_master (id, name, hindi_name, local_name, primary_activity_id) VALUES (13, 'Central Registrar Cooperative Society (CRCS)', 'केंद्रीय रजिस्ट्रार सहकारी समिति (सीआरसीएस)', '', 0);
INSERT INTO public.registration_authorities_master (id, name, hindi_name, local_name, primary_activity_id) VALUES (14, 'Jute & Coir Commissioner/Functional Registrar', 'जूट एवं कॉयर आयुक्त/कार्यात्मक रजिस्ट्रार', '', 90);
INSERT INTO public.registration_authorities_master (id, name, hindi_name, local_name, primary_activity_id) VALUES (15, 'Livestock & Poultry Director/Commissioner', 'पशुधन एवं कुक्कुट निदेशक/आयुक्त', '', 54);
INSERT INTO public.registration_authorities_master (id, name, hindi_name, local_name, primary_activity_id) VALUES (16, 'Sericulture Commissioner', 'रेशम उत्पादन आयुक्त', '', 96);
INSERT INTO public.registration_authorities_master (id, name, hindi_name, local_name, primary_activity_id) VALUES (17, 'Women Welfare Commissioner/Functional Registrar', 'महिला कल्याण आयुक्त/कार्यात्मक रजिस्ट्रार', '', 15);
INSERT INTO public.registration_authorities_master (id, name, hindi_name, local_name, primary_activity_id) VALUES (18, 'Director, Hand Looms/Funtional Registrar', 'निदेशक, हथकरघा/कार्यात्मक रजिस्ट्रार', '', 85);
INSERT INTO public.registration_authorities_master (id, name, hindi_name, local_name, primary_activity_id) VALUES (19, 'Bee Farming Commissioner', 'मधुमक्खी पालन आयुक्त', '', 79);
INSERT INTO public.registration_authorities_master (id, name, hindi_name, local_name, primary_activity_id) VALUES (20, 'Commissioner Cane & Sugar', 'आयुक्त गन्ना एवं चीनी', '', 77);
INSERT INTO public.registration_authorities_master (id, name, hindi_name, local_name, primary_activity_id) VALUES (21, 'Social Welfare & Cultural Commissioner/Functional Registrar', 'समाज कल्याण एवं सांस्कृतिक आयुक्त/कार्यात्मक रजिस्ट्रार', '', 98);
INSERT INTO public.registration_authorities_master (id, name, hindi_name, local_name, primary_activity_id) VALUES (22, 'Sugar Commissioner/Functional Registrar', 'चीनी आयुक्त/कार्यात्मक रजिस्ट्रार', '', 11);
INSERT INTO public.registration_authorities_master (id, name, hindi_name, local_name, primary_activity_id) VALUES (23, 'Director Horticulture', 'निदेशक बागवानी', '', 77);


-- Table: education_society_types_master
CREATE TABLE IF NOT EXISTS public.education_society_types_master (
    id integer PRIMARY KEY,
    name character varying(255),
    hindi_name character varying(255),
    local_name character varying(255)
);
TRUNCATE TABLE public.education_society_types_master;
INSERT INTO public.education_society_types_master (id, name, hindi_name, local_name) VALUES (1, 'Education Cooperative Society', 'शिक्षा सहकारी समिति', '');
INSERT INTO public.education_society_types_master (id, name, hindi_name, local_name) VALUES (2, 'Training Cooperative Society', 'प्रशिक्षण सहकारी समिति', '');
INSERT INTO public.education_society_types_master (id, name, hindi_name, local_name) VALUES (3, 'Both Training & Education', 'प्रशिक्षण और शिक्षा दोनों', '');


-- Table: designations_master
CREATE TABLE IF NOT EXISTS public.designations_master (
    id integer PRIMARY KEY,
    name character varying(255),
    hindi_name character varying(255),
    local_name character varying(255)
);
TRUNCATE TABLE public.designations_master;
INSERT INTO public.designations_master (id, name, hindi_name, local_name) VALUES (1, 'President', 'President', '');
INSERT INTO public.designations_master (id, name, hindi_name, local_name) VALUES (2, 'Chairperson', 'अध्यक्ष', '');
INSERT INTO public.designations_master (id, name, hindi_name, local_name) VALUES (3, 'Secretary', 'सचिव', '');
INSERT INTO public.designations_master (id, name, hindi_name, local_name) VALUES (4, 'Managing Director', 'प्रबंध निदेशक', '');
INSERT INTO public.designations_master (id, name, hindi_name, local_name) VALUES (5, 'Chief Executive Officer', 'मुख्य कार्यकारी अधिकारी', '');
INSERT INTO public.designations_master (id, name, hindi_name, local_name) VALUES (6, 'Other', 'अन्य', '');
INSERT INTO public.designations_master (id, name, hindi_name, local_name) VALUES (12, 'Director of board', 'बोर्ड के निदेशक', '');
INSERT INTO public.designations_master (id, name, hindi_name, local_name) VALUES (13, 'Member of board', 'बोर्ड के सदस्य', '');
INSERT INTO public.designations_master (id, name, hindi_name, local_name) VALUES (14, 'Liquidation officer', 'परिसमापन अधिकारी', '');
INSERT INTO public.designations_master (id, name, hindi_name, local_name) VALUES (15, 'Chief Promotor', 'मुख्य प्रवर्तक', '');


-- Table: labour_society_types_master
CREATE TABLE IF NOT EXISTS public.labour_society_types_master (
    id integer PRIMARY KEY,
    name character varying(255),
    hindi_name character varying(255),
    local_name character varying(255)
);
TRUNCATE TABLE public.labour_society_types_master;
INSERT INTO public.labour_society_types_master (id, name, hindi_name, local_name) VALUES (1, 'Labour Contract & Construction Cooperative Society', 'श्रम अनुबंध एवं निर्माण सहकारी समिति', '');
INSERT INTO public.labour_society_types_master (id, name, hindi_name, local_name) VALUES (2, 'Forest Labour Cooperative Society', 'वन श्रमिक सहकारी समिति', '');


-- Table: sector_operations_master
CREATE TABLE IF NOT EXISTS public.sector_operations_master (
    id integer PRIMARY KEY,
    name character varying(255),
    hindi_name character varying(255),
    local_name character varying(255)
);
TRUNCATE TABLE public.sector_operations_master;
INSERT INTO public.sector_operations_master (id, name, hindi_name, local_name) VALUES (1, 'Credit', 'श्रेय', '');
INSERT INTO public.sector_operations_master (id, name, hindi_name, local_name) VALUES (2, 'Non-Credit', 'गैर क्रेडिट', '');


-- Table: livestock_society_types_master
CREATE TABLE IF NOT EXISTS public.livestock_society_types_master (
    id integer PRIMARY KEY,
    name character varying(255),
    hindi_name character varying(255),
    local_name character varying(255)
);
TRUNCATE TABLE public.livestock_society_types_master;
INSERT INTO public.livestock_society_types_master (id, name, hindi_name, local_name) VALUES (1, 'Cattle(Buffalo/Cow/Oxen)', 'मवेशी (भैंस/गाय/बैल)', '');
INSERT INTO public.livestock_society_types_master (id, name, hindi_name, local_name) VALUES (2, 'Sheep/Goat', 'भेड़ बकरी', '');
INSERT INTO public.livestock_society_types_master (id, name, hindi_name, local_name) VALUES (3, 'Pig', 'सुअर', '');
INSERT INTO public.livestock_society_types_master (id, name, hindi_name, local_name) VALUES (4, 'Horse/Donkey/Mule', 'घोड़ा/गधा/खच्चर', '');
INSERT INTO public.livestock_society_types_master (id, name, hindi_name, local_name) VALUES (5, 'Camel', 'ऊंट', '');
INSERT INTO public.livestock_society_types_master (id, name, hindi_name, local_name) VALUES (6, 'Chicken', 'मुर्गा', '');
INSERT INTO public.livestock_society_types_master (id, name, hindi_name, local_name) VALUES (7, 'Duck', 'बत्तख', '');
INSERT INTO public.livestock_society_types_master (id, name, hindi_name, local_name) VALUES (8, 'Turkey', 'टर्की', '');
INSERT INTO public.livestock_society_types_master (id, name, hindi_name, local_name) VALUES (9, 'Geese', 'कुछ कलहंस', '');
INSERT INTO public.livestock_society_types_master (id, name, hindi_name, local_name) VALUES (10, 'Pigeon', 'कबूतर', '');
INSERT INTO public.livestock_society_types_master (id, name, hindi_name, local_name) VALUES (11, 'Other(please specify)', 'अन्य (कृपया निर्दिष्ट करें)', '');


-- Table: social_cultural_activities_master
CREATE TABLE IF NOT EXISTS public.social_cultural_activities_master (
    id integer PRIMARY KEY,
    name character varying(255),
    hindi_name character varying(255),
    local_name character varying(255)
);
TRUNCATE TABLE public.social_cultural_activities_master;
INSERT INTO public.social_cultural_activities_master (id, name, hindi_name, local_name) VALUES (1, 'Women Wefare', 'महिला कल्याण', '');
INSERT INTO public.social_cultural_activities_master (id, name, hindi_name, local_name) VALUES (2, 'Child Welfare', 'बाल कल्याण', '');
INSERT INTO public.social_cultural_activities_master (id, name, hindi_name, local_name) VALUES (3, 'Employee Welfare', 'कर्मचारी कल्याण', '');
INSERT INTO public.social_cultural_activities_master (id, name, hindi_name, local_name) VALUES (4, 'Health & Medical related', 'स्वास्थ्य एवं चिकित्सा संबंधी', '');
INSERT INTO public.social_cultural_activities_master (id, name, hindi_name, local_name) VALUES (5, 'Cremation related', 'दाह-संस्कार संबंधी', '');
INSERT INTO public.social_cultural_activities_master (id, name, hindi_name, local_name) VALUES (6, 'Drinking Water', 'पेय जल', '');
INSERT INTO public.social_cultural_activities_master (id, name, hindi_name, local_name) VALUES (7, 'Hygiene & Sanitation', 'स्वच्छता एवं सफ़ाई', '');
INSERT INTO public.social_cultural_activities_master (id, name, hindi_name, local_name) VALUES (8, 'Weaker Section Welfate(SC/ST)', 'कमजोर वर्ग कल्याण (एससी/एसटी)', '');
INSERT INTO public.social_cultural_activities_master (id, name, hindi_name, local_name) VALUES (9, 'Weldfare of specific section of society(Caste,Relegion etc.)', 'समाज के विशिष्ट वर्ग का कल्याण (जाति, धर्म आदि)', '');
INSERT INTO public.social_cultural_activities_master (id, name, hindi_name, local_name) VALUES (10, 'Minority Welfare', 'अल्पसंख्यक कल्याण', '');
INSERT INTO public.social_cultural_activities_master (id, name, hindi_name, local_name) VALUES (11, 'Cultural activities', 'सांस्कृति गतिविधियां', '');
INSERT INTO public.social_cultural_activities_master (id, name, hindi_name, local_name) VALUES (12, 'Educational activities', 'शैक्षणिक गतिविधियां', '');
INSERT INTO public.social_cultural_activities_master (id, name, hindi_name, local_name) VALUES (13, 'Animal & Bird Protection', 'पशु एवं पक्षी संरक्षण', '');
INSERT INTO public.social_cultural_activities_master (id, name, hindi_name, local_name) VALUES (14, 'Relegious activities', 'धार्मिक गतिविधियाँ', '');
INSERT INTO public.social_cultural_activities_master (id, name, hindi_name, local_name) VALUES (15, 'Other', 'अन्य', '');


