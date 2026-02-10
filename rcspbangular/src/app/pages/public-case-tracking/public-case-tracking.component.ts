import { Component, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import {
  PublicTrackingService,
  PublicCaseDetails,
} from '../../core/services/public-tracking.service';

@Component({
  selector: 'app-public-case-tracking',
  standalone: true,
  imports: [CommonModule, FormsModule],
  templateUrl: './public-case-tracking.component.html',
  styleUrls: ['./public-case-tracking.component.scss'],
})
export class PublicCaseTrackingComponent {
  caseNumber = signal('');
  isLoading = signal(false);
  caseDetails = signal<PublicCaseDetails | null>(null);
  error = signal<string | null>(null);

  constructor(private trackingService: PublicTrackingService) {}

  searchCase(): void {
    const caseNum = this.caseNumber().trim();

    if (!caseNum) {
      this.error.set('Please enter a case number');
      return;
    }

    this.isLoading.set(true);
    this.error.set(null);
    this.caseDetails.set(null);

    this.trackingService.trackCase(caseNum).subscribe({
      next: (data) => {
        this.caseDetails.set(data);
        this.isLoading.set(false);
      },
      error: (err) => {
        if (err.status === 404) {
          this.error.set(
            'Case not found. Please check the case number and try again.',
          );
        } else {
          this.error.set(
            'Failed to retrieve case details. Please try again later.',
          );
        }
        this.isLoading.set(false);
        console.error('Error tracking case:', err);
      },
    });
  }

  formatDate(dateString?: string): string {
    if (!dateString) return 'N/A';
    const date = new Date(dateString);
    return date.toLocaleDateString('en-IN', {
      year: 'numeric',
      month: 'long',
      day: 'numeric',
    });
  }

  reset(): void {
    this.caseNumber.set('');
    this.caseDetails.set(null);
    this.error.set(null);
  }
}
