import { ChangeDetectionStrategy, Component, Input } from '@angular/core';
import { CommonModule } from '@angular/common';
import { SidebarMenuComponent } from '../sidebar-menu/sidebar-menu.component';
import {
  DashboardMenuItem,
  SidebarMenuItem,
  SidebarSupportItem,
} from '../../models/sidebar-menu.models';
import { UserPermission } from '../../../core/models/user.models';
import { SystemRole } from '../../../core/models/role.models';

// make the dynamic dashboard menu items from check the user role and assign the dashboard menu items accordingly
const DASHBOARD_MENU_ITEMS: DashboardMenuItem[] = [
  {
    label: 'Super Admin Dashboard',
    description: 'Overview of all activity',
    icon: 'space_dashboard',
    accent: 'bg-sky-500/20 text-sky-100',
    // requiredPermissions: ['ui_view_super_admin_dashboard'],
    href: '/superadmin/dashboard',
  },
  {
    label: 'Admin Dashboard NIC',
    description: 'Overview of all activity',
    icon: 'space_dashboard',
    accent: 'bg-sky-500/20 text-sky-100',
    requiredPermissions: ['ui_view_admin_dashboard'],
    href: '/admin-nic/dashboard',
  },
  {
    label: 'Nodal Officer Dashboard NIC',
    description: 'Overview of all activity',
    icon: 'space_dashboard',
    accent: 'bg-sky-500/20 text-sky-100',
    requiredPermissions: ['ui_view_nodalofficer_user_dashboard'],
    href: '/nodalofficer/dashboard',
  },
  {
    label: 'SR Auditor Dashboard',
    description: 'Overview of all activity',
    icon: 'space_dashboard',
    accent: 'bg-sky-500/20 text-sky-100',
    requiredPermissions: ['ui_view_srauditor_user_dashboard'],
    href: '/srauditor/dashboard',
  },
  {
    label: 'Audit Inspector Dashboard',
    description: 'Overview of all activity',
    icon: 'space_dashboard',
    accent: 'bg-sky-500/20 text-sky-100',
    requiredPermissions: ['ui_view_auditinspector_user_dashboard'],
    href: '/auditinspector/dashboard',
  },
  {
    label: 'Inspector Dashboard',
    description: 'Overview of all activity',
    icon: 'space_dashboard',
    accent: 'bg-sky-500/20 text-sky-100',
    requiredPermissions: ['ui_view_inspector_user_dashboard'],
    href: '/inspector/dashboard',
  },
  {
    label: 'Account Officer Dashboard',
    description: 'Overview of all activity',
    icon: 'space_dashboard',
    accent: 'bg-sky-500/20 text-sky-100',
    requiredPermissions: ['ui_view_accountofficer_user_dashboard'],
    href: '/accountofficer/dashboard',
  },
  {
    label: 'Dealing Hand Dashboard',
    description: 'Overview of all activity',
    icon: 'space_dashboard',
    accent: 'bg-sky-500/20 text-sky-100',
    requiredPermissions: ['ui_view_dealinghand_user_dashboard'],
    href: '/dealinghand/dashboard',
  },
  {
    label: 'System Administrator NIC Dashboard',
    description: 'Overview of all activity',
    icon: 'space_dashboard',
    accent: 'bg-sky-500/20 text-sky-100',
    requiredPermissions: ['ui_view_systemadministrator_user_dashboard'],
    href: '/systemadministratornic/dashboard',
  },
  {
    label: 'Registrar Dashboard',
    description: 'Overview of all activity',
    icon: 'space_dashboard',
    accent: 'bg-sky-500/20 text-sky-100',
    requiredPermissions: ['ui_view_registrar_user_dashboard'],
    href: '/registrar/dashboard',
  },
  {
    label: 'Chief Auditor Dashboard',
    description: 'Overview of all activity',
    icon: 'space_dashboard',
    accent: 'bg-sky-500/20 text-sky-100',
    requiredPermissions: ['ui_view_chiefauditor_user_dashboard'],
    href: '/chiefauditor/dashboard',
  },
  {
    label: 'Joint Registrar Dashboard',
    description: 'Overview of all activity',
    icon: 'space_dashboard',
    accent: 'bg-sky-500/20 text-sky-100',
    requiredPermissions: ['ui_view_jointregistrar_user_dashboard'],
    href: '/jointregistrar/dashboard',
  },
  {
    label: 'Deputy Registrar Dashboard',
    description: 'Overview of all activity',
    icon: 'space_dashboard',
    accent: 'bg-sky-500/20 text-sky-100',
    requiredPermissions: ['ui_view_deputyregistrar_user_dashboard'],
    href: '/deputyregistrar/dashboard',
  },
  {
    label: 'Assistant Registrar Dashboard',
    description: 'Overview of all activity',
    icon: 'space_dashboard',
    accent: 'bg-sky-500/20 text-sky-100',
    requiredPermissions: ['ui_view_assistantregistrar_user_dashboard'],
    href: '/assistantregistrar/dashboard',
  },
  {
    label: 'Returning Officer Dashboard',
    description: 'Overview of all activity',
    icon: 'space_dashboard',
    accent: 'bg-sky-500/20 text-sky-100',
    requiredPermissions: ['ui_view_returningofficer_user_dashboard'],
    href: '/returningofficer/dashboard',
  },
  {
    label: 'Liquidator Dashboard',
    description: 'Overview of all activity',
    icon: 'space_dashboard',
    accent: 'bg-sky-500/20 text-sky-100',
    requiredPermissions: ['ui_view_liquidator_user_dashboard'],
    href: '/liquidator/dashboard',
  },
  {
    label: 'Admin Dashboard',
    description: 'Overview of all activity',
    icon: 'space_dashboard',
    accent: 'bg-sky-500/20 text-sky-100',
    requiredPermissions: ['ui_view_admin_dashboard'],
    href: '/admin/dashboard',
  },
  {
    label: 'Society User Dashboard',
    description: 'Overview of all activity',
    icon: 'space_dashboard',
    accent: 'bg-sky-500/20 text-sky-100',
    requiredPermissions: ['ui_view_society_dashboard'],
    href: '/societyuser/dashboard',
  },
  {
    label: 'Applicant Dashboard',
    description: 'Overview of all activity',
    icon: 'space_dashboard',
    accent: 'bg-sky-500/20 text-sky-100',
    requiredPermissions: ['ui_view_society_dashboard'],
    href: '/applicant/dashboard',
  },
];
const sidebarmenuitem: SidebarMenuItem[] = [
  {
    label: 'Registration',
    description: 'Application workflow',
    icon: 'app_registration',
    accent: 'bg-emerald-500/20 text-emerald-100',
    href: '/applicant/registration/new',
  },
  {
    label: 'Audit of Cooperative Societies',
    description: 'Schedule and manage audits',
    icon: 'gavel',
    accent: 'bg-cyan-500/20 text-cyan-100',
    href: '/admin/audit-cooperative-societies',
  },
  {
    label: 'Settlement of Disputes',
    description: 'Manage dispute resolutions',
    icon: 'balance',
    accent: 'bg-orange-500/20 text-orange-100',
    href: '/admin/settlement-of-disputes',
  },
  {
    label: 'Appeals',
    description: 'Handle appeal cases',
    icon: 'gavel',
    accent: 'bg-red-500/20 text-red-100',
    href: '/admin/appeals',
  },
  {
    label: 'Inspections',
    description: 'Department notices',
    icon: 'fact_check',
    accent: 'bg-indigo-500/20 text-indigo-100',
  },
  {
    label: 'Elections',
    description: 'Manage cooperative elections',
    icon: 'how_to_vote',
    accent: 'bg-green-500/20 text-green-100',
    href: '/admin/elections',
  },
  {
    label: 'Complaints / Grievances',
    description: 'Raise & track issues',
    icon: 'support_agent',
    accent: 'bg-rose-500/20 text-rose-100',
  },
  {
    label: 'Annual Return',
    description: 'Review submitted returns',
    icon: 'assignment_turned_in',
    accent: 'bg-purple-500/20 text-purple-100',
    href: '/admin/annual-return',
  },
  {
    label: 'Amendment',
    description: 'Bye-law updates',
    icon: 'contract_edit',
    accent: 'bg-amber-500/20 text-amber-100',
  },
  {
    label: 'Liquidation',
    description: 'Closure requests',
    icon: 'science',
    accent: 'bg-fuchsia-500/20 text-fuchsia-100',
  },
  {
    label: 'Team Access',
    description: 'Manage linked users & roles',
    icon: 'groups',
    accent: 'bg-violet-500/20 text-violet-100',
    href: '/applicant/users',
  },
  {
    label: 'User Management',
    description: 'Admin directory & role mapping',
    icon: 'manage_accounts',
    accent: 'bg-rose-500/20 text-rose-100',
    href: '/admin/user-management',
  },
  {
    label: 'Role Permissions',
    description: 'Assign capabilities per role',
    icon: 'workspace_premium',
    accent: 'bg-amber-500/20 text-amber-100',
    href: '/admin/role-permissions',
  },
];
const sidebarSupport: SidebarSupportItem[] = [
  {
    label: 'Payments',
    description: 'Complete online payments',
    icon: 'credit_card',
    accent: 'bg-white/15',
  },
  {
    label: 'Profile',
    description: 'Manage applicant details',
    icon: 'account_circle',
    accent: 'bg-white/15',
    href: '/applicant/profile',
  },
  {
    label: 'User Access',
    description: 'Assign workspace roles',
    icon: 'workspace_premium',
    accent: 'bg-white/15',
    href: '/applicant/users/access',
  },
  {
    label: 'Help & FAQ',
    description: 'Guides and escalation',
    icon: 'contact_support',
    accent: 'bg-white/15',
  },
];

