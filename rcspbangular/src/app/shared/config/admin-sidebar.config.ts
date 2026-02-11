import {
  SidebarMenuItem,
  SidebarSupportItem,
} from '../models/sidebar-menu.models';

export const ADMIN_SIDEBAR_ITEMS: SidebarMenuItem[] = [
  // Main
  {
    group: 'Main',
    label: 'Admin Dashboard',
    icon: 'space_dashboard',
    accent: 'bg-sky-500/20 text-sky-50',
    href: '/dashboard',
  },
  {
    group: 'Main',
    label: 'Inspector Dashboard',
    icon: 'space_dashboard',
    accent: 'bg-cyan-500/20 text-cyan-50',
    href: '/ins/dashboard',
  },
  {
    group: 'Main',
    label: 'AR Dashboard',
    icon: 'space_dashboard',
    accent: 'bg-amber-500/20 text-amber-50',
    href: '/ar/dashboard',
  },
  {
    group: 'Main',
    label: 'DR Dashboard',
    icon: 'space_dashboard',
    accent: 'bg-indigo-500/20 text-indigo-50',
    href: '/dr/dashboard',
  },
  {
    group: 'Main',
    label: 'JR Dashboard',
    icon: 'space_dashboard',
    accent: 'bg-emerald-500/20 text-emerald-50',
    href: '/jr/dashboard',
  },
  {
    group: 'Main',
    label: 'Audit Officer Dashboard',
    icon: 'space_dashboard',
    accent: 'bg-rose-500/20 text-rose-50',
    href: '/audo/dashboard',
  },
  {
    group: 'Main',
    label: 'Senior Auditor Dashboard',
    icon: 'space_dashboard',
    accent: 'bg-fuchsia-500/20 text-fuchsia-50',
    href: '/saud/dashboard',
  },
  {
    group: 'Main',
    label: 'Chief Auditor Dashboard',
    icon: 'space_dashboard',
    accent: 'bg-slate-500/20 text-slate-50',
    href: '/caud/dashboard',
  },

  // Modules
  {
    group: 'Modules',
    label: 'Analytics',
    icon: 'bar_chart',
    accent: 'bg-indigo-500/20 text-indigo-50',
    children: [
      {
        label: 'Dashboard Analytics',
        icon: 'stacked_line_chart',
        href: '/admin/analytics/dashboard-analytics',
      },
      {
        label: 'User Analytics',
        icon: 'pie_chart',
        href: '/admin/analytics/user-analytics',
      },
      {
        label: 'Application Trends',
        icon: 'trending_up',
        href: '/admin/analytics/application-trends',
      },
      {
        label: 'Revenue Reports',
        icon: 'payments',
        href: '/admin/analytics/revenue-reports',
      },
      {
        label: 'District Analysis',
        icon: 'map',
        href: '/admin/analytics/district-analysis',
      },
    ],
  },
  {
    group: 'Modules',
    label: 'Content',
    icon: 'library_books',
    accent: 'bg-slate-500/20 text-slate-50',
  },
  {
    group: 'Modules',
    label: 'Integrations',
    icon: 'extension',
    accent: 'bg-amber-500/20 text-amber-50',
  },
  {
    group: 'Modules',
    label: 'Workspace',
    icon: 'inbox',
    accent: 'bg-cyan-500/20 text-cyan-50',
  },
  {
    group: 'Modules',
    label: 'Submit Report',
    icon: 'post_add',
    accent: 'bg-emerald-500/20 text-emerald-50',
    href: '/ins/reports/new',
  },
  {
    group: 'Modules',
    label: 'My Reports',
    icon: 'description',
    accent: 'bg-emerald-500/20 text-emerald-50',
    href: '/ins/reports',
  },
  {
    group: 'Modules',
    label: 'Queries',
    icon: 'help_center',
    accent: 'bg-rose-500/20 text-rose-50',
  },
  {
    group: 'Modules',
    label: 'SLA Monitor',
    icon: 'alarm',
    accent: 'bg-indigo-500/20 text-indigo-50',
    href: '/ar/sla-monitor',
  },
  {
    group: 'Modules',
    label: 'Reports',
    icon: 'query_stats',
    accent: 'bg-indigo-500/20 text-indigo-50',
    href: '/ar/reports',
  },
  {
    group: 'Modules',
    label: 'Calendar/Hearings',
    icon: 'calendar_today',
    accent: 'bg-slate-500/20 text-slate-50',
    href: '/ar/calendar-visits',
  },
  {
    group: 'Modules',
    label: 'District Analytics',
    icon: 'bar_chart',
    accent: 'bg-cyan-500/20 text-cyan-50',
    href: '/dr/analytics',
  },
  {
    group: 'Modules',
    label: 'DR SLA Monitor',
    icon: 'alarm',
    accent: 'bg-cyan-500/20 text-cyan-50',
    href: '/dr/sla-monitor',
  },
  {
    group: 'Modules',
    label: 'Societies Master',
    icon: 'book',
    accent: 'bg-amber-500/20 text-amber-50',
    href: '/jr/societies',
  },
  {
    group: 'Modules',
    label: 'Certificates Queue',
    icon: 'description',
    accent: 'bg-emerald-500/20 text-emerald-50',
    href: '/jr/certificates',
  },
  {
    group: 'Modules',
    label: 'Calendar/Visits',
    icon: 'calendar_month',
    accent: 'bg-emerald-500/20 text-emerald-50',
    href: '/jr/calendar-visits',
  },
  {
    group: 'Modules',
    label: 'Audit Submit Report',
    icon: 'post_add',
    accent: 'bg-rose-500/20 text-rose-50',
    href: '/audo/reports/new',
  },
  {
    group: 'Modules',
    label: 'Audit Reports',
    icon: 'description',
    accent: 'bg-rose-500/20 text-rose-50',
    href: '/audo/reports',
  },
  {
    group: 'Modules',
    label: 'Para Management',
    icon: 'list_alt',
    accent: 'bg-rose-500/20 text-rose-50',
    href: '/audo/paras',
  },

  // Audit Management Module
  {
    group: 'Modules',
    label: 'Audit Management',
    icon: 'fact_check',
    accent: 'bg-purple-500/20 text-purple-50',
    children: [
      {
        label: 'Audit Calendar',
        icon: 'calendar_month',
        href: '/dashboard/audit/calendar',
      },
      {
        label: 'Audit Reports',
        icon: 'description',
        href: '/dashboard/audit/reports',
      },
      {
        label: 'Para Removal',
        icon: 'rule',
        href: '/dashboard/audit/paras',
      },
      {
        label: 'Fee Payment',
        icon: 'payments',
        href: '/dashboard/audit/fees',
      },
      {
        label: 'Compliance Committees',
        icon: 'groups',
        href: '/dashboard/audit/committees',
      },
    ],
  },
  {
    group: 'Modules',
    label: 'Work Centre',
    icon: 'work',
    accent: 'bg-sky-500/20 text-sky-50',
    children: [
      {
        label: 'Application Workflow',
        icon: 'assignment_turned_in',
        href: '/dashboard/approvals',
      },
      {
        label: 'Calendar Workflow',
        icon: 'calendar_month',
        href: '/dashboard/audit/calendar/workflow',
      },
      {
        label: 'Audit Workflow',
        icon: 'verified',
        href: '/dashboard/audit/reports/verification',
      },
      {
        label: 'Inspection Workflow',
        icon: 'fact_check',
      },
      {
        label: 'Dispute Monitoring',
        icon: 'balance',
        href: '/dashboard/dispute-monitoring',
      },
    ],
  },

  // Management
  {
    group: 'Management',
    label: 'User Management',
    icon: 'groups',
    accent: 'bg-rose-500/20 text-rose-50',
    href: '/dashboard/user-management',
  },
  {
    group: 'Management',
    label: 'Role Permissions',
    icon: 'workspace_premium',
    accent: 'bg-amber-500/20 text-amber-50',
    href: '/dashboard/role-permissions',
  },
  {
    group: 'Management',
    label: 'System Settings',
    icon: 'settings',
    accent: 'bg-slate-500/20 text-slate-50',
  },
  {
    group: 'Management',
    label: 'System Management',
    icon: 'dns',
    accent: 'bg-indigo-500/20 text-indigo-50',
  },
];

export const ADMIN_SUPPORT_ITEMS: SidebarSupportItem[] = [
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
