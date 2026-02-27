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
import {
  NonNullableFormBuilder,
  ReactiveFormsModule,
  Validators,
} from '@angular/forms';
import { takeUntilDestroyed, toSignal } from '@angular/core/rxjs-interop';
import { UserService } from '../../core/services/user.service';
import {
  AdminPasswordResetPayload,
  AdminUserUpdatePayload,
  ManagedUserSummary,
  RegisterOfficerPayload,
} from '../../core/models/user.models';
import {
  DivisionOption,
  DistrictOption,
  BlockOption,
  CircleOption,
} from '../../core/models/location.models';
import { AuthService } from '../../core/services/auth.service';
import { hasSystemWideAccess } from '../../core/utils/user-access';
import { PortalShellComponent } from '../../shared/components/portal-shell/portal-shell.component';
import { Router } from '@angular/router';
import { LocationService } from '../../core/services/location.service';
import { RoleService } from '../../core/services/role.service';
import { SystemRole } from '../../core/models/role.models';

type ViewMode = 'scope' | 'global';
type StatusFilter = 'all' | 'active' | 'inactive';

@Component({
  selector: 'app-managed-users',
  standalone: true,
  imports: [
    CommonModule,
    RouterLink,
    ReactiveFormsModule,
    PortalShellComponent,
  ],
  templateUrl: './managed-users.component.html',
  styleUrl: './managed-users.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ManagedUsersComponent implements OnInit {
  private readonly userService = inject(UserService);
  private readonly authService = inject(AuthService);
  private readonly router = inject(Router);
  private readonly destroyRef = inject(DestroyRef);
  private readonly fb = inject(NonNullableFormBuilder);
  private readonly locationService = inject(LocationService);
  private readonly roleService = inject(RoleService);
  private searchDebounceId: ReturnType<typeof setTimeout> | null = null;
  private readonly searchDebounceMs = 300;

  readonly roles = signal<SystemRole[]>([]);
  readonly rolesLoading = signal(true);
  readonly rolesError = signal('');

  readonly availableRoles = computed(() =>
    [...this.roles()]
      .filter((role) => {
        const name = role.roleName?.toUpperCase() ?? '';
        // console.log(name);
        // remove the !name.includes('LIQUIDATOR') if you want to show liquidator in the list
        return (
          !name.includes('ADMIN') &&
          !name.includes('SYSTEM ADMINISTRATOR') &&
          !name.includes('NODALOFFICER') &&
          !name.includes('LIQUIDATOR') &&
          !name.includes('RETURNING OFFICER') &&
          !name.includes('SR AUDITOR') &&
          !name.includes('APPLICANT') &&
          !name.includes('SOCIETY USER')
        );
      })
      .sort((a, b) => (a.hierarchyLevel ?? 0) - (b.hierarchyLevel ?? 0)),
  );

  readonly currentUser = toSignal(this.authService.currentUser$, {
    initialValue: null,
  });

  readonly scopeUsers = signal<ManagedUserSummary[]>([]);
  readonly globalUsers = signal<ManagedUserSummary[]>([]);
  readonly viewMode = signal<ViewMode>('scope');
  readonly loading = signal(false);
  readonly error = signal('');
  readonly searchTerm = signal('');
  readonly selectedUser = signal<ManagedUserSummary | null>(null);
  readonly actionMessage = signal('');
  readonly actionError = signal('');
  readonly actionBusyUserId = signal<string | null>(null);
  readonly actionMenuUserId = signal<string | null>(null);
  readonly statusFilter = signal<StatusFilter>('all');
  readonly currentPage = signal(1);
  readonly pageSize = signal(10);
  readonly totalCount = signal(0);
  readonly editForm = this.fb.group({
    name: ['', [Validators.required, Validators.maxLength(256)]],
  });
  readonly passwordForm = this.fb.group({
    password: ['', [Validators.required, Validators.minLength(8)]],
    confirmPassword: ['', [Validators.required, Validators.minLength(8)]],
  });

  // ── Create User signals & form ──────────────────────────────────────────
  readonly showCreateModal = signal(false);
  readonly createSaving = signal(false);
  readonly createError = signal('');
  readonly createForm = this.fb.group({
    name: ['', [Validators.required, Validators.maxLength(256)]],
    mobileNumber: ['', [Validators.pattern('^[0-9]{10}$')]],
    email: ['', [Validators.email]],
    password: ['', [Validators.required, Validators.minLength(8)]],
    confirmPassword: ['', [Validators.required, Validators.minLength(8)]],
    roleKey: ['', [Validators.required]],
  });

  // ── Location cascade signals ───────────────────────────────────────────
  readonly divisionOptions = signal<DivisionOption[]>([]);
  readonly allDistricts = signal<DistrictOption[]>([]);
  readonly allBlocks = signal<BlockOption[]>([]);
  readonly districtOptions = signal<DistrictOption[]>([]);
  readonly blockOptions = signal<BlockOption[]>([]);
  readonly circleOptions = signal<CircleOption[]>([]);

  // Selected IDs (multi-select — stored as Set<string> for O(1) toggle)
  readonly selectedDivisionIds = signal<Set<string>>(new Set());
  readonly selectedDistrictIds = signal<Set<string>>(new Set());
  readonly selectedBlockIds = signal<Set<string>>(new Set());
  readonly selectedCircleIds = signal<Set<string>>(new Set());

  readonly locationLoading = signal(false);
  readonly locationError = signal('');
  readonly locationSaving = signal(false);

  readonly canViewGlobal = computed(() =>
    hasSystemWideAccess(this.currentUser()),
  );

  readonly activeUsers = computed(() =>
    this.viewMode() === 'global' ? this.globalUsers() : this.scopeUsers(),
  );

  readonly filteredUsers = computed(() => this.activeUsers());

  readonly totalPages = computed(() => {
    const total = this.totalCount();
    const size = this.pageSize();
    return Math.max(1, Math.ceil(total / size));
  });

  readonly pageStart = computed(() => {
    const total = this.totalCount();
    if (!total) {
      return 0;
    }
    return (this.currentPage() - 1) * this.pageSize() + 1;
  });

  readonly pageEnd = computed(() => {
    const total = this.totalCount();
    if (!total) {
      return 0;
    }
    return Math.min(
      total,
      (this.currentPage() - 1) * this.pageSize() + this.activeUsers().length,
    );
  });

  readonly pagedUsers = computed(() => this.activeUsers());

  readonly totalUsers = computed(() => this.totalCount());
  readonly staffCount = computed(() => this.totalCount());
  readonly applicantCount = computed(() => this.totalCount());
  readonly coverageCount = computed(
    () =>
      new Set(
        this.activeUsers()
          .map((user) => user.district?.toLowerCase())
          .filter((value): value is string => Boolean(value)),
      ).size,
  );

  ngOnInit(): void {
    this.registerLocationListeners();
    this.loadLocationHierarchy();
    this.loadRoles();
    this.loadUsers('scope');
    this.authService
      .loadCurrentUser()
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe();
  }

  switchView(mode: ViewMode): void {
    if (mode === 'global' && !this.canViewGlobal()) {
      return;
    }
    this.currentPage.set(1);
    this.loadUsers(mode);
  }

  refresh(): void {
    this.currentPage.set(1);
    this.loadUsers(this.viewMode());
  }

  handleSearch(event: Event): void {
    const input = event.target as HTMLInputElement | null;
    this.searchTerm.set(input?.value ?? '');
    this.currentPage.set(1);
    this.queueSearch();
  }

  selectUser(user: ManagedUserSummary): void {
    this.selectedUser.set(user);
    this.actionMenuUserId.set(null);
    this.editForm.patchValue({
      name: user.name || '',
    });
    this.loadUserAssignments(user.id);
    this.passwordForm.reset({
      password: '',
      confirmPassword: '',
    });
  }

  trackByUserId(_: number, user: ManagedUserSummary): string {
    return user.id;
  }

  previousPage(): void {
    this.setPage(this.currentPage() - 1);
  }

  nextPage(): void {
    this.setPage(this.currentPage() + 1);
  }

  setPage(page: number): void {
    const total = this.totalPages();
    const safePage = Math.min(Math.max(page, 1), total);
    this.currentPage.set(safePage);
    this.loadUsers(this.viewMode());
  }

  private queueSearch(): void {
    if (this.searchDebounceId) {
      clearTimeout(this.searchDebounceId);
    }

    this.searchDebounceId = setTimeout(() => {
      this.searchDebounceId = null;
      this.loadUsers(this.viewMode());
    }, this.searchDebounceMs);
  }

  setStatusFilter(event: Event): void {
    const target = event.target as HTMLSelectElement | null;
    const value = (target?.value as StatusFilter) ?? 'all';
    this.statusFilter.set(value);
    this.currentPage.set(1);
    this.loadUsers(this.viewMode());
  }

  saveProfile(): void {
    const user = this.selectedUser();
    if (!user) return;
    if (this.editForm.invalid) {
      this.editForm.markAllAsTouched();
      return;
    }
    const raw = this.editForm.getRawValue();
    const payload: AdminUserUpdatePayload = { ...raw };

    // Save basic profile
    this.performAction(user.id, () =>
      this.userService.updateUserByAdmin(user.id, payload),
    );

    // Build comma-separated location codes from selected IDs
    const locationPayload = {
      stateCodes: '3', // Punjab — fixed for this deployment
      divisionCodes: [...this.selectedDivisionIds()].join(','),
      districtCodes: [...this.selectedDistrictIds()].join(','),
      blockCodes: [...this.selectedBlockIds()].join(','),
      circleCodes: [...this.selectedCircleIds()].join(','),
    };
    this.locationSaving.set(true);
    this.locationService
      .updateUserAssignments(user.id, locationPayload)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: () => this.locationSaving.set(false),
        error: () => {
          this.locationSaving.set(false);
          this.actionError.set('Location save failed.');
        },
      });
  }

  // ── Create User Modal Actions ──────────────────────────────────────────

  openCreateModal(): void {
    this.createForm.reset({
      name: '',
      mobileNumber: '',
      email: '',
      password: '',
      confirmPassword: '',
      roleKey: '',
    });
    this.createError.set('');
    this.showCreateModal.set(true);
    // Reset location selections for new user
    this.selectedDivisionIds.set(new Set());
    this.selectedDistrictIds.set(new Set());
    this.selectedBlockIds.set(new Set());
    this.selectedCircleIds.set(new Set());
    this.updateCascadeOptions();
  }

  closeCreateModal(): void {
    this.showCreateModal.set(false);
  }

  submitCreateUser(): void {
    if (this.createForm.invalid) {
      this.createForm.markAllAsTouched();
      this.createError.set('Please fill out all required fields correctly.');
      return;
    }

    const value = this.createForm.getRawValue();

    if (!value.mobileNumber && !value.email) {
      this.createError.set('Either Mobile Number or Email is required.');
      return;
    }

    if (value.password !== value.confirmPassword) {
      this.createError.set('Passwords do not match.');
      return;
    }

    const hasLocation =
      this.selectedDivisionIds().size > 0 ||
      this.selectedDistrictIds().size > 0 ||
      this.selectedBlockIds().size > 0 ||
      this.selectedCircleIds().size > 0;

    if (!hasLocation) {
      this.createError.set(
        'Please select at least one geographic jurisdiction.',
      );
      return;
    }

    this.createError.set('');
    this.createSaving.set(true);

    const payload: RegisterOfficerPayload = {
      name: value.name,
      mobileNumber: value.mobileNumber || undefined,
      email: value.email || undefined,
      password: value.password,
      confirmPassword: value.confirmPassword,
      roleKey: value.roleKey,
      stateCodes: '3', // Default Punjab
      divisionCodes: [...this.selectedDivisionIds()].join(',') || undefined,
      districtCodes: [...this.selectedDistrictIds()].join(',') || undefined,
      blockCodes: [...this.selectedBlockIds()].join(',') || undefined,
      circleCodes: [...this.selectedCircleIds()].join(',') || undefined,
    };

    this.userService
      .registerInternalUser(payload)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: () => {
          this.createSaving.set(false);
          this.closeCreateModal();
          this.refresh();
        },
        error: (err) => {
          this.createSaving.set(false);
          this.createError.set(
            err?.error || err?.message || 'Failed to create user.',
          );
        },
      });
  }

  submitPasswordReset(): void {
    const user = this.selectedUser();

    if (!user) return;
    if (this.passwordForm.invalid) {
      this.passwordForm.markAllAsTouched();
      this.actionError.set('Invalid Password.');
      return;
    }
    console.log(user);
    const payload = this.passwordForm.getRawValue();
    if (payload.password !== payload.confirmPassword) {
      this.actionError.set('Passwords must match.');
      return;
    }
    this.performAction(user.id, () =>
      this.userService.resetPasswordByAdmin(user.id, payload),
    );
  }

  private loadUsers(mode: ViewMode): void {
    if (mode === 'global' && !this.canViewGlobal()) {
      return;
    }
    this.viewMode.set(mode);
    this.loading.set(true);
    this.error.set('');
    this.selectedUser.set(null);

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

        const list = this.normalizeUsers(result?.items ?? []);
        if (mode === 'global') {
          this.globalUsers.set(list);
        } else {
          this.scopeUsers.set(list);
        }
        this.totalCount.set(totalCount);
        this.currentPage.set(result?.page ?? page);
        this.loading.set(false);
      },
      error: () => {
        this.loading.set(false);
        this.error.set(
          mode === 'global'
            ? 'Unable to load all users right now.'
            : 'Unable to fetch workspace users.',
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

  toggleActionMenu(userId: string): void {
    this.actionMenuUserId.update((current) =>
      current === userId ? null : userId,
    );
  }

  navigateToEditProfile(user: ManagedUserSummary): void {
    this.router.navigate(['/dashboard/profile'], {
      queryParams: { userId: user.id },
    });
  }

  resetPassword(user: ManagedUserSummary): void {
    const password = prompt('Enter new password for this user');
    if (!password) {
      return;
    }
    const confirmPassword = prompt('Confirm the new password');
    if (!confirmPassword) {
      return;
    }
    const payload: AdminPasswordResetPayload = {
      password,
      confirmPassword,
    };
    this.performAction(user.id, () =>
      this.userService.resetPasswordByAdmin(user.id, payload),
    );
  }

  deactivateUser(user: ManagedUserSummary): void {
    if (!confirm('Deactivate this user?')) {
      return;
    }
    this.performAction(user.id, () => this.userService.deactivateUser(user.id));
  }

  activateUser(user: ManagedUserSummary): void {
    if (!confirm('Activate this user?')) {
      return;
    }
    this.performAction(user.id, () => this.userService.activateUser(user.id));
  }

  deleteUser(user: ManagedUserSummary): void {
    if (
      !confirm(
        'Delete this user? This action cannot be undone and will revoke access.',
      )
    ) {
      return;
    }
    this.performAction(user.id, () => this.userService.deleteUser(user.id));
  }

  private performAction(
    userId: string,
    action: () => ReturnType<UserService['deactivateUser']>,
  ): void {
    this.actionMessage.set('');
    this.actionError.set('');
    this.actionBusyUserId.set(userId);
    action()
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (res: any) => {
          this.actionMessage.set(res?.message || 'Action completed.');
          this.actionError.set('');
          this.actionMenuUserId.set(null);
          this.refresh();
        },
        error: (err) => {
          this.actionError.set(
            err?.error || 'Unable to complete the action right now.',
          );
        },
      })
      .add(() => {
        this.actionBusyUserId.set(null);
      });
  }

  private normalizeUsers(users: ManagedUserSummary[]): ManagedUserSummary[] {
    return users.map((user) => ({
      ...user,
      isActive: this.normalizeIsActive(user.isActive),
    }));
  }

  private normalizeIsActive(value: unknown): boolean {
    if (typeof value === 'boolean') {
      return value;
    }
    if (typeof value === 'number') {
      return value !== 0;
    }
    if (typeof value === 'string') {
      const normalized = value.trim().toLowerCase();
      if (['active', 'true', '1', 'yes', 'y', 'enabled'].includes(normalized)) {
        return true;
      }
      if (
        [
          'inactive',
          'false',
          '0',
          'no',
          'n',
          'disabled',
          'deactive',
          'deactivated',
          'de-activated',
        ].includes(normalized)
      ) {
        return false;
      }
    }
    // Default to active when API omits the flag so the UI doesn't show "Unknown".
    return true;
  }

  private loadLocationHierarchy(): void {
    this.locationLoading.set(true);
    this.locationError.set('');
    this.locationService
      .getFullHierarchy()
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (hierarchy) => {
          this.locationLoading.set(false);
          this.divisionOptions.set(hierarchy.divisions ?? []);
          this.allDistricts.set(hierarchy.districts ?? []);
          this.allBlocks.set(hierarchy.blocks ?? []);
        },
        error: () => {
          this.locationLoading.set(false);
          this.locationError.set('Unable to load locations right now.');
        },
      });
  }

  private loadUserAssignments(userId: string): void {
    this.locationLoading.set(true);
    this.locationService
      .getUserAssignments(userId)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (resp) => {
          // Parse comma-separated codes into Sets for the cascade UI
          const toSet = (s: string) =>
            new Set(
              s
                ? s
                    .split(',')
                    .map((c) => c.trim())
                    .filter(Boolean)
                : [],
            );
          this.selectedDivisionIds.set(toSet(resp.divisionCodes));
          this.selectedDistrictIds.set(toSet(resp.districtCodes));
          this.selectedBlockIds.set(toSet(resp.blockCodes));
          this.selectedCircleIds.set(toSet(resp.circleCodes));
          this.locationLoading.set(false);
          this.updateCascadeOptions();
        },
        error: () => this.locationLoading.set(false),
      });
  }

  // ── Cascade toggle helpers ──────────────────────────────────────────────

  toggleDivision(id: string): void {
    this.selectedDivisionIds.update((s) => {
      const next = new Set(s);
      next.has(id) ? next.delete(id) : next.add(id);
      return next;
    });
    // Reset downstream selections when divisions change
    this.selectedDistrictIds.set(new Set());
    this.selectedBlockIds.set(new Set());
    this.selectedCircleIds.set(new Set());
    this.updateCascadeOptions();
  }

  toggleDistrict(id: string): void {
    this.selectedDistrictIds.update((s) => {
      const next = new Set(s);
      next.has(id) ? next.delete(id) : next.add(id);
      return next;
    });
    this.selectedBlockIds.set(new Set());
    this.selectedCircleIds.set(new Set());
    this.updateCascadeOptions();
  }

  toggleBlock(id: string): void {
    this.selectedBlockIds.update((s) => {
      const next = new Set(s);
      next.has(id) ? next.delete(id) : next.add(id);
      return next;
    });
    this.selectedCircleIds.set(new Set());
    this.updateCascadeOptions();
  }

  toggleCircle(id: string): void {
    this.selectedCircleIds.update((s) => {
      const next = new Set(s);
      next.has(id) ? next.delete(id) : next.add(id);
      return next;
    });
  }

  isDivisionSelected(id: string): boolean {
    return this.selectedDivisionIds().has(id);
  }

  isDistrictSelected(id: string): boolean {
    return this.selectedDistrictIds().has(id);
  }

  isBlockSelected(id: string): boolean {
    return this.selectedBlockIds().has(id);
  }

  isCircleSelected(id: string): boolean {
    return this.selectedCircleIds().has(id);
  }

  private updateCascadeOptions(): void {
    const divIds = this.selectedDivisionIds();
    const divisions = this.divisionOptions();

    // Filter districts by selected divisions
    // If no divisions are selected, show all districts
    const districts =
      divIds.size > 0
        ? divisions.filter((d) => divIds.has(d.id)).flatMap((d) => d.districts)
        : this.allDistricts();
    this.districtOptions.set(districts);

    // Filter blocks by selected districts (if none selected, show all districts' blocks)
    const distIds = this.selectedDistrictIds();
    const blocks =
      distIds.size > 0
        ? districts.filter((d) => distIds.has(d.id)).flatMap((d) => d.blocks)
        : districts.flatMap((d) => d.blocks);
    this.blockOptions.set(blocks);

    // Filter circles by selected blocks
    const blkIds = this.selectedBlockIds();
    const circles =
      blkIds.size > 0
        ? blocks.filter((b) => blkIds.has(b.id)).flatMap((b) => b.circles)
        : blocks.flatMap((b) => b.circles);
    this.circleOptions.set(circles);
  }

  private registerLocationListeners(): void {
    /* handled by toggle methods */
  }
  private syncLocationSelections(): void {
    /* handled by loadUserAssignments */
  }

  getDistrictNames(districtCodes: string | undefined | null): string {
    if (!districtCodes) return '—';
    const ids = districtCodes.split(',').map((id) => id.trim());
    const names = ids
      .map((id) => this.allDistricts().find((d) => d.id === id)?.name)
      .filter(Boolean);
    return names.length > 0 ? names.join(', ') : districtCodes;
  }

  getBlockNames(blockCodes: string | undefined | null): string {
    if (!blockCodes) return '—';
    const ids = blockCodes.split(',').map((id) => id.trim());
    const names = ids
      .map((id) => this.allBlocks().find((b) => b.id === id)?.name)
      .filter(Boolean);
    return names.length > 0 ? names.join(', ') : blockCodes;
  }
}
