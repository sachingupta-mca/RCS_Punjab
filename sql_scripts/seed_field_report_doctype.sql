-- This script ensures 'FIELD_REPORT' exists in the 'document_type' table.
-- Adjust field names if your schema differs (e.g. if you use valid_from instead of created_on).

INSERT INTO document_type (document_type_name, description, is_active, created_on)
SELECT 'FIELD_REPORT', 'Field Inspection Report by Inspector', TRUE, NOW()
WHERE NOT EXISTS (
    SELECT 1 FROM document_type WHERE document_type_name = 'FIELD_REPORT' OR document_type_name = 'Field Report'
);
