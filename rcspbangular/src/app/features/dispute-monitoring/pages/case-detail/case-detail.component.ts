import { Component, OnInit, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { ActivatedRoute, Router } from '@angular/router';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { MatTabsModule } from '@angular/material/tabs';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { PortalShellComponent } from '../../../../shared/components/portal-shell/portal-shell.component';
import { DisputeMonitoringService } from '../../../../core/services/dispute-monitoring.service';

@Component({
  selector: 'app-case-detail',
  standalone: true,
  imports: [
    CommonModule,
    MatButtonModule,
    MatIconModule,
    MatTabsModule,
    MatProgressSpinnerModule,
    PortalShellComponent,
  ],
  templateUrl: './case-detail.component.html',
  styleUrls: ['./case-detail.component.scss'],
})
export class CaseDetailComponent implements OnInit {
  caseId = signal<string | null>(null);
  caseDetails = signal<any | null>(null);
  isLoading = signal(true);
  error = signal<string | null>(null);

  constructor(
    private route: ActivatedRoute,
    private router: Router,
    private monitoringService: DisputeMonitoringService,
  ) {}

  ngOnInit(): void {
    const id = this.route.snapshot.paramMap.get('caseId');
    if (id) {
      this.caseId.set(id);
      this.loadCaseDetails(id);
    } else {
      this.router.navigate(['/dashboard/dispute-monitoring']);
    }
  }

  loadCaseDetails(caseId: string): void {
    this.isLoading.set(true);
    this.error.set(null);

    this.monitoringService.getCaseDetails(caseId).subscribe({
      next: (data) => {
        console.log('Case details:', data);
        this.caseDetails.set(data);
        this.isLoading.set(false);
      },
      error: (err) => {
        console.error('Error fetching case details', err);
        this.error.set('Failed to load case details. Please try again.');
        this.isLoading.set(false);
      },
    });
  }

  formatFileSize(bytes: number): string {
    if (bytes < 1024) return bytes + ' B';
    if (bytes < 1024 * 1024) return (bytes / 1024).toFixed(2) + ' KB';
    return (bytes / (1024 * 1024)).toFixed(2) + ' MB';
  }

  downloadDocument(documentId: string): void {
    const caseId = this.caseId();
    if (caseId) {
      window.open(
        `/api/DisputeCases/${caseId}/documents/${documentId}/download`,
        '_blank',
      );
    }
  }

  goBack(): void {
    this.router.navigate(['/dashboard/dispute-monitoring/hearing-detail']);
  }
}
