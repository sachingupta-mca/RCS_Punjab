import { Component, OnInit, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { PortalShellComponent } from '../../../../shared/components/portal-shell/portal-shell.component';
import {
  DisputeMonitoringService,
  DisputeCauselistItem,
} from '../../../../core/services/dispute-monitoring.service';
import { DisputeCaseService } from '../../../../core/services/dispute-case.service';

@Component({
  selector: 'app-dispute-causelist',
  standalone: true,
  imports: [CommonModule, FormsModule, PortalShellComponent],
  templateUrl: './dispute-causelist.component.html',
  styleUrls: ['./dispute-causelist.component.scss'],
})
export class DisputeCauselistComponent implements OnInit {
  readonly isLoading = signal(false);
  readonly error = signal<string | null>(null);
  readonly causelistItems = signal<DisputeCauselistItem[]>([]);

  // Case details management
  readonly selectedCase = signal<any | null>(null);
  readonly showCaseDetailsDialog = signal(false);

  constructor(
    private monitoringService: DisputeMonitoringService,
    private disputeService: DisputeCaseService,
  ) {}

  ngOnInit(): void {
    this.loadCauselist();
  }

  loadCauselist(): void {
    this.isLoading.set(true);
    this.error.set(null);
    const today = new Date().toISOString().split('T')[0];
    this.monitoringService.getCauselist(today).subscribe({
      next: (data) => {
        this.causelistItems.set(data);
        this.isLoading.set(false);
      },
      error: (err) => {
        this.error.set('Failed to load causelist. Please try again.');
        this.isLoading.set(false);
        console.error('Error loading causelist:', err);
      },
    });
  }

  viewCaseDetails(caseId: string): void {
    this.isLoading.set(true);
    this.disputeService.getCaseById(caseId).subscribe({
      next: (data) => {
        this.selectedCase.set(data);
        this.showCaseDetailsDialog.set(true);
        this.isLoading.set(false);
      },
      error: (err) => {
        this.isLoading.set(false);
        alert('Failed to load case details: ' + err.message);
        console.error('Error loading case details:', err);
      },
    });
  }

  closeCaseDetailsDialog(): void {
    this.showCaseDetailsDialog.set(false);
    this.selectedCase.set(null);
  }
}
