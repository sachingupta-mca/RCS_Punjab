-- SQL Script to Add Audit Module Permissions
-- Run this script in your PostgreSQL database to add all required permissions for the Audit module

-- 1. Add main audit module permission
INSERT INTO permissions (permission_name, description, created_at, updated_at) 
VALUES ('sidebar:audit_of_cooperative_societies', 'Access to Audit of Cooperative Societies module', NOW(), NOW())
ON CONFLICT (permission_name) DO NOTHING;

-- 2. Add audit submenu permissions
INSERT INTO permissions (permission_name, description, created_at, updated_at) VALUES
('sidebar:audit_calendar', 'Access to Audit Calendar', NOW(), NOW()),
('sidebar:audit_reports', 'Access to Audit Reports', NOW(), NOW()),
('sidebar:para_removal', 'Access to Para Removal workflow', NOW(), NOW()),
('sidebar:audit_fees', 'Access to Audit Fee Payment', NOW(), NOW()),
('sidebar:compliance_committees', 'Access to Compliance Committees', NOW(), NOW())
ON CONFLICT (permission_name) DO NOTHING;

-- 3. Assign permissions to a role (Example: Assigning to role_id = 1, adjust as needed)
-- You can repeat this for different roles like Inspector, Sr. Auditor, Audit Officer, etc.

-- For testing, assign all audit permissions to role_id 1 (usually SuperAdmin or similar)
INSERT INTO role_permissions (role_id, permission_id)
SELECT 1, id FROM permissions 
WHERE permission_name IN (
  'sidebar:audit_of_cooperative_societies',
  'sidebar:audit_calendar',
  'sidebar:audit_reports',
  'sidebar:para_removal',
  'sidebar:audit_fees',
  'sidebar:compliance_committees'
)
ON CONFLICT DO NOTHING;

-- 4. Assign specific permissions based on user roles
-- Example: Inspector role (adjust role_id as needed)
-- INSERT INTO role_permissions (role_id, permission_id)
-- SELECT 2, id FROM permissions WHERE permission_name = 'sidebar:audit_calendar'
-- ON CONFLICT DO NOTHING;

-- Example: Sr. Auditor role
-- INSERT INTO role_permissions (role_id, permission_id)
-- SELECT 3, id FROM permissions WHERE permission_name IN ('sidebar:audit_calendar', 'sidebar:audit_reports')
-- ON CONFLICT DO NOTHING;

-- 5. Verify permissions were added
SELECT p.permission_name, p.description, r.role_name
FROM permissions p
LEFT JOIN role_permissions rp ON p.id = rp.permission_id
LEFT JOIN roles r ON rp.role_id = r.id
WHERE p.permission_name LIKE 'sidebar:audit%'
ORDER BY p.permission_name;

-- Note: Replace role_id values (1, 2, 3 etc.) with actual role IDs from your roles table
-- To find your role IDs, run: SELECT id, role_name FROM roles;
