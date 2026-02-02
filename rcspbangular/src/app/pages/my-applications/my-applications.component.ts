import {
  ChangeDetectionStrategy,
  Component,
  DestroyRef,
  OnInit,
  computed,
  inject,
  signal,
} from '@angular/core';
import { CommonModule, DatePipe } from '@angular/common';
import { NonNullableFormBuilder, ReactiveFormsModule } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { takeUntilDestroyed, toSignal } from '@angular/core/rxjs-interop';
import { debounceTime, distinctUntilChanged, finalize, startWith } from 'rxjs';

import { RegistrationService } from '../../core/services/registration.service';
import { RegistrationApplication } from '../../core/models/registration-application.models';
import { PortalShellComponent } from '../../shared/components/portal-shell/portal-shell.component';

@Component({
  selector: 'app-my-applications',
  standalone: true,
  imports: [
    CommonModule,
    ReactiveFormsModule,
    RouterLink,
    DatePipe,
    PortalShellComponent,
  ],
  templateUrl: './my-applications.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class MyApplicationsComponent implements OnInit {
  private readonly registrationService = inject(RegistrationService);
  private readonly fb = inject(NonNullableFormBuilder);
  private readonly destroyRef = inject(DestroyRef);
  private readonly router = inject(Router);

  readonly searchControl = this.fb.control('');
  private readonly searchTerm = toSignal(
    this.searchControl.valueChanges.pipe(startWith('')),
    { initialValue: '' },
  );

  readonly applications = signal<RegistrationApplication[]>([]);
  readonly loading = signal(true);
  readonly error = signal('');
  readonly currentPage = signal(1);
  readonly pageSize = signal(10);
  readonly totalCount = signal(0);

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
      (this.currentPage() - 1) * this.pageSize() + this.applications().length,
    );
  });

  readonly statusConfig: Record<
    RegistrationApplication['status'],
    { label: string; classes: string }
  > = {
    DRAFT: {
      label: 'Draft',
      classes: 'bg-slate-100 text-slate-1000 text-xs font-semibold px-3 py-1 ',
    },
    SUBMITTED: {
      label: 'Submitted',
      classes: 'bg-orange-100 text-orange-700 text-xs font-semibold px-3 py-1 ',
    },
    QUERY_RAISED: {
      label: 'Query Raised',
      classes: 'bg-red-100 text-red-700 text-xs font-semibold px-3 py-1 ',
    },
    APPROVED: {
      label: 'Approved',
      classes: 'bg-blue-100 text-blue-700 text-xs font-semibold px-3 py-1 ',
    },
    REJECTED: {
      label: 'Rejected',
      classes: 'bg-red-100 text-red-700 text-xs font-semibold px-3 py-1 ',
    },
    CANCELLED: {
      label: 'Cancelled',
      classes: 'bg-red-100 text-red-700 text-xs font-semibold px-3 py-1 ',
    },
  };

  ngOnInit(): void {
    this.searchControl.valueChanges
      .pipe(
        debounceTime(300),
        distinctUntilChanged(),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe(() => {
        this.currentPage.set(1);
        this.loadApplications();
      });
    this.loadApplications();
  }

  private loadApplications() {
    this.loading.set(true);
    this.error.set('');

    this.registrationService
      .getMyApplicationsPaged({
        pageNumber: this.currentPage(),
        pageSize: this.pageSize(),
        search: (this.searchTerm() ?? '').trim(),
      })
      .pipe(
        takeUntilDestroyed(this.destroyRef),
        finalize(() => this.loading.set(false)),
      )
      .subscribe({
        next: (result) => {
          const totalCount = result.totalCount ?? 0;
          const pageSize = this.pageSize();
          const totalPages = Math.max(1, Math.ceil(totalCount / pageSize));
          if (totalCount > 0 && this.currentPage() > totalPages) {
            this.currentPage.set(totalPages);
            this.loadApplications();
            return;
          }
          this.applications.set(result.items ?? []);
          this.totalCount.set(totalCount);
          this.currentPage.set(result.pageNumber ?? this.currentPage());
          this.error.set('');
        },
        error: (err) => {
          console.error('Failed to fetch registration applications', err);
          this.error.set(
            err?.message ||
              'Unable to load applications from the server. Showing sample data for preview.',
          );
        },
      });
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
    this.loadApplications();
  }

  private applySampleData(): void {
    const query = (this.searchTerm() ?? '').trim().toLowerCase();
    const filtered = query
      ? this.applications().filter((application) => {
          const idMatch = application.applicationId
            .toLowerCase()
            .includes(query);
          const nameMatch = application.societyName
            .toLowerCase()
            .includes(query);
          return idMatch || nameMatch;
        })
      : this.applications();

    const totalCount = filtered.length;
    const pageSize = this.pageSize();
    const totalPages = Math.max(1, Math.ceil(totalCount / pageSize));
    const safePage = Math.min(Math.max(this.currentPage(), 1), totalPages);
    const startIndex = (safePage - 1) * pageSize;

    this.currentPage.set(safePage);
    this.totalCount.set(totalCount);
    this.applications.set(filtered.slice(startIndex, startIndex + pageSize));
  }

  viewApplication(application: RegistrationApplication): void {
    const backendId = application.backendId;
    if (!backendId) {
      return;
    }
    this.router.navigate(['/dashboard/registrations', backendId]);
  }
}
