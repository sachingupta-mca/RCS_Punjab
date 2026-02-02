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

  readonly srAuditorStatusFilter = signal('');
  readonly auditOfficerStatusFilter = signal('');
  readonly fromDateFilter = signal('');
  readonly toDateFilter = signal('');

  readonly totalPages = computed(() =>
    Math.ceil(this.totalCount() / this.pageSize()),
  );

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
      (this.currentPage() - 1) * this.pageSize() + this.calendars().length,
    );
  });

  readonly filteredCalendars = computed(() => this.calendars());

  ngOnInit(): void {

    this.loadCalendars();

  }

  async loadCalendars(): Promise<void> {
    this.loading.set(true);
    this.error.set('');

    try {
      const societyId = this.societyIdFilter().trim();

      const response = await firstValueFrom(
        this.auditCalendarService.getCalendarList({
          page: this.currentPage(),
          pageSize: this.pageSize(),
          search: this.searchText() || undefined,
          societyId: societyId ? societyId : undefined,
          fromDate: this.fromDateFilter() || undefined,
          toDate: this.toDateFilter() || undefined,
        }),
      );

      // --- START CHANGED PART ---
      const totalCount = response.totalCount || 0;
      console.log("total count : ", totalCount);
      const pageSize = this.pageSize();
      console.log("total size : ",pageSize);
      const totalPages = Math.max(1, Math.ceil(totalCount / pageSize));

      console.log("total pages : ", totalPages);

      console.log(response);

      if (totalCount > 0 && this.currentPage() > totalPages) {
        this.currentPage.set(totalPages);
        this.loadCalendars(); // Recursive call to load correct page
        return;
      }

      this.calendars.set(response.items || []);
      this.totalCount.set(totalCount);
    } catch (err: any) {
      console.error('Failed to load audit calendars', err);
      this.error.set(
        err?.error?.message ||
          err?.message ||
          'Failed to load audit calendars. Please try again.',
      );
    } finally {
      this.loading.set(false);
    }
  }

  previousPage(): void {
    this.setPage(this.currentPage() - 1);
  }

  nextPage(): void {
    this.setPage(this.currentPage() + 1);
  }

  setPage(page: number): void {
    const total = this.totalPages();
    // Ensures page is never less than 1 and never more than total pages
    const safePage = Math.min(Math.max(page, 1), total);
    
    // Only load if the page actually changed
    if (safePage !== this.currentPage()) {
        this.currentPage.set(safePage);
        this.loadCalendars();
    }
  }

  isDraft(status: any): boolean {
    if (!status) return false;
    const cleanStatus = String(status).trim().toUpperCase();
    return cleanStatus === 'AC_DRAFT' || cleanStatus === 'DRAFT';
  }

  // onPageChange(page: number): void {
  //   this.currentPage.set(page);
  //   this.loadCalendars();
  // }

  applyFilters(): void {
    this.currentPage.set(1);
    this.loadCalendars();
  }

  resetFilters(): void {
    this.searchText.set('');
    this.societyIdFilter.set('');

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
      },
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
        this.auditCalendarService.deleteCalendar(calendarId),
      );
      await this.loadCalendars();
    } catch (err: any) {
      console.error('Failed to delete calendar', err);
      alert('Failed to delete calendar. Please try again.');
    }
  }

  readonly statusConfig: Record<string, { label: string; classes: string }> = {
    'AC_DRAFT': {
      label: 'Draft',
      classes: 'bg-slate-100 text-slate-700 text-xs font-semibold px-3 py-1',
    },
    'AC_SUBMIT': { 
      label: 'Submitted',
      classes: 'bg-yellow-100 text-yellow-800 text-xs font-semibold px-3 py-1',
    },
    'AC_PENDING_SR_AUDITOR': {
      label: 'Pending Sr. Auditor',
      classes: 'bg-orange-100 text-orange-700 text-xs font-semibold px-3 py-1',
    },
    'AC_PENDING_AUDIT_OFFICER': {
      label: 'Pending Audit Officer',
      classes: 'bg-indigo-100 text-indigo-700 text-xs font-semibold px-3 py-1',
    },
    'AC_APPROVED': {
      label: 'Approved',
      classes: 'bg-green-100 text-green-700 text-xs font-semibold px-3 py-1',
    },
    'AC_REJECTED': {
      label: 'Rejected',
      classes: 'bg-red-100 text-red-700 text-xs font-semibold px-3 py-1',
    },
  };

  getStatusConfig(status?: string): { label: string; classes: string } {
    const safeStatus = (status || '').trim();
    return (
      this.statusConfig[safeStatus] || 
      this.statusConfig['AC_DRAFT'] || 
      {
        label: safeStatus || 'Unknown',
        classes: 'bg-gray-100 text-gray-600 text-xs font-semibold px-3 py-1',
      }
    );
  }
}
