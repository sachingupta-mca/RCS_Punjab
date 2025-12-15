import {
  ChangeDetectionStrategy,
  Component,
  OnInit,
  computed,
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

type StatusFilterOption = {
  label: string;
  value: WorkflowStatus | 'ALL';
  color: string;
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

  readonly loading = signal(true);
  readonly errorMessage = signal('');
  readonly query = signal('');
  readonly statusFilter = signal<StatusFilterOption>({
    label: 'All',
    value: 'ALL',
    color: 'bg-slate-100 text-slate-700',
  });
  private readonly applicantOnlyStatuses = ['RETURNED_APPLICANT', 'DRAFT'];

  readonly statusOptions: StatusFilterOption[] = [
    { label: 'All', value: 'ALL', color: 'bg-slate-100 text-slate-700' },
    {
      label: 'New Submissions',
      value: 'SUBMITTED_NEW',
      color: 'bg-sky-100 text-sky-700',
    },
    {
      label: 'Account Verification',
      value: 'PENDING_ACCOUNT_VERIFY',
      color: 'bg-indigo-100 text-indigo-700',
    },
    {
      label: 'DR Review',
      value: 'PENDING_DR_REVIEW',
      color: 'bg-violet-100 text-violet-700',
    },
    {
      label: 'AR Review',
      value: 'PENDING_AR_REVIEW',
      color: 'bg-amber-100 text-amber-700',
    },
    {
      label: 'Inspector Field Work',
      value: 'PENDING_INSPECTOR_VERIFY',
      color: 'bg-emerald-100 text-emerald-700',
    },
    {
      label: 'Pending Approval',
      value: 'PENDING_AR_APPROVAL',
      color: 'bg-purple-100 text-purple-700',
    },
  ];
  readonly cases = signal<WorkflowCaseSummary[]>([]);
  readonly filteredCases = computed(() => {
    const search = this.query().trim().toLowerCase();
    const statusFilter = this.statusFilter().value;
    return this.cases().filter((item) => {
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

  ngOnInit(): void {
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
}
