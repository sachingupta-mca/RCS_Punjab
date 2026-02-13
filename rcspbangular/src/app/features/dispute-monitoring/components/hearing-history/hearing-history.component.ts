import {
  Component,
  Input,
  OnChanges,
  SimpleChanges,
  signal,
  inject,
} from '@angular/core';
import { CommonModule } from '@angular/common';
import {
  DisputeMonitoringService,
  DisputeHearing,
} from '../../../../core/services/dispute-monitoring.service';

@Component({
  selector: 'app-hearing-history',
  standalone: true,
  imports: [CommonModule],
  template: `
    <div class="h-full flex flex-col">
      <div class="p-4 border-b border-slate-200 bg-slate-50">
        <h3 class="font-semibold text-slate-800">Hearing History</h3>
        <p class="text-xs text-slate-500 mt-1">Timeline of proceedings</p>
      </div>

      <div class="flex-1 overflow-y-auto p-4 space-y-4">
        @if (isLoading()) {
          <div class="text-center py-4 text-slate-500 text-sm">
            Loading history...
          </div>
        } @else if (hearings().length === 0) {
          <div class="text-center py-4 text-slate-500 text-sm">
            No hearing history found.
          </div>
        } @else {
          @for (hearing of hearings(); track hearing.hearingId) {
            <div
              class="relative pl-6 pb-6 border-l border-slate-200 last:border-0 last:pb-0 group"
            >
              <div
                class="absolute -left-[5px] top-0 h-2.5 w-2.5 rounded-full border border-white ring-2"
                [ngClass]="{
                  'bg-emerald-500 ring-emerald-100':
                    hearing.status === 'CONDUCTED' ||
                    hearing.status === 'DISPOSED',
                  'bg-sky-500 ring-sky-100': hearing.status === 'SCHEDULED',
                  'bg-slate-300 ring-slate-100': hearing.status === 'PENDING',
                }"
              ></div>

              <div class="flex items-start justify-between">
                <div>
                  <p
                    class="text-xs font-semibold text-slate-500 uppercase tracking-wide"
                  >
                    {{ hearing.hearingDate | date: 'mediumDate' }}
                  </p>
                  <p class="text-sm font-medium text-slate-900 mt-0.5">
                    {{ hearing.hearingTime || 'Time N/A' }}
                  </p>
                </div>
                @if (hearing.hearingId === currentHearingId) {
                  <span
                    class="px-2 py-0.5 rounded text-[10px] font-bold bg-sky-100 text-sky-700 uppercase"
                    >Current</span
                  >
                }
              </div>

              @if (hearing.proceedings) {
                <div
                  class="mt-2 text-sm text-slate-600 line-clamp-3 bg-slate-50 p-2 rounded border border-slate-100"
                >
                  {{ hearing.proceedings }}
                </div>
              } @else {
                <p class="mt-1 text-xs text-slate-400 italic">
                  No proceedings recorded
                </p>
              }
            </div>
          }
        }
      </div>
    </div>
  `,
  styles: [],
})
export class HearingHistoryComponent implements OnChanges {
  @Input() caseId: string | null = null;
  @Input() currentHearingId: string | null = null;

  hearings = signal<DisputeHearing[]>([]);
  isLoading = signal(false);
  private monitoringService = inject(DisputeMonitoringService);

  ngOnChanges(changes: SimpleChanges): void {
    if (changes['caseId'] && this.caseId) {
      this.loadHistory(this.caseId);
    }
  }

  loadHistory(caseId: string) {
    this.isLoading.set(true);
    this.monitoringService.getHearingsByCaseId(caseId).subscribe({
      next: (hearings) => {
        this.hearings.set(hearings);
        this.isLoading.set(false);
      },
      error: (err) => {
        console.error('Error fetching history', err);
        this.isLoading.set(false);
      },
    });
  }
}
