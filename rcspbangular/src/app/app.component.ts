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
import { TranslateModule, TranslateService } from '@ngx-translate/core';
import { AuthService } from './core/services/auth.service';
import { resolveWorkspaceRoute } from './core/utils/workspace-route';
import { LanguageSwitcherComponent } from './shared/components/language-switcher/language-switcher.component';

type NavMenuItem = {
  label: string; // i18n key, e.g. 'NAV.ABOUT_MENU.INTRODUCTION'
  href: string;
};

type NavigationItem = {
  id: string;
  labelKey: string; // i18n key, e.g. 'NAV.ABOUT'
  href?: string;
  menuItems?: NavMenuItem[];
};

type RoleOption = {
  code: string;
  titleKey: string; // i18n key, e.g. 'ROLES.APPL'
  accent: string;
};

@Component({
  selector: 'app-root',
  imports: [
    CommonModule,
    RouterOutlet,
    RouterLink,
    RouterLinkActive,
    TranslateModule,
    LanguageSwitcherComponent,
  ],
  templateUrl: './app.component.html',
  styleUrl: './app.component.scss',
})
export class AppComponent implements OnDestroy {
  readonly title = 'APP.TITLE'; // i18n key — used via translate pipe in template

  readonly navigation: NavigationItem[] = [
    {
      id: 'about',
      labelKey: 'NAV.ABOUT',
      menuItems: [
        { label: 'NAV.ABOUT_MENU.INTRODUCTION', href: '#' },
        { label: 'NAV.ABOUT_MENU.MISSION_VISION', href: '#' },
        { label: 'NAV.ABOUT_MENU.OBJECTIVE', href: '#' },
        { label: 'NAV.ABOUT_MENU.INNOVATIVE', href: '#' },
        { label: 'NAV.ABOUT_MENU.ORG_STRUCTURE', href: '#' },
        { label: 'NAV.ABOUT_MENU.ACHIEVEMENTS', href: '#' },
      ],
    },
    { id: 'schemes', labelKey: 'NAV.SCHEMES', href: '#' },
    {
      id: 'services',
      labelKey: 'NAV.SERVICES',
      menuItems: [{ label: 'NAV.SERVICES_MENU.MODULES_PORTAL', href: '#' }],
    },
    {
      id: 'media',
      labelKey: 'NAV.MEDIA',
      menuItems: [
        { label: 'NAV.MEDIA_MENU.PHOTO_GALLERY', href: '#' },
        { label: 'NAV.MEDIA_MENU.VIDEO_GALLERY', href: '#' },
      ],
    },
    {
      id: 'ecitizen',
      labelKey: 'NAV.ECITIZEN',
      menuItems: [
        { label: 'NAV.ECITIZEN_MENU.PUBLICATIONS', href: '#' },
        { label: 'NAV.ECITIZEN_MENU.CITIZEN_CHARTER', href: '#' },
        { label: 'NAV.ECITIZEN_MENU.MODEL_BYLAWS', href: '#' },
        { label: 'NAV.ECITIZEN_MENU.RTI', href: '#' },
        { label: 'NAV.ECITIZEN_MENU.ACTS_RULES', href: '#' },
        { label: 'NAV.ECITIZEN_MENU.IMPORTANT_JUDGMENT', href: '#' },
        { label: 'NAV.ECITIZEN_MENU.GOVT_RESOLUTION', href: '#' },
      ],
    },
    { id: 'contacts', labelKey: 'NAV.CONTACTS', href: '#footer' },
  ];

  readonly roleOptions: RoleOption[] = [
    { code: 'APPL', titleKey: 'ROLES.APPL', accent: '#dbeafe' },
    { code: 'CIT', titleKey: 'ROLES.CIT', accent: '#fef3c7' },
    { code: 'INS', titleKey: 'ROLES.INS', accent: '#ffe4e6' },
    { code: 'AR', titleKey: 'ROLES.AR', accent: '#ede9fe' },
    { code: 'DR', titleKey: 'ROLES.DR', accent: '#fbcfe8' },
    { code: 'JR', titleKey: 'ROLES.JR', accent: '#fde68a' },
    { code: 'ADR', titleKey: 'ROLES.ADR', accent: '#c7d2fe' },
    { code: 'RCS', titleKey: 'ROLES.RCS', accent: '#bae6fd' },
    { code: 'SECY', titleKey: 'ROLES.SECY', accent: '#fee2e2' },
    { code: 'AUDO', titleKey: 'ROLES.AUDO', accent: '#e0f2fe' },
    { code: 'LIQ', titleKey: 'ROLES.LIQ', accent: '#fef9c3' },
    { code: 'RO', titleKey: 'ROLES.RO', accent: '#f3e8ff' },
    { code: 'ADM', titleKey: 'ROLES.ADM', accent: '#f1f5f9' },
  ];

  readonly currentYear = new Date().getFullYear();

  private readonly router = inject(Router);
  private readonly authService = inject(AuthService);
  private readonly translateService = inject(TranslateService);
  private readonly currentUrl = toSignal(
    this.router.events.pipe(
      filter((event): event is NavigationEnd => event instanceof NavigationEnd),
      map((event) => event.urlAfterRedirects),
      startWith(this.router.url),
    ),
    { initialValue: this.router.url },
  );
  readonly isDashboardView = linkedSignal<boolean>(() =>
    this.isWorkspaceRoute(this.currentUrl()),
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
    const key = nextMode ? 'THEME.DARK_ENABLED' : 'THEME.LIGHT_ENABLED';
    this.showActionMessage(this.translateService.instant(key));
  }

  simulateLogin(role: RoleOption): void {
    const title = this.translateService.instant(role.titleKey);
    this.showActionMessage(`Login triggered for ${title}.`);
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
      (prefix) => url === prefix || url.startsWith(`${prefix}/`),
    );
  }

  private isAuthRoute(url: string): boolean {
    return url.startsWith('/login') || url.startsWith('/register');
  }
}
