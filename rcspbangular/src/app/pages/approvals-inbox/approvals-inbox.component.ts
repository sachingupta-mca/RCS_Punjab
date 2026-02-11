import {
  ChangeDetectionStrategy,
  Component,
  OnInit,
  computed,
  effect,
  inject,
  signal,
} from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { Router } from '@angular/router';
import { PortalShellComponent } from '../../shared/components/portal-shell/portal-shell.component';
import {
  WorkflowCaseSummary,
  WorkflowStatus,
} from '../../core/models/workflow.models';
import { WorkflowCasesService } from '../../core/services/workflow-cases.service';
import { firstValueFrom } from 'rxjs';
import { RolePermissionsService } from '../../core/services/role-permissions.service';
import { UserRolesService } from '../../core/services/user-roles.service';
import { AuthService } from '../../core/services/auth.service';
import { Permission } from '../../core/models/permission.models';
import { UserProfile } from '../../core/models/user.models';

type StatusFilterOption = {
  label: string;
  value: WorkflowStatus | 'ALL';
  color: string;
  requiredPermissions?: string[];
};

@Component({
  selector: 'app-approvals-inbox',
  standalone: true,
  imports: [CommonModule, FormsModule, PortalShellComponent],
  templateUrl: './approvals-inbox.component.html',
  styleUrl: './approvals-inbox.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ApprovalsInboxComponent implements OnInit {
  private readonly workflowService = inject(WorkflowCasesService);
  private readonly router = inject(Router);
  private readonly rolePermissionsService = inject(RolePermissionsService);
  private readonly userRolesService = inject(UserRolesService);
  private readonly authService = inject(AuthService);
  private searchDebounceId: ReturnType<typeof setTimeout> | null = null;
  private readonly searchDebounceMs = 300;

  readonly loading = signal(true);
  readonly errorMessage = signal('');
  readonly query = signal('');
  readonly currentPage = signal(1);
  readonly pageSize = signal(10);
  readonly totalCount = signal(0);
  readonly permissionsLoading = signal(true);
  private readonly permissionKeys = signal<Set<string>>(new Set());
  private readonly applicantOnlyStatuses = ['RETURNED_APPLICANT', 'DRAFT'];
  private readonly allStatusOptions: StatusFilterOption[] = [
    {
      label: 'All',
      value: 'ALL',
      color: 'bg-slate-100 text-slate-1000',
      requiredPermissions: ['approvals_inbox:view_all'],
    },
    {
      label: 'New Submissions',
      value: 'SUBMITTED_NEW',
      color: 'bg-sky-100 text-sky-700',
      requiredPermissions: ['approvals_inbox:view_new_submissions'],
    },
    {
      label: 'Resubmissions',
      value: 'SUBMITTED_RESUBMIT',
      color: 'bg-orange-100 text-orange-700',
      requiredPermissions: ['approvals_inbox:view_resubmit_submissions'],
    },
    {
      label: 'Account Verification',
      value: 'PENDING_ACCOUNT_VERIFY',
      color: 'bg-indigo-100 text-indigo-700',
      requiredPermissions: ['approvals_inbox:view_account_verification'],
    },
    {
      label: 'DR Review',
      value: 'PENDING_DR_REVIEW',
      color: 'bg-violet-100 text-violet-700',
      requiredPermissions: ['approvals_inbox:view_dr_review'],
    },
    {
      label: 'AR Review',
      value: 'PENDING_AR_REVIEW',
      color: 'bg-amber-100 text-amber-700',
      requiredPermissions: ['approvals_inbox:view_ar_review'],
    },
    {
      label: 'Inspector Field Work',
      value: 'PENDING_INSPECTOR_VERIFY',
      color: 'bg-emerald-100 text-emerald-700',
      requiredPermissions: ['approvals_inbox:view_inspector_field_work'],
    },
    {
      label: 'DR Approval',
      value: 'PENDING_DR_APPROVAL',
      color: 'bg-violet-100 text-violet-700',
      requiredPermissions: ['approvals_inbox:view_dr_pending_approval'],
    },
    {
      label: 'AR Approval',
      value: 'PENDING_AR_APPROVAL',
      color: 'bg-purple-100 text-purple-700',
      requiredPermissions: ['approvals_inbox:view_ar_pending_approval'],
    },
    {
      label: 'Approved Pending Signing',
      value: 'APPROVED_PENDING_SIGNING',
      color: 'bg-purple-100 text-purple-700',
      requiredPermissions: ['approvals_inbox:view_approved_pending_signing'],
    },
  ];
  readonly statusFilter = signal<StatusFilterOption>(this.allStatusOptions[0]);

  readonly statusOptions = computed(() => {
    const permissionKeys = this.permissionKeys();
    if (!permissionKeys?.size) {
      return [];
    }
    return this.allStatusOptions.filter((option) =>
      this.canViewStatusOption(option, permissionKeys),
    );
  });
  readonly cases = signal<WorkflowCaseSummary[]>([]);
  readonly hasInboxAccess = computed(() => this.statusOptions().length > 0);
  readonly filteredCases = computed(() => {
    return this.cases();
  });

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
      (this.currentPage() - 1) * this.pageSize() + this.cases().length,
    );
  });

  private readonly syncFilterEffect = effect(() => {
    if (this.permissionsLoading()) {
      return;
    }
    const available = this.statusOptions();
    if (!available.length) {
      return;
    }
    const current = this.statusFilter();
    const stillAllowed = available.some(
      (option) => option.value === current.value,
    );
    if (!stillAllowed) {
      this.statusFilter.set(available[0]);
      this.currentPage.set(1);
      void this.loadInbox();
    }
  });

  ngOnInit(): void {
    void this.initializePermissions();
    this.loadInbox();
  }

  async loadInbox(): Promise<void> {
    this.loading.set(true);
    this.errorMessage.set('');
    try {
      const statusValue = this.statusFilter().value;
      const status = statusValue === 'ALL' ? undefined : statusValue;
      const search = this.query().trim();
      const pageNumber = this.currentPage();
      const pageSize = this.pageSize();
      const result = await firstValueFrom(
        this.workflowService.getInboxPaged({
          pageNumber,
          pageSize,
          search,
          status,
        }),
      );
      const items = this.filterApplicantOnlyCases(result.items ?? []);
      const totalCount = result.totalCount ?? 0;
      const totalPages = Math.max(1, Math.ceil(totalCount / pageSize));
      if (totalCount > 0 && pageNumber > totalPages) {
        this.currentPage.set(totalPages);
        await this.loadInbox();
        return;
      }
      this.cases.set(items);
      this.totalCount.set(totalCount);
      this.currentPage.set(result.pageNumber ?? pageNumber);
    } catch (error: any) {
      console.error('Failed to load workflow inbox', error);
      this.errorMessage.set(
        'Unable to load inbox data from the workflow service. Please try again after confirming the backend API is available.',
      );
      this.cases.set([]);
      this.totalCount.set(0);
    } finally {
      this.loading.set(false);
    }
  }

  updateStatusFilter(option: StatusFilterOption): void {
    this.statusFilter.set(option);
    this.currentPage.set(1);
    void this.loadInbox();
  }

  handleSearchChange(value: string): void {
    this.query.set(value);
    this.currentPage.set(1);
    this.queueSearch();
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
    void this.loadInbox();
  }

  reviewCase(item: WorkflowCaseSummary): void {
    this.router.navigate(['/dashboard/approvals', item.caseId]);
  }

  private filterApplicantOnlyCases(
    items: WorkflowCaseSummary[],
  ): WorkflowCaseSummary[] {
    return items.filter(
      (item) => !this.isApplicantOnlyStatus(item.currentStatus),
    );
  }

  private isApplicantOnlyStatus(status: string): boolean {
    const normalized = status?.toUpperCase() ?? '';
    return this.applicantOnlyStatuses.some(
      (candidate) => normalized === candidate.toUpperCase(),
    );
  }

  private canViewStatusOption(
    option: StatusFilterOption,
    permissionKeys: Set<string>,
  ): boolean {
    if (!option.requiredPermissions?.length) {
      return true;
    }
    return option.requiredPermissions.some((permission) =>
      this.hasPermission(permission, permissionKeys),
    );
  }

  private hasPermission(
    permissionKey: string,
    permissionKeys: Set<string>,
  ): boolean {
    const normalized = permissionKey?.toLowerCase().trim();
    if (!normalized) {
      return false;
    }
    return permissionKeys.has(normalized);
  }

  private async initializePermissions(): Promise<void> {
    this.permissionsLoading.set(true);
    try {
      const user = await this.ensureCurrentUser();
      if (!user?.id) {
        this.permissionKeys.set(new Set());
        return;
      }
      const roles = await firstValueFrom(
        this.userRolesService.getRolesForUser(user.id),
      );
      const roleId = this.parseRoleId(roles?.[0]?.id);
      if (roleId == null) {
        this.permissionKeys.set(new Set());
        return;
      }
      const permissions = await firstValueFrom(
        this.rolePermissionsService.getPermissionsForRole(roleId),
      );
      this.permissionKeys.set(this.buildPermissionKeySet(permissions));
    } catch (error) {
      console.error('Failed to load approvals permissions', error);
      this.permissionKeys.set(new Set());
    } finally {
      this.permissionsLoading.set(false);
    }
  }

  private buildPermissionKeySet(permissions: Permission[]): Set<string> {
    const keys = new Set<string>();
    for (const permission of permissions ?? []) {
      const key = permission?.permissionKey?.toLowerCase().trim();
      if (key) {
        keys.add(key);
      }
    }
    return keys;
  }

  private async ensureCurrentUser(): Promise<UserProfile | null> {
    if (this.authService.currentUser) {
      return this.authService.currentUser;
    }
    try {
      return await firstValueFrom(this.authService.loadCurrentUser());
    } catch {
      return null;
    }
  }

  private parseRoleId(
    roleId: number | string | undefined | null,
  ): number | null {
    if (typeof roleId === 'number') {
      return roleId;
    }
    if (typeof roleId === 'string') {
      const numeric = Number(roleId);
      return Number.isFinite(numeric) ? numeric : null;
    }
    return null;
  }

  private queueSearch(): void {
    if (this.searchDebounceId) {
      clearTimeout(this.searchDebounceId);
    }

    this.searchDebounceId = setTimeout(() => {
      this.searchDebounceId = null;
      void this.loadInbox();
    }, this.searchDebounceMs);
  }
}
