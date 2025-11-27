import { UserProfile, UserPermission } from '../models/user.models';
import { hasSystemWideAccess, isStaffUser } from './user-access';

const SUPER_ADMIN_DASHBOARD_ROUTE = '/superadmin/dashboard';
const ADMIN_DASHBOARD_ROUTE = '/admin/dashboard';
const NODALOFFICER_DASHBOARD_ROUTE = '/nodalofficer/dashboard';
const REGISTRAR_DASHBOARD_ROUTE = 'registrar/dashboard';
const CHIEFAUDITOR_DASHBOARD_ROUTE = 'chiefauditor/dashboard';
const JOINTREGISTRAR_DASHBOARD_ROUTE = 'jointregistrar/dashboard';
const DEPUTY_REGISTRAR_DASHBOARD_ROUTE = '/deputyregistrar/dashboard';
const ASSISTANT_REGISTRAR_DASHBOARD_ROUTE = '/assistantregistrar/dashboard';
const SR_AUDITOR_DASHBOARD_ROUTE = '/srauditor/dashboard';
const AUDIT_INSPECTOR_DASHBOARD_ROUTE = '/auditinspector/dashboard';
const INSPECTOR_DASHBOARD_ROUTE = '/inspector/dashboard';
const ACCOUNT_OFFICER_DASHBOARD_ROUTE = '/accountofficer/dashboard';
const DEALING_HAND_DASHBOARD_ROUTE = '/dealinghand/dashboard';
const RETURNING_OFFICER_DASHBOARD_ROUTE = '/returningofficer/dashboard';
const LIQUIDATOR_DASHBOARD_ROUTE = '/liquidator/dashboard';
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
    matcher: (keys) => keys.has('workspace:registrar_user_dashboard'),
    route: REGISTRAR_DASHBOARD_ROUTE,
  },
  {
    matcher: (keys) => keys.has('workspace:chiefauditor_user_dashboard'),
    route: CHIEFAUDITOR_DASHBOARD_ROUTE,
  },
  {
    matcher: (keys) => keys.has('workspace:jointregistrar_user_dashboard'),
    route: JOINTREGISTRAR_DASHBOARD_ROUTE,
  },
  {
    matcher: (keys) => keys.has('workspace:deputyregistrar_user_dashboard'),
    route: DEPUTY_REGISTRAR_DASHBOARD_ROUTE,
  },
  {
    matcher: (keys) => keys.has('workspace:assistantregistrar_user_dashboard'),
    route: ASSISTANT_REGISTRAR_DASHBOARD_ROUTE,
  },
  {
    matcher: (keys) => keys.has('workspace:srauditor_user_dashboard'),
    route: SR_AUDITOR_DASHBOARD_ROUTE,
  },
  {
    matcher: (keys) => keys.has('workspace:auditinspector_user_dashboard'),
    route: AUDIT_INSPECTOR_DASHBOARD_ROUTE,
  },
  {
    matcher: (keys) => keys.has('workspace:inspector_user_dashboard'),
    route: INSPECTOR_DASHBOARD_ROUTE,
  },
  {
    matcher: (keys) => keys.has('workspace:AccountofficerUserDashboard'),
    route: ACCOUNT_OFFICER_DASHBOARD_ROUTE,
  },
  {
    matcher: (keys) => keys.has('workspace:DealingHandUserDashboard'),
    route: DEALING_HAND_DASHBOARD_ROUTE,
  },
  {
    matcher: (keys) => keys.has('workspace:returningofficer_user_dashboard'),
    route: RETURNING_OFFICER_DASHBOARD_ROUTE,
  },
  {
    matcher: (keys) => keys.has('workspace:liquidator_user_dashboard'),
    route: LIQUIDATOR_DASHBOARD_ROUTE,
  },
  {
    matcher: (keys) => keys.has('workspace:society_dashboard'),
    route: SOCIETIES_DASHBOARD_ROUTE,
  },
  {
    matcher: (keys) => keys.has('workspace:applicant_dashboard'),
    route: APPLICANT_DASHBOARD_ROUTE,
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
