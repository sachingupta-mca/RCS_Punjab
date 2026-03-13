import {
  ChangeDetectionStrategy,
  Component,
  HostListener,
  Input,
  inject,
  signal,
} from '@angular/core';
import { CommonModule } from '@angular/common';
import { TranslatePipe } from '@ngx-translate/core';
import { Router } from '@angular/router';
import { toSignal } from '@angular/core/rxjs-interop';
import { take } from 'rxjs';
import { AuthService } from '../../../core/services/auth.service';
import { PortalSidebarComponent } from '../portal-sidebar/portal-sidebar.component';
import { PortalHeaderComponent } from '../portal-header/portal-header.component';

@Component({
  selector: 'app-portal-shell',
  standalone: true,
  imports: [
    CommonModule,
    TranslatePipe,
    PortalSidebarComponent,
    PortalHeaderComponent,
  ],
  templateUrl: './portal-shell.component.html',
  styleUrl: './portal-shell.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class PortalShellComponent {
  private readonly authService = inject(AuthService);
  private readonly router = inject(Router);
  readonly currentUser = toSignal(this.authService.currentUser$, {
    initialValue: null,
  });

  @Input() pageTitle = 'Applicant Workspace';
  @Input() breadcrumbLabel = 'Applicant Workspace';
  @Input() breadcrumbParentLabel = 'Dashboard';
  @Input() breadcrumbParentLink = '/dashboard';
  @Input() activeNav: string | null = null;
  @Input() activeSupport: string | null = null;

  /** Single source of truth for the portal label used in header strapline. */
  readonly portalLabel = 'Punjab e-RCS Portal';

  readonly logoutProcessing = signal(false);
  readonly userMenuOpen = signal(false);

  getInitials(name?: string | null): string {
    if (!name) {
      return 'AD';
    }
    const parts = name.trim().split(/\s+/);
    if (!parts.length) {
      return 'AD';
    }
    const first = parts[0][0]?.toUpperCase() ?? 'A';
    const last =
      parts.length > 1
        ? (parts[parts.length - 1][0]?.toUpperCase() ?? 'D')
        : '';
    return `${first}${last || 'D'}`;
  }

  toggleUserMenu(event: MouseEvent): void {
    event.stopPropagation();
    this.userMenuOpen.update((open) => !open);
  }

  @HostListener('document:click')
  closeUserMenu(): void {
    this.userMenuOpen.set(false);
  }

  navigateToProfile(): void {
    this.closeUserMenu();
    this.router.navigate(['/dashboard/profile']);
  }

  navigateToResetPassword(): void {
    this.closeUserMenu();
    this.router.navigate(['/dashboard/profile'], {
      queryParams: { reset: '1' },
    });
  }

  navigateToBilling(): void {
    this.closeUserMenu();
    this.router.navigate(['/dashboard'], {
      queryParams: { view: 'billing' },
    });
  }

  navigateToSettings(): void {
    this.closeUserMenu();
    this.router.navigate(['/dashboard'], {
      queryParams: { view: 'settings' },
    });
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
