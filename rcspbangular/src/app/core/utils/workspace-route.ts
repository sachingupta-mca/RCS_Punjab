export const ADMIN_WORKSPACE_ROLES = new Set(['admin', 'systemadministratornic']);
export const NODAL_WORKSPACE_ROLES = new Set([
  'nodalofficer',
  'registrar',
  'deputyregistrar',
  'assistantregistrar',
  'jointregistrar',
  'chiefauditor',
  'srauditor',
  'auditinspector',
  'inspector',
  'accountofficer',
  'dealinghand',
  'returningofficer',
  'liquidator',
]);

export function resolveWorkspaceRoute(userType?: string | null): string {
  const normalized = userType?.toLowerCase() ?? '';
  if (ADMIN_WORKSPACE_ROLES.has(normalized)) {
    return '/admin/dashboard';
  }
  if (NODAL_WORKSPACE_ROLES.has(normalized)) {
    return '/nodal/dashboard';
  }
  return '/applicant/dashboard';
}
