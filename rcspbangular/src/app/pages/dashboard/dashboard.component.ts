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
import { CommonModule } from '@angular/common';
import { Router, RouterLink } from '@angular/router';
import {
  NonNullableFormBuilder,
  ReactiveFormsModule,
  Validators,
} from '@angular/forms';
import { takeUntilDestroyed, toSignal } from '@angular/core/rxjs-interop';
import { AuthService } from '../../core/services/auth.service';
import { ApplicationRegistrationService } from '../../core/services/application-registration.service';
import { UserService } from '../../core/services/user.service';
import { RoleService } from '../../core/services/role.service';
import { RolePermissionsService } from '../../core/services/role-permissions.service';
import {
  ApplicationRegistrationDetail,
  ApplicationRegistrationStatus,
  ApplicationRegistrationSummary,
  isDraftLikeStatus,
} from '../../core/models/application-registration.models';
import { ManagedUserSummary } from '../../core/models/user.models';
import { SystemRole } from '../../core/models/role.models';
import { Permission } from '../../core/models/permission.models';
import { TranslateModule } from '@ngx-translate/core';
import { PortalShellComponent } from '../../shared/components/portal-shell/portal-shell.component';

type DashboardAlert = {
  title: string;
  description: string;
  date: string;
  type: 'info' | 'warning' | 'danger';
};

type QuickAction = {
  label: string;
  description: string;
  href: string;
  icon: string;
};

