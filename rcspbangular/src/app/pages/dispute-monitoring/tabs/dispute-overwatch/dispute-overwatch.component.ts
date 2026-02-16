import { Component, OnInit, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { PortalShellComponent } from '../../../../shared/components/portal-shell/portal-shell.component';
import {
  DisputeMonitoringService,
  DisputeOverwatchCourt,
} from '../../../../core/services/dispute-monitoring.service';

@Component({
  selector: 'app-dispute-overwatch',
  standalone: true,
  imports: [CommonModule, PortalShellComponent],
  templateUrl: './dispute-overwatch.component.html',
  styleUrls: ['./dispute-overwatch.component.scss'],
})
export class DisputeOverwatchComponent implements OnInit {
  readonly isLoading = signal(false);
  readonly error = signal<string | null>(null);
  readonly overwatchData = signal<DisputeOverwatchCourt[]>([]);

  constructor(private monitoringService: DisputeMonitoringService) {}

  ngOnInit(): void {
    this.loadOverwatch();
  }

  loadOverwatch(): void {
    this.isLoading.set(true);
    this.error.set(null);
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
}
