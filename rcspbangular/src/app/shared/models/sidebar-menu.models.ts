export interface SidebarMenuItem {
  label: string;
  description?: string;
  icon: string;
  accent?: string;
  href?: string;
  badge?: string;
  requiredPermissions?: string[];
  children?: SidebarMenuItem[];
  group?: string;
  isVisible?: boolean;
}

export type SidebarSupportItem = SidebarMenuItem;
export type DashboardMenuItem = SidebarMenuItem;
