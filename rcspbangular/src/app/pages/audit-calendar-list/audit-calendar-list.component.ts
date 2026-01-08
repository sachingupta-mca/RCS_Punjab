import {
  ChangeDetectionStrategy,
  Component,
  inject,
  OnInit,
  signal,
  computed,
} from '@angular/core';
import { CommonModule } from '@angular/common';
import { Router } from '@angular/router';
import { firstValueFrom } from 'rxjs';
import { PortalShellComponent } from '../../shared/components/portal-shell/portal-shell.component';
import { AuditCalendarService } from '../../core/services/audit-calendar.service';
import {
  AuditCalendar,
  CalendarStatus,
} from '../../core/models/audit-module.models';

@Component({
  selector: 'app-audit-calendar-list',
  standalone: true,
  imports: [CommonModule, PortalShellComponent],
  templateUrl: './audit-calendar-list.component.html',
  styleUrl: './audit-calendar-list.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class AuditCalendarListComponent implements OnInit {
  private readonly auditCalendarService = inject(AuditCalendarService);
  private readonly router = inject(Router);

  readonly calendars = signal<AuditCalendar[]>([]);
  readonly loading = signal(true);
  readonly error = signal('');
  readonly currentPage = signal(1);
  readonly pageSize = signal(10);
  readonly totalCount = signal(0);

  readonly searchText = signal('');
  readonly societyIdFilter = signal('');
  readonly circleIdFilter = signal('');
  readonly srAuditorStatusFilter = signal('');
  readonly auditOfficerStatusFilter = signal('');
  readonly fromDateFilter = signal('');
  readonly toDateFilter = signal('');

  readonly totalPages = computed(() =>
    Math.ceil(this.totalCount() / this.pageSize())
  );

  readonly filteredCalendars = computed(() => this.calendars());

  ngOnInit(): void {
    this.loadCalendars();
  }

  async loadCalendars(): Promise<void> {
    this.loading.set(true);
    this.error.set('');

    try {
      const societyId = Number(this.societyIdFilter());
      const circleId = Number(this.circleIdFilter());
      const response = await firstValueFrom(
        this.auditCalendarService.getCalendarList({
          page: this.currentPage(),
          pageSize: this.pageSize(),
          search: this.searchText() || undefined,
          societyId:
            !Number.isNaN(societyId) && societyId > 0 ? societyId : undefined,
          circleId:
            !Number.isNaN(circleId) && circleId > 0 ? circleId : undefined,
          srAuditorStatus: this.srAuditorStatusFilter() || undefined,
          auditOfficerStatus: this.auditOfficerStatusFilter() || undefined,
          fromDate: this.fromDateFilter() || undefined,
          toDate: this.toDateFilter() || undefined,
        })
      );

      this.calendars.set(response.items || []);
      this.totalCount.set(response.totalCount || 0);
    } catch (err: any) {
      console.error('Failed to load audit calendars', err);
      this.error.set(
        err?.error?.message ||
          err?.message ||
          'Failed to load audit calendars. Please try again.'
      );
    } finally {
      this.loading.set(false);
    }
  }

  onPageChange(page: number): void {
    this.currentPage.set(page);
    this.loadCalendars();
  }

  applyFilters(): void {
    this.currentPage.set(1);
    this.loadCalendars();
  }

  resetFilters(): void {
    this.searchText.set('');
    this.societyIdFilter.set('');
    this.circleIdFilter.set('');
    this.srAuditorStatusFilter.set('');
    this.auditOfficerStatusFilter.set('');
    this.fromDateFilter.set('');
    this.toDateFilter.set('');
    this.currentPage.set(1);
    this.loadCalendars();
  }

  navigateToCreate(): void {
    this.router.navigate(['/dashboard/audit/calendar/new']);
  }

  navigateToEdit(calendar: AuditCalendar): void {
    this.router.navigate(
      ['/dashboard/audit/calendar', calendar.calendarId, 'edit'],
      {
        state: { calendar },
      }
    );
  }

  navigateToWorkflow(): void {
    this.router.navigate(['/dashboard/audit/calendar/workflow']);
  }

  async deleteCalendar(calendarId: number): Promise<void> {
    if (!confirm('Are you sure you want to delete this audit calendar?')) {
      return;
    }

    try {
      await firstValueFrom(
        this.auditCalendarService.deleteCalendar(calendarId)
      );
      await this.loadCalendars();
    } catch (err: any) {
      console.error('Failed to delete calendar', err);
      alert('Failed to delete calendar. Please try again.');
    }
  }

  readonly statusConfig: Record<string, { label: string; classes: string }> = {
    DRAFT: {
      label: 'Draft',
      classes:
        'bg-slate-100 text-slate-600 text-xs font-semibold px-3 py-1 rounded-full',
    },
    PENDING_SR_AUDITOR: {
      label: 'Pending Sr. Auditor',
      classes:
        'bg-orange-100 text-orange-700 text-xs font-semibold px-3 py-1 rounded-full',
    },
    PENDING_AUDIT_OFFICER: {
      label: 'Pending Audit Officer',
      classes:
        'bg-indigo-100 text-indigo-700 text-xs font-semibold px-3 py-1 rounded-full',
    },
    APPROVED: {
      label: 'Approved',
      classes:
        'bg-green-100 text-green-700 text-xs font-semibold px-3 py-1 rounded-full',
    },
    REJECTED: {
      label: 'Rejected',
      classes:
        'bg-red-100 text-red-700 text-xs font-semibold px-3 py-1 rounded-full',
    },
  };

  getStatusConfig(status?: string): { label: string; classes: string } {
    return (
      this.statusConfig[status || 'DRAFT'] || {
        label: status || 'Unknown',
        classes: 'bg-gray-100 text-gray-600',
      }
    );
  }
}
