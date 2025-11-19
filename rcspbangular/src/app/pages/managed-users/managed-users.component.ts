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
import { takeUntilDestroyed, toSignal } from '@angular/core/rxjs-interop';
import { ApplicantShellComponent } from '../../shared/components/applicant-shell/applicant-shell.component';
import { UserService } from '../../core/services/user.service';
import { ManagedUserSummary } from '../../core/models/user.models';
import { AuthService } from '../../core/services/auth.service';
import {
  hasSystemWideAccess,
  isStaffUser,
} from '../../core/utils/user-access';

type ViewMode = 'scope' | 'global';

@Component({
  selector: 'app-managed-users',
  standalone: true,
  imports: [CommonModule, RouterLink, ApplicantShellComponent],
  templateUrl: './managed-users.component.html',
  styleUrl: './managed-users.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ManagedUsersComponent implements OnInit {
  private readonly userService = inject(UserService);
  private readonly authService = inject(AuthService);
  private readonly destroyRef = inject(DestroyRef);

  readonly currentUser = toSignal(this.authService.currentUser$, {
    initialValue: null,
  });

  readonly scopeUsers = signal<ManagedUserSummary[]>([]);
  readonly globalUsers = signal<ManagedUserSummary[]>([]);
  readonly viewMode = signal<ViewMode>('scope');
  readonly loading = signal(false);
  readonly error = signal('');
  readonly searchTerm = signal('');
  readonly selectedUser = signal<ManagedUserSummary | null>(null);

  readonly canViewGlobal = computed(() =>
    hasSystemWideAccess(this.currentUser())
  );

  readonly activeUsers = computed(() =>
    this.viewMode() === 'global' ? this.globalUsers() : this.scopeUsers()
  );

  readonly filteredUsers = computed(() => {
    const list = this.activeUsers();
    const search = this.searchTerm().trim().toLowerCase();
    if (!search) {
      return list;
    }
    return list.filter((user) => {
      return (
        user.name.toLowerCase().includes(search) ||
        (user.email ?? '').toLowerCase().includes(search) ||
        (user.mobile ?? '').toLowerCase().includes(search) ||
        (user.district ?? '').toLowerCase().includes(search)
      );
    });
  });

  readonly totalUsers = computed(() => this.activeUsers().length);
  readonly staffCount = computed(
    () =>
      this.activeUsers().filter((user) => isStaffUser(user.userType)).length
  );
  readonly applicantCount = computed(
    () =>
      this.activeUsers().filter((user) => !isStaffUser(user.userType)).length
  );
  readonly coverageCount = computed(
    () =>
      new Set(
        this.activeUsers()
          .map((user) => user.district?.toLowerCase())
          .filter((value): value is string => Boolean(value))
      ).size
  );

  ngOnInit(): void {
    this.loadUsers('scope');
    this.authService
      .loadCurrentUser()
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe();
  }

  switchView(mode: ViewMode): void {
    if (mode === 'global' && !this.canViewGlobal()) {
      return;
    }
    if (
      this.viewMode() === mode &&
      (mode === 'global' ? this.globalUsers().length : this.scopeUsers().length)
    ) {
      this.viewMode.set(mode);
      this.error.set('');
      return;
    }
    this.loadUsers(mode);
  }

  refresh(): void {
    this.loadUsers(this.viewMode());
  }

  handleSearch(event: Event): void {
    const input = event.target as HTMLInputElement | null;
    this.searchTerm.set(input?.value ?? '');
  }

  selectUser(user: ManagedUserSummary): void {
    this.selectedUser.set(user);
  }

  trackByUserId(_: number, user: ManagedUserSummary): string {
    return user.id;
  }

  private loadUsers(mode: ViewMode): void {
    if (mode === 'global' && !this.canViewGlobal()) {
      return;
    }
    this.viewMode.set(mode);
    this.loading.set(true);
    this.error.set('');
    this.selectedUser.set(null);

    const source$ =
      mode === 'global'
        ? this.userService.getAllUsers()
        : this.userService.getAllUsersUnderMe();

    source$.pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: (users) => {
        const list = users ?? [];
        if (mode === 'global') {
          this.globalUsers.set(list);
        } else {
          this.scopeUsers.set(list);
        }
        this.loading.set(false);
      },
      error: () => {
        this.loading.set(false);
        this.error.set(
          mode === 'global'
            ? 'Unable to load all users right now.'
            : 'Unable to fetch workspace users.'
        );
        if (mode === 'global') {
          this.globalUsers.set([]);
        } else {
          this.scopeUsers.set([]);
        }
      },
    });
  }
}
