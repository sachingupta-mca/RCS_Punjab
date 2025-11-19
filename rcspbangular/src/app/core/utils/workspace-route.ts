import { UserProfile, UserPermission } from '../models/user.models';
import { SystemRole } from '../models/role.models';

type WorkspaceScopeRoute = {
  scope: string;
  route: string;
};
// fetch permission from logged in userid and check the assign role to userid form users_role tabel and fetch all the permssion with that role id from role_permission table

const DEFAULT_WORKSPACE_ROUTE = '/applicant/dashboard';

const DASHBOARD_PERMISSION_ROUTES: Record<string, string> = {
  ui_view_super_admin_dashboard: '/superadmin/dashboard',
  ui_view_admin_dashboard: '/admin/dashboard',
  ui_view_internal_user_dashboard: '/internal/dashboard',
  ui_view_society_dashboard: '/applicant/dashboard',
  ui_view_public_dashboard: '/',
};

const DASHBOARD_PERMISSION_PRIORITY = [
  'ui_view_super_admin_dashboard',
  'ui_view_admin_dashboard',
  'ui_view_internal_user_dashboard',
  'ui_view_society_dashboard',
  'ui_view_public_dashboard',
] as const;

const WORKSPACE_SCOPE_ROUTES: WorkspaceScopeRoute[] = [
  { scope: 'superadmin', route: '/superadmin/dashboard' },
  { scope: 'admin', route: '/admin/dashboard' },
  { scope: 'nodal', route: '/nodal/dashboard' },
  { scope: 'internal', route: '/internal/dashboard' },
  { scope: 'society', route: '/applicant/dashboard' },
  { scope: 'applicant', route: DEFAULT_WORKSPACE_ROUTE },
];

const WORKSPACE_SCOPE_PRIORITY = [
  'superadmin',
  'admin',
  'nodal',
  'internal',
  'society',
  'applicant',
];

function extractPermissionKeys(
  permissions?: UserPermission[] | null
): Set<string> {
  const keys = new Set<string>();
  if (!permissions?.length) {
    return keys;
  }
  for (const permission of permissions) {
    const key =
      typeof permission === 'string'
        ? permission
        : permission?.permissionKey ?? '';
    if (key) {
      keys.add(key.toLowerCase());
    }
  }
  return keys;
}

export function resolveWorkspaceRoute(
  subject?: UserProfile | string | null
): string {
  const user = typeof subject === 'string' || subject == null ? null : subject;
  const permissionKeys = extractPermissionKeys(user?.permissions);

  const permissionRoute = matchRouteFromPermissions(permissionKeys);
  if (permissionRoute) {
    return permissionRoute;
  }

  const roleBasedRoute = matchRouteFromRoles(user?.roles);
  if (roleBasedRoute) {
    return roleBasedRoute;
  }

  return DEFAULT_WORKSPACE_ROUTE;
}

function matchRouteFromPermissions(permissionKeys: Set<string>): string | null {
  if (!permissionKeys.size) {
    return null;
  }

  for (const permission of DASHBOARD_PERMISSION_PRIORITY) {
    if (permissionKeys.has(permission)) {
      return DASHBOARD_PERMISSION_ROUTES[permission];
    }
  }

  return null;
}

function matchRouteFromRoles(roles?: SystemRole[] | null): string | null {
  if (!roles?.length) {
    return null;
  }

  const scopes = new Set<string>();
  for (const role of roles) {
    appendNormalizedScope(scopes, role.scopeLevel);
    appendNormalizedScope(scopes, role.roleKey);
    appendNormalizedScope(scopes, role.category);
  }

  return pickWorkspaceRoute(Array.from(scopes));
}

function pickWorkspaceRoute(scopes: string[]): string | null {
  if (!scopes.length) {
    return null;
  }

  for (const priorityScope of WORKSPACE_SCOPE_PRIORITY) {
    const normalizedScope = normalize(priorityScope);
    if (scopes.includes(normalizedScope)) {
      return resolveRouteFromScope(normalizedScope);
    }
  }

  for (const scope of scopes) {
    const resolved = resolveRouteFromScope(scope);
    if (resolved) {
      return resolved;
    }
  }

  return null;
}

function appendNormalizedScope(
  target: Set<string>,
  value?: string | null
): void {
  const normalized = normalize(value);
  if (normalized) {
    target.add(normalized);
  }
}

function resolveRouteFromScope(scope: string): string | null {
  const normalizedScope = normalize(scope);
  if (!normalizedScope) {
    return null;
  }
  const matched = WORKSPACE_SCOPE_ROUTES.find(
    (entry) => normalize(entry.scope) === normalizedScope
  );
  if (matched) {
    return matched.route;
  }
  return `/${normalizedScope}/dashboard`;
}

function normalize(value?: string | null): string {
  return value?.toLowerCase().replace(/[^a-z]/g, '') ?? '';
}
