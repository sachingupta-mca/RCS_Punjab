import {
  ChangeDetectionStrategy,
  Component,
  DestroyRef,
  OnInit,
  computed,
  inject,
  signal,
} from '@angular/core';
import { CommonModule } from '@angular/common';
import { RouterLink } from '@angular/router';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { StaffShellComponent } from '../../shared/components/staff-shell/staff-shell.component';
import {
  ADMIN_NAV_ITEMS,
  STAFF_SUPPORT_ITEMS,
} from '../../shared/config/staff-navigation';
import { UserService } from '../../core/services/user.service';
import { RoleService } from '../../core/services/role.service';
import { ManagedUserSummary } from '../../core/models/user.models';
import { SystemRole } from '../../core/models/role.models';

type HealthAlert = {
  title: string;
  description: string;
  icon: string;
  severity: 'info' | 'warning' | 'danger';
  target?: string;
};

@Component({
  selector: 'app-admin-dashboard',
  standalone: true,
  imports: [CommonModule, RouterLink, StaffShellComponent],
  templateUrl: './admin-dashboard.component.html',
  styleUrl: './admin-dashboard.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class AdminDashboardComponent implements OnInit {
  private readonly userService = inject(UserService);
  private readonly roleService = inject(RoleService);
  private readonly destroyRef = inject(DestroyRef);

  readonly navItems = ADMIN_NAV_ITEMS;
  readonly supportItems = STAFF_SUPPORT_ITEMS;

  readonly users = signal<ManagedUserSummary[]>([]);
  readonly usersLoading = signal(true);
  readonly usersError = signal('');

  readonly roles = signal<SystemRole[]>([]);
  readonly rolesLoading = signal(true);
  readonly rolesError = signal('');

  readonly totalUsers = computed(() => this.users().length);
  readonly staffUsers = computed(() =>
    this.users().filter((user) => this.isStaffUser(user.userType)).length
  );
  readonly applicantUsers = computed(() =>
    this.users().filter(
      (user) => (user.userType ?? '').toLowerCase() === 'applicant'
    ).length
  );
  readonly societyUsers = computed(() =>
    this.users().filter(
      (user) => (user.userType ?? '').toLowerCase().includes('society')
    ).length
  );
  readonly uniqueDistricts = computed(() => {
    const collection = new Set(
      this.users()
        .map((user) => user.district?.toLowerCase())
        .filter((value): value is string => Boolean(value))
    );
    return collection.size;
  });

  readonly statCards = computed(() => [
    {
      label: 'Active Accounts',
      value: this.formatNumber(this.totalUsers()),
      change: '+12 registrations today',
      icon: 'hub',
      accent: 'bg-sky-100 text-sky-700',
    },
    {
      label: 'Internal Staff',
      value: this.formatNumber(this.staffUsers()),
      change: 'Includes admin, nodal, inspectors',
      icon: 'shield_person',
      accent: 'bg-emerald-100 text-emerald-700',
    },
    {
      label: 'Society Delegates',
      value: this.formatNumber(this.societyUsers()),
      change: 'Scope limited to society workspace',
      icon: 'groups_2',
      accent: 'bg-amber-100 text-amber-700',
    },
    {
      label: 'Districts Covered',
      value: this.uniqueDistricts().toString(),
      change: 'Automated scope enforcement in effect',
      icon: 'map',
      accent: 'bg-indigo-100 text-indigo-700',
    },
  ]);

  readonly recentUsers = computed(() => this.users().slice(0, 6));

  readonly actionTiles = [
    {
      title: 'User Management Hub',
      description: 'Review officers, society delegates, and applicants.',
      icon: 'manage_accounts',
      link: '/admin/user-management',
      accent: 'bg-rose-100 text-rose-700',
    },
    {
      title: 'Role Assignment Control',
      description: 'Assign nodal / registrar roles with automated checks.',
      icon: 'badge',
      link: '/admin/user-management',
      accent: 'bg-violet-100 text-violet-700',
    },
    {
      title: 'Security Sessions',
      description: 'Monitor active logins & revoke stale sessions.',
      icon: 'lock_reset',
      link: '/admin/dashboard#audit',
      accent: 'bg-slate-100 text-slate-700',
    },
  ];

  readonly governanceAlerts: HealthAlert[] = [
    {
      title: '3 nodal assignments pending concurrence',
      description:
        'Nodal offices requested for Mohali, Bathinda, and Gurdaspur districts.',
      icon: 'flag',
      severity: 'warning',
    },
    {
      title: '2 escalations from audit inspectors',
      description: 'Scope validation required due to boundary changes.',
      icon: 'priority_high',
      severity: 'danger',
    },
    {
      title: 'System health stable',
      description: 'No configuration drifts detected in the last 24 hours.',
      icon: 'check_circle',
      severity: 'info',
    },
  ];

  readonly auditHighlights = [
    {
      label: 'Live Sessions',
      metric: '18',
      detail: '4 flagged for follow-up',
      icon: 'devices',
    },
    {
      label: 'Assignments Today',
      metric: '9',
      detail: '+3 vs. yesterday',
      icon: 'playlist_add_check',
    },
    {
      label: 'Revoked Sessions',
      metric: '5',
      detail: 'Auto-revoked by policy',
      icon: 'gpp_maybe',
    },
  ];

  ngOnInit(): void {
    this.loadUsers();
    this.loadRoles();
  }

  private loadUsers(): void {
    this.usersLoading.set(true);
    this.usersError.set('');
    this.userService
      .getAllUsers()
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (users) => {
          this.users.set(users ?? []);
          this.usersLoading.set(false);
        },
        error: () => {
          this.usersError.set('Unable to load users right now.');
          this.usersLoading.set(false);
          this.users.set([]);
        },
      });
  }

  private loadRoles(): void {
    this.rolesLoading.set(true);
    this.rolesError.set('');
    this.roleService
      .getAllRoles()
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (roles) => {
          this.roles.set(roles ?? []);
          this.rolesLoading.set(false);
        },
        error: () => {
          this.rolesError.set('Unable to load role directory.');
          this.rolesLoading.set(false);
          this.roles.set([]);
        },
      });
  }

  refreshRoles(): void {
    if (!this.rolesLoading()) {
      this.loadRoles();
    }
  }

  private isStaffUser(userType?: string | null): boolean {
    if (!userType) {
      return false;
    }
    const normalized = userType.toLowerCase();
    if (normalized === 'applicant') {
      return false;
    }
    return true;
  }

  private formatNumber(value: number): string {
    return new Intl.NumberFormat('en-IN').format(value);
  }
}