@Component({
  selector: 'app-applicant-super-admin-dashboard',
  imports: [
    CommonModule,
    RouterLink,
    ReactiveFormsModule,
    PortalShellComponent,
    TranslateModule,
  ],
  templateUrl: './dashboard.component.html',
  styleUrl: './dashboard.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class DashboardComponent implements OnInit {
  private readonly authService = inject(AuthService);
  private readonly applicationRegistrationService = inject(
    ApplicationRegistrationService,
  );
  private readonly userService = inject(UserService);
  private readonly roleService = inject(RoleService);
  private readonly rolePermissionsService = inject(RolePermissionsService);
  private readonly destroyRef = inject(DestroyRef);
  private readonly fb = inject(NonNullableFormBuilder);
  private readonly router = inject(Router);
  readonly currentUser = toSignal(this.authService.currentUser$, {
    initialValue: null,
  });

  readonly Status = ApplicationRegistrationStatus;
  readonly isDraftLikeStatus = isDraftLikeStatus;

  readonly quickActions: QuickAction[] = [
    {
      label: 'Start New Application',
      description: 'Begin a new society registration workflow',
      href: '/dashboard/registration/new',
      icon: 'add_circle',
    },
    {
      label: 'Manage Profile',
      description: 'Update applicant contact and address details',
      href: '/dashboard/profile',
      icon: 'account_circle',
    },
    {
      label: 'Team & Roles',
      description: 'View workspace users and assign access',
      href: '/dashboard/users',
      icon: 'groups',
    },
    {
      label: 'Upload Documents',
      description: 'Attach supporting documents & affidavits',
      href: '#documents',
      icon: 'upload_file',
    },
    {
      label: 'Raise Grievance',
      description: 'Report issues or request clarifications',
      href: '#grievance',
      icon: 'forum',
    },
    {
      label: 'Help & FAQ',
      description: 'Understand timelines, fees, and support',
      href: '#help',
      icon: 'help_center',
    },
  ];

  readonly alerts: DashboardAlert[] = [
    {
      title: 'Annual Return Filing Due',
      description: 'Submit FY 2023-24 annual returns before 30th September.',
      date: '15 Jul 2024',
      type: 'info',
    },
    {
      title: 'KYC Update Required',
      description:
        'Update KYC for “My Test Society Alpha” before 31st Aug 2024.',
      date: '10 Jul 2024',
      type: 'warning',
    },
    {
      title: 'Query on Amendment AMDC005',
      description: 'A clarification is pending on your amendment application.',
      date: '04 Jul 2024',
      type: 'danger',
    },
  ];

  readonly users = signal<ManagedUserSummary[]>([]);
  readonly usersLoading = signal(true);
  readonly usersError = signal('');

  readonly roles = signal<SystemRole[]>([]);
  readonly rolesLoading = signal(true);
  readonly rolesError = signal('');

  readonly permissions = signal<Permission[]>([]);
  readonly permissionsLoading = signal(true);
  readonly permissionsError = signal('');

  readonly totalUsers = computed(() => this.users().length);
  readonly staffUsers = computed(() => this.users().length);
  readonly applicantUsers = computed(() => this.users().length);
  readonly permissionCount = computed(() => this.permissions().length);

  readonly adminStatCards = computed(() => [
    {
      label: 'Active Accounts',
      value: this.formatNumber(this.totalUsers()),
      change: 'All staff, society, and applicant users',
      icon: 'hub',
      accent: 'bg-sky-100 text-sky-700',
    },
    {
      label: 'Internal Staff',
      value: this.formatNumber(this.staffUsers()),
      change: 'Admins, nodal officers, inspectors',
      icon: 'shield_person',
      accent: 'bg-emerald-100 text-emerald-700',
    },
    {
      label: 'Applicants',
      value: this.formatNumber(this.applicantUsers()),
      change: 'Citizen-facing registered accounts',
      icon: 'groups_2',
      accent: 'bg-amber-100 text-amber-700',
    },
    {
      label: 'Permissions',
      value: this.formatNumber(this.permissionCount()),
      change: 'Catalogued access rules from /api/roles',
      icon: 'rule',
      accent: 'bg-indigo-100 text-indigo-700',
    },
  ]);

  readonly recentUsers = computed(() => this.users().slice(0, 6));
  readonly roleSnapshot = computed(() => this.roles().slice(0, 6));

  readonly progressSteps = ['Submitted', 'Scrutiny', 'Fee Paid', 'Approval'];
  readonly resetPasswordForm = this.fb.group({
    oldPassword: ['', [Validators.required, Validators.minLength(8)]],
    password: ['', [Validators.required, Validators.minLength(8)]],
    confirmPassword: ['', [Validators.required, Validators.minLength(8)]],
  });

  readonly applications = signal<ApplicationRegistrationSummary[]>([]);
  readonly highlightedApplication =
    signal<ApplicationRegistrationDetail | null>(null);
  readonly loading = signal(true);
  readonly heroLoading = signal(false);
  readonly errorMessage = signal('');
  readonly heroErrorMessage = signal('');
  readonly showResetPanel = signal(false);
  readonly resetSubmitting = signal(false);
  readonly resetStatusMessage = signal('');
  readonly resetErrorMessage = signal('');
  readonly logoutProcessing = signal(false);
  readonly userMenuOpen = signal(false);
  readonly deletingApplicationId = signal<string | null>(null);
  readonly inProgressCount = computed(
    () =>
      this.applications().filter((app) => !this.isTerminalStatus(app.statusId))
        .length,
  );
  readonly completedCount = computed(
    () =>
      this.applications().filter(
        (app) => app.statusId === ApplicationRegistrationStatus.Approved,
      ).length,
  );
  readonly queryCount = computed(
    () =>
      this.applications().filter((app) => this.isQueryStatus(app.statusName))
        .length,
  );
  readonly paymentDueAmount = computed(
    () =>
      this.highlightedApplication()?.feeDetail?.calculatedRegistrationFee ?? 0,
  );
  readonly heroSocietyName = computed(
    () =>
      this.highlightedApplication()?.societyContactDetails
        ?.proposedSocietyName || 'Your Society Name',
  );
  readonly heroApplicantName = computed(
    () =>
      this.highlightedApplication()?.societyContactDetails
        ?.primaryContactPersonName || 'Citizen',
  );
  readonly heroRegistrationNumber = computed(
    () => this.highlightedApplication()?.applicationNumber || '—',
  );
  readonly heroStatus = computed(() => {
    const highlighted = this.highlightedApplication();
    if (!highlighted) {
      return 'No active applications';
    }
    return this.displayStatusName(highlighted);
  });
  readonly timelineApplications = computed(() =>
    this.applications().slice(0, 5),
  );
  readonly currentStepIndex = computed(() => {
    const highlighted = this.highlightedApplication();
    if (!highlighted) {
      return 0;
    }
    const statusHints = this.extractStatusLabels(highlighted);
    return this.mapStatusToStep(
      highlighted.statusId ?? 0,
      highlighted.statusName ?? '',
      ...statusHints,
    );
  });
  readonly progressPercent = computed(() => {
    const steps = Math.max(this.progressSteps.length - 1, 1);
    return (Math.min(this.currentStepIndex(), steps) / steps) * 100;
  });

  ngOnInit(): void {
    this.loadApplications();
    this.authService
      .loadCurrentUser()
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe();
    this.loadAccessDirectory();
  }

  viewApplication(application: ApplicationRegistrationSummary): void {
    const applicationId = application?.applicationId;
    if (!applicationId) {
      this.heroErrorMessage.set('Unable to determine application details.');
      return;
    }

    this.router
      .navigate(['/dashboard/registrations', applicationId])
      .catch((error) => {
        console.error('Dashboard navigation failed', error);
        this.heroErrorMessage.set(
          'Unable to open the application detail view.',
        );
      });
  }

  deleteDraft(
    application:
      | ApplicationRegistrationSummary
      | ApplicationRegistrationDetail
      | null,
  ): void {
    if (!application?.applicationId) {
      return;
    }
    const statusHints = this.extractStatusLabels(application);
    if (!isDraftLikeStatus(application.statusId, ...statusHints)) {
      this.heroErrorMessage.set(
        'Only draft or returned applications can be deleted.',
      );
      return;
    }
    const confirmed = window.confirm(
      'Delete this draft application? This action cannot be undone.',
    );
    if (!confirmed) {
      return;
    }

    this.deletingApplicationId.set(application.applicationId);
    this.applicationRegistrationService
      .deleteApplication(application.applicationId)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: () => {
          this.deletingApplicationId.set(null);
          this.heroErrorMessage.set('');
          this.loadApplications();
        },
        error: (error) => {
          this.deletingApplicationId.set(null);
          const message =
            error?.error || 'Unable to delete the draft application right now.';
          this.heroErrorMessage.set(message);
        },
      });
  }

  displayStatusName(
    application?:
      | ApplicationRegistrationSummary
      | ApplicationRegistrationDetail
      | null,
  ): string {
    if (!application) {
      return 'Draft';
    }

    const statusHints = this.extractStatusLabels(application);
    if (this.hasQueryStatus(application.statusName, ...statusHints)) {
      return 'Query Raised';
    }
    if (isDraftLikeStatus(application.statusId, ...statusHints)) {
      return 'Draft';
    }

    return application.statusName?.trim() || 'Draft';
  }

  trackByApplicationId(
    _: number,
    application: ApplicationRegistrationSummary,
  ): string {
    return application.applicationId;
  }

  get passwordMismatch(): boolean {
    const { password, confirmPassword } = this.resetPasswordForm.getRawValue();
    return !!password && !!confirmPassword && password !== confirmPassword;
  }

  toggleResetPanel(): void {
    const nextState = !this.showResetPanel();
    this.showResetPanel.set(nextState);
    if (!nextState) {
      this.resetPasswordForm.reset({
        oldPassword: '',
        password: '',
        confirmPassword: '',
      });
      this.resetStatusMessage.set('');
      this.resetErrorMessage.set('');
    }
  }

  submitResetPassword(): void {
    console.log('Initiating password reset...');
    this.resetStatusMessage.set('');
    this.resetErrorMessage.set('');

    if (this.resetPasswordForm.invalid || this.passwordMismatch) {
      this.resetPasswordForm.markAllAsTouched();
      if (this.passwordMismatch) {
        this.resetErrorMessage.set('New password and confirmation must match.');
      }
      return;
    }
    console.log('Submitting password reset...');
    this.resetSubmitting.set(true);
    this.authService
      .resetPassword(this.resetPasswordForm.getRawValue())
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (res) => {
          this.resetSubmitting.set(false);
          this.resetStatusMessage.set(
            res?.message ?? 'Password updated successfully.',
          );
          this.toggleResetPanel();
        },
        error: (error) => {
          this.resetSubmitting.set(false);
          this.resetErrorMessage.set(
            error?.error ?? 'Unable to reset password. Please try again.',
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

  getInitials(name?: string | null): string {
    if (!name) {
      return 'AD';
    }
    const parts = name.trim().split(/\s+/);
    const first = parts[0]?.[0]?.toUpperCase() ?? 'A';
    const last =
      parts.length > 1
        ? (parts[parts.length - 1][0]?.toUpperCase() ?? 'D')
        : 'D';
    return `${first}${last}`;
  }

  private loadApplications(): void {
    const applicantUserId = this.authService.userId;
    if (!applicantUserId) {
      this.loading.set(false);
      this.errorMessage.set(
        'Please log in to access your applicant dashboard.',
      );
      return;
    }

    this.loading.set(true);
    this.errorMessage.set('');

    this.applicationRegistrationService
      .getApplicationsForApplicant(applicantUserId)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (applications) => {
          this.applications.set(applications);
          this.loading.set(false);
          if (applications.length) {
            this.selectPrimaryApplication(applications);
          } else {
            this.highlightedApplication.set(null);
          }
        },
        error: (error) => {
          this.loading.set(false);
          this.errorMessage.set(
            error?.error ?? 'Unable to load applications right now.',
          );
        },
      });
  }

  private selectPrimaryApplication(
    applications: ApplicationRegistrationSummary[],
  ): void {
    const preferred =
      applications.find((app) => !this.isTerminalStatus(app.statusId)) ??
      applications[0];
    this.loadApplicationDetail(preferred.applicationId);
  }

  private loadApplicationDetail(applicationId: string): void {
    this.heroLoading.set(true);
    this.heroErrorMessage.set('');

    this.applicationRegistrationService
      .getApplicationById(applicationId)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (detail) => {
          this.highlightedApplication.set(detail);
          this.heroLoading.set(false);
        },
        error: (error) => {
          this.heroLoading.set(false);
          this.heroErrorMessage.set(
            error?.error ?? 'Unable to fetch application details.',
          );
        },
      });
  }

  isInternalLink(link: string): boolean {
    return link.startsWith('/');
  }

  refreshAccessData(): void {
    this.loadAccessDirectory();
  }

  private isTerminalStatus(statusId: number): boolean {
    return (
      statusId === ApplicationRegistrationStatus.Approved ||
      statusId === ApplicationRegistrationStatus.Rejected
    );
  }

  isQueryStatus(statusName?: string | null): boolean {
    const normalized = statusName?.toLowerCase().trim() ?? '';
    if (!normalized) {
      return false;
    }
    if (normalized.includes('query') || normalized.includes('clarification')) {
      return true;
    }
    const normalizedCode = normalized.replace(/[\s-]+/g, '_');
    return normalizedCode === 'returned_applicant';
  }

  private hasQueryStatus(
    statusName: string | null | undefined,
    ...statusHints: (string | null | undefined)[]
  ): boolean {
    return [statusName, ...statusHints].some((label) =>
      label ? this.isQueryStatus(label) : false,
    );
  }

  statusAccentClasses(statusId: number, statusName: string): string {
    if (statusId === ApplicationRegistrationStatus.Approved) {
      return 'bg-emerald-100 text-emerald-700 border border-emerald-200';
    }
    if (statusId === ApplicationRegistrationStatus.Rejected) {
      return 'bg-rose-50 text-rose-600 border border-rose-200';
    }
    if (this.isQueryStatus(statusName)) {
      return 'bg-amber-50 text-amber-700 border border-amber-200';
    }
    return 'bg-sky-50 text-sky-700 border border-sky-200';
  }

  stepCircleClasses(index: number): string {
    return index <= this.currentStepIndex()
      ? 'bg-white text-sky-700'
      : 'bg-white/20 text-white/70';
  }

  stepConnectorClasses(index: number): string {
    return index < this.currentStepIndex() ? 'bg-white/70' : 'bg-white/30';
  }

  timelineDotClasses(statusId: number, statusName: string): string {
    if (statusId === ApplicationRegistrationStatus.Approved) {
      return 'bg-emerald-400';
    }
    if (statusId === ApplicationRegistrationStatus.Rejected) {
      return 'bg-rose-400';
    }
    if (this.isQueryStatus(statusName)) {
      return 'bg-amber-400';
    }
    return 'bg-sky-400';
  }

  private mapStatusToStep(
    statusId: number,
    statusName: string,
    ...statusHints: (string | null | undefined)[]
  ): number {
    if (isDraftLikeStatus(statusId, statusName, ...statusHints)) {
      return 0;
    }
    if (
      statusId === ApplicationRegistrationStatus.Approved ||
      statusId === ApplicationRegistrationStatus.Rejected
    ) {
      return 3;
    }
    if (statusId === ApplicationRegistrationStatus.Submitted) {
      return 1;
    }
    if (this.isQueryStatus(statusName)) {
      return 1;
    }
    if (statusName?.toLowerCase().includes('fee')) {
      return 2;
    }
    return 0;
  }

  private extractStatusLabels(
    entity:
      | ApplicationRegistrationSummary
      | ApplicationRegistrationDetail
      | null,
  ): (string | null | undefined)[] {
    if (!entity) {
      return [];
    }
    const anyEntity = entity as any;
    return [
      entity.statusName,
      (anyEntity?.workflowStatus as string | null | undefined) ?? null,
      (anyEntity?.workflowStatusName as string | null | undefined) ?? null,
      (anyEntity?.currentWorkflowStatus as string | null | undefined) ?? null,
      (anyEntity?.currentStatus as string | null | undefined) ?? null,
      (anyEntity?.status as string | null | undefined) ?? null,
    ];
  }

  private loadAccessDirectory(): void {
    this.loadUsers();
    this.loadRoles();
    this.loadPermissions();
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

  private formatNumber(value: number): string {
    return new Intl.NumberFormat('en-IN').format(value);
  }
}
