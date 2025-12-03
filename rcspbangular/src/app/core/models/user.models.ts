import { Permission } from './permission.models';
import { SystemRole } from './role.models';

export type UserPermission = string | Permission;

export interface UserProfile {
  id: string;
  name: string;
  email: string;
  mobile?: string | null;
  userType?: string | null;
  district?: string | null;
  tehsil?: string | null;
  circle?: string | null;
  locality?: string | null;
  city?: string | null;
  state: string;
  country: string;
  permissions?: UserPermission[] | null;
  roles?: SystemRole[] | null;
}

export interface UserUpdatePayload {
  name: string;
  district: string;
  tehsil: string;
  circle: string;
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
  userType?: string | null;
  isActive?: boolean | null;
  lastLogin?: string | null;
  roles?: string[] | null;
  country: string;
  state: string;
  district?: string | null;
  tehsil?: string | null;
  circle?: string | null;
}

export interface AdminUserUpdatePayload {
  name: string;
  userType: string | number;
  district: string | number;
  tehsil: string | number;
  circle: string | number;
}

export interface AdminPasswordResetPayload {
  password: string;
  confirmPassword: string;
}
