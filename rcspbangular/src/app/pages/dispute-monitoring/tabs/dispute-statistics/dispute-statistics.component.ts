import { Component, OnInit, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { PortalShellComponent } from '../../../../shared/components/portal-shell/portal-shell.component';
import {
  DisputeMonitoringService,
  DisputeStatistics,
} from '../../../../core/services/dispute-monitoring.service';

@Component({
  selector: 'app-dispute-statistics',
  standalone: true,
  imports: [CommonModule, PortalShellComponent],
  templateUrl: './dispute-statistics.component.html',
  styleUrls: ['./dispute-statistics.component.scss'],
})
export class DisputeStatisticsComponent implements OnInit {
  readonly isLoading = signal(false);
  readonly error = signal<string | null>(null);
  readonly statistics = signal<DisputeStatistics | null>(null);

  constructor(private monitoringService: DisputeMonitoringService) {}

  ngOnInit(): void {
    this.loadStatistics();
  }

  loadStatistics(): void {
    this.isLoading.set(true);
    this.error.set(null);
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
}
