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
    label: 'SIDEBAR_MENU.DASHBOARD',
    icon: 'space_dashboard',
    accent: 'bg-sky-500/20 text-sky-100',
    requiredPermissions: ['workspace:dashboard'],
    href: '/dashboard',
    isVisible: false,
  },
];
let sidebarmenuitem: SidebarMenuItem[] = [
  // {
  //   label: 'SIDEBAR_MENU.REGISTRATION',
  //   icon: 'app_registration',
  //   accent: 'bg-emerald-500/20 text-emerald-100',
  //   requiredPermissions: [
  //     'registration:view_by_id',
  //     'registration:view_by_applicant',
  //   ],
  //   isVisible: false,
  //   children: [
  //     {
  //       label: 'SIDEBAR_MENU.NEW_REGISTRATION',
  //       icon: 'add_circle',
  //       requiredPermissions: ['registration:submit_application'],
  //       href: '/dashboard/registration/new',
  //       isVisible: false,
  //     },
  //     {
  //       label: 'SIDEBAR_MENU.MY_APPLICATIONS',
  //       icon: 'visibility',
  //       requiredPermissions: [
  //         'registration:view_by_id',
  //         'registration:view_by_applicant',
  //       ],
  //       href: '/dashboard/registrations',
  //       isVisible: false,
  //     },
  //   ],
  // },
  // {
  //   label: 'SIDEBAR_MENU.AUDIT_COOPERATIVE',
  //   icon: 'fact_check',
  //   accent: 'bg-purple-500/20 text-purple-100',
  //   requiredPermissions: ['sidebar:audit_of_cooperative_societies'],
  //   isVisible: false,
  //   children: [
  //     {
  //       label: 'SIDEBAR_MENU.AUDIT_CALENDAR',
  //       icon: 'calendar_month',
  //       requiredPermissions: ['sidebar:audit_calendar'],
  //       href: '/dashboard/audit/calendar',
  //       isVisible: false,
  //     },
  //     {
  //       label: 'SIDEBAR_MENU.AUDIT_REPORTS',
  //       icon: 'description',
  //       requiredPermissions: ['sidebar:audit_reports'],
  //       href: '/dashboard/audit/reports',
  //       isVisible: false,
  //     },
  //     {
  //       label: 'SIDEBAR_MENU.AUDIT_COMPLIANCE_MEETINGS',
  //       icon: 'groups',
  //       href: '/dashboard/audit-compliance-meeting',
  //       requiredPermissions: ['sidebar:para_removal'],
  //       isVisible: false,
  //     },
  //     {
  //       label: 'SIDEBAR_MENU.PARA_REMOVAL',
  //       icon: 'rule',
  //       requiredPermissions: ['sidebar:para_removal'],
  //       href: '/dashboard/audit/paras',
  //       isVisible: false,
  //     },
  //     {
  //       label: 'SIDEBAR_MENU.FEE_PAYMENT',
  //       icon: 'payments',
  //       requiredPermissions: ['sidebar:audit_fees'],
  //       href: '/dashboard/audit/fees',
  //       isVisible: false,
  //     },
  //     {
  //       label: 'SIDEBAR_MENU.COMPLIANCE_COMMITTEES',
  //       icon: 'groups',
  //       requiredPermissions: ['sidebar:compliance_committees'],
  //       href: '/dashboard/audit/committees',
  //       isVisible: false,
  //     },
  //   ],
  // },
  // {
  //   label: 'Society Compliance',
  //   icon: 'verified_user',
  //   accent: 'bg-orange-500/20 text-orange-100',
  //   requiredPermissions: ['sidebar:para_removal'],
  //   isVisible: false,
  //   children: [
  //     {
  //       label: 'My Audit Observations',
  //       icon: 'fact_check',
  //       requiredPermissions: ['sidebar:para_removal'],
  //       href: '/dashboard/society/compliance',
  //       isVisible: false,
  //     },
  //   ],
  // },
  // {
  //   label: 'SIDEBAR_MENU.WORK_CENTRE',
  //   icon: 'work',
  //   accent: 'bg-sky-500/20 text-sky-100',
  //   requiredPermissions: ['workscenter:view_all_modules_data'],
  //   isVisible: false,
  //   children: [
  //     {
  //       label: 'SIDEBAR_MENU.APPLICATION',
  //       icon: 'assignment_turned_in',
  //       requiredPermissions: ['workscenter:view_all_modules_data'],
  //       href: '/dashboard/approvals',
  //       isVisible: false,
  //     },
  //   ],
  // },
  // {
  //   label: 'Settlement of Disputes',
  //   icon: 'balance',
  //   accent: 'bg-indigo-500/20 text-indigo-100',
  //   requiredPermissions: ['dispute:view_dashboard'],
  //   isVisible: false,
  //   children: [
  //     {
  //       label: 'New Dispute',
  //       icon: 'add_circle',
  //       requiredPermissions: ['dispute:submit'],
  //       href: '/dashboard/disputes/new',
  //       isVisible: false,
  //     },
  //     {
  //       label: 'My Disputes',
  //       icon: 'visibility',
  //       requiredPermissions: ['dispute:view_by_applicant'],
  //       href: '/dashboard/disputes',
  //       isVisible: false,
  //     },
  //   ],
  // },
  // {
  //   label: 'Dispute Monitoring',
  //   icon: 'monitor_heart',
  //   accent: 'bg-indigo-500/20 text-indigo-100',
  //   requiredPermissions: ['dispute:view_dashboard'],
  //   isVisible: false,
  //   children: [
  //     {
  //       label: 'Inbox',
  //       icon: 'inbox',
  //       requiredPermissions: ['dispute:view_dashboard'],
  //       href: '/dashboard/dispute-monitoring/inbox',
  //       isVisible: false,
  //     },
  //     {
  //       label: 'Scheduled Hearings',
  //       icon: 'gavel',
  //       requiredPermissions: ['dispute:view_dashboard'], // Using same perm for now
  //       href: '/dashboard/dispute-monitoring/hearing',
  //       isVisible: false,
  //     },
  //     {
  //       label: 'Causelist',
  //       icon: 'list_alt',
  //       requiredPermissions: ['dispute:view_dashboard'],
  //       href: '/dashboard/dispute-monitoring/causelist',
  //       isVisible: false,
  //     },
  //     {
  //       label: 'Statistics',
  //       icon: 'analytics',
  //       requiredPermissions: ['dispute:view_dashboard'],
  //       href: '/dashboard/dispute-monitoring/statistics',
  //       isVisible: false,
  //     },
  //     {
  //       label: 'Overwatch',
  //       icon: 'visibility',
  //       requiredPermissions: ['dispute:view_dashboard'],
  //       href: '/dashboard/dispute-monitoring/overwatch',
  //       isVisible: false,
  //     },
  //     {
  //       label: 'Track Case Status',
  //       icon: 'search',
  //       requiredPermissions: ['dispute:view_dashboard'],
  //       href: '/track-case',
  //       isVisible: false,
  //     },
  //   ],
  // },
  // {
  //   label: 'Amendment',
  //   icon: 'contract_edit',
  //   accent: 'bg-amber-500/20 text-amber-100',
  //   requiredPermissions: ['amendment:view'],
  //   isVisible: false,
  //   children: [
  //     {
  //       label: 'New Amendment',
  //       icon: 'add_circle',
  //       requiredPermissions: ['amendment:create'],
  //       href: '/dashboard/amendment/new',
  //       isVisible: false,
  //     },
  //     {
  //       label: 'My Amendments',
  //       icon: 'visibility',
  //       requiredPermissions: ['amendment:view'],
  //       href: '/dashboard/amendments',
  //       isVisible: false,
  //     },
  //   ],
  // },
  // {
  //   label: 'Appeals',
  //   icon: 'gavel',
  //   accent: 'bg-red-500/20 text-red-100',
  //   requiredPermissions: ['sidebar:appeals'],
  //   href: '/admin/appeals',
  //   isVisible: false,
  // },
  // {
  //   label: 'Inspections',
  //   icon: 'fact_check',
  //   accent: 'bg-indigo-500/20 text-indigo-100',
  //   requiredPermissions: ['sidebar:inspections'],
  //   href: '/admin/appeals',
  //   isVisible: false,
  // },
  // {
  //   label: 'Elections',
  //   icon: 'how_to_vote',
  //   accent: 'bg-green-500/20 text-green-100',
  //   requiredPermissions: ['sidebar:elections'],
  //   href: '/admin/elections',
  //   isVisible: false,
  // },
  // {
  //   label: 'Complaints / Grievances',
  //   icon: 'support_agent',
  //   accent: 'bg-rose-500/20 text-rose-100',
  //   requiredPermissions: ['sidebar:complaints_grievances'],
  //   href: '/admin/annual-return',
  //   isVisible: false,
  // },
  // {
  //   label: 'Annual Return',
  //   icon: 'assignment_turned_in',
  //   accent: 'bg-purple-500/20 text-purple-100',
  //   requiredPermissions: ['sidebar:annual_return'],
  //   href: '/admin/annual-return',
  //   isVisible: false,
  // },
  // {
  //   label: 'Liquidation',
  //   icon: 'science',
  //   accent: 'bg-fuchsia-500/20 text-fuchsia-100',
  //   requiredPermissions: ['sidebar:liquidation'],
  //   href: '/admin/annual-return',
  //   isVisible: false,
  // },
];

