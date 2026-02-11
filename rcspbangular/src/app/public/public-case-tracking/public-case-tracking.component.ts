import { Component, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { DisputeMonitoringService } from '../../core/services/dispute-monitoring.service';
import { RouterLink } from '@angular/router';

@Component({
  selector: 'app-public-case-tracking',
  standalone: true,
  imports: [CommonModule, FormsModule, RouterLink],
  templateUrl: './public-case-tracking.component.html',
})
export class PublicCaseTrackingComponent {
  caseNumber = signal('');
  isLoading = signal(false);
  error = signal<string | null>(null);
  caseDetails = signal<any | null>(null);

  constructor(private monitoringService: DisputeMonitoringService) {}

  searchCase() {
    if (!this.caseNumber()) return;

    this.isLoading.set(true);
    this.error.set(null);
    this.caseDetails.set(null);

    this.monitoringService.trackCasePublic(this.caseNumber()).subscribe({
      next: (data) => {
        this.caseDetails.set(data);
        this.isLoading.set(false);
      },
      error: (err) => {
        console.error('Error tracking case:', err);
        this.error.set(
          'Case not found or an error occurred. Please check the case number.',
        );
        this.isLoading.set(false);
      },
    });
  }

  downloadOrder(path: string) {
    // Implement download logic or link
    window.open(path, '_blank');
  }
}
