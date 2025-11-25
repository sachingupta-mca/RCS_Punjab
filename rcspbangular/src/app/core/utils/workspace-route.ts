import { UserProfile, UserPermission } from '../models/user.models';
import { hasSystemWideAccess, isStaffUser } from './user-access';

const SUPER_ADMIN_DASHBOARD_ROUTE = '/superadmin/dashboard';
const ADMIN_DASHBOARD_ROUTE = '/admin/dashboard';
const NODALOFFICER_DASHBOARD_ROUTE = '/nodalofficer/dashboard';
const SOCIETIES_DASHBOARD_ROUTE = '/societies/dashboard';
const APPLICANT_DASHBOARD_ROUTE = '/applicant/dashboard';
const APPLICANT_PROFILE_ROUTE = '/applicant/profile';
const APPLICANT_REGISTRATION_ROUTE = '/applicant/registration/new';
const PUBLIC_DASHBOARD_ROUTE = SOCIETIES_DASHBOARD_ROUTE;
const DEFAULT_WORKSPACE_ROUTE = ADMIN_DASHBOARD_ROUTE;

const PERMISSION_ROUTE_PRIORITY: Array<{
  matcher: (keys: Set<string>) => boolean;
  route: string;
}> = [
  {
    matcher: (keys) => keys.has('workspace:super_admin_dashboard'),
    route: SUPER_ADMIN_DASHBOARD_ROUTE,
  },
  {
    matcher: (keys) => keys.has('workspace:admin_dashboard'),
    route: ADMIN_DASHBOARD_ROUTE,
  },
  {
    matcher: (keys) => keys.has('workspace:nodalofficer_user_dashboard'),
    route: NODALOFFICER_DASHBOARD_ROUTE,
  },
  {
    matcher: (keys) => keys.has('workspace:society_dashboard'),
    route: SOCIETIES_DASHBOARD_ROUTE,
  },
  {
    matcher: (keys) => keys.has('workspace:applicant_dashboard'),
    route: [PUBLIC_DASHBOARD_ROUTE, APPLICANT_PROFILE_ROUTE].join(','),
  },
  {
    matcher: (keys) =>
      keys.has('view_all_users') ||
      keys.has('manage_users') ||
      keys.has('manage_user_role_mapping'),
    route: '/admin/user-management',
  },
  {
    matcher: (keys) =>
      keys.has('view_permissions') ||
      keys.has('manage_permissions') ||
      keys.has('workspace:super_admin_dashboard'),
    route: '/admin/role-permissions',
  },
  {
    matcher: (keys) =>
      keys.has('apply_society_registration') || keys.has('registration_create'),
    route: APPLICANT_REGISTRATION_ROUTE,
  },
  {
    matcher: (keys) => keys.has('track_own_cases'),
    route: APPLICANT_DASHBOARD_ROUTE,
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

  const permissionRoute = matchRouteFromPermissions(permissionKeys);
  if (permissionRoute) {
    if (
      userTypeRoute === SOCIETIES_DASHBOARD_ROUTE &&
      permissionRoute !== SOCIETIES_DASHBOARD_ROUTE &&
      (permissionKeys.has('ui_view_society_dashboard') ||
        permissionKeys.has('ui_view_public_dashboard'))
    ) {
      return SOCIETIES_DASHBOARD_ROUTE;
    }
    return permissionRoute;
  }

  if (userTypeRoute) {
    return userTypeRoute;
  }

  if (hasSystemWideAccess(user)) {
    return ADMIN_DASHBOARD_ROUTE;
  }

  if (user) {
    if (isStaffUser(user.userType)) {
      return ADMIN_DASHBOARD_ROUTE;
    }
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

  if (normalized.includes('society')) {
    return SOCIETIES_DASHBOARD_ROUTE;
  }

  if (
    normalized.includes('applicant') ||
    normalized.includes('citizen') ||
    normalized.includes('grievance')
  ) {
    return APPLICANT_DASHBOARD_ROUTE;
  }

  return null;
}
