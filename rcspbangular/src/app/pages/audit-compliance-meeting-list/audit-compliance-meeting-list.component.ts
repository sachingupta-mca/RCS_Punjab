import {
  ChangeDetectionStrategy,
  Component,
  inject,
  OnInit,
  signal,
  computed,
} from '@angular/core';
import { CommonModule } from '@angular/common';
import { Router } from '@angular/router';
import { PortalShellComponent } from '../../shared/components/portal-shell/portal-shell.component';

// Define Interface locally for demo
interface ComplianceMeeting {
  id: string;
  societyName: string;
  societyRegNo: string;
  title: string;
  date: string; // ISO String
  time: string;
  status: 'SCHEDULED' | 'CONCLUDED';
}

@Component({
  selector: 'app-audit-compliance-meeting-list',
  standalone: true,
  imports: [CommonModule, PortalShellComponent],
  templateUrl: './audit-compliance-meeting-list.component.html',
  styleUrl: './audit-compliance-meeting-list.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class AuditComplianceMeetingListComponent implements OnInit {
  private readonly router = inject(Router);

  // Signals for state
  readonly meetings = signal<ComplianceMeeting[]>([]);
  readonly loading = signal(true);
  readonly searchText = signal('');
  readonly statusFilter = signal('');

  // Computed signal for filtering
  readonly filteredMeetings = computed(() => {
    const search = this.searchText().toLowerCase();
    const status = this.statusFilter();

    return this.meetings().filter((m) => {
      const matchesSearch =
        m.societyName.toLowerCase().includes(search) ||
        m.title.toLowerCase().includes(search);
      const matchesStatus = status ? m.status === status : true;
      return matchesSearch && matchesStatus;
    });
  });

  ngOnInit(): void {
    this.loadDummyData();
  }

  loadDummyData() {
    this.loading.set(true);
    // Simulate API Call
    setTimeout(() => {
      this.meetings.set([
        {
          id: '1',
          societyName: 'The Punjab State Cooperative Bank Ltd.',
          societyRegNo: 'REG-001',
          title: 'March 2026 Compliance Review',
          date: '2026-03-10T00:00:00',
          time: '10:00 AM',
          status: 'SCHEDULED',
        },
        {
          id: '2',
          societyName: 'Jalandhar Central Cooperative Bank',
          societyRegNo: 'REG-002',
          title: 'Feb 2026 Monthly Meeting',
          date: '2026-02-15T00:00:00',
          time: '02:00 PM',
          status: 'CONCLUDED',
        },
        {
          id: '3',
          societyName: 'Ludhiana Primary Agri Society',
          societyRegNo: 'REG-003',
          title: 'Urgent Audit Compliance Check',
          date: '2026-03-12T00:00:00',
          time: '11:00 AM',
          status: 'SCHEDULED',
        },
      ]);
      this.loading.set(false);
    }, 800);
  }

  navigateToSchedule(): void {
    // Navigate to the schedule form component
    this.router.navigate(['/dashboard/audit-compliance-meeting/schedule']);
  }

  applyFilters(): void {
    // Logic handled by computed signal in this demo
  }

  resetFilters(): void {
    this.searchText.set('');
    this.statusFilter.set('');
  }

  // Helper for Status Badge Styling
  getStatusConfig(status: string): { label: string; classes: string } {
    if (status === 'SCHEDULED') {
      return {
        label: 'Scheduled',
        classes: 'bg-blue-100 text-blue-700 text-xs font-semibold px-3 py-1 rounded-full',
      };
    } else if (status === 'CONCLUDED') {
      return {
        label: 'Concluded',
        classes: 'bg-green-100 text-green-700 text-xs font-semibold px-3 py-1 rounded-full',
      };
    }
    return {
      label: status,
      classes: 'bg-gray-100 text-gray-700 text-xs font-semibold px-3 py-1 rounded-full',
    };
  }
}