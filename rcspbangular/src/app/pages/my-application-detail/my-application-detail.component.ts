import {
  ChangeDetectionStrategy,
  Component,
  DestroyRef,
  OnInit,
  computed,
  inject,
  signal,
} from '@angular/core';
import { CommonModule, DatePipe, CurrencyPipe } from '@angular/common';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { catchError, map, switchMap } from 'rxjs/operators';
import { of } from 'rxjs';

import { PortalShellComponent } from '../../shared/components/portal-shell/portal-shell.component';
import { ApplicationRegistrationService } from '../../core/services/application-registration.service';
import {
  ApplicationRegistrationDetail,
  ApplicationRegistrationStatus,
  DocumentUpload,
  isDraftLikeStatus,
} from '../../core/models/application-registration.models';
import { environment } from '../../../environments/environment';

@Component({
  selector: 'app-my-application-detail',
  standalone: true,
  imports: [
    CommonModule,
    PortalShellComponent,
    DatePipe,
    CurrencyPipe,
    RouterLink,
  ],
  templateUrl: './my-application-detail.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class MyApplicationDetailComponent implements OnInit {
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly registrationService = inject(ApplicationRegistrationService);
  private readonly destroyRef = inject(DestroyRef);
  private readonly apiBase = environment.rcsapiBaseUrl.replace(/\/$/, '');

  readonly loading = signal(true);
  readonly error = signal('');
  readonly application = signal<ApplicationRegistrationDetail | null>(null);

  readonly contact = computed(() => this.application()?.societyContactDetails);
  readonly documents = computed(() => this.application()?.documents ?? []);
  readonly members = computed(() => this.application()?.members ?? []);
  readonly feeDetail = computed(() => this.application()?.feeDetail);
  readonly societyDetails = computed(() => this.application()?.societyDetails);
  readonly Status = ApplicationRegistrationStatus;
  readonly isDraftLikeStatus = isDraftLikeStatus;
  readonly deleteProcessing = signal(false);
  readonly deleteError = signal('');
  readonly lastActivity = computed(() => {
    const documents = this.documents();
    const members = this.members();
    const docDate = documents.length
      ? documents[documents.length - 1].uploadedOn
      : null;
    const memberDate = members.length
      ? members[members.length - 1].createdOn
      : null;
    return (
      docDate ??
      memberDate ??
      this.application()?.submittedOn ??
      this.application()?.createdOn ??
      null
    );
  });

  ngOnInit(): void {
    this.route.paramMap
      .pipe(
        takeUntilDestroyed(this.destroyRef),
        map((params) => params.get('applicationId')),
        switchMap((id) => {
          if (!id) {
            this.error.set('Missing application identifier.');
            this.loading.set(false);
            return of(null);
          }
          this.loading.set(true);
          this.error.set('');
          return this.registrationService.getApplicationById(id).pipe(
            catchError(() => {
              this.loading.set(false);
              this.error.set('Unable to fetch the application details.');
              return of(null);
            }),
          );
        }),
      )
      .subscribe((detail) => {
        if (!detail) {
          this.application.set(null);
          return;
        }
        console.log('API Response - Application:', detail);
        console.log('API Response - SocietyDetails:', detail.societyDetails);
        console.log(
          'API Response - CertificatePath:',
          detail.societyDetails?.certificatePath,
        );

        this.application.set(detail);
        this.loading.set(false);
      });
  }

  goBack(): void {
    this.router.navigate(['/dashboard/registrations']);
  }

  statusClasses(): string {
    const statusName = this.application()?.statusName?.toLowerCase() ?? '';
    if (statusName.includes('query') || statusName.includes('clarification')) {
      return 'bg-amber-100 text-amber-700';
    }
    if (statusName.includes('approve')) {
      return 'bg-emerald-100 text-emerald-700';
    }
    if (statusName.includes('reject')) {
      return 'bg-rose-100 text-rose-700';
    }
    return 'bg-sky-100 text-sky-700';
  }

  getDocumentLink(document: DocumentUpload): string | null {
    const documentId = document?.documentId;
    const applicationId = this.application()?.applicationId;
    if (documentId && applicationId) {
      return this.resolveDocumentUrl(
        `/registrations/${applicationId}/documents/${documentId}/download`,
      );
    }
    return this.resolveDocumentUrl(document?.storagePath);
  }

  downloadCertificate(): void {
    const applicationId = this.application()?.applicationId;
    if (!applicationId) {
      return;
    }

    this.registrationService
      .downloadCertificate(applicationId)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (blob) => {
          const url = window.URL.createObjectURL(blob);
          const link = document.createElement('a');
          link.href = url;
          link.download = `Certificate_${this.application()?.applicationNumber || 'RCS'}.pdf`;
          link.click();
          window.URL.revokeObjectURL(url);
        },
        error: () => {
          alert('Unable to download the certificate. Please try again later.');
        },
      });
  }

  deleteDraft(): void {
    const application = this.application();
    if (!application?.applicationId) {
      return;
    }
    const statusHints = this.extractStatusLabels(application);
    if (!isDraftLikeStatus(application.statusId, ...statusHints)) {
      this.deleteError.set(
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

    this.deleteProcessing.set(true);
    this.deleteError.set('');
    this.registrationService
      .deleteApplication(application.applicationId)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: () => {
          this.deleteProcessing.set(false);
          this.router.navigate(['/dashboard/registrations']);
        },
        error: (error) => {
          this.deleteProcessing.set(false);
          this.deleteError.set(
            error?.error || 'Unable to delete the draft application right now.',
          );
        },
      });
  }

  displayStatus(): string {
    const detail = this.application();
    if (!detail) {
      return 'Draft';
    }

    const statusHints = this.extractStatusLabels(detail);
    if (isDraftLikeStatus(detail.statusId, ...statusHints)) {
      return 'Draft';
    }

    return detail.statusName?.trim() || 'Draft';
  }

  private resolveDocumentUrl(path?: string | null): string | null {
    const trimmed = path?.trim();
    if (!trimmed) {
      return null;
    }
    if (/^https?:\/\//i.test(trimmed)) {
      return trimmed;
    }
    const normalized = trimmed.startsWith('/') ? trimmed : `/${trimmed}`;
    return `${this.apiBase}${normalized}`;
  }

  private extractStatusLabels(
    detail: ApplicationRegistrationDetail | null,
  ): (string | null | undefined)[] {
    if (!detail) {
      return [];
    }
    const anyDetail = detail as any;
    return [
      detail.statusName,
      (anyDetail?.workflowStatus as string | null | undefined) ?? null,
      (anyDetail?.workflowStatusName as string | null | undefined) ?? null,
      (anyDetail?.currentWorkflowStatus as string | null | undefined) ?? null,
      (anyDetail?.currentStatus as string | null | undefined) ?? null,
      (anyDetail?.status as string | null | undefined) ?? null,
    ];
  }
}
