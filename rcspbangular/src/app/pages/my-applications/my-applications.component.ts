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
import {
  NonNullableFormBuilder,
  ReactiveFormsModule,
} from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { takeUntilDestroyed, toSignal } from '@angular/core/rxjs-interop';
import { finalize, startWith } from 'rxjs';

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
    { initialValue: '' }
  );

  private readonly sampleApplications: RegistrationApplication[] = [
    {
      applicationId: 'REG001',
      societyName: 'My Test Society Alpha',
      type: 'Housing',
      submittedOn: '2024-07-10',
      lastUpdatedOn: '2024-07-11',
      status: 'SUBMITTED',
    },
    {
      applicationId: 'REG002',
      societyName: 'Green Punjab Initiative',
      type: 'Agriculture',
      submittedOn: '2024-06-15',
      lastUpdatedOn: '2024-07-01',
      status: 'QUERY_RAISED',
    },
    {
      applicationId: 'REG003',
      societyName: 'Citizen Welfare Group',
      type: 'Social Welfare',
      submittedOn: '2024-05-01',
      lastUpdatedOn: '2024-05-20',
      status: 'APPROVED',
    },
    {
      applicationId: 'REG004',
      societyName: 'Sunrise Rural Cooperative',
      type: 'Agriculture',
      submittedOn: '2024-08-01',
      lastUpdatedOn: '2024-08-05',
      status: 'DRAFT',
    },
  ];

  readonly applications = signal<RegistrationApplication[]>([]);
  readonly loading = signal(true);
  readonly error = signal('');
  readonly usingSampleData = signal(false);

  readonly statusConfig: Record<
    RegistrationApplication['status'],
    { label: string; classes: string }
  > = {
    DRAFT: {
      label: 'Draft',
      classes:
        'bg-slate-100 text-slate-600 text-xs font-semibold px-3 py-1 rounded-full',
    },
    SUBMITTED: {
      label: 'Submitted',
      classes:
        'bg-orange-100 text-orange-700 text-xs font-semibold px-3 py-1 rounded-full',
    },
    QUERY_RAISED: {
      label: 'Query Raised',
      classes:
        'bg-red-100 text-red-700 text-xs font-semibold px-3 py-1 rounded-full',
    },
    APPROVED: {
      label: 'Approved',
      classes:
        'bg-blue-100 text-blue-700 text-xs font-semibold px-3 py-1 rounded-full',
    },
  };

  readonly filteredApplications = computed(() => {
    const query = (this.searchTerm() ?? '').trim().toLowerCase();
    const apps = this.applications();
    if (!query) {
      return apps;
    }

    return apps.filter((application) => {
      const idMatch = application.applicationId
        .toLowerCase()
        .includes(query);
      const nameMatch = application.societyName
        .toLowerCase()
        .includes(query);
      return idMatch || nameMatch;
    });
  });

  ngOnInit(): void {
    this.loadApplications();
  }

  private loadApplications() {
    this.loading.set(true);
    this.error.set('');

    this.registrationService
      .getMyApplications()
      .pipe(
        takeUntilDestroyed(this.destroyRef),
        finalize(() => this.loading.set(false))
      )
      .subscribe({
        next: (applications) => {
          this.applications.set(applications ?? []);
          this.error.set('');
          this.usingSampleData.set(false);
        },
        error: (err) => {
          console.error('Failed to fetch registration applications', err);
          this.error.set(
            err?.message ||
              'Unable to load applications from the server. Showing sample data for preview.'
          );
          this.applications.set(this.sampleApplications);
          this.usingSampleData.set(true);
        },
      });
  }

  viewApplication(application: RegistrationApplication): void {
    const backendId = application.backendId;
    if (!backendId) {
      return;
    }
    this.router.navigate(['/dashboard/registrations', backendId]);
  }
}
