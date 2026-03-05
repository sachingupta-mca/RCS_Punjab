-- ================================================
-- Court Level Permissions Setup for Dispute Monitoring
-- ================================================
-- This script creates the court-level access permissions
-- for the Dispute Case Monitoring system
-- ================================================

-- Step 1: Insert the three court-level permissions
INSERT INTO permissions (permission_id, permission_key, permission_name, description, created_at)
VALUES 
    (gen_random_uuid(), 'dispute:access:court_ar', 'Dispute Access - AR Court', 'Access to view and manage dispute cases at Assistant Registrar (AR) court level', NOW()),
    (gen_random_uuid(), 'dispute:access:court_jr', 'Dispute Access - JR Court', 'Access to view and manage dispute cases at Joint Registrar (JR) court level', NOW()),
    (gen_random_uuid(), 'dispute:access:court_dr', 'Dispute Access - DR Court', 'Access to view and manage dispute cases at Deputy Registrar (DR) court level', NOW())
ON CONFLICT (permission_key) DO NOTHING;

-- Step 2: Verify the permissions were created
SELECT permission_id, permission_key, permission_name 
FROM permissions 
WHERE permission_key IN ('dispute:access:court_ar', 'dispute:access:court_jr', 'dispute:access:court_dr')
ORDER BY permission_key;

-- ================================================
-- Example: Assign permissions to roles
-- ================================================

-- Find role IDs (replace with actual role names from your system)
-- Example for AR level users (view only AR level cases)
-- INSERT INTO role_permissions (role_id, permission_id, created_at)
-- SELECT r.role_id, p.permission_id, NOW()
-- FROM roles r
-- CROSS JOIN permissions p
-- WHERE r.role_name = 'Assistant Registrar'
--   AND p.permission_key = 'dispute:access:court_ar';

-- Example for JR level users (view AR + JR level cases)
-- INSERT INTO role_permissions (role_id, permission_id, created_at)
-- SELECT r.role_id, p.permission_id, NOW()
-- FROM roles r
-- CROSS JOIN permissions p
-- WHERE r.role_name = 'Joint Registrar'
--   AND p.permission_key IN ('dispute:access:court_ar', 'dispute:access:court_jr');

-- Example for DR level users (view all: AR + JR + DR level cases)
-- INSERT INTO role_permissions (role_id, permission_id, created_at)
-- SELECT r.role_id, p.permission_id, NOW()
-- FROM roles r
-- CROSS JOIN permissions p
-- WHERE r.role_name = 'Deputy Registrar'
--   AND p.permission_key IN ('dispute:access:court_ar', 'dispute:access:court_jr', 'dispute:access:court_dr');

-- ================================================
-- Verification Query: Check user's court level
-- ================================================
-- Use this query to verify what court levels a user has access to:
/*
SELECT 
    u.user_id,
    u.email,
    r.role_name,
    p.permission_key,
    p.permission_name
FROM users u
JOIN user_roles ur ON ur.user_id = u.user_id
JOIN roles r ON r.role_id = ur.role_id
JOIN role_permissions rp ON rp.role_id = r.role_id
JOIN permissions p ON p.permission_id = rp.permission_id
WHERE u.user_id = 'YOUR_USER_ID_HERE'
  AND p.permission_key LIKE 'dispute:access:court%'
ORDER BY p.permission_key;
*/

-- ================================================
-- Notes:
-- ================================================
-- * AR users get: dispute:access:court_ar
-- * JR users get: dispute:access:court_ar + dispute:access:court_jr
-- * DR users get: dispute:access:court_ar + dispute:access:court_jr + dispute:access:court_dr
-- 
-- The hierarchy is enforced in the application code by checking
-- which court-level permissions the user has.
