import {
  ChangeDetectionStrategy,
  Component,
  DestroyRef,
  OnInit,
  computed,
  inject,
  signal,
} from '@angular/core';
import { CommonModule, NgClass } from '@angular/common';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { StaffShellComponent } from '../../shared/components/staff-shell/staff-shell.component';
import {
  ADMIN_NAV_ITEMS,
  STAFF_SUPPORT_ITEMS,
} from '../../shared/config/staff-navigation';
import { RoleService } from '../../core/services/role.service';
import { SystemRole } from '../../core/models/role.models';
import {
  Permission,
  PermissionGroup,
} from '../../core/models/permission.models';
import { RolePermissionsService } from '../../core/services/role-permissions.service';
import { forkJoin, of, Observable } from 'rxjs';
import {
  SidebarMenuItem,
  SidebarSupportItem,
} from '../../shared/models/sidebar-menu.models';
@Component({
  selector: 'app-role-permissions',
  standalone: true,
  imports: [CommonModule, StaffShellComponent, NgClass],
  templateUrl: './role-permissions.component.html',
  styleUrl: './role-permissions.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class RolePermissionsComponent implements OnInit {
  private readonly roleService = inject(RoleService);
  private readonly rolePermissionsService = inject(RolePermissionsService);
  private readonly destroyRef = inject(DestroyRef);

  readonly navItems = ADMIN_NAV_ITEMS;
  readonly supportItems = STAFF_SUPPORT_ITEMS;
  readonly pageTitle = 'Role Permissions';
  readonly workspaceTag = 'Administrative Command Center';
  readonly categoryLabels: Record<string, string> = {
    user: 'User Management',
    role: 'Role Management',
    settings: 'System Settings',
    content: 'Content Management',
    application: 'Application Modules',
    action: 'Workflow Actions',
    audit: 'Audit & Compliance',
    dashboard: 'Dashboards',
    workspace: 'Workspace Views',
    queries: 'Query Desk',
    sla: 'SLA & Compliance',
    reports: 'Reports',
    calendar: 'Calendar',
    societies: 'Society Registry',
  };
  readonly sidebarNav: SidebarMenuItem[] = [
    {
      label: 'Dashboard',
      description: 'Overview of all activity',
      icon: 'space_dashboard',
      accent: 'bg-sky-500/20 text-sky-100',
      href: '/applicant/dashboard',
    },
    {
      label: 'Registration',
      description: 'Application workflow',
      icon: 'app_registration',
      accent: 'bg-emerald-500/20 text-emerald-100',
      href: '/applicant/registration/new',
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
      label: 'Inspections',
      description: 'Department notices',
      icon: 'fact_check',
      accent: 'bg-indigo-500/20 text-indigo-100',
    },
    {
      label: 'Grievances',
      description: 'Raise & track issues',
      icon: 'support_agent',
      accent: 'bg-rose-500/20 text-rose-100',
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

  readonly sidebarSupport: SidebarSupportItem[] = [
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
  readonly roles = signal<SystemRole[]>([]);
  readonly rolesLoading = signal(true);
  readonly rolesError = signal('');
  readonly selectedRole = signal<SystemRole | null>(null);

  readonly permissions = signal<Permission[]>([]);
  readonly permissionsLoading = signal(true);
  readonly permissionsError = signal('');

  readonly rolePermissionsLoading = signal(false);
  readonly statusMessage = signal('');
  readonly actionError = signal('');
  readonly isEditing = signal(false);
  readonly saving = signal(false);

  readonly originalPermissions = signal<Set<string>>(new Set());
  readonly editedPermissions = signal<Set<string>>(new Set());

  readonly groupedPermissions = computed<PermissionGroup[]>(() => {
    const items = this.permissions();
    if (!items.length) {
      return [];
    }
    const buckets = new Map<string, Permission[]>();
    for (const permission of items) {
      const key = this.getCategoryKey(permission.permissionKey);
      const current = buckets.get(key) ?? [];
      current.push(permission);
      buckets.set(key, current);
    }
    return Array.from(buckets.entries())
      .sort((a, b) => a[0].localeCompare(b[0]))
      .map(([key, perms]) => ({
        key,
        label: this.getCategoryLabel(key),
        permissions: [...perms].sort((a, b) =>
          this.getPermissionLabel(a).localeCompare(this.getPermissionLabel(b))
        ),
      }));
  });

  readonly isLockedRole = computed(() =>
    this.isRoleLocked(this.selectedRole())
  );
  readonly canModifySelectedRole = computed(
    () =>
      !this.isLockedRole() &&
      typeof this.selectedRole()?.id === 'number' &&
      !this.rolePermissionsLoading()
  );

  ngOnInit(): void {
    this.loadRoles();
    this.loadAllPermissions();
  }

  selectRole(role: SystemRole): void {
    if (this.selectedRole()?.id === role.id) {
      return;
    }
    this.selectedRole.set(role);
    this.statusMessage.set('');
    this.actionError.set('');
    this.isEditing.set(false);
    if (typeof role.id !== 'number') {
      this.originalPermissions.set(new Set());
      this.editedPermissions.set(new Set());
      this.rolePermissionsLoading.set(false);
      this.actionError.set(
        'Role identifier missing; permissions cannot be managed.'
      );
      return;
    }
    this.loadPermissionsForRole(role.id);
  }

  toggleEditing(): void {
    if (!this.canModifySelectedRole()) {
      return;
    }
    const editing = this.isEditing();
    this.isEditing.set(!editing);
    if (editing) {
      this.resetEditedPermissions();
    }
  }

  handlePermissionToggle(permissionId: string, checked: boolean): void {
    if (!this.isEditing()) {
      return;
    }
    this.editedPermissions.update((current) => {
      const copy = new Set(current);
      if (checked) {
        copy.add(permissionId);
      } else {
        copy.delete(permissionId);
      }
      return copy;
    });
  }

  saveChanges(): void {
    const role = this.selectedRole();
    if (
      !this.isEditing() ||
      !role ||
      typeof role.id !== 'number' ||
      this.saving()
    ) {
      return;
    }
    const desired = this.editedPermissions();
    const existing = this.originalPermissions();
    const toAssign = Array.from(desired).filter((id) => !existing.has(id));
    const toRemove = Array.from(existing).filter((id) => !desired.has(id));

    if (!toAssign.length && !toRemove.length) {
      this.statusMessage.set('No permission changes detected.');
      this.isEditing.set(false);
      return;
    }

    this.saving.set(true);
    this.statusMessage.set('');
    this.actionError.set('');

    const requests: Observable<void>[] = [];
    if (toAssign.length) {
      requests.push(
        this.rolePermissionsService.assignPermissions({
          roleId: role.id,
          permissionIds: toAssign,
        })
      );
    }
    if (toRemove.length) {
      requests.push(
        this.rolePermissionsService.removePermissions({
          roleId: role.id,
          permissionIds: toRemove,
        })
      );
    }

    const request$: Observable<unknown> = requests.length
      ? forkJoin(requests)
      : of(null);

    request$.pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: () => {
        this.saving.set(false);
        this.statusMessage.set('Permissions updated successfully.');
        this.originalPermissions.set(new Set(desired));
        this.isEditing.set(false);
      },
      error: (error: unknown) => {
        this.saving.set(false);
        const serverMessage = (error as { error?: string })?.error;
        this.actionError.set(
          serverMessage ?? 'Unable to update permissions for the selected role.'
        );
      },
    });
  }

  getPermissionLabel(permission: Permission): string {
    const description = permission.description?.trim();
    if (description) {
      return description;
    }
    const [, action = permission.permissionKey] =
      permission.permissionKey.split(':');
    return action
      .replace(/[_:-]/g, ' ')
      .replace(/\b\w/g, (char) => char.toUpperCase());
  }

  isPermissionChecked(permissionId: string): boolean {
    return this.editedPermissions().has(permissionId);
  }

  private loadRoles(): void {
    this.rolesLoading.set(true);
    this.rolesError.set('');
    this.roleService
      .getAllRoles()
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (roles) => {
          const list = roles ?? [];
          this.roles.set(list);
          this.rolesLoading.set(false);
          const defaultRole = list[0] ?? null;
          if (defaultRole) {
            this.selectRole(defaultRole);
          }
        },
        error: (error) => {
          this.rolesLoading.set(false);
          this.rolesError.set(
            error?.error ?? 'Unable to load roles from the server.'
          );
        },
      });
  }

  private loadAllPermissions(): void {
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
        error: (error) => {
          this.permissionsLoading.set(false);
          this.permissionsError.set(
            error?.error ?? 'Unable to load permissions from the server.'
          );
        },
      });
  }

  private loadPermissionsForRole(roleId: number): void {
    this.rolePermissionsLoading.set(true);
    this.originalPermissions.set(new Set());
    this.editedPermissions.set(new Set());
    this.rolePermissionsService
      .getPermissionsForRole(roleId)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (permissions) => {
          const ids = new Set(
            (permissions ?? []).map((permission) => permission.id)
          );
          this.originalPermissions.set(new Set(ids));
          this.editedPermissions.set(new Set(ids));
          this.rolePermissionsLoading.set(false);
        },
        error: (error) => {
          this.rolePermissionsLoading.set(false);
          this.actionError.set(
            error?.error ?? 'Unable to fetch permissions for the selected role.'
          );
        },
      });
  }

  private resetEditedPermissions(): void {
    this.editedPermissions.set(new Set(this.originalPermissions()));
  }

  private getCategoryKey(permissionKey: string): string {
    return permissionKey?.split(':')[0]?.toLowerCase() || 'general';
  }

  private getCategoryLabel(key: string): string {
    return this.categoryLabels[key] ?? key.replace(/[_:-]/g, ' ');
  }

  isRoleLocked(role: SystemRole | null | undefined): boolean {
    if (!role) {
      return false;
    }
    const key = role.roleKey?.toUpperCase();
    if (key && key === 'ADM') {
      return true;
    }
    const name = role.roleName?.toUpperCase() ?? '';
    return name.includes('MASTER ADMIN');
  }
}
