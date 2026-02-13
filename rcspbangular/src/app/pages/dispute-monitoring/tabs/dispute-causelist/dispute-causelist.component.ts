import { Component, OnInit, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { PortalShellComponent } from '../../../../shared/components/portal-shell/portal-shell.component';
import {
  DisputeMonitoringService,
  DisputeCauselistItem,
} from '../../../../core/services/dispute-monitoring.service';
import { RouterLink } from '@angular/router';

@Component({
  selector: 'app-dispute-causelist',
  standalone: true,
  imports: [CommonModule, PortalShellComponent, RouterLink],
  templateUrl: './dispute-causelist.component.html',
  styleUrls: ['./dispute-causelist.component.scss'],
})
export class DisputeCauselistComponent implements OnInit {
  readonly isLoading = signal(false);
  readonly error = signal<string | null>(null);
  readonly causelistItems = signal<DisputeCauselistItem[]>([]);

  constructor(private monitoringService: DisputeMonitoringService) {}

  ngOnInit(): void {
    this.loadCauselist();
  }

  loadCauselist(): void {
    this.isLoading.set(true);
    this.error.set(null);
    const date = new Date();
    const today = `${date.getFullYear()}-${String(date.getMonth() + 1).padStart(2, '0')}-${String(date.getDate()).padStart(2, '0')}`;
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
}
