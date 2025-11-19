import { UserProfile, UserPermission } from '../models/user.models';
import { hasSystemWideAccess, isStaffUser } from './user-access';

const SUPER_ADMIN_DASHBOARD_ROUTE = '/superadmin/dashboard';
const ADMIN_DASHBOARD_ROUTE = '/admin/dashboard';
const INTERNAL_DASHBOARD_ROUTE = '/internal/dashboard';
const NODAL_DASHBOARD_ROUTE = '/nodal/dashboard';
const SOCIETIES_DASHBOARD_ROUTE = '/Societies/dashboard';
const APPLICANT_DASHBOARD_ROUTE = '/applicant/dashboard';
const APPLICANT_PROFILE_ROUTE = '/applicant/profile';
const APPLICANT_REGISTRATION_ROUTE = '/applicant/registration/new';
const PUBLIC_HOME_ROUTE = '/';
const DEFAULT_WORKSPACE_ROUTE = ADMIN_DASHBOARD_ROUTE;

const PERMISSION_ROUTE_PRIORITY: Array<{
  matcher: (keys: Set<string>) => boolean;
  route: string;
}> = [
  {
    matcher: (keys) => keys.has('workspace:admin'),
    route: ADMIN_DASHBOARD_ROUTE,
  },
  {
    matcher: (keys) => keys.has('workspace:nodal'),
    route: NODAL_DASHBOARD_ROUTE,
  },
  {
    matcher: (keys) => keys.has('workspace:internal'),
    route: INTERNAL_DASHBOARD_ROUTE,
  },
  {
    matcher: (keys) => keys.has('ui_view_super_admin_dashboard'),
    route: SUPER_ADMIN_DASHBOARD_ROUTE,
  },
  {
    matcher: (keys) => keys.has('ui_view_admin_dashboard'),
    route: ADMIN_DASHBOARD_ROUTE,
  },
  {
    matcher: (keys) => keys.has('ui_view_internal_user_dashboard'),
    route: INTERNAL_DASHBOARD_ROUTE,
  },
  {
    matcher: (keys) => keys.has('ui_view_society_dashboard'),
    route: SOCIETIES_DASHBOARD_ROUTE,
  },
  {
    matcher: (keys) => keys.has('ui_view_public_dashboard'),
    route: PUBLIC_HOME_ROUTE,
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
      keys.has('view_permissions') || keys.has('manage_permissions'),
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

  if (hasSystemWideAccess(user)) {
    return ADMIN_DASHBOARD_ROUTE;
  }

  if (user) {
    if (isStaffUser(user.userType)) {
      return ADMIN_DASHBOARD_ROUTE;
    }
    if (isApplicantUser(user)) {
      return APPLICANT_DASHBOARD_ROUTE;
    }
  }

  return DEFAULT_WORKSPACE_ROUTE;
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

function isApplicantUser(user?: UserProfile | null): boolean {
  const normalized = user?.userType?.toLowerCase() ?? '';
  if (!normalized) {
    return false;
  }
  return (
    normalized.includes('applicant') ||
    normalized.includes('society') ||
    normalized.includes('citizen') ||
    normalized.includes('grievance')
  );
}
