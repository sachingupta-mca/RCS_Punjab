import { Component, Input } from '@angular/core';
import { CommonModule } from '@angular/common';
import { DisputeHearing } from '../../../../../core/services/dispute-monitoring.service';

@Component({
  selector: 'app-hearing-overview-tab',
  standalone: true,
  imports: [CommonModule],
  template: `
    <div class="space-y-6">
      <!-- Case Summary -->
      <div class="rounded-lg border border-slate-200 p-4">
        <h4 class="mb-4 text-sm font-bold uppercase text-slate-500">
          Case Summary
        </h4>
        <div class="grid grid-cols-2 gap-4">
          <div>
            <p class="text-xs text-slate-400">Case Number</p>
            <p class="font-semibold text-slate-900">
              {{ caseDetails?.caseNumber || 'N/A' }}
            </p>
          </div>
          <div>
            <p class="text-xs text-slate-400">Status</p>
            <span
              class="inline-flex rounded-full bg-slate-100 px-2 py-1 text-xs font-semibold text-slate-700"
            >
              {{ caseDetails?.status || 'Active' }}
            </span>
          </div>
          <div class="col-span-2">
            <p class="text-xs text-slate-400">Subject</p>
            <p class="text-sm text-slate-900">
              {{ caseDetails?.subject || 'N/A' }}
            </p>
          </div>
        </div>
      </div>

      <!-- Parties -->
      <div class="grid grid-cols-2 gap-4">
        <div class="rounded-lg border border-slate-200 p-4">
          <span
            class="mb-2 inline-block rounded bg-sky-50 px-2 py-0.5 text-xs font-semibold text-sky-700"
            >Petitioner</span
          >
          <p class="font-bold text-slate-900">
            {{ caseDetails?.petitionerDetails?.name || 'N/A' }}
          </p>
        </div>
        <div class="rounded-lg border border-slate-200 p-4">
          <span
            class="mb-2 inline-block rounded bg-indigo-50 px-2 py-0.5 text-xs font-semibold text-indigo-700"
            >Respondent</span
          >
          <p class="font-bold text-slate-900">
            {{ caseDetails?.respondentDetails?.name || 'N/A' }}
          </p>
        </div>
      </div>
    </div>
  `,
})
export class HearingOverviewTabComponent {
  @Input() caseDetails: any;
  @Input() hearing: DisputeHearing | null = null;
}
