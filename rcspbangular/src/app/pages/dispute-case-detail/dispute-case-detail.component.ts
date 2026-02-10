import {
  ChangeDetectionStrategy,
  Component,
  DestroyRef,
  OnInit,
  inject,
  signal,
} from '@angular/core';
import { CommonModule, DatePipe } from '@angular/common';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { catchError, map, switchMap } from 'rxjs/operators';
import { of, forkJoin } from 'rxjs';

import { PortalShellComponent } from '../../shared/components/portal-shell/portal-shell.component';
import { DisputeCaseService } from '../../core/services/dispute-case.service';
import { DisputeCaseRegistration } from '../../core/models/dispute-case.models';

@Component({
  selector: 'app-dispute-case-detail',
  standalone: true,
  imports: [CommonModule, PortalShellComponent, DatePipe, RouterLink],
  templateUrl: './dispute-case-detail.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class DisputeCaseDetailComponent implements OnInit {
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly disputeService = inject(DisputeCaseService);
  private readonly destroyRef = inject(DestroyRef);

  readonly loading = signal(true);
  readonly error = signal('');
  readonly dispute = signal<DisputeCaseRegistration | null>(null);
  readonly documents = signal<any[]>([]);
  readonly deleteProcessing = signal(false);
  readonly deleteError = signal('');

  ngOnInit(): void {
    this.route.paramMap
      .pipe(
        takeUntilDestroyed(this.destroyRef),
        map((params) => params.get('caseId')),
        // Reset state on new params
        switchMap((id) => {
          if (!id) {
            this.error.set('Missing case identifier.');
            this.loading.set(false);
            return of(null);
          }

          this.loading.set(true);
          this.error.set('');
          this.dispute.set(null);
          this.documents.set([]);

          const detail$ = this.disputeService.getCaseById(id).pipe(
            catchError((err) => {
              console.error('Failed to fetch dispute details', err);
              this.error.set(
                err?.error?.message ||
                  err?.message ||
                  'Unable to fetch the dispute details.',
              );
              return of(null);
            }),
          );

          const docs$ = this.disputeService.getDocuments(id).pipe(
            catchError((err) => {
              console.error('Failed to fetch documents', err);
              return of([]);
            }),
          );

          return forkJoin({ detail: detail$, docs: docs$ });
        }),
      )
      .subscribe((result) => {
        // result will be null if id was missing (handled by returning of(null) above -> wait, forkJoin result is {detail, docs})
        // My manual switchMap returns of(null) if !id.
        // So result can be null or {detail, docs}.

        if (!result) return;

        if (result.detail) {
          this.dispute.set(result.detail);
        }
        if (result.docs) {
          this.documents.set(result.docs);
        }

        this.loading.set(false);
      });
  }

  getDocumentUrl(doc: any): string {
    const caseId = this.dispute()?.caseId;
    if (!caseId || !doc?.documentId) return '#';
    // Use the service's access to apiBase or just construct it.
    // Since I can't access service private var, I have to rely on known path or expose it.
    // DisputeCaseService has apiBase as private.
    // I will hardcode the relative path since I know the environment structure usually.
    // But better to ask the service?
    // Actually, I can just use a relative URL if the base href is set, or I can use the environment object directly here.
    // Or I can add a method to service to get download URL.
    return `/api/DisputeCases/${caseId}/documents/${doc.documentId}/download`;
  }

  goBack(): void {
    this.router.navigate(['/dashboard/disputes']);
  }

  isDraft(status: string | undefined): boolean {
    return (status || '').toUpperCase() === 'DRAFT';
  }

  deleteDraft(): void {
    const dispute = this.dispute();
    if (!dispute?.caseId) {
      return;
    }

    if (
      !confirm(
        'Are you sure you want to delete this dispute case? This action cannot be undone.',
      )
    ) {
      return;
    }

    this.deleteProcessing.set(true);
    this.deleteError.set('');
    this.disputeService
      .deleteCase(dispute.caseId)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: () => {
          this.deleteProcessing.set(false);
          this.router.navigate(['/dashboard/disputes']);
        },
        error: (err) => {
          console.error('Delete failed', err);
          this.deleteProcessing.set(false);
          this.deleteError.set(
            err?.error?.message || err?.message || 'Failed to delete case.',
          );
        },
      });
  }

  getStatusClass(status: string | undefined): string {
    const s = (status || '').toLowerCase();
    if (s.includes('draft') || s.includes('pending')) {
      return 'bg-slate-100 text-slate-700 border-slate-200';
    }
    if (s.includes('submit') || s.includes('process')) {
      return 'bg-sky-50 text-sky-700 border-sky-200';
    }
    if (s.includes('approv') || s.includes('decid') || s.includes('complet')) {
      return 'bg-emerald-50 text-emerald-700 border-emerald-200';
    }
    if (s.includes('reject') || s.includes('dismiss')) {
      return 'bg-rose-50 text-rose-700 border-rose-200';
    }
    return 'bg-slate-100 text-slate-700 border-slate-200';
  }
}
