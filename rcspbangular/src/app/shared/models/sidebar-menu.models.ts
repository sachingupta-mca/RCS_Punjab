export interface SidebarMenuItem {
  label: string;
  description?: string;
  icon: string;
  accent?: string;
  href?: string;
  badge?: string;
  requiredPermissions?: string[];
}

export type SidebarSupportItem = SidebarMenuItem;
