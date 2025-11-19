import {
  Component,
  HostListener,
  OnDestroy,
  effect,
  inject,
  linkedSignal,
  signal,
} from '@angular/core';
import { CommonModule } from '@angular/common';
import {
  Router,
  RouterLink,
  RouterLinkActive,
  RouterOutlet,
  NavigationEnd,
} from '@angular/router';
import { filter, map, startWith } from 'rxjs';
import { toSignal } from '@angular/core/rxjs-interop';
import { AuthService } from './core/services/auth.service';
import { resolveWorkspaceRoute } from './core/utils/workspace-route';

type NavMenuItem = {
  label: string;
  href: string;
};

type NavigationItem = {
  id: string;
  label: string;
  href?: string;
  menuItems?: NavMenuItem[];
};

type RoleOption = {
  code: string;
  title: string;
  accent: string;
};

@Component({
  selector: 'app-root',
  imports: [CommonModule, RouterOutlet, RouterLink, RouterLinkActive],
  templateUrl: './app.component.html',
  styleUrl: './app.component.scss',
})
export class AppComponent implements OnDestroy {
  readonly title = 'Registrar of Cooperative Societies';
  readonly navigation: NavigationItem[] = [
    {
      id: 'about',
      label: 'About Us',
      menuItems: [
        { label: 'Introduction', href: '#' },
        { label: 'Mission & Vision', href: '#' },
        { label: 'Objective', href: '#' },
        { label: 'Innovative Co-operative & Success Stories', href: '#' },
        { label: 'Organization Structure', href: '#' },
        { label: 'Achievements', href: '#' },
      ],
    },
    { id: 'schemes', label: 'Schemes', href: '#' },
    {
      id: 'services',
      label: 'Services',
      menuItems: [{ label: 'Modules And Portal', href: '#' }],
    },
    {
      id: 'media',
      label: 'Media',
      menuItems: [
        { label: 'Photo Gallery', href: '#' },
        { label: 'Video Gallery', href: '#' },
      ],
    },
    {
      id: 'ecitizen',
      label: 'E-Citizen',
      menuItems: [
        { label: 'Publications', href: '#' },
        { label: 'Citizen Charter', href: '#' },
        { label: 'Model Bylaws', href: '#' },
        { label: 'Right To Information', href: '#' },
        { label: 'Acts & Rules', href: '#' },
        { label: 'Important Judgment', href: '#' },
        { label: 'Government Resolution', href: '#' },
      ],
    },
    { id: 'contacts', label: 'Contacts', href: '#footer' },
  ];
  readonly roleOptions: RoleOption[] = [
    { code: 'APPL', title: 'Applicant / Society User', accent: '#dbeafe' },
    { code: 'CIT', title: 'Citizen (Grievance)', accent: '#fef3c7' },
    { code: 'INS', title: 'Inspector', accent: '#ffe4e6' },
    { code: 'AR', title: 'Assistant Registrar', accent: '#ede9fe' },
    { code: 'DR', title: 'Deputy Registrar', accent: '#fbcfe8' },
    { code: 'JR', title: 'Joint Registrar', accent: '#fde68a' },
    { code: 'ADR', title: 'Additional Registrar', accent: '#c7d2fe' },
    { code: 'RCS', title: 'Registrar Coop. Societies', accent: '#bae6fd' },
    { code: 'SECY', title: 'Secretary Cooperation', accent: '#fee2e2' },
    { code: 'AUDO', title: 'Auditor', accent: '#e0f2fe' },
    { code: 'LIQ', title: 'Liquidator', accent: '#fef9c3' },
    { code: 'RO', title: 'Returning Officer', accent: '#f3e8ff' },
    { code: 'ADM', title: 'System Admin', accent: '#f1f5f9' },
  ];
  readonly currentYear = new Date().getFullYear();

