import {
  ChangeDetectionStrategy,
  Component,
  HostListener,
  Input,
  inject,
  signal,
} from '@angular/core';
import { CommonModule } from '@angular/common';
import { Router } from '@angular/router';
import { toSignal } from '@angular/core/rxjs-interop';
import { take } from 'rxjs';
import { AuthService } from '../../../core/services/auth.service';
import {
  SidebarMenuItem,
  SidebarSupportItem,
} from '../../models/sidebar-menu.models';
import { PortalSidebarComponent } from '../portal-sidebar/portal-sidebar.component';
import { PortalHeaderComponent } from '../portal-header/portal-header.component';

@Component({
  selector: 'app-applicant-shell',
  standalone: true,
  imports: [CommonModule, PortalSidebarComponent, PortalHeaderComponent],
  templateUrl: './applicant-shell.component.html',
  styleUrl: './applicant-shell.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ApplicantShellComponent {
  private readonly authService = inject(AuthService);
  private readonly router = inject(Router);
  readonly currentUser = toSignal(this.authService.currentUser$, {
    initialValue: null,
  });

  @Input() pageTitle = 'Applicant Workspace';
  @Input() breadcrumbLabel = 'Applicant Workspace';
  @Input() breadcrumbParentLabel = 'Dashboard';
  @Input() breadcrumbParentLink = '/admin/dashboard';
  @Input() activeNav: string | null = null;
  @Input() activeSupport: string | null = null;

  readonly sidebarNav: SidebarMenuItem[] = [
    {
      label: 'Dashboard',
      description: 'Overview of all activity',
      icon: 'space_dashboard',
      accent: 'bg-sky-500/20 text-sky-100',
      href: '/applicant/dashboard',
    },
    {
      label: 'Registration',
      description: 'Application workflow',
      icon: 'app_registration',
      accent: 'bg-emerald-500/20 text-emerald-100',
      href: '/applicant/registration/new',
    },
    {
      label: 'Amendment',
      description: 'Bye-law updates',
      icon: 'contract_edit',
      accent: 'bg-amber-500/20 text-amber-100',
    },
    {
      label: 'Liquidation',
      description: 'Closure requests',
      icon: 'science',
      accent: 'bg-fuchsia-500/20 text-fuchsia-100',
    },
    {
      label: 'Inspections',
      description: 'Department notices',
      icon: 'fact_check',
      accent: 'bg-indigo-500/20 text-indigo-100',
    },
    {
      label: 'Grievances',
      description: 'Raise & track issues',
      icon: 'support_agent',
      accent: 'bg-rose-500/20 text-rose-100',
    },
    {
      label: 'Team Access',
      description: 'Manage linked users & roles',
      icon: 'groups',
      accent: 'bg-violet-500/20 text-violet-100',
      href: '/applicant/users',
    },
    {
      label: 'User Management',
      description: 'Admin directory & role mapping',
      icon: 'manage_accounts',
      accent: 'bg-rose-500/20 text-rose-100',
      href: '/admin/user-management',
    },
    {
      label: 'Role Permissions',
      description: 'Assign capabilities per role',
      icon: 'workspace_premium',
      accent: 'bg-amber-500/20 text-amber-100',
      href: '/admin/role-permissions',
    },
  ];

  readonly sidebarSupport: SidebarSupportItem[] = [
    {
      label: 'Payments',
      description: 'Complete online payments',
      icon: 'credit_card',
      accent: 'bg-white/15',
    },
    {
      label: 'Profile',
      description: 'Manage applicant details',
      icon: 'account_circle',
      accent: 'bg-white/15',
      href: '/applicant/profile',
    },
    {
      label: 'Team Support',
      description: 'Assign workspace roles',
      icon: 'workspace_premium',
      accent: 'bg-white/15',
      href: '/applicant/users/access',
    },
    {
      label: 'Help & FAQ',
      description: 'Guides and escalation',
      icon: 'contact_support',
      accent: 'bg-white/15',
    },
  ];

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
      parts.length > 1 ? parts[parts.length - 1][0]?.toUpperCase() ?? 'D' : '';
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
    this.router.navigate(['/applicant/profile']);
  }

  navigateToResetPassword(): void {
    this.closeUserMenu();
    this.router.navigate(['/applicant/profile'], {
      queryParams: { reset: '1' },
    });
  }

  navigateToBilling(): void {
    this.closeUserMenu();
    this.router.navigate(['/admin/dashboard'], {
      queryParams: { view: 'billing' },
    });
  }

  navigateToSettings(): void {
    this.closeUserMenu();
    this.router.navigate(['/admin/dashboard'], {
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
