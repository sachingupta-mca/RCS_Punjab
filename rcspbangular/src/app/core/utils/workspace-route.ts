import { UserProfile, UserPermission } from '../models/user.models';
import { hasSystemWideAccess, isStaffUser } from './user-access';

const DASHBOARD_ROUTE = '/dashboard';
const APPLICANT_PROFILE_ROUTE = '/dashboard/profile';
const APPLICANT_REGISTRATION_ROUTE = '/dashboard/registration/new';
const DEFAULT_WORKSPACE_ROUTE = DASHBOARD_ROUTE;

const PERMISSION_ROUTE_PRIORITY: Array<{
  matcher: (keys: Set<string>) => boolean;
  route: string;
}> = [
  {
    matcher: (keys) =>
      keys.has('view_all_users') ||
      keys.has('manage_users') ||
      keys.has('manage_user_role_mapping'),
    route: '/dashboard/user-management',
  },
  {
    matcher: (keys) =>
      keys.has('view_permissions') ||
      keys.has('manage_permissions') ||
      keys.has('workspace:super_admin_dashboard'),
    route: '/dashboard/role-permissions',
  },
  {
    matcher: (keys) =>
      keys.has('publicsocietyapply_society_registration') ||
      keys.has('registration:create') ||
      keys.has('registration:update') ||
      keys.has('registration:sign'), // need to change permsision here
    route: APPLICANT_PROFILE_ROUTE,
  },
  {
    matcher: (keys) =>
      keys.has('publicsocietyapply_society_registration') ||
      keys.has('registration:create') ||
      keys.has('registration:update') ||
      keys.has('registration:sign'),
    route: APPLICANT_REGISTRATION_ROUTE,
  },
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
        : permission?.permissionKey ?? permission?.id ?? '';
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
  const userTypeRoute = resolveRouteFromUserType(user);

  if (userTypeRoute) {
    return userTypeRoute;
  }

  return DEFAULT_WORKSPACE_ROUTE;
}

export function canAccessDashboard(
  subject?: UserProfile | string | null
): boolean {
  const user = typeof subject === 'string' || subject == null ? null : subject;
  if (!user) {
    return false;
  }

  if (hasSystemWideAccess(user)) {
    return true;
  }

  const permissionKeys = extractPermissionKeys(user.permissions);
  if (permissionKeys.size) {
    const hasDashboardPermission = PERMISSION_ROUTE_PRIORITY.some(
      ({ matcher, route }) =>
        route.includes('/dashboard') && matcher(permissionKeys)
    );
    if (hasDashboardPermission) {
      return true;
    }
  }

  if (resolveRouteFromUserType(user)) {
    return true;
  }

  if (isStaffUser(user.userType)) {
    return true;
  }

  return false;
}

function matchRouteFromPermissions(permissionKeys: Set<string>): string | null {
  if (!permissionKeys.size) {
    return null;
  }

  for (const candidate of PERMISSION_ROUTE_PRIORITY) {
    if (candidate.matcher(permissionKeys)) {
      return candidate.route;
    }
  }

  return null;
}

function resolveRouteFromUserType(user?: UserProfile | null): string | null {
  const normalized = user?.userType?.toLowerCase().trim() ?? '';
  if (!normalized) {
    return null;
  }

  return null;
}
