export interface StaffNavItem {
  label: string;
  description?: string;
  icon: string;
  accent?: string;
  href?: string;
  external?: boolean;
  badge?: string;
  disabled?: boolean;
}

export type StaffSupportItem = StaffNavItem;
