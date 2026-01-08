import {
  ChangeDetectionStrategy,
  Component,
  OnInit,
  inject,
  signal,
} from '@angular/core';
import { CommonModule } from '@angular/common';
import {
  NonNullableFormBuilder,
  ReactiveFormsModule,
  Validators,
} from '@angular/forms';
import { firstValueFrom } from 'rxjs';
import { PortalShellComponent } from '../../shared/components/portal-shell/portal-shell.component';
import { AuditCalendarWorkflowService } from '../../core/services/audit-calendar-workflow.service';
import { AuditCalendarService } from '../../core/services/audit-calendar.service';
import { AuthService } from '../../core/services/auth.service';
import {
  AuditCalendar,
  AuditCalendarChangeRequest,
} from '../../core/models/audit-module.models';

type CalendarWorkflowTab = 'srAuditor' | 'auditOfficer' | 'changeRequests';

@Component({
  selector: 'app-audit-calendar-workflow',
  standalone: true,
  imports: [CommonModule, ReactiveFormsModule, PortalShellComponent],
  templateUrl: './audit-calendar-workflow.component.html',
  styleUrl: './audit-calendar-workflow.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class AuditCalendarWorkflowComponent implements OnInit {
  private readonly workflowService = inject(AuditCalendarWorkflowService);
  private readonly calendarService = inject(AuditCalendarService);
  private readonly authService = inject(AuthService);
  private readonly fb = inject(NonNullableFormBuilder);
  readonly activeTab = signal<CalendarWorkflowTab>('srAuditor');
  readonly loading = signal(false);
  readonly errorMessage = signal('');

  readonly srAuditorCalendars = signal<AuditCalendar[]>([]);
  readonly auditOfficerCalendars = signal<AuditCalendar[]>([]);
  readonly changeRequests = signal<AuditCalendarChangeRequest[]>([]);

  readonly statusFilter = signal('');
  readonly searchText = signal('');
  readonly fromDate = signal('');
  readonly toDate = signal('');
  readonly changeRequestStatus = signal('');

  readonly changeRequestForm = this.fb.group({
    calendarId: [0, [Validators.required, Validators.min(1)]],
    fromMonth: [1, [Validators.required, Validators.min(1), Validators.max(12)]],
    toMonth: [1, [Validators.required, Validators.min(1), Validators.max(12)]],
    financialYear: ['', [Validators.maxLength(20)]],
    reason: ['', [Validators.maxLength(300)]],
  });

  ngOnInit(): void {
    this.loadSrAuditorQueue();
  }

  async setTab(tab: CalendarWorkflowTab): Promise<void> {
    this.activeTab.set(tab);
    this.errorMessage.set('');
    if (tab === 'srAuditor') {
      await this.loadSrAuditorQueue();
    } else if (tab === 'auditOfficer') {
      await this.loadAuditOfficerQueue();
    } else {
      await this.loadChangeRequests();
    }
  }

  async applyFilters(): Promise<void> {
    const tab = this.activeTab();
    if (tab === 'srAuditor') {
      await this.loadSrAuditorQueue();
    } else if (tab === 'auditOfficer') {
      await this.loadAuditOfficerQueue();
    }
  }

  async loadSrAuditorQueue(): Promise<void> {
    this.loading.set(true);
    this.errorMessage.set('');
    try {
      const response = await firstValueFrom(
        this.workflowService.getSrAuditorQueue({
          search: this.searchText() || undefined,
          status: this.statusFilter() || undefined,
          fromDate: this.fromDate() || undefined,
          toDate: this.toDate() || undefined,
        })
      );
      this.srAuditorCalendars.set(response.items ?? []);
    } catch (error: any) {
      this.errorMessage.set(
        error?.error?.message ??
          error?.message ??
          'Unable to load the Sr. Auditor queue.'
      );
    } finally {
      this.loading.set(false);
    }
  }

  async loadAuditOfficerQueue(): Promise<void> {
    this.loading.set(true);
    this.errorMessage.set('');
    try {
      const response = await firstValueFrom(
        this.workflowService.getAuditOfficerQueue({
          search: this.searchText() || undefined,
          status: this.statusFilter() || undefined,
          fromDate: this.fromDate() || undefined,
          toDate: this.toDate() || undefined,
        })
      );
      this.auditOfficerCalendars.set(response.items ?? []);
    } catch (error: any) {
      this.errorMessage.set(
        error?.error?.message ??
          error?.message ??
          'Unable to load the Audit Officer queue.'
      );
    } finally {
      this.loading.set(false);
    }
  }

  async loadChangeRequests(): Promise<void> {
    this.loading.set(true);
    this.errorMessage.set('');
    try {
      const response = await firstValueFrom(
        this.workflowService.getChangeRequests({
          status: this.changeRequestStatus() || undefined,
        })
      );
      this.changeRequests.set(response.items ?? []);
    } catch (error: any) {
      this.errorMessage.set(
        error?.error?.message ??
          error?.message ??
          'Unable to load change requests.'
      );
    } finally {
      this.loading.set(false);
    }
  }

  async updateCalendarStatus(
    calendarId: number,
    status: string,
    role: 'srAuditor' | 'auditOfficer'
  ): Promise<void> {
    const userId = this.authService.currentUser?.id ?? this.authService.userId;
    if (!userId) {
      this.errorMessage.set('Unable to identify the current user.');
      return;
    }

    this.loading.set(true);
    try {
      if (role === 'srAuditor') {
        await firstValueFrom(
          this.calendarService.updateSrAuditorStatus({
            calendarId,
            userId,
            status,
          })
        );
        await this.loadSrAuditorQueue();
      } else {
        await firstValueFrom(
          this.calendarService.updateAuditOfficerStatus({
            calendarId,
            userId,
            status,
          })
        );
        await this.loadAuditOfficerQueue();
      }
    } catch (error: any) {
      this.errorMessage.set(
        error?.error?.message ??
          error?.message ??
          'Unable to update the calendar status.'
      );
    } finally {
      this.loading.set(false);
    }
  }

  async submitChangeRequest(): Promise<void> {
    this.errorMessage.set('');
    if (this.changeRequestForm.invalid) {
      this.changeRequestForm.markAllAsTouched();
      return;
    }

    const userId = this.authService.currentUser?.id ?? this.authService.userId;
    if (!userId) {
      this.errorMessage.set('Unable to identify the current user.');
      return;
    }

    const payload = this.changeRequestForm.getRawValue();
    this.loading.set(true);
    try {
      await firstValueFrom(
        this.workflowService.createChangeRequest({
          calendarId: payload.calendarId,
          userId,
          fromMonth: payload.fromMonth,
          toMonth: payload.toMonth,
          reason: payload.reason || undefined,
          financialYear: payload.financialYear || undefined,
        })
      );
      this.changeRequestForm.reset({
        calendarId: 0,
        fromMonth: 1,
        toMonth: 1,
        financialYear: '',
        reason: '',
      });
      await this.loadChangeRequests();
    } catch (error: any) {
      this.errorMessage.set(
        error?.error?.message ??
          error?.message ??
          'Unable to submit the change request.'
      );
    } finally {
      this.loading.set(false);
    }
  }

  async updateChangeRequestStatus(
    changeRequestId: number,
    status: string
  ): Promise<void> {
    const userId = this.authService.currentUser?.id ?? this.authService.userId;
    if (!userId) {
      this.errorMessage.set('Unable to identify the current user.');
      return;
    }

    this.loading.set(true);
    try {
      await firstValueFrom(
        this.workflowService.updateChangeRequestStatus({
          changeRequestId,
          userId,
          status,
        })
      );
      await this.loadChangeRequests();
    } catch (error: any) {
      this.errorMessage.set(
        error?.error?.message ??
          error?.message ??
          'Unable to update the change request.'
      );
    } finally {
      this.loading.set(false);
    }
  }

  getStatusBadgeClass(status?: string): string {
    switch (status) {
      case 'APPROVED':
        return 'badge-success';
      case 'REJECTED':
        return 'badge-error';
      case 'PENDING_SR_AUDITOR':
      case 'PENDING_AUDIT_OFFICER':
        return 'badge-warning';
      case 'DRAFT':
        return 'badge-neutral';
      default:
        return 'badge-neutral';
    }
  }
}
