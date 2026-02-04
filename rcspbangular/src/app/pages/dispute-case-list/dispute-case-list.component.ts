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
    if (!confirm('Are you sure you want to delete this dispute case?')) {
      return;
    }

    this.disputeService
      .deleteDispute(caseId)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: () => {
          this.loadDisputes();
        },
        error: (err) => {
          console.error('Failed to delete dispute', err);
          alert(
            'Failed to delete dispute: ' + (err?.message || 'Unknown error'),
          );
        },
      });
  }
}
