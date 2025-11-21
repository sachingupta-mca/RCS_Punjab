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
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { StaffShellComponent } from '../../shared/components/staff-shell/staff-shell.component';
import {
  ADMIN_NAV_ITEMS,
  STAFF_SUPPORT_ITEMS,
} from '../../shared/config/staff-navigation';
import { RoleService } from '../../core/services/role.service';
import { UserRolesService } from '../../core/services/user-roles.service';
import { ManagedUserSummary } from '../../core/models/user.models';
import { SystemRole } from '../../core/models/role.models';
import { ActivatedRoute } from '@angular/router';
import {
  SidebarMenuItem,
  SidebarSupportItem,
} from '../../shared/models/sidebar-menu.models';
type ManagementContext = 'admin' | 'nodal';

@Component({
  selector: 'app-user-role-management',
  standalone: true,
  imports: [CommonModule, StaffShellComponent],
  templateUrl: './user-role-management.component.html',
  styleUrl: './user-role-management.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class UserRoleManagementComponent implements OnInit {
  private readonly roleService = inject(RoleService);
  private readonly userRolesService = inject(UserRolesService);
  private readonly destroyRef = inject(DestroyRef);
  private readonly route = inject(ActivatedRoute);

  readonly context = signal<ManagementContext>('admin');
  readonly navItems = computed(() => ADMIN_NAV_ITEMS);
  readonly supportItems = STAFF_SUPPORT_ITEMS;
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
  readonly assignmentInProgress = signal(false);
  readonly removalInProgress = signal<number | null>(null);
  readonly statusMessage = signal('');
  readonly actionError = signal('');

  ngOnInit(): void {
    this.route.data
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe((data) => {
        const context = data?.['context'] === 'nodal' ? 'nodal' : 'admin';
        this.context.set(context);
      });
    this.loadRoles();
  }

  selectRole(role: SystemRole): void {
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
          if (list.length) {
            const defaultRole =
              list.find((role) => typeof role.id === 'number') ?? list[0];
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
    const role = this.roles().find(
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
}
