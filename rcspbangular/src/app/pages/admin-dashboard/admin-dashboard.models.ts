export type AdminStatus = 'success' | 'info' | 'warning';

export type AdminPriority = 'High' | 'Medium' | 'Low';

export type SecuritySeverity = 'Info' | 'Warning' | 'Alert';

export interface AdminStatCard {
  label: string;
  value: string;
  description: string;
  status: AdminStatus;
  icon: string;
}

export interface AdminActionItem {
  id: string;
  type: string;
  description: string;
  priority: AdminPriority;
  date: string;
  actionLabel: string;
  actionIcon: string;
}

export interface QuickActionCard {
  label: string;
  description: string;
  icon: string;
  href: string;
}

export interface ModuleAccessCard {
  title: string;
  description: string;
  icon: string;
  href: string;
  requiredPermissions?: string[];
}

export interface SecurityEvent {
  timestamp: string;
  message: string;
  severity: SecuritySeverity;
  detail: string;
}