@Component({
  selector: 'app-portal-sidebar',
  standalone: true,
  imports: [CommonModule, SidebarMenuComponent],
  templateUrl: './portal-sidebar.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class PortalSidebarComponent {
  @Input() headerLabel = 'Punjab e-RCS Portal';
  @Input() headerTitle = 'e-RCS Portal';
  @Input() headerSubtitle = 'Dept. of Cooperation, Punjab';
  @Input() roles: SystemRole[] | string[] | null = null;
  @Input() dashboardnavItems: DashboardMenuItem[] = DASHBOARD_MENU_ITEMS;
  @Input() navItems: SidebarMenuItem[] = sidebarmenuitem;
  @Input() supportItems: SidebarSupportItem[] = sidebarSupport;
  @Input() activeNav: string | null = null;
  @Input() activeSupport: string | null = null;
  @Input() permissions: UserPermission[] | null = null;
  @Input() showActiveBadge = false;

  get effectivePermissions(): UserPermission[] | null {
    const roleKeys =
      this.roles?.map((role) =>
        typeof role === 'string' ? role : role.roleKey ?? role.roleName ?? ''
      ) ?? [];
    if (!this.permissions?.length && !roleKeys.length) {
      return null;
    }
    return [...(this.permissions ?? []), ...roleKeys.filter(Boolean)];
  }
}
