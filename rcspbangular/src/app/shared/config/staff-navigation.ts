import { StaffNavItem, StaffSupportItem } from '../models/staff-shell.models';

export const ADMIN_NAV_ITEMS: StaffNavItem[] = [
  {
    label: 'Dashboard',
    description: 'Command overview',
    icon: 'space_dashboard',
    accent: 'bg-sky-500/20 text-sky-50',
    href: '/admin/dashboard',
  },
  {
    label: 'User Management',
    description: 'Officers and society users',
    icon: 'groups',
    accent: 'bg-rose-500/20 text-rose-50',
    href: '/admin/user-management',
  },
  {
    label: 'Role Permissions',
    description: 'Assign capabilities per role',
    icon: 'workspace_premium',
    accent: 'bg-amber-500/20 text-amber-50',
    href: '/admin/role-permissions',
  },
  {
    label: 'Sessions & Audits',
    description: 'Proctor access activity',
    icon: 'history',
    accent: 'bg-indigo-500/20 text-indigo-50',
    href: '/admin/dashboard#audit',
  },
];

export const NODAL_NAV_ITEMS: StaffNavItem[] = [
  {
    label: 'Dashboard',
    description: 'Scope-wide insights',
    icon: 'analytics',
    accent: 'bg-sky-500/20 text-sky-50',
    href: '/nodal/dashboard',
  },
  {
    label: 'User Management',
    description: 'Manage field teams',
    icon: 'account_tree',
    accent: 'bg-emerald-500/20 text-emerald-50',
    href: '/nodal/user-management',
  },
  {
    label: 'Escalations',
    description: 'Track pending actions',
    icon: 'priority_high',
    accent: 'bg-amber-500/20 text-amber-50',
    href: '/nodal/dashboard#escalations',
  },
  {
    label: 'Reports',
    description: 'Download scope reports',
    icon: 'summarize',
    accent: 'bg-indigo-500/20 text-indigo-50',
  },
];

export const INTERNAL_NAV_ITEMS: StaffNavItem[] = [
  {
    label: 'Dashboard',
    description: 'Internal control room',
    icon: 'monitoring',
    accent: 'bg-emerald-500/20 text-emerald-50',
    href: '/internal/dashboard',
  },
  {
    label: 'Assignments',
    description: 'Inspections & audits',
    icon: 'playlist_add_check',
    accent: 'bg-sky-500/20 text-sky-50',
    href: '/internal/dashboard#assignments',
  },
  {
    label: 'Reports',
    description: 'Compliance digests',
    icon: 'summarize',
    accent: 'bg-indigo-500/20 text-indigo-50',
  },
  {
    label: 'Support',
    description: 'Reach nodal desks',
    icon: 'support_agent',
    accent: 'bg-rose-500/20 text-rose-50',
    href: '/nodal/user-management',
  },
];

export const STAFF_SUPPORT_ITEMS: StaffSupportItem[] = [
  {
    label: 'Active Sessions',
    description: 'Terminate stale logins',
    icon: 'devices',
    accent: 'bg-white/15',
  },
  {
    label: 'Audit Logs',
    description: 'View last 30 days',
    icon: 'assignment_turned_in',
    accent: 'bg-white/15',
  },
  {
    label: 'Helpdesk',
    description: 'Reach system control room',
    icon: 'support_agent',
    accent: 'bg-white/15',
    href: '#helpdesk',
  },
];
