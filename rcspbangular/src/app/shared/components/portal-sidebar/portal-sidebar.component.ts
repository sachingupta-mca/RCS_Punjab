import {
  ChangeDetectorRef,
  ChangeDetectionStrategy,
  Component,
  DestroyRef,
  Input,
  OnInit,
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
import { AuthService } from '../../../core/services/auth.service';
import { UserRolesService } from '../../../core/services/user-roles.service';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { filter, of, switchMap } from 'rxjs';

// make the dynamic dashboard menu items from check the user role and assign the dashboard menu items accordingly
let DASHBOARD_MENU_ITEMS: DashboardMenuItem[] = [
  {
    label: 'Dashboard',
    description: 'Overview of all activity',
    icon: 'space_dashboard',
    accent: 'bg-sky-500/20 text-sky-100',
    requiredPermissions: ['workspace:dashboard'],
    href: '/dashboard',
    isVisible: false,
  },
];
let sidebarmenuitem: SidebarMenuItem[] = [
  {
    label: 'Registration',
    description: 'Application workflow',
    icon: 'app_registration',
    accent: 'bg-emerald-500/20 text-emerald-100',
    requiredPermissions: ['sidebar:registration'],
    isVisible: false,
    children: [
      {
        label: 'New Registration',
        description: 'Start a new application',
        icon: 'add_circle',
        requiredPermissions: ['registration:submit_application'],
        href: '/dashboard/registration/new',
        isVisible: false,
      },
      {
        label: 'My Applications',
        description: 'Track submitted registrations',
        icon: 'visibility',
        requiredPermissions: [
          'registration:view_by_id',
          'registration:view_by_applicant',
        ],
        href: '/dashboard/registrations',
        isVisible: false,
      },
    ],
  },
  {
    label: 'Audit of Cooperative Societies',
    description: 'Schedule and manage audits',
    icon: 'fact_check',
    accent: 'bg-purple-500/20 text-purple-100',
    requiredPermissions: ['sidebar:audit_of_cooperative_societies'],
    isVisible: false,
    children: [
      {
        label: 'Audit Calendar Management',
        description: 'Plan and schedule audits',
        icon: 'calendar_month',
        requiredPermissions: ['sidebar:audit_calendar'],
        href: '/dashboard/audit/calendar',
        isVisible: false,
      },
      {
        label: 'Audit Reports',
        description: 'View and manage audit reports',
        icon: 'description',
        requiredPermissions: ['sidebar:audit_reports'],
        href: '/dashboard/audit/reports',
        isVisible: false,
      },
      {
        label: 'Para Removal',
        description: 'Manage audit objections',
        icon: 'rule',
        requiredPermissions: ['sidebar:para_removal'],
        href: '/dashboard/audit/paras',
        isVisible: false,
      },
      {
        label: 'Fee Payment',
        description: 'Audit fee management',
        icon: 'payments',
        requiredPermissions: ['sidebar:audit_fees'],
        href: '/dashboard/audit/fees',
        isVisible: false,
      },
      {
        label: 'Compliance Committees',
        description: 'Committee management',
        icon: 'groups',
        requiredPermissions: ['sidebar:compliance_committees'],
        href: '/dashboard/audit/committees',
        isVisible: false,
      },
    ],
  },
  {
    label: 'Work Centre',
    description: 'Workflow approvals & reviews',
    icon: 'work',
    accent: 'bg-sky-500/20 text-sky-100',
    requiredPermissions: ['workscenter:view_all_modules_data'],
    isVisible: false,
    children: [
      {
        label: 'Application Workflow',
        description: 'Registration approvals',
        icon: 'assignment_turned_in',
        requiredPermissions: ['workscenter:view_all_modules_data'],
        href: '/dashboard/approvals',
        isVisible: false,
      },
      {
        label: 'Calendar Workflow',
        description: 'Audit calendar approvals',
        icon: 'calendar_month',
        requiredPermissions: ['sidebar:audit_calendar'],
        href: '/dashboard/audit/calendar/workflow',
        isVisible: false,
      },
      {
        label: 'Audit Workflow',
        description: 'Audit report verification',
        icon: 'verified',
        requiredPermissions: ['sidebar:audit_reports'],
        href: '/dashboard/audit/reports/verification',
        isVisible: false,
      },
      {
        label: 'Inspection Workflow',
        description: 'Coming soon',
        icon: 'fact_check',
        requiredPermissions: ['sidebar:inspections'],
        isVisible: false,
      },
      {
        label: 'Dispute Workflow',
        description: 'Coming soon',
        icon: 'balance',
        requiredPermissions: ['sidebar:settlement_of_disputes'],
        isVisible: false,
      },
    ],
  },
  {
    label: 'Settlement of Disputes',
    description: 'Manage dispute resolutions',
    icon: 'balance',
    accent: 'bg-orange-500/20 text-orange-100',
    requiredPermissions: ['sidebar:settlement_of_disputes'],
    href: '/admin/settlement-of-disputes',
    isVisible: false,
  },
  {
    label: 'Appeals',
    description: 'Handle appeal cases',
    icon: 'gavel',
    accent: 'bg-red-500/20 text-red-100',
    requiredPermissions: ['sidebar:appeals'],
    href: '/admin/appeals',
    isVisible: false,
  },
  {
    label: 'Inspections',
    description: 'Department notices',
    icon: 'fact_check',
    accent: 'bg-indigo-500/20 text-indigo-100',
    requiredPermissions: ['sidebar:inspections'],
    href: '/admin/appeals',
    isVisible: false,
  },
  {
    label: 'Elections',
    description: 'Manage cooperative elections',
    icon: 'how_to_vote',
    accent: 'bg-green-500/20 text-green-100',
    requiredPermissions: ['sidebar:elections'],
    href: '/admin/elections',
    isVisible: false,
  },
  {
    label: 'Complaints / Grievances',
    description: 'Raise & track issues',
    icon: 'support_agent',
    accent: 'bg-rose-500/20 text-rose-100',
    requiredPermissions: ['sidebar:complaints_grievances'],
    href: '/admin/annual-return',
    isVisible: false,
  },
  {
    label: 'Annual Return',
    description: 'Review submitted returns',
    icon: 'assignment_turned_in',
    accent: 'bg-purple-500/20 text-purple-100',
    requiredPermissions: ['sidebar:annual_return'],
    href: '/admin/annual-return',
    isVisible: false,
  },
  {
    label: 'Amendment',
    description: 'Bye-law updates',
    icon: 'contract_edit',
    accent: 'bg-amber-500/20 text-amber-100',
    requiredPermissions: ['sidebar:amendment'],
    href: '/admin/annual-return',
    isVisible: false,
  },
  {
    label: 'Liquidation',
    description: 'Closure requests',
    icon: 'science',
    accent: 'bg-fuchsia-500/20 text-fuchsia-100',
    requiredPermissions: ['sidebar:liquidation'],
    href: '/admin/annual-return',
    isVisible: false,
  },
];

let sidebarSupport: SidebarSupportItem[] = [
  {
    label: 'Team Access',
    description: 'Manage linked users & roles',
    icon: 'groups',
    accent: 'bg-violet-500/20 text-violet-100',
    requiredPermissions: ['sidebar:team_access'],
    href: '/dashboard/users',
    isVisible: false,
  },
  {
    label: 'User Management',
    description: 'Admin directory & role mapping',
    icon: 'manage_accounts',
    accent: 'bg-rose-500/20 text-rose-100',
    href: '/dashboard/user-management',
    requiredPermissions: ['sidebar:user_management'],
    isVisible: false,
  },
  {
    label: 'Role Permissions',
    description: 'Assign capabilities per role',
    icon: 'workspace_premium',
    accent: 'bg-amber-500/20 text-amber-100',
    requiredPermissions: [
      'sidebar:role_permissions',
      'workspace:super_admin_dashboard',
    ],
    href: '/dashboard/role-permissions',
    isVisible: false,
  },
  {
    label: 'Payments',
    description: 'Complete online payments',
    icon: 'credit_card',
    accent: 'bg-white/15',
    requiredPermissions: ['sidebar:payments'],
    isVisible: false,
  },
  {
    label: 'Profile',
    description: 'Manage applicant details',
    icon: 'account_circle',
    accent: 'bg-white/15',
    href: '/dashboard/profile',
    requiredPermissions: ['sidebar:profile'],
    isVisible: false,
  },
  {
    label: 'User Access',
    description: 'Assign workspace roles',
    icon: 'workspace_premium',
    accent: 'bg-white/15',
    href: '/dashboard/users/access',
    requiredPermissions: ['sidebar:user_access'],
    isVisible: false,
  },
  {
    label: 'Type of Society',
    description: 'Browse all society categories',
    icon: 'category',
    accent: 'bg-white/15',
    href: '/dashboard/type-of-society',
    requiredPermissions: ['sidebar:type_of_society'],
    isVisible: false,
  },
  {
    label: 'Applicable Acts',
    description: 'Manage act references',
    icon: 'gavel',
    accent: 'bg-white/15',
    href: '/dashboard/applicable-acts',
    requiredPermissions: ['sidebar:applicable_act'],
    isVisible: false,
  },
  {
    label: 'Locations',
    description: 'Manage districts & tehsils',
    icon: 'map',
    accent: 'bg-white/15',
    href: '/dashboard/locations',
    requiredPermissions: ['sidebar:location_directory'],
    isVisible: false,
  },
  {
    label: 'Help & FAQ',
    description: 'Guides and escalation',
    icon: 'contact_support',
    accent: 'bg-white/15',
    requiredPermissions: ['sidebar:help_and_faq'],
    isVisible: false,
  },
];

@Component({
  selector: 'app-portal-sidebar',
  standalone: true,
  imports: [CommonModule, SidebarMenuComponent],
  templateUrl: './portal-sidebar.component.html',
  styleUrl: './portal-sidebar.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class PortalSidebarComponent implements OnInit {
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
  private readonly userRolesService = inject(UserRolesService);
  private readonly rolePermissionsService = inject(RolePermissionsService);
  private readonly destroyRef = inject(DestroyRef);
  private readonly cdr = inject(ChangeDetectorRef);

  ngOnInit(): void {
    this.auth.currentUser$
      .pipe(
        filter((user): user is NonNullable<typeof user> => !!user),
        switchMap((user) =>
          this.userRolesService.getRolesForUser(user.id).pipe(
            switchMap((roles: any[]) => {
              const roleId = roles?.[0]?.id;
              if (!roleId) {
                return of<Permission[]>([]);
              }
              return this.rolePermissionsService.getPermissionsForRole(roleId);
            })
          )
        ),
        takeUntilDestroyed(this.destroyRef)
      )
      .subscribe((permissions: Permission[]) => {
        this.dashboardnavItems = this.applyVisibility(
          DASHBOARD_MENU_ITEMS,
          permissions
        );

        this.navItems = this.applyVisibility(sidebarmenuitem, permissions);

        this.supportItems = this.applyVisibility(sidebarSupport, permissions);

        this.cdr.markForCheck();
      });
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

  private applyVisibility(
    items: SidebarMenuItem[],
    permissions: Permission[]
  ): SidebarMenuItem[] {
    return items.map((item) => {
      const childItems = item.children
        ? this.applyVisibility(item.children, permissions)
        : undefined;
      const childVisible = childItems?.some((child) => !!child.isVisible);
      const hasPermission = permissions.some((p) =>
        item.requiredPermissions?.some(
          (rp) =>
            rp.toLowerCase().trim() === p.permissionKey.toLowerCase().trim()
        )
      );

      return {
        ...item,
        children: childItems,
        isVisible: hasPermission || childVisible,
      };
    });
  }
}
