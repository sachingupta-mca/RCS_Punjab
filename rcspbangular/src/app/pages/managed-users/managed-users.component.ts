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
type JurisdictionLevel = 'state' | 'division' | 'district' | 'block' | 'circle';
type CreateRolePolicy = {
  id: string;
  matchRoleKeys: string[];
  allowRoleKeys: string[];
  limit: Exclude<JurisdictionLevel, 'state'>;
  forceTargetScope?: Partial<Record<string, Exclude<JurisdictionLevel, 'state'>>>;
};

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

  private readonly createRolePolicies: CreateRolePolicy[] = [
    {
      id: 'joint-registrar',
      matchRoleKeys: ['jointregistrar', 'jr'],
      allowRoleKeys: ['deputyregistrar'],
      limit: 'district',
    },
    {
      id: 'deputy-registrar',
      matchRoleKeys: ['deputyregistrar', 'dr'],
      allowRoleKeys: [
        'assistantregistrar',
        'accountofficer',
        'dealinghand',
        'inspector',
      ],
      limit: 'district',
      forceTargetScope: {
        assistantregistrar: 'block',
      },
    },
  ];

  readonly availableRoles = computed(() => {
    const policy = this.createRolePolicy();
    const allowed = policy
      ? new Set(policy.allowRoleKeys.map((key) => key.toLowerCase()))
      : null;
    return [...this.roles()]
      .filter((role) => {
        const name = role.roleName?.toUpperCase() ?? '';
        // remove the !name.includes('LIQUIDATOR') if you want to show liquidator in the list
        const baseAllowed =
          !name.includes('ADMIN') &&
          !name.includes('SYSTEM ADMINISTRATOR') &&
          !name.includes('NODALOFFICER') &&
          !name.includes('LIQUIDATOR') &&
          !name.includes('RETURNING OFFICER') &&
          !name.includes('SR AUDITOR') &&
          !name.includes('APPLICANT') &&
          !name.includes('SOCIETY USER');
        if (!baseAllowed) return false;
        if (!allowed) return true;
        return allowed.has(this.normalizeRoleKey(role.roleKey ?? role.roleName));
      })
      .sort((a, b) => (a.hierarchyLevel ?? 0) - (b.hierarchyLevel ?? 0));
  });

  readonly currentUser = toSignal(this.authService.currentUser$, {
    initialValue: null,
  });

  readonly currentUserRoleKeys = computed<Set<string>>(() => {
    const roles = this.currentUser()?.roles ?? [];
    const keys = roles
      .map((role) => this.normalizeRoleKey(role.roleKey ?? role.roleName))
      .filter(Boolean);
    return new Set(keys);
  });

  readonly createRolePolicy = computed<CreateRolePolicy | null>(() => {
    const roleKeys = this.currentUserRoleKeys();
    if (roleKeys.has('admin') || roleKeys.has('systemadministrator')) {
      return null;
    }
    return (
      this.createRolePolicies.find((policy) =>
        policy.matchRoleKeys.some((key) => roleKeys.has(key)),
      ) ?? null
    );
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

  // Selected IDs (multi-select for edit panel — stored as Set<string> for O(1) toggle)
  readonly selectedDivisionIds = signal<Set<string>>(new Set());
  readonly selectedDistrictIds = signal<Set<string>>(new Set());
  readonly selectedBlockIds = signal<Set<string>>(new Set());
  readonly selectedCircleIds = signal<Set<string>>(new Set());

  readonly locationLoading = signal(false);
  readonly locationError = signal('');
  readonly locationSaving = signal(false);

  // ── Create Modal: Jurisdiction tab ────────────────────────────────────
  /** Tracks which tab is active in the Create User modal */
  readonly createJurisdictionTab = signal<'main' | 'additional'>('main');

  // ── Scope Level Enforcement ────────────────────────────────────────────
  // Maps a scopeLevel string from the DB to a numeric rank for comparison.
  // state=0 (no restriction), division=1, district=2, block=3 (max)
  private readonly scopeRank: Record<string, number> = {
    state: 0,
    division: 1,
    district: 2,
    block: 3,
  };

  readonly currentUserDistrictId = computed(() => {
    const district = this.currentUser()?.district ?? '';
    return district ? district.split(',')[0]?.trim() ?? '' : '';
  });

  readonly currentUserBlockId = computed(() => {
    const block = this.currentUser()?.block ?? '';
    return block ? block.split(',')[0]?.trim() ?? '' : '';
  });

  readonly currentUserDivisionId = computed(() => {
    const districtId = this.currentUserDistrictId();
    if (!districtId) return '';
    const byDivision = this.divisionOptions().find((div) =>
      div.districts?.some((dist) => dist.id === districtId),
    );
    if (byDivision?.id) return byDivision.id;
    const district = this.allDistricts().find((dist) => dist.id === districtId);
    if (district?.divisionCode != null) {
      return String(district.divisionCode);
    }
    return '';
  });

  readonly createJurisdictionLimit = computed(() => {
    const policy = this.createRolePolicy();
    if (!policy) {
      return {};
    }
    const divisionId = this.currentUserDivisionId();
    const districtId = this.currentUserDistrictId();
    const blockId = this.currentUserBlockId();
    if (policy.limit === 'division') {
      return { divisionId };
    }
    if (policy.limit === 'district') {
      return { divisionId, districtId };
    }
    if (policy.limit === 'block') {
      return { divisionId, districtId, blockId };
    }
    return { divisionId, districtId, blockId };
  });

  readonly createDivisionOptions = computed<DivisionOption[]>(() => {
    const divisions = this.divisionOptions();
    const limit = this.createJurisdictionLimit() as {
      divisionId?: string;
      districtId?: string;
    };
    if (limit.divisionId) {
      return divisions.filter((div) => div.id === limit.divisionId);
    }
    if (limit.districtId) {
      return divisions.filter((div) =>
        div.districts?.some((dist) => dist.id === limit.districtId),
      );
    }
    return divisions;
  });

  readonly createAllDistricts = computed<DistrictOption[]>(() => {
    const limit = this.createJurisdictionLimit() as { districtId?: string };
    const districts = this.createDivisionOptions().flatMap((d) => d.districts);
    if (limit.districtId) {
      return districts.filter((dist) => dist.id === limit.districtId);
    }
    return districts;
  });

  /** Reactive signal that tracks the currently selected roleKey in the Create form */
  private readonly createRoleKey = toSignal(
    this.createForm.controls['roleKey'].valueChanges,
    { initialValue: '' },
  );

  /** The scopeLevel of the role chosen in the Create User modal */
  readonly createSelectedScopeLevel = computed<string>(() => {
    const key = this.createRoleKey();
    if (!key) return 'state';
    const role = this.roles().find((r) => r.roleKey === key);
    const policy = this.createRolePolicy();
    const override =
      policy?.forceTargetScope?.[this.normalizeRoleKey(key)] ?? null;
    return override ?? role?.scopeLevel ?? 'state';
  });

  /** Whether District selection is shown in the Create modal */
  readonly createShowDistrict = computed(
    () => (this.scopeRank[this.createSelectedScopeLevel()] ?? 0) >= 2,
  );
  /** Whether Block selection is shown in the Create modal */
  readonly createShowBlock = computed(
    () => (this.scopeRank[this.createSelectedScopeLevel()] ?? 0) >= 3,
  );
  /** Whether Circle selection is shown in the Create modal */
  readonly createShowCircle = computed(
    () => (this.scopeRank[this.createSelectedScopeLevel()] ?? 0) >= 3,
  );

  /**
   * True when the Main Jurisdiction selection satisfies the role's scope:
   *  - state   → no restriction (always valid once division picked)
   *  - division → division must be selected
   *  - district → division AND district must be selected
   *  - block    → division AND district AND block must be selected
   */
  readonly isCreateJurisdictionValid = computed<boolean>(() => {
    const rank = this.scopeRank[this.createSelectedScopeLevel()] ?? 0;
    if (rank === 0) return true; // state-level: no geo restriction
    if (!this.mainDivisionId()) return false; // division always required
    if (rank >= 2 && !this.mainDistrictId()) return false; // district required
    if (rank >= 3 && !this.mainBlockId()) return false; // block required
    return true;
  });

  /** Hint text shown below the section when jurisdiction is incomplete */
  readonly createJurisdictionHint = computed<string>(() => {
    const rank = this.scopeRank[this.createSelectedScopeLevel()] ?? 0;
    if (rank === 0 || this.isCreateJurisdictionValid()) return '';
    if (!this.mainDivisionId()) return 'Please select a Division.';
    if (rank >= 2 && !this.mainDistrictId())
      return 'Please also select a District for this role.';
    if (rank >= 3 && !this.mainBlockId())
      return 'Please also select a Block for this role.';
    return '';
  });

  /** The scopeLevel of the currently selected user being edited */
  readonly editUserScopeLevel = computed<string>(() => {
    const user = this.selectedUser();
    if (!user?.roles?.length) return 'state';
    // Match first role name against loaded roles
    const firstName = user.roles[0];
    const match = this.roles().find(
      (r) =>
        r.roleName?.toLowerCase() === firstName?.toLowerCase() ||
        r.roleKey?.toLowerCase() === firstName?.toLowerCase(),
    );
    return match?.scopeLevel ?? 'state';
  });

  /** Whether District selection is shown in the Edit panel */
  readonly editShowDistrict = computed(
    () => (this.scopeRank[this.editUserScopeLevel()] ?? 0) >= 2,
  );
  /** Whether Block selection is shown in the Edit panel */
  readonly editShowBlock = computed(
    () => (this.scopeRank[this.editUserScopeLevel()] ?? 0) >= 3,
  );
  /** Whether Circle selection is shown in the Edit panel */
  readonly editShowCircle = computed(
    () => (this.scopeRank[this.editUserScopeLevel()] ?? 0) >= 3,
  );

  // Main Jurisdiction — single-select (radio) cascade
  readonly mainDivisionId = signal<string>('');
  readonly mainDistrictId = signal<string>('');
  readonly mainBlockId = signal<string>('');
  readonly mainCircleId = signal<string>('');

  // Additional Jurisdiction — multi-select (checkbox) cascade; main items locked in
  readonly additionalDivisionIds = signal<Set<string>>(new Set());
  readonly additionalDistrictIds = signal<Set<string>>(new Set());
  readonly additionalBlockIds = signal<Set<string>>(new Set());
  readonly additionalCircleIds = signal<Set<string>>(new Set());

  // Computed cascade for Main tab
  readonly mainDistrictOptions = computed<DistrictOption[]>(() => {
    const divId = this.mainDivisionId();
    if (!divId) return [];
    const div = this.createDivisionOptions().find((d) => d.id === divId);
    return div?.districts ?? [];
  });

  readonly mainBlockOptions = computed<BlockOption[]>(() => {
    const distId = this.mainDistrictId();
    if (!distId) return [];
    const dist = this.mainDistrictOptions().find((d) => d.id === distId);
    return dist?.blocks ?? [];
  });

  readonly mainCircleOptions = computed<CircleOption[]>(() => {
    const blkId = this.mainBlockId();
    if (!blkId) return [];
    const blk = this.mainBlockOptions().find((b) => b.id === blkId);
    return blk?.circles ?? [];
  });

  // Computed cascade for Additional tab (filtered by additional selections)
  readonly additionalDistrictOptions = computed<DistrictOption[]>(() => {
    const addDivIds = this.additionalDivisionIds();
    const mainDiv = this.mainDivisionId();
    const allSelectedDivs = new Set([
      ...addDivIds,
      ...(mainDiv ? [mainDiv] : []),
    ]);
    if (allSelectedDivs.size === 0) return this.createAllDistricts();
    return this.createDivisionOptions()
      .filter((d) => allSelectedDivs.has(d.id))
      .flatMap((d) => d.districts);
  });

  readonly additionalBlockOptions = computed<BlockOption[]>(() => {
    const addDistIds = this.additionalDistrictIds();
    const mainDist = this.mainDistrictId();
    const allSelectedDists = new Set([
      ...addDistIds,
      ...(mainDist ? [mainDist] : []),
    ]);
    const districts = this.additionalDistrictOptions();
    if (allSelectedDists.size === 0) return districts.flatMap((d) => d.blocks);
    return districts
      .filter((d) => allSelectedDists.has(d.id))
      .flatMap((d) => d.blocks);
  });

  readonly additionalCircleOptions = computed<CircleOption[]>(() => {
    const addBlkIds = this.additionalBlockIds();
    const mainBlk = this.mainBlockId();
    const allSelectedBlks = new Set([
      ...addBlkIds,
      ...(mainBlk ? [mainBlk] : []),
    ]);
    const blocks = this.additionalBlockOptions();
    if (allSelectedBlks.size === 0) return blocks.flatMap((b) => b.circles);
    return blocks
      .filter((b) => allSelectedBlks.has(b.id))
      .flatMap((b) => b.circles);
  });

  // ── Edit Panel: Jurisdiction tab ───────────────────────────────────────
  /** Tracks which tab is active in the Edit Profile panel */
  readonly editJurisdictionTab = signal<'main' | 'additional'>('main');

  // Edit – Main Jurisdiction (locked, loaded from first assignment code)
  readonly editMainDivisionId = signal<string>('');
  readonly editMainDistrictId = signal<string>('');
  readonly editMainBlockId = signal<string>('');
  readonly editMainCircleId = signal<string>('');

  // Edit – Additional Jurisdiction (editable multi-select)
  readonly editAdditionalDivisionIds = signal<Set<string>>(new Set());
  readonly editAdditionalDistrictIds = signal<Set<string>>(new Set());
  readonly editAdditionalBlockIds = signal<Set<string>>(new Set());
  readonly editAdditionalCircleIds = signal<Set<string>>(new Set());

  // Computed cascades for Edit Main tab
  readonly editMainDistrictOptions = computed<DistrictOption[]>(() => {
    const divId = this.editMainDivisionId();
    if (!divId) return [];
    const div = this.divisionOptions().find((d) => d.id === divId);
    return div?.districts ?? [];
  });

  readonly editMainBlockOptions = computed<BlockOption[]>(() => {
    const distId = this.editMainDistrictId();
    if (!distId) return [];
    const dist = this.editMainDistrictOptions().find((d) => d.id === distId);
    return dist?.blocks ?? [];
  });

  readonly editMainCircleOptions = computed<CircleOption[]>(() => {
    const blkId = this.editMainBlockId();
    if (!blkId) return [];
    const blk = this.editMainBlockOptions().find((b) => b.id === blkId);
    return blk?.circles ?? [];
  });

  // Computed cascades for Edit Additional tab
  readonly editAdditionalDistrictOptions = computed<DistrictOption[]>(() => {
    const addDivIds = this.editAdditionalDivisionIds();
    const mainDiv = this.editMainDivisionId();
    const allDivIds = new Set([...addDivIds, ...(mainDiv ? [mainDiv] : [])]);
    if (allDivIds.size === 0) return this.allDistricts();
    return this.divisionOptions()
      .filter((d) => allDivIds.has(d.id))
      .flatMap((d) => d.districts);
  });

  readonly editAdditionalBlockOptions = computed<BlockOption[]>(() => {
    const addDistIds = this.editAdditionalDistrictIds();
    const mainDist = this.editMainDistrictId();
    const allDistIds = new Set([
      ...addDistIds,
      ...(mainDist ? [mainDist] : []),
    ]);
    const dists = this.editAdditionalDistrictOptions();
    if (allDistIds.size === 0) return dists.flatMap((d) => d.blocks);
    return dists.filter((d) => allDistIds.has(d.id)).flatMap((d) => d.blocks);
  });

  readonly editAdditionalCircleOptions = computed<CircleOption[]>(() => {
    const addBlkIds = this.editAdditionalBlockIds();
    const mainBlk = this.editMainBlockId();
    const allBlkIds = new Set([...addBlkIds, ...(mainBlk ? [mainBlk] : [])]);
    const blks = this.editAdditionalBlockOptions();
    if (allBlkIds.size === 0) return blks.flatMap((b) => b.circles);
    return blks.filter((b) => allBlkIds.has(b.id)).flatMap((b) => b.circles);
  });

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

  private normalizeRoleKey(value: string | null | undefined): string {
    return (value ?? '').toLowerCase().replace(/[^a-z0-9]/g, '');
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

    // Merge edit main + additional jurisdiction IDs
    // IMPORTANT: main ID must come FIRST so that on reload, arr[0] is always the main.
    const mergeEditCodes = (
      mainId: string,
      additionalIds: Set<string>,
    ): string => {
      const parts: string[] = [];
      if (mainId) parts.push(mainId);
      for (const id of additionalIds) {
        if (id !== mainId) parts.push(id); // skip if same as main (de-dup)
      }
      return parts.join(',');
    };

    const locationPayload = {
      stateCodes: '3',
      divisionCodes: mergeEditCodes(
        this.editMainDivisionId(),
        this.editAdditionalDivisionIds(),
      ),
      districtCodes: mergeEditCodes(
        this.editMainDistrictId(),
        this.editAdditionalDistrictIds(),
      ),
      blockCodes: mergeEditCodes(
        this.editMainBlockId(),
        this.editAdditionalBlockIds(),
      ),
      circleCodes: mergeEditCodes(
        this.editMainCircleId(),
        this.editAdditionalCircleIds(),
      ),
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
    // Reset jurisdiction tab + main/additional signals
    this.createJurisdictionTab.set('main');
    this.mainDivisionId.set('');
    this.mainDistrictId.set('');
    this.mainBlockId.set('');
    this.mainCircleId.set('');
    this.additionalDivisionIds.set(new Set());
    this.additionalDistrictIds.set(new Set());
    this.additionalBlockIds.set(new Set());
    this.additionalCircleIds.set(new Set());
    this.applyCreateJurisdictionDefaults();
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

    // Require at least a Main Division to be selected
    if (!this.mainDivisionId()) {
      this.createError.set(
        'Please select a Main Jurisdiction Division before creating the user.',
      );
      return;
    }

    this.createError.set('');
    this.createSaving.set(true);

    // Merge main + additional IDs into final comma-separated codes.
    // IMPORTANT: main ID must come FIRST so that on reload, arr[0] is always the main.
    const mergeCodes = (
      mainId: string,
      additionalIds: Set<string>,
    ): string | undefined => {
      const parts: string[] = [];
      if (mainId) parts.push(mainId);
      for (const id of additionalIds) {
        if (id !== mainId) parts.push(id);
      }
      return parts.length > 0 ? parts.join(',') : undefined;
    };

    const payload: RegisterOfficerPayload = {
      name: value.name,
      mobileNumber: value.mobileNumber || undefined,
      email: value.email || undefined,
      password: value.password,
      confirmPassword: value.confirmPassword,
      roleKey: value.roleKey,
      stateCodes: '3', // Default Punjab
      divisionCodes: mergeCodes(
        this.mainDivisionId(),
        this.additionalDivisionIds(),
      ),
      districtCodes: mergeCodes(
        this.mainDistrictId(),
        this.additionalDistrictIds(),
      ),
      blockCodes: mergeCodes(this.mainBlockId(), this.additionalBlockIds()),
      circleCodes: mergeCodes(this.mainCircleId(), this.additionalCircleIds()),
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
          if (this.showCreateModal()) {
            this.applyCreateJurisdictionDefaults();
          }
        },
        error: () => {
          this.locationLoading.set(false);
          this.locationError.set('Unable to load locations right now.');
        },
      });
  }

  private applyCreateJurisdictionDefaults(): void {
    const limit = this.createJurisdictionLimit() as {
      divisionId?: string;
      districtId?: string;
      blockId?: string;
    };
    if (limit.divisionId) {
      this.mainDivisionId.set(limit.divisionId);
    }
    if (limit.districtId) {
      this.mainDistrictId.set(limit.districtId);
    }
    if (limit.blockId) {
      this.mainBlockId.set(limit.blockId);
    }
  }

  private loadUserAssignments(userId: string): void {
    this.locationLoading.set(true);
    // Reset edit tab to main on each user select
    this.editJurisdictionTab.set('main');
    this.locationService
      .getUserAssignments(userId)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (resp) => {
          // Helper: parse comma-separated string into ordered array
          const toArr = (s: string): string[] =>
            s
              ? s
                  .split(',')
                  .map((c) => c.trim())
                  .filter(Boolean)
              : [];

          // First code = main jurisdiction; rest = additional
          const divArr = toArr(resp.divisionCodes);
          const distArr = toArr(resp.districtCodes);
          const blkArr = toArr(resp.blockCodes);
          const circArr = toArr(resp.circleCodes);

          const user = this.selectedUser();
          const fallbackDistrict = toArr(user?.district ?? '')[0] ?? '';
          const fallbackBlock = toArr(user?.block ?? '')[0] ?? '';

          const findDivisionIdForDistrict = (districtId: string): string => {
            if (!districtId) return '';
            const byDivision = this.divisionOptions().find((div) =>
              div.districts?.some((dist) => dist.id === districtId),
            );
            if (byDivision?.id) return byDivision.id;
            const district = this.allDistricts().find(
              (dist) => dist.id === districtId,
            );
            if (district?.divisionCode != null) {
              return String(district.divisionCode);
            }
            return '';
          };

          const findDistrictIdForBlock = (blockId: string): string => {
            if (!blockId) return '';
            const block = this.allBlocks().find((blk) => blk.id === blockId);
            if (block?.districtCode != null) {
              return String(block.districtCode);
            }
            return '';
          };

          let mainDivisionId = divArr[0] ?? '';
          let mainDistrictId = distArr[0] ?? fallbackDistrict;
          let mainBlockId = blkArr[0] ?? fallbackBlock;
          const mainCircleId = circArr[0] ?? '';

          if (!mainDistrictId && mainBlockId) {
            mainDistrictId = findDistrictIdForBlock(mainBlockId);
          }
          if (!mainDivisionId && mainDistrictId) {
            mainDivisionId = findDivisionIdForDistrict(mainDistrictId);
          }

          const buildFinalArr = (mainId: string, source: string[]): string[] => {
            const rest = source.filter((id) => id && id !== mainId);
            return mainId ? [mainId, ...rest] : rest;
          };

          const finalDivArr = buildFinalArr(mainDivisionId, divArr);
          const finalDistArr = buildFinalArr(mainDistrictId, distArr);
          const finalBlkArr = buildFinalArr(mainBlockId, blkArr);
          const finalCircArr = buildFinalArr(mainCircleId, circArr);

          this.editMainDivisionId.set(mainDivisionId);
          this.editMainDistrictId.set(mainDistrictId);
          this.editMainBlockId.set(mainBlockId);
          this.editMainCircleId.set(mainCircleId);

          this.editAdditionalDivisionIds.set(new Set(finalDivArr.slice(1)));
          this.editAdditionalDistrictIds.set(new Set(finalDistArr.slice(1)));
          this.editAdditionalBlockIds.set(new Set(finalBlkArr.slice(1)));
          this.editAdditionalCircleIds.set(new Set(finalCircArr.slice(1)));

          // Keep legacy sets in sync (used by edit-panel cascade helpers)
          const toSet = (arr: string[]) => new Set(arr);
          this.selectedDivisionIds.set(toSet(finalDivArr));
          this.selectedDistrictIds.set(toSet(finalDistArr));
          this.selectedBlockIds.set(toSet(finalBlkArr));
          this.selectedCircleIds.set(toSet(finalCircArr));

          this.locationLoading.set(false);
          this.updateCascadeOptions();
        },
        error: () => this.locationLoading.set(false),
      });
  }

  // ── Edit-panel Cascade toggle helpers ──────────────────────────────────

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

  // ── Create Modal: Main Jurisdiction (single-select) helpers ─────────────

  selectMainDivision(id: string): void {
    this.mainDivisionId.set(id);
    // Clear downstream on change
    this.mainDistrictId.set('');
    this.mainBlockId.set('');
    this.mainCircleId.set('');
  }

  selectMainDistrict(id: string): void {
    this.mainDistrictId.set(id);
    this.mainBlockId.set('');
    this.mainCircleId.set('');
  }

  selectMainBlock(id: string): void {
    this.mainBlockId.set(id);
    this.mainCircleId.set('');
  }

  selectMainCircle(id: string): void {
    this.mainCircleId.set(id);
  }

  // ── Create Modal: Additional Jurisdiction (multi-select) helpers ────────

  toggleAdditionalDivision(id: string): void {
    // Cannot remove main division from additional tab
    if (id === this.mainDivisionId()) return;

    const wasSelected = this.additionalDivisionIds().has(id);
    this.additionalDivisionIds.update((s) => {
      const next = new Set(s);
      next.has(id) ? next.delete(id) : next.add(id);
      return next;
    });

    // When removing a division, prune only its child districts/blocks/circles
    if (wasSelected) {
      const div = this.divisionOptions().find((d) => d.id === id);
      const divDistrictIds = new Set((div?.districts ?? []).map((d) => d.id));
      const divBlockIds = new Set(
        (div?.districts ?? []).flatMap((d) => d.blocks).map((b) => b.id),
      );
      const divCircleIds = new Set(
        (div?.districts ?? [])
          .flatMap((d) => d.blocks)
          .flatMap((b) => b.circles)
          .map((c) => c.id),
      );
      this.additionalDistrictIds.update((s) => {
        const next = new Set(s);
        for (const dId of divDistrictIds) next.delete(dId);
        return next;
      });
      this.additionalBlockIds.update((s) => {
        const next = new Set(s);
        for (const bId of divBlockIds) next.delete(bId);
        return next;
      });
      this.additionalCircleIds.update((s) => {
        const next = new Set(s);
        for (const cId of divCircleIds) next.delete(cId);
        return next;
      });
    }
  }

  toggleAdditionalDistrict(id: string): void {
    if (id === this.mainDistrictId()) return;

    const wasSelected = this.additionalDistrictIds().has(id);
    this.additionalDistrictIds.update((s) => {
      const next = new Set(s);
      next.has(id) ? next.delete(id) : next.add(id);
      return next;
    });

    // When removing a district, prune only its child blocks/circles
    if (wasSelected) {
      const dist = this.additionalDistrictOptions().find((d) => d.id === id);
      const distBlockIds = new Set((dist?.blocks ?? []).map((b) => b.id));
      const distCircleIds = new Set(
        (dist?.blocks ?? []).flatMap((b) => b.circles).map((c) => c.id),
      );
      this.additionalBlockIds.update((s) => {
        const next = new Set(s);
        for (const bId of distBlockIds) next.delete(bId);
        return next;
      });
      this.additionalCircleIds.update((s) => {
        const next = new Set(s);
        for (const cId of distCircleIds) next.delete(cId);
        return next;
      });
    }
  }

  toggleAdditionalBlock(id: string): void {
    if (id === this.mainBlockId()) return;
    const wasSelected = this.additionalBlockIds().has(id);
    this.additionalBlockIds.update((s) => {
      const next = new Set(s);
      next.has(id) ? next.delete(id) : next.add(id);
      return next;
    });
    // When removing a block, remove its circles
    if (wasSelected) {
      const blk = this.additionalBlockOptions().find((b) => b.id === id);
      const blkCircleIds = new Set((blk?.circles ?? []).map((c) => c.id));
      this.additionalCircleIds.update((s) => {
        const next = new Set(s);
        for (const cId of blkCircleIds) next.delete(cId);
        return next;
      });
    }
  }

  toggleAdditionalCircle(id: string): void {
    if (id === this.mainCircleId()) return;
    this.additionalCircleIds.update((s) => {
      const next = new Set(s);
      next.has(id) ? next.delete(id) : next.add(id);
      return next;
    });
  }

  isAdditionalDivisionChecked(id: string): boolean {
    return id === this.mainDivisionId() || this.additionalDivisionIds().has(id);
  }

  isAdditionalDistrictChecked(id: string): boolean {
    return id === this.mainDistrictId() || this.additionalDistrictIds().has(id);
  }

  isAdditionalBlockChecked(id: string): boolean {
    return id === this.mainBlockId() || this.additionalBlockIds().has(id);
  }

  isAdditionalCircleChecked(id: string): boolean {
    return id === this.mainCircleId() || this.additionalCircleIds().has(id);
  }

  isMainLocked(
    type: 'division' | 'district' | 'block' | 'circle',
    id: string,
  ): boolean {
    switch (type) {
      case 'division':
        return id === this.mainDivisionId();
      case 'district':
        return id === this.mainDistrictId();
      case 'block':
        return id === this.mainBlockId();
      case 'circle':
        return id === this.mainCircleId();
    }
  }

  // ── Edit Panel: Additional Jurisdiction toggle/checker helpers ───────────

  toggleEditAdditionalDivision(id: string): void {
    if (id === this.editMainDivisionId()) return; // locked

    const wasSelected = this.editAdditionalDivisionIds().has(id);
    this.editAdditionalDivisionIds.update((s) => {
      const next = new Set(s);
      next.has(id) ? next.delete(id) : next.add(id);
      return next;
    });

    // When removing a division, prune its child districts/blocks/circles
    if (wasSelected) {
      const div = this.divisionOptions().find((d) => d.id === id);
      const divDistrictIds = new Set((div?.districts ?? []).map((d) => d.id));
      const divBlockIds = new Set(
        (div?.districts ?? []).flatMap((d) => d.blocks).map((b) => b.id),
      );
      const divCircleIds = new Set(
        (div?.districts ?? [])
          .flatMap((d) => d.blocks)
          .flatMap((b) => b.circles)
          .map((c) => c.id),
      );
      this.editAdditionalDistrictIds.update((s) => {
        const next = new Set(s);
        for (const dId of divDistrictIds) next.delete(dId);
        return next;
      });
      this.editAdditionalBlockIds.update((s) => {
        const next = new Set(s);
        for (const bId of divBlockIds) next.delete(bId);
        return next;
      });
      this.editAdditionalCircleIds.update((s) => {
        const next = new Set(s);
        for (const cId of divCircleIds) next.delete(cId);
        return next;
      });
    }
  }

  toggleEditAdditionalDistrict(id: string): void {
    if (id === this.editMainDistrictId()) return;

    const wasSelected = this.editAdditionalDistrictIds().has(id);
    this.editAdditionalDistrictIds.update((s) => {
      const next = new Set(s);
      next.has(id) ? next.delete(id) : next.add(id);
      return next;
    });

    // When removing a district, prune its child blocks/circles
    if (wasSelected) {
      const dist = this.editAdditionalDistrictOptions().find(
        (d) => d.id === id,
      );
      const distBlockIds = new Set((dist?.blocks ?? []).map((b) => b.id));
      const distCircleIds = new Set(
        (dist?.blocks ?? []).flatMap((b) => b.circles).map((c) => c.id),
      );
      this.editAdditionalBlockIds.update((s) => {
        const next = new Set(s);
        for (const bId of distBlockIds) next.delete(bId);
        return next;
      });
      this.editAdditionalCircleIds.update((s) => {
        const next = new Set(s);
        for (const cId of distCircleIds) next.delete(cId);
        return next;
      });
    }
  }

  toggleEditAdditionalBlock(id: string): void {
    if (id === this.editMainBlockId()) return;
    const wasSelected = this.editAdditionalBlockIds().has(id);
    this.editAdditionalBlockIds.update((s) => {
      const next = new Set(s);
      next.has(id) ? next.delete(id) : next.add(id);
      return next;
    });
    // When removing a block, remove its circles
    if (wasSelected) {
      const blk = this.editAdditionalBlockOptions().find((b) => b.id === id);
      const blkCircleIds = new Set((blk?.circles ?? []).map((c) => c.id));
      this.editAdditionalCircleIds.update((s) => {
        const next = new Set(s);
        for (const cId of blkCircleIds) next.delete(cId);
        return next;
      });
    }
  }

  toggleEditAdditionalCircle(id: string): void {
    if (id === this.editMainCircleId()) return;
    this.editAdditionalCircleIds.update((s) => {
      const next = new Set(s);
      next.has(id) ? next.delete(id) : next.add(id);
      return next;
    });
  }

  isEditMainLocked(
    type: 'division' | 'district' | 'block' | 'circle',
    id: string,
  ): boolean {
    switch (type) {
      case 'division':
        return id === this.editMainDivisionId();
      case 'district':
        return id === this.editMainDistrictId();
      case 'block':
        return id === this.editMainBlockId();
      case 'circle':
        return id === this.editMainCircleId();
    }
  }

  isEditAdditionalDivisionChecked(id: string): boolean {
    return (
      id === this.editMainDivisionId() ||
      this.editAdditionalDivisionIds().has(id)
    );
  }

  isEditAdditionalDistrictChecked(id: string): boolean {
    return (
      id === this.editMainDistrictId() ||
      this.editAdditionalDistrictIds().has(id)
    );
  }

  isEditAdditionalBlockChecked(id: string): boolean {
    return (
      id === this.editMainBlockId() || this.editAdditionalBlockIds().has(id)
    );
  }

  isEditAdditionalCircleChecked(id: string): boolean {
    return (
      id === this.editMainCircleId() || this.editAdditionalCircleIds().has(id)
    );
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

  // ── Display helpers for Edit Profile Main Jurisdiction chip ──────────────

  getDivisionName(id: string): string {
    return this.divisionOptions().find((d) => d.id === id)?.name ?? id;
  }

  getDistrictNameById(id: string): string {
    return this.allDistricts().find((d) => d.id === id)?.name ?? id;
  }

  getBlockNameById(id: string): string {
    return this.allBlocks().find((b) => b.id === id)?.name ?? id;
  }

  getCircleNameById(id: string): string {
    for (const blk of this.allBlocks()) {
      const circ = blk.circles?.find((c) => c.id === id);
      if (circ) return circ.name;
    }
    return id;
  }

  // ── Table column helpers: Main & Additional Jurisdiction ─────────────────

  /**
   * Returns the display label for a user's MAIN jurisdiction.
   * Derived from the first division / district / block code in each field.
   */
  getUserMainJurisdiction(user: {
    district?: string | null;
    block?: string | null;
  }): string {
    const firstId = (codes: string | null | undefined) =>
      codes ? codes.split(',')[0]?.trim() : null;

    const divisionId = firstId(
      // division is stored in the division field; fallback: derive from district
      (user as { division?: string | null }).division ?? null,
    );
    const districtId = firstId(user.district);
    const blockId = firstId(user.block);

    const parts: string[] = [];
    if (divisionId) {
      const name = this.divisionOptions().find(
        (d) => d.id === divisionId,
      )?.name;
      if (name) parts.push(name);
    }
    if (districtId) {
      const name = this.allDistricts().find((d) => d.id === districtId)?.name;
      if (name) parts.push(name);
    }
    if (blockId) {
      const name = this.allBlocks().find((b) => b.id === blockId)?.name;
      if (name) parts.push(name);
    }
    return parts.length > 0 ? parts.join(' › ') : '—';
  }

  /**
   * Returns the display label for a user's ADDITIONAL jurisdiction.
   * Derived from all codes AFTER the first one in each field.
   */
  getUserAdditionalJurisdiction(user: {
    district?: string | null;
    block?: string | null;
  }): string {
    const restIds = (codes: string | null | undefined): string[] =>
      codes
        ? codes
            .split(',')
            .slice(1)
            .map((s) => s.trim())
            .filter(Boolean)
        : [];

    const divisionRest = restIds(
      (user as { division?: string | null }).division ?? null,
    );
    const districtRest = restIds(user.district);
    const blockRest = restIds(user.block);

    const parts: string[] = [];

    for (const id of divisionRest) {
      const name = this.divisionOptions().find((d) => d.id === id)?.name;
      if (name) parts.push(name);
    }
    for (const id of districtRest) {
      const name = this.allDistricts().find((d) => d.id === id)?.name;
      if (name) parts.push(name);
    }
    for (const id of blockRest) {
      const name = this.allBlocks().find((b) => b.id === id)?.name;
      if (name) parts.push(name);
    }
    return parts.length > 0 ? parts.join(', ') : '—';
  }
}
