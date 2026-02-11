import { Component, OnInit, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { PortalShellComponent } from '../../shared/components/portal-shell/portal-shell.component';
import {
  DisputeMonitoringService,
  DisputeInboxItem,
  DisputeCauselistItem,
  DisputeStatistics,
  DisputeOverwatchCourt,
  CreateHearingRequest,
  UpdateHearingRequest,
} from '../../core/services/dispute-monitoring.service';

type TabType = 'inbox' | 'causelist' | 'statistics' | 'overwatch';

@Component({
  selector: 'app-dispute-monitoring',
  standalone: true,
  imports: [CommonModule, FormsModule, PortalShellComponent],
  templateUrl: './dispute-monitoring.component.html',
  styleUrls: ['./dispute-monitoring.component.scss'],
})
export class DisputeMonitoringComponent implements OnInit {
  readonly activeTab = signal<TabType>('inbox');
  readonly isLoading = signal(false);
  readonly error = signal<string | null>(null);

  // Data signals
  readonly inboxItems = signal<DisputeInboxItem[]>([]);
  readonly causelistItems = signal<DisputeCauselistItem[]>([]);
  readonly statistics = signal<DisputeStatistics | null>(null);
  readonly overwatchData = signal<DisputeOverwatchCourt[]>([]);

  // Hearing management
  readonly showCreateHearingDialog = signal(false);
  readonly showUpdateHearingDialog = signal(false);
  readonly selectedCaseId = signal<string | null>(null);
  readonly selectedHearingId = signal<string | null>(null);

  // Form data
  createHearingForm: CreateHearingRequest = {
    caseId: '',
    hearingDate: '',
    hearingTime: '',
    internalNotes: '',
  };

  updateHearingForm: UpdateHearingRequest = {
    hearingId: '',
    proceedings: '',
    internalNotes: '',
    nextHearingDate: '',
    status: 'CONDUCTED',
  };

  constructor(private monitoringService: DisputeMonitoringService) {}

  ngOnInit(): void {
    this.loadActiveTabData();
  }

  switchTab(tab: TabType): void {
    this.activeTab.set(tab);
    this.loadActiveTabData();
  }

  loadActiveTabData(): void {
    const tab = this.activeTab();
    this.isLoading.set(true);
    this.error.set(null);

    switch (tab) {
      case 'inbox':
        this.loadInbox();
        break;
      case 'causelist':
        this.loadCauselist();
        break;
      case 'statistics':
        this.loadStatistics();
        break;
      case 'overwatch':
        this.loadOverwatch();
        break;
    }
  }

  private loadInbox(): void {
    this.monitoringService.getInbox('FILED').subscribe({
      next: (data) => {
        this.inboxItems.set(data);
        this.isLoading.set(false);
      },
      error: (err) => {
        this.error.set('Failed to load inbox. Please try again.');
        this.isLoading.set(false);
        console.error('Error loading inbox:', err);
      },
    });
  }

  private loadCauselist(): void {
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

  private loadStatistics(): void {
    this.monitoringService.getStatistics().subscribe({
      next: (data) => {
        this.statistics.set(data);
        this.isLoading.set(false);
      },
      error: (err) => {
        this.error.set('Failed to load statistics. Please try again.');
        this.isLoading.set(false);
        console.error('Error loading statistics:', err);
      },
    });
  }

  private loadOverwatch(): void {
    this.monitoringService.getOverwatch().subscribe({
      next: (data) => {
        this.overwatchData.set(data);
        this.isLoading.set(false);
      },
      error: (err) => {
        this.error.set('Failed to load overwatch data. Please try again.');
        this.isLoading.set(false);
        console.error('Error loading overwatch:', err);
      },
    });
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
        this.loadCauselist();
        alert('Hearing scheduled successfully');
      },
      error: (err) => {
        this.isLoading.set(false);
        alert('Failed to schedule hearing: ' + err.message);
        console.error('Error creating hearing:', err);
      },
    });
  }

  openUpdateHearingDialog(hearingId: string): void {
    this.selectedHearingId.set(hearingId);
    this.updateHearingForm = {
      hearingId: hearingId,
      proceedings: '',
      internalNotes: '',
      nextHearingDate: '',
      status: 'CONDUCTED',
    };
    this.showUpdateHearingDialog.set(true);
  }

  closeUpdateHearingDialog(): void {
    this.showUpdateHearingDialog.set(false);
    this.selectedHearingId.set(null);
  }

  submitUpdateHearing(): void {
    this.isLoading.set(true);
    this.monitoringService.updateHearing(this.updateHearingForm).subscribe({
      next: () => {
        this.isLoading.set(false);
        this.closeUpdateHearingDialog();
        this.loadCauselist();
        alert('Hearing updated successfully');
      },
      error: (err) => {
        this.isLoading.set(false);
        alert('Failed to update hearing: ' + err.message);
        console.error('Error updating hearing:', err);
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
