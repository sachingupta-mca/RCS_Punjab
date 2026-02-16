import { Component, OnInit, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { PortalShellComponent } from '../../../../shared/components/portal-shell/portal-shell.component';
import {
  DisputeMonitoringService,
  DisputeInboxItem,
  CreateHearingRequest,
} from '../../../../core/services/dispute-monitoring.service';

@Component({
  selector: 'app-dispute-inbox',
  standalone: true,
  imports: [CommonModule, FormsModule, PortalShellComponent],
  templateUrl: './dispute-inbox.component.html',
  styleUrls: ['./dispute-inbox.component.scss'],
})
export class DisputeInboxComponent implements OnInit {
  readonly isLoading = signal(false);
  readonly error = signal<string | null>(null);
  readonly inboxItems = signal<DisputeInboxItem[]>([]);

  // Pagination & Search
  readonly currentPage = signal(1);
  readonly pageSize = signal(10);
  readonly totalItems = signal(0);
  readonly searchTerm = signal('');

  // Hearing management
  readonly showCreateHearingDialog = signal(false);
  readonly selectedCaseId = signal<string | null>(null);

  createHearingForm: CreateHearingRequest = {
    caseId: '',
    hearingDate: '',
    hearingTime: '',
    internalNotes: '',
  };

  constructor(private monitoringService: DisputeMonitoringService) {}

  ngOnInit(): void {
    this.loadInbox();
  }

  loadInbox(): void {
    this.isLoading.set(true);
    this.error.set(null);
    this.monitoringService
      .getInbox('FILED', this.currentPage(), this.pageSize(), this.searchTerm())
      .subscribe({
        next: (data) => {
          this.inboxItems.set(data.items);
          this.totalItems.set(data.totalCount);
          this.isLoading.set(false);
        },
        error: (err) => {
          this.error.set('Failed to load inbox. Please try again.');
          this.isLoading.set(false);
          console.error('Error loading inbox:', err);
        },
      });
  }

  onPageChange(page: number): void {
    this.currentPage.set(page);
    this.loadInbox();
  }

  onSearch(term: string): void {
    this.searchTerm.set(term);
    this.currentPage.set(1); // Reset to first page on search
    this.loadInbox();
  }

  get totalPages(): number {
    return Math.ceil(this.totalItems() / this.pageSize());
  }

  get pages(): number[] {
    const total = this.totalPages;
    const current = this.currentPage();
    const visiblePages = 5;

    let start = Math.max(1, current - Math.floor(visiblePages / 2));
    let end = Math.min(total, start + visiblePages - 1);

    if (end - start + 1 < visiblePages) {
      start = Math.max(1, end - visiblePages + 1);
    }

    return Array.from({ length: end - start + 1 }, (_, i) => start + i);
  }

  // Hearing Management Methods
  openCreateHearingDialog(caseId: string): void {
    this.selectedCaseId.set(caseId);
    this.createHearingForm = {
      caseId: caseId,
      hearingDate: '',
      hearingTime: '',
      internalNotes: '',
    };
    this.showCreateHearingDialog.set(true);
  }

  closeCreateHearingDialog(): void {
    this.showCreateHearingDialog.set(false);
    this.selectedCaseId.set(null);
  }

  submitCreateHearing(): void {
    if (!this.createHearingForm.hearingDate) {
      alert('Please select a hearing date');
      return;
    }

    this.isLoading.set(true);
    this.monitoringService.createHearing(this.createHearingForm).subscribe({
      next: () => {
        this.isLoading.set(false);
        this.closeCreateHearingDialog();
        this.loadInbox(); // Reload inbox to reflect changes if necessary
        alert('Hearing scheduled successfully');
      },
      error: (err) => {
        this.isLoading.set(false);
        alert('Failed to schedule hearing: ' + err.message);
        console.error('Error creating hearing:', err);
      },
    });
  }

  formatDate(dateString: string): string {
    const date = new Date(dateString);
    return date.toLocaleDateString('en-IN', {
      year: 'numeric',
      month: 'short',
      day: 'numeric',
    });
  }
}
