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
import { takeUntilDestroyed, toSignal } from '@angular/core/rxjs-interop';

import { RoleService } from '../../core/services/role.service';
import { UserRolesService } from '../../core/services/user-roles.service';
import { ManagedUserSummary } from '../../core/models/user.models';
import { SystemRole } from '../../core/models/role.models';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { AuthService } from '../../core/services/auth.service';
import { RoleAssignmentPanelComponent } from './role-assignment-panel.component';
import { PortalShellComponent } from '../../shared/components/portal-shell/portal-shell.component';

type ManagementContext = 'admin' | 'nodal';

@Component({
  selector: 'app-user-role-management',
  standalone: true,
  imports: [CommonModule, PortalShellComponent, RoleAssignmentPanelComponent],
  templateUrl: './user-role-management.component.html',
  styleUrl: './user-role-management.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class UserRoleManagementComponent implements OnInit {
  private readonly auth = inject(AuthService);
  private readonly roleService = inject(RoleService);
  private readonly userRolesService = inject(UserRolesService);
  private readonly destroyRef = inject(DestroyRef);
  readonly errorMessage = signal('');
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  readonly logoutProcessing = signal(false);
  readonly currentUser = toSignal(this.auth.currentUser$, {
    initialValue: null,
  });

  readonly context = signal<ManagementContext>('admin');
  readonly pageTitle = computed(() =>
    this.context() === 'nodal'
      ? 'Scope Role Management'
      : 'User & Role Operations'
  );
  readonly workspaceTag = computed(() =>
    this.context() === 'nodal'
      ? 'State / District Control Room'
      : 'Administrative Command Center'
  );
  readonly contextBadge = computed(() =>
    this.context() === 'nodal' ? 'Nodal Officer' : 'Admin'
  );

  readonly roles = signal<SystemRole[]>([]);
  readonly rolesLoading = signal(true);
  readonly rolesError = signal('');
  readonly availableRoles = computed(() =>
    [...this.roles()]
      .filter((role) => !this.isAdminRole(role))
      .sort((a, b) => (a.hierarchyLevel ?? 0) - (b.hierarchyLevel ?? 0))
  );

  readonly selectedRole = signal<SystemRole | null>(null);
  readonly assignableUsers = signal<ManagedUserSummary[]>([]);
  readonly assignableLoading = signal(false);
  readonly assignableError = signal('');

  readonly selectedUser = signal<ManagedUserSummary | null>(null);
  readonly userRoles = signal<SystemRole[]>([]);
  readonly userRolesLoading = signal(false);
  readonly userRolesError = signal('');

  readonly searchTerm = signal('');
  readonly filteredUsers = computed(() => {
    const users = this.assignableUsers();
    const search = this.searchTerm().trim().toLowerCase();
    if (!search) {
      return users;
    }
    return users.filter(
      (user) =>
        user.name.toLowerCase().includes(search) ||
        (user.email ?? '').toLowerCase().includes(search) ||
        (user.mobile ?? '').toLowerCase().includes(search)
    );
  });
  readonly assignmentInProgress = signal(false);
  readonly removalInProgress = signal<number | null>(null);
  readonly statusMessage = signal('');
  readonly actionError = signal('');

  ngOnInit(): void {
    const currentUser = this.auth.currentUser;
    console.log('Current user roles', currentUser?.roles);
    this.route.data
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe((data) => {
        const context = data?.['context'] === 'nodal' ? 'nodal' : 'admin';
        this.context.set(context);
      });
    this.loadRoles();
  }

  selectRole(role: SystemRole): void {
    if (this.isAdminRole(role)) {
      this.actionError.set('Admin role cannot be selected for assignment.');
      return;
    }
    this.selectedUser.set(null);
    this.userRoles.set([]);
    this.userRolesError.set('');
    this.statusMessage.set('');
    this.actionError.set('');
    this.selectedRole.set(role);
    if (typeof role.id !== 'number') {
      this.assignableUsers.set([]);
      this.assignableError.set('Role identifier missing; cannot load users.');
      return;
    }
    this.loadAssignableUsers(role.id);
  }

  selectUser(user: ManagedUserSummary): void {
    this.selectedUser.set(user);
    this.statusMessage.set('');
    this.actionError.set('');
    this.loadRolesForUser(user.id);
  }

  assignSelectedRole(): void {
    const currentUser = this.selectedUser();
    const role = this.selectedRole();
    if (!currentUser || !role || typeof role.id !== 'number') {
      this.actionError.set('Select a user and role before assigning.');
      return;
    }
    this.assignmentInProgress.set(true);
    this.statusMessage.set('');
    this.actionError.set('');

    this.userRolesService
      .assignRoleToUser(currentUser.id, role.id)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (response) => {
          this.assignmentInProgress.set(false);
          this.statusMessage.set(
            response?.message ?? 'Role assigned successfully.'
          );
          this.loadRolesForUser(currentUser.id);
        },
        error: (error) => {
          this.assignmentInProgress.set(false);
          this.actionError.set(
            error?.error ?? 'Unable to assign role. Check permissions.'
          );
        },
      });
  }

  removeRole(role: SystemRole): void {
    const currentUser = this.selectedUser();
    if (!currentUser || typeof role.id !== 'number') {
      this.actionError.set('Missing role identifier for revocation.');
      return;
    }
    this.removalInProgress.set(role.id);
    this.statusMessage.set('');
    this.actionError.set('');
    this.userRolesService
      .removeRoleFromUser(currentUser.id, role.id)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (response) => {
          this.removalInProgress.set(null);
          this.statusMessage.set(
            response?.message ?? 'Role removed successfully.'
          );
          this.loadRolesForUser(currentUser.id);
        },
        error: (error) => {
          this.removalInProgress.set(null);
          this.actionError.set(
            error?.error ?? 'Unable to remove role for this user.'
          );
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
          const list = roles ?? [];
          this.roles.set(list);
          this.rolesLoading.set(false);
          const filtered = this.availableRoles();
          if (filtered.length) {
            const defaultRole =
              filtered.find((role) => typeof role.id === 'number') ??
              filtered[0];
            this.selectRole(defaultRole);
          }
        },
        error: () => {
          this.rolesLoading.set(false);
          this.rolesError.set('Unable to load roles at the moment.');
          this.roles.set([]);
        },
      });
  }

  private loadAssignableUsers(roleId: number): void {
    this.assignableLoading.set(true);
    this.assignableError.set('');
    this.assignableUsers.set([]);
    this.userRoles.set([]);
    this.selectedUser.set(null);
    this.userRolesError.set('');
    this.userRolesLoading.set(false);
    this.userRolesService
      .getAssignableUsers(roleId)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (users) => {
          this.assignableUsers.set(users ?? []);
          this.assignableLoading.set(false);
        },
        error: (error) => {
          this.assignableLoading.set(false);
          this.assignableError.set(
            error?.error ?? 'Unable to fetch assignable users.'
          );
        },
      });
  }

  private loadRolesForUser(userId: string): void {
    this.userRolesLoading.set(true);
    this.userRolesError.set('');
    this.userRolesService
      .getRolesForUser(userId)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (roles) => {
          this.userRoles.set(roles ?? []);
          this.userRolesLoading.set(false);
        },
        error: (error) => {
          this.userRoles.set([]);
          this.userRolesLoading.set(false);
          this.userRolesError.set(
            error?.error ?? 'Unable to fetch roles for this user.'
          );
        },
      });
  }

  getSelectedRoleValue(): string {
    const role = this.selectedRole();
    return role ? this.roleOptionValue(role) : '';
  }

  handleRoleChange(event: Event): void {
    const select = event.target as HTMLSelectElement | null;
    const value = select?.value;
    if (!value) {
      return;
    }
    const role = this.availableRoles().find(
      (candidate) => this.roleOptionValue(candidate) === value
    );
    if (role) {
      this.selectRole(role);
    }
  }

  handleSearchInput(event: Event): void {
    const input = event.target as HTMLInputElement | null;
    this.searchTerm.set(input?.value ?? '');
  }

  roleOptionValue(role: SystemRole): string {
    return typeof role.id === 'number' ? String(role.id) : role.roleName;
  }

  private isAdminRole(role: SystemRole | null | undefined): boolean {
    if (!role) {
      return false;
    }
    const key = role.roleKey?.toUpperCase();
    if (key === 'ADM' || key === 'ADMIN') {
      return true;
    }
    const name = role.roleName?.toUpperCase() ?? '';
    return name === 'ADMIN' || name.includes('MASTER ADMIN');
  }
}
