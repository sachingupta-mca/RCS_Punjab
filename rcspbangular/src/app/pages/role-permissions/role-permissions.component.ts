import {
  ChangeDetectionStrategy,
  Component,
  DestroyRef,
  HostListener,
  OnInit,
  computed,
  inject,
  signal,
} from '@angular/core';
import { CommonModule, NgClass } from '@angular/common';
import { takeUntilDestroyed, toSignal } from '@angular/core/rxjs-interop';
import { RoleService } from '../../core/services/role.service';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { SystemRole } from '../../core/models/role.models';
import {
  Permission,
  PermissionGroup,
} from '../../core/models/permission.models';
import { RolePermissionsService } from '../../core/services/role-permissions.service';
import { forkJoin, of, Observable } from 'rxjs';
import { PortalSidebarComponent } from '../../shared/components/portal-sidebar/portal-sidebar.component';
import { AuthService } from '../../core/services/auth.service';
import { PortalHeaderComponent } from '../../shared/components/portal-header/portal-header.component';

@Component({
  selector: 'app-role-permissions',
  standalone: true,
  imports: [
    CommonModule,
    NgClass,
    PortalSidebarComponent,
    PortalHeaderComponent,
  ],
  templateUrl: './role-permissions.component.html',
  styleUrl: './role-permissions.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class RolePermissionsComponent implements OnInit {
  private readonly auth = inject(AuthService);
  private readonly roleService = inject(RoleService);
  private readonly rolePermissionsService = inject(RolePermissionsService);
  private readonly destroyRef = inject(DestroyRef);
  readonly errorMessage = signal('');
  private readonly router = inject(Router);
  readonly userMenuOpen = signal(false);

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
  readonly logoutProcessing = signal(false);
  readonly currentUser = toSignal(this.auth.currentUser$, {
    initialValue: null,
  });

  readonly roles = signal<SystemRole[]>([]);
  readonly rolesLoading = signal(true);
  readonly rolesError = signal('');
  readonly showResetPanel = signal(false);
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

  logout(): void {
    if (this.logoutProcessing()) {
      return;
    }

    this.logoutProcessing.set(true);
    this.auth
      .logout()
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: () => {
          this.logoutProcessing.set(false);
          this.auth.clearSession();
          this.router.navigate(['/login']);
        },
        error: (error) => {
          this.logoutProcessing.set(false);
          this.errorMessage.set(
            error?.error ?? 'Unable to logout at the moment.'
          );
        },
      });
  }
  toggleUserMenu(event: MouseEvent): void {
    event.stopPropagation();
    this.userMenuOpen.update((open) => !open);
  }

  @HostListener('document:click')
  closeUserMenu(): void {
    this.userMenuOpen.set(false);
  }
  navigateToProfile(): void {
    this.closeUserMenu();
    this.router.navigate(['/applicant/profile']);
  }
  navigateToResetPassword(): void {
    this.closeUserMenu();
    this.showResetPanel.set(true);
  }

  navigateToBilling(): void {
    this.closeUserMenu();
    this.router.navigate(['/admin/dashboard'], {
      queryParams: { section: 'billing' },
    });
  }

  navigateToSettings(): void {
    this.closeUserMenu();
    this.router.navigate(['/admin/dashboard'], {
      queryParams: { section: 'settings' },
    });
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
