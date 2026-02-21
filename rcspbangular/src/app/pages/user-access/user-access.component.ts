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
import { Router, RouterLink } from '@angular/router';
import { takeUntilDestroyed, toSignal } from '@angular/core/rxjs-interop';
import { UserService } from '../../core/services/user.service';
import { ManagedUserSummary } from '../../core/models/user.models';
import { RoleService } from '../../core/services/role.service';
import { SystemRole } from '../../core/models/role.models';
import { UserRolesService } from '../../core/services/user-roles.service';
import { hasSystemWideAccess } from '../../core/utils/user-access';
import { AuthService } from '../../core/services/auth.service';
import { ActivatedRoute } from '@angular/router';
import { SelectedUserStateService } from '../../core/services/selected-user-state.service';
import { PortalShellComponent } from '../../shared/components/portal-shell/portal-shell.component';

type ViewMode = 'scope' | 'global';

@Component({
  selector: 'app-user-access',
  standalone: true,
  imports: [CommonModule, RouterLink, PortalShellComponent],
  templateUrl: './user-access.component.html',
  styleUrl: './user-access.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class UserAccessComponent implements OnInit {
  private readonly userService = inject(UserService);
  private readonly roleService = inject(RoleService);
  private readonly userRolesService = inject(UserRolesService);
  private readonly authService = inject(AuthService);
  private readonly destroyRef = inject(DestroyRef);
  private readonly router = inject(Router);
  private readonly route = inject(ActivatedRoute);
  private readonly selectedUserState = inject(SelectedUserStateService);

  readonly currentUser = toSignal(this.authService.currentUser$, {
    initialValue: null,
  });

  readonly scopeUsers = signal<ManagedUserSummary[]>([]);
  readonly globalUsers = signal<ManagedUserSummary[]>([]);
  readonly viewMode = signal<ViewMode>('scope');
  readonly usersLoading = signal(false);
  readonly usersError = signal('');
  readonly searchTerm = signal('');
  readonly pendingUserId = signal<string | null>(null);

  readonly roles = signal<SystemRole[]>([]);
  readonly rolesLoading = signal(true);
  readonly rolesError = signal('');

  readonly currentPage = signal(1);
  readonly pageSize = signal(10);
  readonly totalCount = signal(0);
  readonly statusFilter = signal<string>('');

  readonly selectedUser = signal<ManagedUserSummary | null>(null);
  readonly userRoles = signal<SystemRole[]>([]);
  readonly userRolesLoading = signal(false);
  readonly userRolesError = signal('');
  readonly selectedRoleId = signal('');

  readonly assignmentStatus = signal('');
  readonly assignmentError = signal('');
  readonly assignInProgress = signal(false);
  readonly revokeInProgress = signal<number | null>(null);

  readonly canViewGlobal = computed(() =>
    hasSystemWideAccess(this.currentUser()),
  );

  readonly totalPages = computed(() =>
    Math.max(1, Math.ceil(this.totalCount() / this.pageSize())),
  );

  readonly pageStart = computed(() => {
    const tc = this.totalCount();
    return tc ? (this.currentPage() - 1) * this.pageSize() + 1 : 0;
  });

  readonly pageEnd = computed(() => {
    const tc = this.totalCount();
    return tc
      ? Math.min(
          tc,
          (this.currentPage() - 1) * this.pageSize() +
            this.activeUsers().length,
        )
      : 0;
  });

  readonly activeUsers = computed(() =>
    this.viewMode() === 'global' ? this.globalUsers() : this.scopeUsers(),
  );

  readonly filteredUsers = computed(() => this.activeUsers());

  readonly availableRoles = computed(() =>
    [...this.roles()]
      .filter((role) => !this.isAdminRole(role))
      .sort((a, b) => (a.hierarchyLevel ?? 0) - (b.hierarchyLevel ?? 0)),
  );

  ngOnInit(): void {
    this.loadUsers('scope');
    this.loadRoles();
    this.listenForQuerySelection();
    this.authService
      .loadCurrentUser()
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe();
  }

  switchUserView(mode: ViewMode): void {
    if (mode === 'global' && !this.canViewGlobal()) {
      return;
    }
    if (
      this.viewMode() === mode &&
      (mode === 'global' ? this.globalUsers().length : this.scopeUsers().length)
    ) {
      this.viewMode.set(mode);
      this.usersError.set('');
      this.trySelectPendingUser();
      return;
    }
    this.currentPage.set(1);
    this.loadUsers(mode);
  }

  refreshUsers(): void {
    this.currentPage.set(1);
    this.loadUsers(this.viewMode());
  }

  handleSearch(event: Event): void {
    const input = event.target as HTMLInputElement | null;
    this.searchTerm.set(input?.value ?? '');
    this.currentPage.set(1);
    this.loadUsers(this.viewMode());
  }

  previousPage(): void {
    if (this.currentPage() > 1) {
      this.currentPage.update((p) => p - 1);
      this.loadUsers(this.viewMode());
    }
  }

  nextPage(): void {
    if (this.currentPage() < this.totalPages()) {
      this.currentPage.update((p) => p + 1);
      this.loadUsers(this.viewMode());
    }
  }

  selectUser(user: ManagedUserSummary): void {
    this.selectedUser.set(user);
    this.selectedUserState.setUser(user);
    this.assignmentStatus.set('');
    this.assignmentError.set('');
    this.selectedRoleId.set('');
    this.loadRolesForUser(user.id);
  }

  handleRoleChange(event: Event): void {
    const select = event.target as HTMLSelectElement | null;
    this.selectedRoleId.set(select?.value ?? '');
  }

  assignRole(): void {
    const user = this.selectedUser();
    const selectedRole = this.selectedRoleId();
    if (!user || !selectedRole) {
      this.assignmentError.set('Select a user and role first.');
      return;
    }
    const roleId = Number(selectedRole);
    if (!Number.isFinite(roleId)) {
      this.assignmentError.set(
        'Role identifier missing in API response. Cannot assign.',
      );
      return;
    }

    this.assignInProgress.set(true);
    this.assignmentStatus.set('');
    this.assignmentError.set('');
    this.userRolesService
      .assignRoleToUser(user.id, roleId)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (response) => {
          this.assignInProgress.set(false);
          this.assignmentStatus.set(
            response?.message ?? 'Role assigned successfully.',
          );
          this.loadRolesForUser(user.id);
        },
        error: (error) => {
          this.assignInProgress.set(false);
          this.assignmentError.set(
            error?.error ?? 'Unable to assign role. Check permissions.',
          );
        },
      });
  }

  removeRole(role: SystemRole): void {
    const user = this.selectedUser();
    if (!user || typeof role.id !== 'number') {
      this.assignmentError.set('Unable to remove role without identifier.');
      return;
    }
    this.revokeInProgress.set(role.id);
    this.assignmentStatus.set('');
    this.assignmentError.set('');

    this.userRolesService
      .removeRoleFromUser(user.id, role.id)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (response) => {
          this.revokeInProgress.set(null);
          this.assignmentStatus.set(
            response?.message ?? 'Role removed successfully.',
          );
          this.loadRolesForUser(user.id);
        },
        error: (error) => {
          this.revokeInProgress.set(null);
          this.assignmentError.set(
            error?.error ?? 'Unable to remove role for this user.',
          );
        },
      });
  }

  trackByUserId(_: number, user: ManagedUserSummary): string {
    return user.id;
  }

  trackByRoleId(_: number, role: SystemRole): string {
    return role.roleName ?? String(role.id ?? Math.random());
  }

  private listenForQuerySelection(): void {
    this.route.queryParamMap
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe((params) => {
        const userId = params.get('userId');
        this.pendingUserId.set(userId);
        this.trySelectPendingUser();
      });
  }

  private trySelectPendingUser(): void {
    const userId = this.pendingUserId();
    if (!userId) {
      return;
    }
    const user = this.activeUsers().find(
      (candidate) => candidate.id === userId,
    );
    if (user) {
      this.selectUser(user);
      this.pendingUserId.set(null);
      this.router.navigate([], {
        relativeTo: this.route,
        queryParams: { userId: null },
        queryParamsHandling: 'merge',
      });
    }
  }

  private loadUsers(mode: ViewMode): void {
    if (mode === 'global' && !this.canViewGlobal()) {
      return;
    }
    this.viewMode.set(mode);
    this.usersLoading.set(true);
    this.usersError.set('');
    if (!this.activeUsers().length) {
      this.selectedUser.set(null);
      this.userRoles.set([]);
      this.selectedUserState.setUser(null);
      this.selectedUserState.setRoles([]);
    }
    const page = this.currentPage();
    const pageSize = this.pageSize();
    const search = this.searchTerm().trim();
    const status = this.statusFilter();

    const source$ =
      mode === 'global'
        ? this.userService.getAllUsersPaged({
            page,
            pageSize,
            search,
            status,
          })
        : this.userService.getAllUsersUnderMePaged({
            page,
            pageSize,
            search,
            status,
          });

    source$.pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: (result) => {
        const totalCount = result?.totalCount ?? 0;
        const totalPages = Math.max(1, Math.ceil(totalCount / pageSize));

        if (totalCount > 0 && page > totalPages) {
          this.currentPage.set(totalPages);
          this.loadUsers(mode);
          return;
        }

        const list = result?.items ?? [];
        if (mode === 'global') {
          this.globalUsers.set(list);
        } else {
          this.scopeUsers.set(list);
        }

        this.totalCount.set(totalCount);
        this.currentPage.set(result?.page ?? page);
        this.usersLoading.set(false);
        this.trySelectPendingUser();
      },
      error: () => {
        this.usersLoading.set(false);
        this.usersError.set(
          mode === 'global'
            ? 'Unable to load all users right now.'
            : 'Unable to load users within your scope.',
        );
        if (mode === 'global') {
          this.globalUsers.set([]);
        } else {
          this.scopeUsers.set([]);
        }
        this.totalCount.set(0);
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
          this.roles.set([]);
          this.rolesLoading.set(false);
          this.rolesError.set('Unable to retrieve roles directory.');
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
          this.selectedUserState.setRoles(roles);
          this.userRolesLoading.set(false);
        },
        error: (error) => {
          this.userRoles.set([]);
          this.selectedUserState.setRoles([]);
          this.userRolesLoading.set(false);
          this.userRolesError.set(
            error?.error ?? 'Unable to fetch user role assignments.',
          );
        },
      });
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
