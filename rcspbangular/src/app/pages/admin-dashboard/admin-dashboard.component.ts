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
import { RolePermissionsService } from '../../core/services/role-permissions.service';
import { AuditService } from '../../core/services/audit.service';
import { LoginSessionService } from '../../core/services/login-session.service';
import { ManagedUserSummary } from '../../core/models/user.models';
import { SystemRole } from '../../core/models/role.models';
import { Permission } from '../../core/models/permission.models';
import { AuditLogEntry, AuditLogFile } from '../../core/models/audit.models';
import { LoginSession } from '../../core/models/login-session.models';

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
  private readonly rolePermissionsService = inject(RolePermissionsService);
  private readonly auditService = inject(AuditService);
  private readonly loginSessionService = inject(LoginSessionService);
  private readonly destroyRef = inject(DestroyRef);

  readonly navItems = ADMIN_NAV_ITEMS;
  readonly supportItems = STAFF_SUPPORT_ITEMS;

  readonly users = signal<ManagedUserSummary[]>([]);
  readonly usersLoading = signal(true);
  readonly usersError = signal('');

  readonly roles = signal<SystemRole[]>([]);
  readonly rolesLoading = signal(true);
  readonly rolesError = signal('');

  readonly permissions = signal<Permission[]>([]);
  readonly permissionsLoading = signal(true);
  readonly permissionsError = signal('');

  readonly auditLogs = signal<AuditLogEntry[]>([]);
  readonly auditLogsLoading = signal(true);
  readonly auditLogsError = signal('');

  readonly auditFiles = signal<AuditLogFile[]>([]);
  readonly auditFilesLoading = signal(true);
  readonly auditFilesError = signal('');
  readonly selectedAuditFile = signal<AuditLogFile | null>(null);
  readonly auditFilePreview = signal('');
  readonly auditFilePreviewLoading = signal(false);
  readonly auditFilePreviewError = signal('');

  readonly activeSession = signal<LoginSession | null>(null);
  readonly sessionLoading = signal(true);
  readonly sessionError = signal('');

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

  readonly permissionCount = computed(() => this.permissions().length);
  readonly statCards = computed(() => [
    {
      label: 'Active Accounts',
      value: this.formatNumber(this.totalUsers()),
      change: 'Synced from /api/User/GetAllUsers',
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
      change: `${this.formatNumber(this.permissionCount())} permissions enforced`,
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

  readonly auditStats = computed(() => {
    const entries = this.auditLogs();
    let sessionEvents = 0;
    let roleAssignments = 0;
    let permissionChanges = 0;

    for (const entry of entries) {
      const table = (entry.tableName ?? '').toLowerCase();
      if (table === 'login_sessions') {
        sessionEvents += 1;
      } else if (table === 'user_roles') {
        roleAssignments += 1;
      } else if (table === 'role_permissions') {
        permissionChanges += 1;
      }
    }

    return { sessionEvents, roleAssignments, permissionChanges };
  });

  readonly governanceAlerts = computed<HealthAlert[]>(() => {
    const entries = this.auditLogs();
    if (!entries.length) {
      return [
        {
          title: 'Audit feed idle',
          description: 'No recent changes recorded; refresh for live data.',
          icon: 'check_circle',
          severity: 'info',
        },
      ];
    }

    const alerts: HealthAlert[] = [];
    const tablesToWatch = [
      { table: 'user_roles', icon: 'flag', severity: 'warning' as const },
      {
        table: 'role_permissions',
        icon: 'gpp_maybe',
        severity: 'danger' as const,
      },
      { table: 'login_sessions', icon: 'devices', severity: 'info' as const },
    ];

    for (const config of tablesToWatch) {
      const entry = entries.find(
        (item) => item.tableName?.toLowerCase() === config.table
      );
      if (!entry) {
        continue;
      }
      alerts.push({
        title: `${this.formatTableLabel(config.table)} · ${entry.operation}`,
        description: this.describeAuditEntry(entry),
        icon: config.icon,
        severity: config.severity,
        target: entry.recordId,
      });
    }

    return alerts.length
      ? alerts
      : [
          {
            title: 'Audit feed healthy',
            description: 'Latest snapshot shows no anomalies.',
            icon: 'check_circle',
            severity: 'info',
          },
        ];
  });

  readonly auditHighlights = computed(() => {
    const stats = this.auditStats();
    return [
      {
        label: 'Session events',
        metric: this.formatNumber(stats.sessionEvents),
        detail: 'login_sessions table activity',
        icon: 'devices',
      },
      {
        label: 'Role assignments',
        metric: this.formatNumber(stats.roleAssignments),
        detail: 'user_roles changes captured',
        icon: 'playlist_add_check',
      },
      {
        label: 'Permission updates',
        metric: this.formatNumber(stats.permissionChanges),
        detail: 'role_permissions updates tracked',
        icon: 'gpp_maybe',
      },
    ];
  });

  readonly recentAuditLogs = computed(() => this.auditLogs().slice(0, 4));

  ngOnInit(): void {
    this.loadUsers();
    this.loadRoles();
    this.loadPermissions();
    this.loadAuditLogs();
    this.loadAuditFiles();
    this.loadActiveSession();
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

  private loadPermissions(): void {
    this.permissionsLoading.set(true);
    this.permissionsError.set('');
    this.rolePermissionsService
      .getAllPermissions()
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (permissions) => {
          this.permissions.set(permissions ?? []);
          this.permissionsLoading.set(false);
        },
        error: () => {
          this.permissionsError.set('Unable to load permission catalog.');
          this.permissionsLoading.set(false);
          this.permissions.set([]);
        },
      });
  }

  private loadAuditLogs(): void {
    this.auditLogsLoading.set(true);
    this.auditLogsError.set('');
    this.auditService
      .getDbLogs()
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (logs) => {
          this.auditLogs.set(logs ?? []);
          this.auditLogsLoading.set(false);
        },
        error: () => {
          this.auditLogsError.set('Unable to load audit logs.');
          this.auditLogsLoading.set(false);
          this.auditLogs.set([]);
        },
      });
  }

  private loadAuditFiles(): void {
    this.auditFilesLoading.set(true);
    this.auditFilesError.set('');
    this.selectedAuditFile.set(null);
    this.auditFilePreview.set('');
    this.auditService
      .listLogFiles()
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (files) => {
          this.auditFiles.set(files ?? []);
          this.auditFilesLoading.set(false);
        },
        error: () => {
          this.auditFilesError.set('Unable to list audit archives.');
          this.auditFilesLoading.set(false);
          this.auditFiles.set([]);
        },
      });
  }

  private loadActiveSession(): void {
    this.sessionLoading.set(true);
    this.sessionError.set('');
    this.loginSessionService
      .getActiveSession()
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (session) => {
          this.activeSession.set(session ?? null);
          this.sessionLoading.set(false);
        },
        error: (error) => {
          this.activeSession.set(null);
          this.sessionLoading.set(false);
          if (error?.status === 404) {
            this.sessionError.set('No active session reported.');
            return;
          }
          this.sessionError.set(
            error?.error ?? 'Unable to load active session state.'
          );
        },
      });
  }

  refreshRoles(): void {
    if (!this.rolesLoading()) {
      this.loadRoles();
    }
  }

  refreshAuditData(): void {
    this.loadAuditLogs();
    this.loadAuditFiles();
    this.loadActiveSession();
  }

  viewAuditFile(file: AuditLogFile): void {
    if (!file?.path) {
      return;
    }
    if (this.selectedAuditFile()?.path === file.path && this.auditFilePreview()) {
      return;
    }
    this.selectedAuditFile.set(file);
    this.auditFilePreview.set('');
    this.auditFilePreviewError.set('');
    this.auditFilePreviewLoading.set(true);

    this.auditService
      .viewLogFile(file.path)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (content) => {
          this.auditFilePreview.set(content ?? '');
          this.auditFilePreviewLoading.set(false);
        },
        error: () => {
          this.auditFilePreviewError.set('Unable to load log file content.');
          this.auditFilePreviewLoading.set(false);
        },
      });
  }

  clearAuditFilePreview(): void {
    this.selectedAuditFile.set(null);
    this.auditFilePreview.set('');
    this.auditFilePreviewError.set('');
  }

  formatAuditTimestamp(value?: string | null): string {
    return this.formatAbsoluteTime(value);
  }

  relativeTime(value?: string | null): string {
    return this.formatRelativeTime(value);
  }

  formatAuditSource(entry: AuditLogEntry): string {
    return this.formatTableLabel(entry.tableName);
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

  private describeAuditEntry(entry: AuditLogEntry): string {
    const relative = this.formatRelativeTime(entry.changedAt);
    const table = this.formatTableLabel(entry.tableName);
    return `${table} · record ${entry.recordId} · ${relative}`;
  }

  private formatRelativeTime(value?: string | null): string {
    if (!value) {
      return 'just now';
    }
    const date = new Date(value);
    const now = Date.now();
    const diffMs = now - date.getTime();
    if (!Number.isFinite(diffMs)) {
      return 'just now';
    }
    const minutes = Math.round(diffMs / 60000);
    if (Math.abs(minutes) < 1) {
      return 'just now';
    }
    if (Math.abs(minutes) < 60) {
      return `${minutes}m ago`;
    }
    const hours = Math.round(minutes / 60);
    if (Math.abs(hours) < 24) {
      return `${hours}h ago`;
    }
    const days = Math.round(hours / 24);
    return `${days}d ago`;
  }

  private formatAbsoluteTime(value?: string | null): string {
    if (!value) {
      return '—';
    }
    const date = new Date(value);
    if (Number.isNaN(date.getTime())) {
      return value;
    }
    return new Intl.DateTimeFormat('en-IN', {
      dateStyle: 'medium',
      timeStyle: 'short',
    }).format(date);
  }

  private formatTableLabel(value?: string | null): string {
    if (!value) {
      return '';
    }
    return value
      .split(/[_\s]+/)
      .filter(Boolean)
      .map((part) => part.charAt(0).toUpperCase() + part.slice(1))
      .join(' ');
  }
}
