import {
  ChangeDetectionStrategy,
  Component,
  Input,
  inject,
} from '@angular/core';
import { CommonModule } from '@angular/common';
import { SidebarMenuComponent } from '../sidebar-menu/sidebar-menu.component';
import {
  DashboardMenuItem,
  SidebarMenuItem,
  SidebarSupportItem,
} from '../../models/sidebar-menu.models';
import { UserPermission } from '../../../core/models/user.models';
import { SystemRole } from '../../../core/models/role.models';
import { RolePermissionsService } from '../../../core/services/role-permissions.service';
import { Permission } from '../../../core/models/permission.models';
import { SelectedUserStateService } from '../../../core/services/selected-user-state.service';
import { AuthService } from '../../../core/services/auth.service';
import { UserRolesService } from '../../../core/services/user-roles.service';

// make the dynamic dashboard menu items from check the user role and assign the dashboard menu items accordingly
let DASHBOARD_MENU_ITEMS: DashboardMenuItem[] = [
  {
    label: 'Super Admin Dashboard',
    description: 'Overview of all activity',
    icon: 'space_dashboard',
    accent: 'bg-sky-500/20 text-sky-100',
    requiredPermissions: ['workspace:super_admin_dashboard'],
    href: '/superadmin/dashboard',
    isVisible: false,
  },
  {
    label: 'Admin Dashboard NIC',
    description: 'Overview of all activity',
    icon: 'space_dashboard',
    accent: 'bg-sky-500/20 text-sky-100',
    requiredPermissions: ['workspace:admin_dashboard'],
    href: '/admin-nic/dashboard',
    isVisible: false,
  },
  {
    label: 'Nodal Officer Dashboard NIC',
    description: 'Overview of all activity',
    icon: 'space_dashboard',
    accent: 'bg-sky-500/20 text-sky-100',
    requiredPermissions: ['workspace:nodalofficer_user_dashboard'],
    href: '/nodalofficer/dashboard',
    isVisible: false,
  },
  {
    label: 'SR Auditor Dashboard',
    description: 'Overview of all activity',
    icon: 'space_dashboard',
    accent: 'bg-sky-500/20 text-sky-100',
    requiredPermissions: ['Workspace:SRAuditorUserDashboard'],
    href: '/srauditor/dashboard',
    isVisible: false,
  },
  {
    label: 'Audit Inspector Dashboard',
    description: 'Overview of all activity',
    icon: 'space_dashboard',
    accent: 'bg-sky-500/20 text-sky-100',
    requiredPermissions: ['workspace:chiefauditor_user_dashboard'],
    href: '/auditinspector/dashboard',
    isVisible: false,
  },
  {
    label: 'Inspector Dashboard',
    description: 'Overview of all activity',
    icon: 'space_dashboard',
    accent: 'bg-sky-500/20 text-sky-100',
    requiredPermissions: ['Workspace:InspectorUserDashboard'],
    href: '/inspector/dashboard',
    isVisible: false,
  },
  {
    label: 'Account Officer Dashboard',
    description: 'Overview of all activity',
    icon: 'space_dashboard',
    accent: 'bg-sky-500/20 text-sky-100',
    requiredPermissions: ['Workspace:AccountofficerUserDashboard'],
    href: '/accountofficer/dashboard',
    isVisible: false,
  },
  {
    label: 'Dealing Hand Dashboard',
    description: 'Overview of all activity',
    icon: 'space_dashboard',
    accent: 'bg-sky-500/20 text-sky-100',
    requiredPermissions: ['Workspace:DealingHandUserDashboard'],
    href: '/dealinghand/dashboard',
    isVisible: false,
  },
  {
    label: 'System Administrator NIC Dashboard',
    description: 'Overview of all activity',
    icon: 'space_dashboard',
    accent: 'bg-sky-500/20 text-sky-100',
    requiredPermissions: ['Workspace:AdminDashboard'],
    href: '/systemadministratornic/dashboard',
    isVisible: false,
  },
  {
    label: 'Registrar Dashboard',
    description: 'Overview of all activity',
    icon: 'space_dashboard',
    accent: 'bg-sky-500/20 text-sky-100',
    requiredPermissions: ['workspace:registrar_user_dashboard'],
    href: '/registrar/dashboard',
    isVisible: false,
  },
  {
    label: 'Chief Auditor Dashboard',
    description: 'Overview of all activity',
    icon: 'space_dashboard',
    accent: 'bg-sky-500/20 text-sky-100',
    requiredPermissions: ['workspace:chiefauditor_user_dashboard'],
    href: '/chiefauditor/dashboard',
    isVisible: false,
  },
  {
    label: 'Joint Registrar Dashboard',
    description: 'Overview of all activity',
    icon: 'space_dashboard',
    accent: 'bg-sky-500/20 text-sky-100',
    requiredPermissions: ['workspace:jointregistrar_user_dashboard'],
    href: '/jointregistrar/dashboard',
    isVisible: false,
  },
  {
    label: 'Deputy Registrar Dashboard',
    description: 'Overview of all activity',
    icon: 'space_dashboard',
    accent: 'bg-sky-500/20 text-sky-100',
    requiredPermissions: ['workspace:deputyregistrar_user_dashboard'],
    href: '/deputyregistrar/dashboard',
    isVisible: false,
  },
  {
    label: 'Assistant Registrar Dashboard',
    description: 'Overview of all activity',
    icon: 'space_dashboard',
    accent: 'bg-sky-500/20 text-sky-100',
    requiredPermissions: ['workspace:assistantregistrar_user_dashboard'],
    href: '/assistantregistrar/dashboard',
    isVisible: false,
  },
  {
    label: 'Returning Officer Dashboard',
    description: 'Overview of all activity',
    icon: 'space_dashboard',
    accent: 'bg-sky-500/20 text-sky-100',
    requiredPermissions: ['workspace:returningofficer_user_dashboard'],
    href: '/returningofficer/dashboard',
    isVisible: false,
  },
  {
    label: 'Liquidator Dashboard',
    description: 'Overview of all activity',
    icon: 'space_dashboard',
    accent: 'bg-sky-500/20 text-sky-100',
    requiredPermissions: ['workspace:liquidator_user_dashboard'],
    href: '/liquidator/dashboard',
    isVisible: false,
  },
  {
    label: 'Admin Dashboard',
    description: 'Overview of all activity',
    icon: 'space_dashboard',
    accent: 'bg-sky-500/20 text-sky-100',
    requiredPermissions: ['workspace:admin_dashboard'],
    href: '/admin/dashboard',
    isVisible: false,
  },
  {
    label: 'Society User Dashboard',
    description: 'Overview of all activity',
    icon: 'space_dashboard',
    accent: 'bg-sky-500/20 text-sky-100',
    requiredPermissions: ['workspace:society_dashboard'],
    href: '/societyuser/dashboard',
    isVisible: false,
  },
  {
    label: 'Applicant Dashboard',
    description: 'Overview of all activity',
    icon: 'space_dashboard',
    accent: 'bg-sky-500/20 text-sky-100',
    requiredPermissions: ['workspace:applicant_dashboard'],
    href: '/applicant/dashboard',
    isVisible: false,
  },
];
let sidebarmenuitem: SidebarMenuItem[] = [
  {
    label: 'Registration',
    description: 'Application workflow',
    icon: 'app_registration',
    accent: 'bg-emerald-500/20 text-emerald-100',
    requiredPermissions: [
      'workspace:super_admin_dashboard',
      'workspace:nodalofficer_user_dashboard',
    ],
    href: '/applicant/registration/new',
    isVisible: false,
  },
  {
    label: 'Audit of Cooperative Societies',
    description: 'Schedule and manage audits',
    icon: 'gavel',
    accent: 'bg-cyan-500/20 text-cyan-100',
    requiredPermissions: [
      'workspace:super_admin_dashboard',
      'workspace:nodalofficer_user_dashboard',
    ],
    href: '/admin/audit-cooperative-societies',
    isVisible: false,
  },
  {
    label: 'Settlement of Disputes',
    description: 'Manage dispute resolutions',
    icon: 'balance',
    accent: 'bg-orange-500/20 text-orange-100',
    requiredPermissions: [
      'workspace:super_admin_dashboard',
      'workspace:nodalofficer_user_dashboard',
    ],
    href: '/admin/settlement-of-disputes',
    isVisible: false,
  },
  {
    label: 'Appeals',
    description: 'Handle appeal cases',
    icon: 'gavel',
    accent: 'bg-red-500/20 text-red-100',
    requiredPermissions: [
      'workspace:super_admin_dashboard',
      'workspace:nodalofficer_user_dashboard',
    ],
    href: '/admin/appeals',
    isVisible: false,
  },
  {
    label: 'Inspections',
    description: 'Department notices',
    icon: 'fact_check',
    accent: 'bg-indigo-500/20 text-indigo-100',
    requiredPermissions: [
      'workspace:super_admin_dashboard',
      'workspace:nodalofficer_user_dashboard',
    ],
    href: '/admin/appeals',
    isVisible: false,
  },
  {
    label: 'Elections',
    description: 'Manage cooperative elections',
    icon: 'how_to_vote',
    accent: 'bg-green-500/20 text-green-100',
    requiredPermissions: [
      'workspace:super_admin_dashboard',
      'workspace:nodalofficer_user_dashboard',
    ],
    href: '/admin/elections',
    isVisible: false,
  },
  {
    label: 'Complaints / Grievances',
    description: 'Raise & track issues',
    icon: 'support_agent',
    accent: 'bg-rose-500/20 text-rose-100',
    requiredPermissions: [
      'workspace:super_admin_dashboard',
      'workspace:nodalofficer_user_dashboard',
    ],
    href: '/admin/annual-return',
    isVisible: false,
  },
  {
    label: 'Annual Return',
    description: 'Review submitted returns',
    icon: 'assignment_turned_in',
    accent: 'bg-purple-500/20 text-purple-100',
    requiredPermissions: [
      'workspace:super_admin_dashboard',
      'workspace:nodalofficer_user_dashboard',
    ],
    href: '/admin/annual-return',
    isVisible: false,
  },
  {
    label: 'Amendment',
    description: 'Bye-law updates',
    icon: 'contract_edit',
    accent: 'bg-amber-500/20 text-amber-100',
    requiredPermissions: [
      'workspace:super_admin_dashboard',
      'workspace:nodalofficer_user_dashboard',
    ],
    href: '/admin/annual-return',
    isVisible: false,
  },
  {
    label: 'Liquidation',
    description: 'Closure requests',
    icon: 'science',
    accent: 'bg-fuchsia-500/20 text-fuchsia-100',
    requiredPermissions: [
      'workspace:super_admin_dashboard',
      'workspace:nodalofficer_user_dashboard',
    ],
    href: '/admin/annual-return',
    isVisible: false,
  },
  {
    label: 'Team Access',
    description: 'Manage linked users & roles',
    icon: 'groups',
    accent: 'bg-violet-500/20 text-violet-100',
    requiredPermissions: [
      'workspace:super_admin_dashboard',
      'workspace:nodalofficer_user_dashboard',
    ],
    href: '/applicant/users',
    isVisible: false,
  },
  {
    label: 'User Management',
    description: 'Admin directory & role mapping',
    icon: 'manage_accounts',
    accent: 'bg-rose-500/20 text-rose-100',
    href: '/admin/user-management',
    requiredPermissions: [
      'workspace:super_admin_dashboard',
      'workspace:nodalofficer_user_dashboard',
    ],
    isVisible: false,
  },
  {
    label: 'Role Permissions',
    description: 'Assign capabilities per role',
    icon: 'workspace_premium',
    accent: 'bg-amber-500/20 text-amber-100',
    requiredPermissions: [
      'workspace:super_admin_dashboard',
      'workspace:nodalofficer_user_dashboard',
    ],
    href: '/admin/role-permissions',
    isVisible: false,
  },
];
let sidebarSupport: SidebarSupportItem[] = [
  {
    label: 'Payments',
    description: 'Complete online payments',
    icon: 'credit_card',
    accent: 'bg-white/15',
    requiredPermissions: [
      'workspace:admin_dashboard',
      'workspace:super_admin_dashboard',
    ],
    isVisible: false,
  },
  {
    label: 'Profile',
    description: 'Manage applicant details',
    icon: 'account_circle',
    accent: 'bg-white/15',
    href: '/applicant/profile',
    requiredPermissions: [
      'workspace:admin_dashboard',
      'workspace:super_admin_dashboard',
    ],
    isVisible: false,
  },
  {
    label: 'User Access',
    description: 'Assign workspace roles',
    icon: 'workspace_premium',
    accent: 'bg-white/15',
    href: '/applicant/users/access',
    requiredPermissions: [
      'workspace:admin_dashboard',
      'workspace:super_admin_dashboard',
    ],
    isVisible: false,
  },
  {
    label: 'Help & FAQ',
    description: 'Guides and escalation',
    icon: 'contact_support',
    accent: 'bg-white/15',
    requiredPermissions: [
      'workspace:admin_dashboard',
      'workspace:super_admin_dashboard',
    ],
    isVisible: false,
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
  private readonly auth = inject(AuthService);
  constructor(
    // private authService: AuthService,
    private userRolesService: UserRolesService,
    selectedUserStateService: SelectedUserStateService,
    rolePermissionsService: RolePermissionsService
  ) {
    // i want here role id how i can get it with current login user check

    const currentUser = this.auth.currentUser;
    if (!currentUser) {
      console.log('No current user');
    } else {
      const currentRole = userRolesService.getRolesForUser(currentUser?.id);
      currentRole.subscribe((data: any) => {
        // console.log(data[0].id);
        rolePermissionsService
          .getPermissionsForRole(data[0].id)
          .subscribe((data: Permission[]) => {
            // this.dashboardnavItems = DASHBOARD_MENU_ITEMS.map((item) => {
            //   const hasPermission = data.some((p) =>
            //     item.requiredPermissions?.some(
            //       (rp) =>
            //         rp.toLowerCase().trim() ===
            //         p.permissionKey.toLowerCase().trim()
            //     )
            //   );

            //   return { ...item, isVisible: hasPermission };
            // });

            this.navItems = sidebarmenuitem.map((item) => {
              const hasPermission = data.some((p) =>
                item.requiredPermissions?.some(
                  (rp) =>
                    rp.toLowerCase().trim() ===
                    p.permissionKey.toLowerCase().trim()
                )
              );

              return { ...item, isVisible: hasPermission };
            });

            this.supportItems = sidebarSupport.map((item) => {
              const hasPermission = data.some((p) =>
                item.requiredPermissions?.some(
                  (rp) =>
                    rp.toLowerCase().trim() ===
                    p.permissionKey.toLowerCase().trim()
                )
              );

              return { ...item, isVisible: hasPermission };
            });
          });
      });
    }
  }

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
