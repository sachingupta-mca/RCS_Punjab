import {
  ChangeDetectionStrategy,
  Component,
  DestroyRef,
  inject,
  OnInit,
  signal,
} from '@angular/core';
import { CommonModule } from '@angular/common';
import { Router, RouterLink } from '@angular/router';
import { PortalShellComponent } from '../../shared/components/portal-shell/portal-shell.component';
import { SocietyAmendmentService } from '../../core/services/society-amendment.service';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { SocietyAmendmentResponse } from '../../core/models/society-amendment.models';

@Component({
  selector: 'app-society-amendment-list',
  standalone: true,
  imports: [CommonModule, RouterLink, PortalShellComponent],
  templateUrl: './society-amendment-list.component.html',
  styleUrl: './society-amendment-list.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class SocietyAmendmentListComponent implements OnInit {
  private readonly amendmentService = inject(SocietyAmendmentService);
  private readonly router = inject(Router);
  private readonly destroyRef = inject(DestroyRef);

  // Using 'any' briefly to match the response type if it varies, but ideally SocietyAmendmentResponse or similar
  readonly amendments = signal<any[]>([]);
  readonly loading = signal(true);

  ngOnInit(): void {
    this.amendmentService
      .getMyAmendments()
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (data) => {
          this.amendments.set(data || []);
          this.loading.set(false);
        },
        error: (err) => {
          console.error(err);
          this.loading.set(false);
        },
      });
  }

  editAmendment(id: string): void {
    this.router.navigate(['/dashboard/amendment', id, 'edit']);
  }

  isEditable(status: string): boolean {
    const s = status?.toUpperCase() || '';
    return s === 'DRAFT' || s === 'RETURNED' || s === 'AMEND_RETURNED_SOCIETY';
  }

  getStatusBadgeClass(status: string): string {
    switch (status?.toUpperCase()) {
      case 'DRAFT':
        return 'bg-slate-100 text-slate-700';
      case 'SUBMITTED':
      case 'AMEND_AR_PENDING':
        return 'bg-amber-100 text-amber-700';
      case 'APPROVED':
        return 'bg-emerald-100 text-emerald-700';
      case 'REJECTED':
        return 'bg-rose-100 text-rose-700';
      case 'RETURNED':
      case 'AMEND_RETURNED_SOCIETY':
        return 'bg-orange-100 text-orange-700';
      default:
        return 'bg-slate-100 text-slate-600';
    }
  }
}