  private readonly router = inject(Router);
  private readonly authService = inject(AuthService);
  private readonly currentUrl = toSignal(
    this.router.events.pipe(
      filter((event): event is NavigationEnd => event instanceof NavigationEnd),
      map((event) => event.urlAfterRedirects),
      startWith(this.router.url)
    ),
    { initialValue: this.router.url }
  );
  readonly isDashboardView = linkedSignal<boolean>(() =>
    this.isWorkspaceRoute(this.currentUrl())
  );
  readonly isHeaderVisible = linkedSignal<boolean>(() => {
    const url = this.currentUrl();
    return !this.isWorkspaceRoute(url);
  });
  private readonly authState = toSignal(this.authService.authState$, {
    initialValue: null,
  });
  readonly openMenu = signal<string | null>(null);
  readonly isRoleMenuOpen = signal(false);
  readonly isDarkMode = signal(false);
  readonly isMobileNavOpen = signal(false);
  readonly actionMessage = signal<string | null>(null);
  private messageTimeout?: ReturnType<typeof setTimeout>;
  private readonly redirectEffect = effect(() => {
    if (typeof window === 'undefined') {
      return;
    }
    const tokens = this.authState();
    const currentUrl = this.currentUrl();
    if (!tokens || !this.isAuthRoute(currentUrl)) {
      return;
    }
    const target = resolveWorkspaceRoute(this.authService.currentUser);
    this.router.navigateByUrl(target, {
      replaceUrl: true,
    });
  });
  private readonly themeEffect = effect(() => {
    const darkMode = this.isDarkMode();
    if (typeof document === 'undefined') {
      return;
    }
    document.body.classList.toggle('dark-mode', darkMode);
  });

  toggleDropdown(id: string, event: MouseEvent): void {
    event.stopPropagation();
    this.openMenu.update((current) => (current === id ? null : id));
  }

  toggleRoleMenu(event: MouseEvent): void {
    event.stopPropagation();
    this.isRoleMenuOpen.update((open) => !open);
  }

  toggleMobileNav(event?: MouseEvent): void {
    event?.stopPropagation();
    this.isMobileNavOpen.update((isOpen) => {
      if (isOpen) {
        this.openMenu.set(null);
      }
      return !isOpen;
    });
  }

  toggleTheme(event?: MouseEvent): void {
    event?.stopPropagation();
    const nextMode = !this.isDarkMode();
    this.isDarkMode.set(nextMode);
    this.showActionMessage(
      nextMode ? 'Dark theme enabled.' : 'Light theme enabled.'
    );
  }

  simulateLogin(role: RoleOption): void {
    this.showActionMessage(`Login triggered for ${role.title}.`);
    this.isRoleMenuOpen.set(false);
  }

  simulateLogout(): void {
    this.showActionMessage('Session cleared.');
    this.isRoleMenuOpen.set(false);
  }

  closeMenus(): void {
    this.openMenu.set(null);
    this.isRoleMenuOpen.set(false);
    this.isMobileNavOpen.set(false);
  }

  @HostListener('document:click')
  handleDocumentClick(): void {
    this.closeMenus();
  }

  @HostListener('window:resize')
  handleWindowResize(): void {
    if (typeof window === 'undefined') {
      return;
    }
    if (window.innerWidth > 1024 && this.isMobileNavOpen()) {
      this.closeMenus();
    }
  }

  handleNavLinkClick(): void {
    this.closeMenus();
  }

  ngOnDestroy(): void {
    if (this.messageTimeout) {
      clearTimeout(this.messageTimeout);
    }
  }

  dismissActionMessage(): void {
    this.actionMessage.set(null);
  }

  private showActionMessage(message: string): void {
    this.actionMessage.set(message);
    if (this.messageTimeout) {
      clearTimeout(this.messageTimeout);
    }
    this.messageTimeout = setTimeout(() => this.actionMessage.set(null), 4000);
  }

  private readonly workspaceRoutePrefixes = [
    '/superadmin',
    '/admin',
    '/nodal',
    '/internal',
    '/societies',
    '/applicant',
  ];
  private readonly workspaceStandaloneRoutes = ['/dashboard'];

  private isWorkspaceRoute(url: string): boolean {
    if (this.workspaceStandaloneRoutes.some((route) => url.startsWith(route))) {
      return true;
    }
    return this.workspaceRoutePrefixes.some(
      (prefix) => url === prefix || url.startsWith(`${prefix}/`)
    );
  }

  private isAuthRoute(url: string): boolean {
    return url.startsWith('/login') || url.startsWith('/register');
  }
}
