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
  country: string;
  state: string;
  district?: string | null;
  tehsil?: string | null;
  circle?: string | null;
}
