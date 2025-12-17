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

  readonly loading = signal(true);
  readonly errorMessage = signal('');
  readonly query = signal('');
  readonly permissionsLoading = signal(true);
  private readonly permissionKeys = signal<Set<string>>(new Set());
  private readonly applicantOnlyStatuses = ['RETURNED_APPLICANT', 'DRAFT'];
  private readonly allStatusOptions: StatusFilterOption[] = [
    {
      label: 'All',
      value: 'ALL',
      color: 'bg-slate-100 text-slate-700',
      requiredPermissions: ['approvals_inbox:view_all'],
    },
    {
      label: 'New Submissions',
      value: 'SUBMITTED_NEW',
      color: 'bg-sky-100 text-sky-700',
      requiredPermissions: ['approvals_inbox:view_new_submissions'],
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
      label: 'Pending Approval',
      value: 'PENDING_AR_APPROVAL',
      color: 'bg-purple-100 text-purple-700',
      requiredPermissions: ['approvals_inbox:view_pending_approval'],
    },
  ];
  readonly statusFilter = signal<StatusFilterOption>(this.allStatusOptions[0]);

  readonly statusOptions = computed(() => {
    const permissionKeys = this.permissionKeys();
    if (!permissionKeys?.size) {
      return [];
    }
    return this.allStatusOptions.filter((option) =>
      this.canViewStatusOption(option, permissionKeys)
    );
  });
  readonly cases = signal<WorkflowCaseSummary[]>([]);
  readonly hasInboxAccess = computed(() => this.statusOptions().length > 0);
  private readonly permittedStatusValues = computed(() => {
    const allowed = new Set<WorkflowStatus>();
    for (const option of this.statusOptions()) {
      if (option.value !== 'ALL') {
        allowed.add(option.value);
      }
    }
    return allowed;
  });
  readonly filteredCases = computed(() => {
    const search = this.query().trim().toLowerCase();
    const statusFilter = this.statusFilter().value;
    const permissionKeys = this.permissionKeys();
    return this.cases().filter((item) => {
      if (!this.canViewCaseStatus(item.currentStatus, permissionKeys)) {
        return false;
      }
      const matchesStatus =
        statusFilter === 'ALL' || item.currentStatus === statusFilter;
      if (!matchesStatus) {
        return false;
      }
      if (!search) {
        return true;
      }
      return (
        item.caseId.toLowerCase().includes(search) ||
        item.societyName.toLowerCase().includes(search) ||
        item.module.toLowerCase().includes(search)
      );
    });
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
      (option) => option.value === current.value
    );
    if (!stillAllowed) {
      this.statusFilter.set(available[0]);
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
      const items = await firstValueFrom(this.workflowService.getInbox());
      this.cases.set(this.filterApplicantOnlyCases(items));
    } catch (error: any) {
      console.error('Failed to load workflow inbox', error);
      this.errorMessage.set(
        'Unable to load inbox data from the workflow service. Showing the sample queue.'
      );
      this.cases.set(this.filterApplicantOnlyCases(this.buildSampleCases()));
    } finally {
      this.loading.set(false);
    }
  }

  updateStatusFilter(option: StatusFilterOption): void {
    this.statusFilter.set(option);
  }

  reviewCase(item: WorkflowCaseSummary): void {
    this.router.navigate(['/dashboard/approvals', item.caseId]);
  }

  private filterApplicantOnlyCases(
    items: WorkflowCaseSummary[]
  ): WorkflowCaseSummary[] {
    return items.filter(
      (item) => !this.isApplicantOnlyStatus(item.currentStatus)
    );
  }

  private isApplicantOnlyStatus(status: string): boolean {
    const normalized = status?.toUpperCase() ?? '';
    return this.applicantOnlyStatuses.some(
      (candidate) => normalized === candidate.toUpperCase()
    );
  }

  private buildSampleCases(): WorkflowCaseSummary[] {
    return [
      {
        caseId: 'REG-AR-VERIFY',
        module: 'Registration',
        societyName: 'Sunrise Agro Society',
        submittedOn: '2024-07-25T09:15:00Z',
        currentStatus: 'PENDING_AR_REVIEW',
        forwardedBy: 'AR',
        assignedRole: 'ASSISTANT_REGISTRAR',
        district: 'Ludhiana',
      },
      {
        caseId: 'REG-ACCOUNT',
        module: 'Registration',
        societyName: 'Golden Grain Producers',
        submittedOn: '2024-07-22T08:00:00Z',
        currentStatus: 'PENDING_ACCOUNT_VERIFY',
        forwardedBy: 'DR',
        assignedRole: 'ACCOUNT_OFFICER',
        district: 'Bathinda',
      },
      {
        caseId: 'APL0051',
        module: 'Appeal',
        societyName: 'My Test Society Alpha',
        submittedOn: '2024-07-18T05:30:00Z',
        currentStatus: 'PENDING_AR_REVIEW',
        forwardedBy: 'Applicant',
        assignedRole: 'ASSISTANT_REGISTRAR',
        district: 'Patiala',
      },
      {
        caseId: 'AMDC005',
        module: 'Amendment',
        societyName: 'My Test Society Alpha',
        submittedOn: '2024-07-15T11:00:00Z',
        currentStatus: 'RETURNED_APPLICANT',
        forwardedBy: 'AR',
        assignedRole: 'APPLICANT',
        district: 'Patiala',
      },
    ];
  }

  private canViewStatusOption(
    option: StatusFilterOption,
    permissionKeys: Set<string>
  ): boolean {
    if (!option.requiredPermissions?.length) {
      return true;
    }
    return option.requiredPermissions.some((permission) =>
      this.hasPermission(permission, permissionKeys)
    );
  }

  private canViewCaseStatus(
    status: WorkflowStatus,
    permissionKeys: Set<string>
  ): boolean {
    if (this.hasPermission('approvals_inbox:view_all', permissionKeys)) {
      return true;
    }
    return this.permittedStatusValues().has(status);
  }

  private hasPermission(
    permissionKey: string,
    permissionKeys: Set<string>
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
        this.userRolesService.getRolesForUser(user.id)
      );
      const roleId = this.parseRoleId(roles?.[0]?.id);
      if (roleId == null) {
        this.permissionKeys.set(new Set());
        return;
      }
      const permissions = await firstValueFrom(
        this.rolePermissionsService.getPermissionsForRole(roleId)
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
    roleId: number | string | undefined | null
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
}
