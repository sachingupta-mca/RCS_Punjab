import {
  ChangeDetectionStrategy,
  Component,
  DestroyRef,
  OnInit,
  inject,
  signal,
} from '@angular/core';
import { CommonModule, DatePipe } from '@angular/common';
import { RouterLink } from '@angular/router';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { finalize } from 'rxjs';

import { DisputeCaseService } from '../../core/services/dispute-case.service';
import { DisputeCaseSummary } from '../../core/models/dispute-case.models';
import { PortalShellComponent } from '../../shared/components/portal-shell/portal-shell.component';

@Component({
  selector: 'app-dispute-case-list',
  standalone: true,
  imports: [CommonModule, RouterLink, DatePipe, PortalShellComponent],
  templateUrl: './dispute-case-list.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class DisputeCaseListComponent implements OnInit {
  private readonly disputeService = inject(DisputeCaseService);
  private readonly destroyRef = inject(DestroyRef);

  readonly disputes = signal<DisputeCaseSummary[]>([]);
  readonly loading = signal(true);
  readonly error = signal('');

  ngOnInit(): void {
    this.loadDisputes();
  }

  private loadDisputes() {
    this.loading.set(true);
    this.error.set('');

    this.disputeService
      .getMyDisputes()
      .pipe(
        takeUntilDestroyed(this.destroyRef),
        finalize(() => this.loading.set(false)),
      )
      .subscribe({
        next: (result) => {
          this.disputes.set(result || []);
        },
        error: (err) => {
          console.error('Failed to fetch disputes', err);
          this.error.set(
            err?.message || 'Unable to load disputes from the server.',
          );
        },
      });
  }

  deleteDispute(caseId: string): void {
    if (
      !confirm(
        'Are you sure you want to delete this dispute case? This action cannot be undone.',
      )
    ) {
      return;
    }

    this.loading.set(true);
    this.disputeService.deleteCase(caseId).subscribe({
      next: () => {
        this.loadDisputes(); // Refresh list
      },
      error: (err) => {
        console.error('Delete failed', err);
        this.loading.set(false);
        this.error.set(
          err?.error?.message || err?.message || 'Failed to delete case.',
        );
        // Auto-dismiss error after 5 seconds
        setTimeout(() => this.error.set(''), 5000);
      },
    });
  }

  getStatusClass(status: string): string {
    const s = (status || '').toLowerCase();
    if (s.includes('draft') || s.includes('pending')) {
      return 'bg-slate-100 text-slate-700 border-slate-200';
    }
    if (s.includes('submit') || s.includes('process')) {
      return 'bg-sky-50 text-sky-700 border-sky-200';
    }
    if (
      s.includes('approv') ||
      s.includes('register') ||
      s.includes('complet')
    ) {
      return 'bg-emerald-50 text-emerald-700 border-emerald-200';
    }
    if (s.includes('reject') || s.includes('cancel')) {
      return 'bg-rose-50 text-rose-700 border-rose-200';
    }
    if (s.includes('query') || s.includes('clarification')) {
      return 'bg-amber-50 text-amber-700 border-amber-200';
    }
    return 'bg-slate-100 text-slate-700 border-slate-200';
  }
}
