import { Permission } from './permission.models';
import { SystemRole } from './role.models';

export type UserPermission = string | Permission;

export interface UserProfile {
  id: string;
  name: string;
  email: string;
  mobile?: string | null;
  district?: string | null;
  block?: string | null;
  locality?: string | null;
  city?: string | null;
  state: string;
  country: string;
  permissions?: UserPermission[] | null;
  roles?: SystemRole[] | null;
}

export interface UserUpdatePayload {
  name: string;
  district?: string;
  block?: string;
}

export interface UserUpdateResponse {
  message: string;
  usersResult: UserProfile;
}

export interface ManagedUserSummary {
  id: string;
  name: string;
  email: string;
  mobile?: string | null;
  isActive?: boolean | null;
  lastLogin?: string | null;
  roles?: string[] | null;
  country: string;
  state: string;
  district?: string | null;
  block?: string | null;
}

export interface AdminUserUpdatePayload {
  name: string;
}

export interface AdminPasswordResetPayload {
  password: string;
  confirmPassword: string;
}

export interface PagedResult<T> {
  items: T[];
  totalCount: number;
  page: number;
  pageSize: number;
}

export interface RegisterOfficerPayload {
  name: string;
  mobileNumber?: string;
  email?: string;
  password?: string;
  confirmPassword?: string;
  roleKey: string;
  stateCodes?: string;
  divisionCodes?: string;
  districtCodes?: string;
  blockCodes?: string;
  circleCodes?: string;
}
