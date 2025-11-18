import {
  ChangeDetectionStrategy,
  Component,
  DestroyRef,
  OnInit,
  computed,
  inject,
  signal,
} from '@angular/core';
import { CommonModule } from '@angular/common';
import { RouterLink } from '@angular/router';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { StaffShellComponent } from '../../shared/components/staff-shell/staff-shell.component';
import {
  NODAL_NAV_ITEMS,
  STAFF_SUPPORT_ITEMS,
} from '../../shared/config/staff-navigation';
import { UserService } from '../../core/services/user.service';
import { ManagedUserSummary } from '../../core/models/user.models';

type AssignmentNote = {
  title: string;
  status: 'info' | 'warning' | 'success';
  detail: string;
};

@Component({
  selector: 'app-nodal-dashboard',
  standalone: true,
  imports: [CommonModule, RouterLink, StaffShellComponent],
  templateUrl: './nodal-dashboard.component.html',
  styleUrl: './nodal-dashboard.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class NodalOfficerDashboardComponent implements OnInit {
  private readonly userService = inject(UserService);
  private readonly destroyRef = inject(DestroyRef);

  readonly navItems = NODAL_NAV_ITEMS;
  readonly supportItems = STAFF_SUPPORT_ITEMS;

  readonly users = signal<ManagedUserSummary[]>([]);
  readonly loading = signal(true);
  readonly error = signal('');

  readonly totalUsers = computed(() => this.users().length);
  readonly staffUsers = computed(() =>
    this.users().filter((user) => this.isStaffUser(user.userType)).length
  );
  readonly societyUsers = computed(() =>
    this.users().filter(
      (user) => (user.userType ?? '').toLowerCase().includes('society')
    ).length
  );
  readonly applicantUsers = computed(() =>
    this.users().filter(
      (user) => (user.userType ?? '').toLowerCase() === 'applicant'
    ).length
  );
  readonly districtCoverage = computed(() => {
    const districts = new Set(
      this.users()
        .map((user) => user.district?.toLowerCase())
        .filter((value): value is string => Boolean(value))
    );
    return districts.size;
  });

  readonly districtDistribution = computed(() => {
    const distribution = new Map<string, number>();
    this.users().forEach((user) => {
      const key = user.district || 'Statewide';
      distribution.set(key, (distribution.get(key) ?? 0) + 1);
    });
    return Array.from(distribution.entries())
      .map(([district, count]) => ({ district, count }))
      .sort((a, b) => b.count - a.count)
      .slice(0, 4);
  });

  readonly highlightUsers = computed(() =>
    this.users()
      .filter((user) => this.isStaffUser(user.userType))
      .slice(0, 5)
  );

  readonly assignmentNotes: AssignmentNote[] = [
    {
      title: 'Validate mohali scope shift',
      status: 'warning',
      detail: 'New inspector requesting circle level access.',
    },
    {
      title: 'Two society delegates pending',
      status: 'info',
      detail: 'Awaiting supporting documents upload.',
    },
    {
      title: 'Audit follow-up cleared',
      status: 'success',
      detail: 'Earlier flagged node verified and closed.',
    },
  ];

  ngOnInit(): void {
    this.loadScopedUsers();
  }

  refreshUsers(): void {
    if (this.loading()) {
      return;
    }
    this.loadScopedUsers();
  }

  private loadScopedUsers(): void {
    this.loading.set(true);
    this.error.set('');
    this.userService
      .getAllUsersUnderMe()
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (users) => {
          this.users.set(users ?? []);
          this.loading.set(false);
        },
        error: () => {
          this.loading.set(false);
          this.error.set('Unable to fetch scoped users at the moment.');
          this.users.set([]);
        },
      });
  }

  private isStaffUser(userType?: string | null): boolean {
    if (!userType) {
      return false;
    }
    const normalized = userType.toLowerCase();
    return normalized !== 'applicant';
  }
}
