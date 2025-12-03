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
} from '../../core/models/user.models';
import {
  CircleOption,
  DistrictOption,
  TehsilOption,
} from '../../core/models/location.models';
import { AuthService } from '../../core/services/auth.service';
import { hasSystemWideAccess, isStaffUser } from '../../core/utils/user-access';
import { PortalShellComponent } from '../../shared/components/portal-shell/portal-shell.component';
import { Router } from '@angular/router';
import { LocationService } from '../../core/services/location.service';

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
  readonly editForm = this.fb.group({
    name: ['', [Validators.required, Validators.maxLength(256)]],
    userType: [{ value: '', disabled: true }],
    district: ['', [Validators.required]],
    tehsil: ['', [Validators.required]],
    circle: ['', [Validators.required]],
  });
  readonly passwordForm = this.fb.group({
    password: ['', [Validators.required, Validators.minLength(8)]],
    confirmPassword: ['', [Validators.required, Validators.minLength(8)]],
  });

  readonly districtOptions = signal<DistrictOption[]>([]);
  readonly tehsilOptions = signal<TehsilOption[]>([]);
  readonly circleOptions = signal<CircleOption[]>([]);
  readonly locationLoading = signal(false);
  readonly locationError = signal('');
  private locationReady = false;

  readonly canViewGlobal = computed(() =>
    hasSystemWideAccess(this.currentUser())
  );

  readonly activeUsers = computed(() =>
    this.viewMode() === 'global' ? this.globalUsers() : this.scopeUsers()
  );

  readonly filteredUsers = computed(() => {
    const list = this.activeUsers();
    const search = this.searchTerm().trim().toLowerCase();
    const status = this.statusFilter();
    return list.filter((user) => {
      const matchesSearch =
        !search ||
        user.name.toLowerCase().includes(search) ||
        (user.email ?? '').toLowerCase().includes(search) ||
        (user.mobile ?? '').toLowerCase().includes(search) ||
        (user.district ?? '').toLowerCase().includes(search);
      const isActive = user.isActive;
      console.log(isActive);
      const matchesStatus =
        status === 'all' ||
        (status === 'active' && isActive === true) ||
        (status === 'inactive' && isActive === false);
      return matchesSearch && matchesStatus;
    });
  });

  readonly totalUsers = computed(() => this.activeUsers().length);
  readonly staffCount = computed(
    () => this.activeUsers().filter((user) => isStaffUser(user.userType)).length
  );
  readonly applicantCount = computed(
    () =>
      this.activeUsers().filter((user) => !isStaffUser(user.userType)).length
  );
  readonly coverageCount = computed(
    () =>
      new Set(
        this.activeUsers()
          .map((user) => user.district?.toLowerCase())
          .filter((value): value is string => Boolean(value))
      ).size
  );

  ngOnInit(): void {
    this.registerLocationListeners();
    this.loadLocationHierarchy();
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
    if (
      this.viewMode() === mode &&
      (mode === 'global' ? this.globalUsers().length : this.scopeUsers().length)
    ) {
      this.viewMode.set(mode);
      this.error.set('');
      return;
    }
    this.loadUsers(mode);
  }

  refresh(): void {
    this.loadUsers(this.viewMode());
  }

  handleSearch(event: Event): void {
    const input = event.target as HTMLInputElement | null;
    this.searchTerm.set(input?.value ?? '');
  }

  selectUser(user: ManagedUserSummary): void {
    this.selectedUser.set(user);
    this.actionMenuUserId.set(null);
    this.editForm.patchValue({
      name: user.name || '',
      userType: user.userType || '',
      district: user.district || '',
      tehsil: user.tehsil || '',
      circle: user.circle || '',
    });
    this.syncLocationSelections();
    this.passwordForm.reset({
      password: '',
      confirmPassword: '',
    });
  }

  trackByUserId(_: number, user: ManagedUserSummary): string {
    return user.id;
  }

  setStatusFilter(event: Event): void {
    const target = event.target as HTMLSelectElement | null;
    const value = (target?.value as StatusFilter) ?? 'all';
    this.statusFilter.set(value);
  }

  saveProfile(): void {
    const user = this.selectedUser();
    if (!user) return;
    if (this.editForm.invalid) {
      this.editForm.markAllAsTouched();
      return;
    }
    const raw = this.editForm.getRawValue();
    const payload: AdminUserUpdatePayload = {
      ...raw,
    };
    this.performAction(user.id, () =>
      this.userService.updateUserByAdmin(user.id, payload)
    );
    console.log(payload);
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
      this.userService.resetPasswordByAdmin(user.id, payload)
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

    const source$ =
      mode === 'global'
        ? this.userService.getAllUsers()
        : this.userService.getAllUsersUnderMe();

    source$.pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: (users) => {
        const list = this.normalizeUsers(users ?? []);
        if (mode === 'global') {
          this.globalUsers.set(list);
        } else {
          this.scopeUsers.set(list);
        }
        this.loading.set(false);
      },
      error: () => {
        this.loading.set(false);
        this.error.set(
          mode === 'global'
            ? 'Unable to load all users right now.'
            : 'Unable to fetch workspace users.'
        );
        if (mode === 'global') {
          this.globalUsers.set([]);
        } else {
          this.scopeUsers.set([]);
        }
      },
    });
  }

  toggleActionMenu(userId: string): void {
    this.actionMenuUserId.update((current) =>
      current === userId ? null : userId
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
      this.userService.resetPasswordByAdmin(user.id, payload)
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
        'Delete this user? This action cannot be undone and will revoke access.'
      )
    ) {
      return;
    }
    this.performAction(user.id, () => this.userService.deleteUser(user.id));
  }

  private performAction(
    userId: string,
    action: () => ReturnType<UserService['deactivateUser']>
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
            err?.error || 'Unable to complete the action right now.'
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

  private normalizeUserType(value: unknown): string | number {
    if (typeof value === 'number') {
      return value;
    }

    const normalized = value?.toString().trim().toLowerCase();
    if (!normalized) {
      return 0;
    }

    const roleMap: Record<string, number> = {
      applicant: 0,
      societyuseradmin: 1,
      dealinghandclerk: 2,
      accountofficer: 3,
      inspector: 4,
      auditinspector: 5,
      srauditor: 6,
      assistantregistrar: 7,
      deputyregistrar: 8,
      jointregistrar: 9,
      chiefauditor: 10,
      registrarrcs: 11,
      nodalofficer: 12,
      liquidator: 13,
      returningofficer: 14,
      systemadministratornic: 15,
      admin: 16,
    };

    if (normalized in roleMap) {
      return roleMap[normalized];
    }

    const numeric = Number(normalized);
    if (Number.isFinite(numeric)) {
      return numeric;
    }

    return normalized;
  }

  private loadLocationHierarchy(): void {
    this.locationLoading.set(true);
    this.locationError.set('');
    this.locationService
      .getPunjabHierarchy()
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (hierarchy) => {
          this.locationLoading.set(false);
          this.locationReady = true;
          this.districtOptions.set(hierarchy.districts ?? []);
          this.syncLocationSelections();
        },
        error: () => {
          this.locationLoading.set(false);
          this.locationError.set('Unable to load locations right now.');
          this.districtOptions.set([]);
          this.tehsilOptions.set([]);
          this.circleOptions.set([]);
        },
      });
  }

  private registerLocationListeners(): void {
    this.editForm.controls.district.valueChanges
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe((value) => this.handleDistrictSelection(value));

    this.editForm.controls.tehsil.valueChanges
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe((value) => this.handleTehsilSelection(value));
  }

  private handleDistrictSelection(districtId: string | null): void {
    if (!this.locationReady) {
      return;
    }
    const district = this.districtOptions().find(
      (entry) => entry.id === districtId
    );
    const tehsils = district?.tehsils ?? [];
    this.tehsilOptions.set(tehsils);

    const tehsilControl = this.editForm.controls.tehsil;
    const tehsilMatch = tehsils.find(
      (option: TehsilOption) => option.id === tehsilControl.value
    );
    if (!tehsilMatch) {
      tehsilControl.setValue(tehsils[0]?.id ?? '', { emitEvent: false });
    }
    this.handleTehsilSelection(tehsilControl.value);
  }

  private handleTehsilSelection(tehsilId: string | null): void {
    if (!this.locationReady) {
      return;
    }
    const tehsils = this.tehsilOptions();
    const tehsil = tehsils.find((entry) => entry.id === tehsilId);
    const circles = tehsil?.circles ?? [];
    this.circleOptions.set(circles);

    const circleControl = this.editForm.controls.circle;
    const circleMatch = circles.find(
      (option: CircleOption) => option.id === circleControl.value
    );
    if (!circleMatch) {
      circleControl.setValue(circles[0]?.id ?? '', { emitEvent: false });
    }
  }

  private syncLocationSelections(): void {
    if (!this.locationReady) {
      return;
    }
    const districtValue = this.editForm.controls.district.value;
    this.handleDistrictSelection(districtValue);
    const tehsilValue = this.editForm.controls.tehsil.value;
    this.handleTehsilSelection(tehsilValue);
  }
}
