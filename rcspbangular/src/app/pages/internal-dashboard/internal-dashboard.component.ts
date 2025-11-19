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
  INTERNAL_NAV_ITEMS,
  STAFF_SUPPORT_ITEMS,
} from '../../shared/config/staff-navigation';
import { UserService } from '../../core/services/user.service';
import { ManagedUserSummary } from '../../core/models/user.models';

@Component({
  selector: 'app-internal-dashboard',
  standalone: true,
  imports: [CommonModule, RouterLink, StaffShellComponent],
  templateUrl: './internal-dashboard.component.html',
  styleUrl: './internal-dashboard.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class InternalDashboardComponent implements OnInit {
  private readonly userService = inject(UserService);
  private readonly destroyRef = inject(DestroyRef);

  readonly navItems = INTERNAL_NAV_ITEMS;
  readonly supportItems = STAFF_SUPPORT_ITEMS;

  readonly users = signal<ManagedUserSummary[]>([]);
  readonly loading = signal(true);
  readonly error = signal('');

  readonly totalUsers = computed(() => this.users().length);
  readonly inspectorCount = computed(() =>
    this.countByRole(['inspector', 'auditinspector'])
  );
  readonly auditorCount = computed(() =>
    this.countByRole(['chiefauditor', 'srauditor'])
  );
  readonly accountOpsCount = computed(() =>
    this.countByRole(['accountofficer', 'dealinghand'])
  );
  readonly districtCoverage = computed(() => {
    const districts = new Set(
      this.users()
        .map((user) => user.district?.toLowerCase())
        .filter((value): value is string => Boolean(value))
    );
    return districts.size;
  });

  readonly highlightUsers = computed(() =>
    this.users()
      .filter((user) => this.isInternalUser(user.userType))
      .slice(0, 6)
  );

  readonly workQueue = [
    {
      title: 'Audit variance verification',
      status: 'Due today',
      detail: 'Review submissions from SAS Nagar and Bathinda circles.',
    },
    {
      title: 'Scope alignment checks',
      status: 'Pending',
      detail: 'Inspectors requesting new coverage for 3 societies.',
    },
    {
      title: 'Compliance digest',
      status: 'In progress',
      detail: 'Finance branch updating latest account summaries.',
    },
  ];

  ngOnInit(): void {
    this.loadScopedUsers();
  }

  refresh(): void {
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
          this.error.set('Unable to fetch workspace users right now.');
          this.loading.set(false);
          this.users.set([]);
        },
      });
  }

  private countByRole(matches: string[]): number {
    const lookup = matches.map((role) => role.toLowerCase());
    return this.users().filter((user) => {
      const normalized = user.userType?.toLowerCase() ?? '';
      return lookup.includes(normalized);
    }).length;
  }

  private isInternalUser(userType?: string | null): boolean {
    if (!userType) {
      return false;
    }
    const normalized = userType.toLowerCase();
    return [
      'inspector',
      'auditinspector',
      'deputyregistrar',
      'assistantregistrar',
      'jointregistrar',
      'chiefauditor',
      'srauditor',
      'accountofficer',
      'dealinghand',
      'returningofficer',
      'liquidator',
    ].includes(normalized);
  }
}
