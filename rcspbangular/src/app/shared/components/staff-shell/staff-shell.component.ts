import {
  ChangeDetectionStrategy,
  Component,
  HostListener,
  Input,
  inject,
  signal,
} from '@angular/core';
import { CommonModule } from '@angular/common';
import { Router, RouterLink } from '@angular/router';
import { toSignal } from '@angular/core/rxjs-interop';
import { take } from 'rxjs';
import { AuthService } from '../../../core/services/auth.service';
import {
  StaffNavItem,
  StaffSupportItem,
} from '../../models/staff-shell.models';
import { PortalHeaderComponent } from '../../../shared/components/portal-header/portal-header.component';
import { PortalSidebarComponent } from '../../../shared/components/portal-sidebar/portal-sidebar.component';
@Component({
  selector: 'app-staff-shell',
  standalone: true,
  imports: [CommonModule, PortalSidebarComponent, PortalHeaderComponent],
  templateUrl: './staff-shell.component.html',
  styleUrl: './staff-shell.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class StaffShellComponent {
  private readonly authService = inject(AuthService);
  private readonly router = inject(Router);
  readonly currentUser = toSignal(this.authService.currentUser$, {
    initialValue: null,
  });

  @Input() workspaceTag = 'Administration Workspace';
  @Input() pageTitle = 'Control Center';
  @Input() navItems: StaffNavItem[] = [];
  @Input() supportItems: StaffSupportItem[] = [];
  @Input() activeNav: string | null = null;
  @Input() contextBadge?: string;
  @Input() showSearch = true;

  readonly logoutProcessing = signal(false);
  readonly userMenuOpen = signal(false);
  readonly showResetPanel = signal(false);

  getInitials(name?: string | null): string {
    if (!name) {
      return 'AD';
    }
    const [first = 'A', second = 'D'] = name
      .trim()
      .split(/\s+/)
      .map((part) => part[0]?.toUpperCase())
      .filter(Boolean);
    return `${first ?? 'A'}${second ?? first ?? 'D'}`.slice(0, 2);
  }

  isInternalLink(href?: string | null): boolean {
    return !!href && href.startsWith('/');
  }

  isNavActive(label: string): boolean {
    return this.activeNav?.toLowerCase() === label.toLowerCase();
  }

  toggleUserMenu(event: MouseEvent): void {
    event.stopPropagation();
    this.userMenuOpen.update((open) => !open);
  }
  navigateToProfile(): void {
    this.closeUserMenu();
    this.router.navigate(['/applicant/profile']);
  }
  navigateToResetPassword(): void {
    this.closeUserMenu();
    this.showResetPanel.set(true);
  }

  navigateToBilling(): void {
    this.closeUserMenu();
    this.router.navigate(['/admin/dashboard'], {
      queryParams: { section: 'billing' },
    });
  }

  navigateToSettings(): void {
    this.closeUserMenu();
    this.router.navigate(['/admin/dashboard'], {
      queryParams: { section: 'settings' },
    });
  }
  @HostListener('document:click')
  closeUserMenu(): void {
    this.userMenuOpen.set(false);
  }

  logout(): void {
    if (this.logoutProcessing()) {
      return;
    }
    this.logoutProcessing.set(true);
    this.authService
      .logout()
      .pipe(take(1))
      .subscribe({
        next: () => {
          this.logoutProcessing.set(false);
          this.authService.clearSession();
          this.router.navigate(['/login']);
        },
        error: () => {
          this.logoutProcessing.set(false);
        },
      });
  }
}
