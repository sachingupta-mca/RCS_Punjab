export interface LoginSession {
  id: string;
  userId: string;
  target: string;
  ipAddress?: string | null;
  jwtToken?: string | null;
  loginTime: string;
  logoutTime?: string | null;
  isActive: boolean;
  loginAttemptCount: number;
  lastAttemptTime?: string | null;
  createdAt: string;
}
