import { UserProfile, UserPermission } from '../models/user.models';
import { SystemRole } from '../models/role.models';

const GLOBAL_ROLE_SCOPES = ['admin', 'superadmin', 'nodal', 'internal'];

function normalize(value?: string | null): string {
  return value?.toLowerCase() ?? '';
}

function hasGlobalRole(roles?: SystemRole[] | null): boolean {
  if (!roles?.length) {
    return false;
  }
  return roles.some((role) => {
    const scope = normalize(role.scopeLevel);
    const category = normalize(role.category);
    const key = normalize(role.roleKey);
    return (
      GLOBAL_ROLE_SCOPES.includes(scope) ||
      GLOBAL_ROLE_SCOPES.includes(category) ||
      key.includes('admin') ||
      key.includes('nodal') ||
      key.includes('internal')
    );
  });
}

function hasGlobalPermission(permissions?: UserPermission[] | null): boolean {
  if (!permissions?.length) {
    return false;
  }
  return permissions.some((permission) => {
    const key =
      typeof permission === 'string'
        ? permission
        : permission?.permissionKey ?? permission?.id ?? '';
    if (!key) {
      return false;
    }
    const normalized = key.toLowerCase();
    return (
      normalized.includes('admin') ||
      normalized.includes('superadmin') ||
      normalized === 'workspace:admin_dashboard' ||
      normalized === 'workspace:super_admin_dashboard'
    );
  });
}

export function hasSystemWideAccess(user?: UserProfile | null): boolean {
  if (!user) {
    return false;
  }
  if (hasGlobalRole(user.roles)) {
    return true;
  }
  return hasGlobalPermission(user.permissions);
}

export function isStaffUser(userType?: string | null): boolean {
  if (!userType) {
    return false;
  }
  const normalized = userType.toLowerCase();
  return !['applicant', 'society'].includes(normalized);
}