let sidebarSupport: SidebarSupportItem[] = [
  {
    label: 'SIDEBAR_MENU.TEAM_ACCESS',
    icon: 'groups',
    accent: 'bg-violet-500/20 text-violet-100',
    requiredPermissions: ['sidebar:team_access'],
    href: '/dashboard/users',
    isVisible: false,
  },
  {
    label: 'SIDEBAR_MENU.USER_MANAGEMENT',
    icon: 'manage_accounts',
    accent: 'bg-rose-500/20 text-rose-100',
    href: '/dashboard/user-management',
    requiredPermissions: ['sidebar:user_management'],
    isVisible: false,
  },
  {
    label: 'SIDEBAR_MENU.ROLE_PERMISSIONS',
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
    label: 'SIDEBAR_MENU.PAYMENTS',
    icon: 'credit_card',
    accent: 'bg-white/15',
    requiredPermissions: ['sidebar:payments'],
    isVisible: false,
  },
  {
    label: 'SIDEBAR_MENU.PROFILE',
    icon: 'account_circle',
    accent: 'bg-white/15',
    href: '/dashboard/profile',
    requiredPermissions: ['sidebar:profile'],
    isVisible: false,
  },
  {
    label: 'SIDEBAR_MENU.USER_ACCESS',
    icon: 'workspace_premium',
    accent: 'bg-white/15',
    href: '/dashboard/users/access',
    requiredPermissions: ['sidebar:user_access'],
    isVisible: false,
  },
  {
    label: 'SIDEBAR_MENU.APPLICABLE_ACTS',
    icon: 'gavel',
    accent: 'bg-white/15',
    href: '/dashboard/applicable-acts',
    requiredPermissions: ['sidebar:applicable_act'],
    isVisible: false,
  },
  {
    label: 'SIDEBAR_MENU.LOCATIONS',
    icon: 'map',
    accent: 'bg-white/15',
    href: '/dashboard/locations',
    requiredPermissions: ['sidebar:location_directory'],
    isVisible: false,
  },
  {
    label: 'SIDEBAR_MENU.HELP_FAQ',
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
  @Input() headerLabel = '';
  @Input() headerTitle = '';
  @Input() headerSubtitle = '';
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
            }),
          ),
        ),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe((permissions: Permission[]) => {
        this.dashboardnavItems = this.applyVisibility(
          DASHBOARD_MENU_ITEMS,
          permissions,
        );

        this.navItems = this.applyVisibility(sidebarmenuitem, permissions);

        this.supportItems = this.applyVisibility(sidebarSupport, permissions);

        this.cdr.markForCheck();
      });
  }

  get effectivePermissions(): UserPermission[] | null {
    const roleKeys =
      this.roles?.map((role) =>
        typeof role === 'string' ? role : (role.roleKey ?? role.roleName ?? ''),
      ) ?? [];
    if (!this.permissions?.length && !roleKeys.length) {
      return null;
    }
    return [...(this.permissions ?? []), ...roleKeys.filter(Boolean)];
  }

  private applyVisibility(
    items: SidebarMenuItem[],
    permissions: Permission[],
  ): SidebarMenuItem[] {
    return items.map((item) => {
      const childItems = item.children
        ? this.applyVisibility(item.children, permissions)
        : undefined;
      const childVisible = childItems?.some((child) => !!child.isVisible);
      const hasPermission = permissions.some((p) =>
        item.requiredPermissions?.some(
          (rp) =>
            rp.toLowerCase().trim() === p.permissionKey.toLowerCase().trim(),
        ),
      );

      return {
        ...item,
        children: childItems,
        isVisible: hasPermission || childVisible,
      };
    });
  }
}
