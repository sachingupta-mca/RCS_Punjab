import {
  ChangeDetectionStrategy,
  Component,
  EventEmitter,
  Input,
  Output,
  computed,
  inject,
  signal,
} from '@angular/core';
import { CommonModule } from '@angular/common';
import { Router, RouterLink, NavigationEnd } from '@angular/router';
import { toSignal } from '@angular/core/rxjs-interop';
import { filter, map, startWith } from 'rxjs';
import { AuthService } from '../../../core/services/auth.service';
import { UserPermission } from '../../../core/models/user.models';

type AdminSidebarItem = {
  label: string;
  description: string;
  icon: string;
  href: string;
  requiredPermissions?: string[];
};

type AdminSidebarSection = {
  label: string;
  items: AdminSidebarItem[];
};

const NAV_SECTIONS: AdminSidebarSection[] = [
  {
    label: 'Main',
    items: [
      {
        label: 'Admin Dashboard',
        description: 'Command center',
        icon: 'space_dashboard',
        href: '/admin/dashboard',
        requiredPermissions: ['workspace:admin', 'ui_view_admin_dashboard'],
      },
      {
        label: 'Inspector Dashboard',
        description: 'Field oversight',
        icon: 'monitoring',
        href: '/internal/dashboard',
        requiredPermissions: ['workspace:internal'],
      },
      {
        label: 'Nodal Dashboard',
        description: 'State circle view',
        icon: 'analytics',
        href: '/nodal/dashboard',
        requiredPermissions: ['workspace:nodal'],
      },
    ],
  },
  {
    label: 'Analytics',
    items: [
      {
        label: 'Insights',
        description: 'Policy dashboards',
        icon: 'insights',
        href: '/admin/dashboard#insights',
      },
      {
        label: 'District Heatmap',
        description: 'District level coverage',
        icon: 'map',
        href: '/admin/dashboard#heatmap',
      },
    ],
  },
  {
    label: 'Reports',
    items: [
      {
        label: 'Audit Reports',
        description: 'Operational audits',
        icon: 'assignment',
        href: '/admin/role-permissions',
        requiredPermissions: ['workspace:admin'],
      },
      {
        label: 'Compliance',
        description: 'Regulatory status',
        icon: 'rule',
        href: '/admin/dashboard#compliance',
      },
    ],
  },
  {
    label: 'Management',
    items: [
      {
        label: 'User Management',
        description: 'Staff & society roles',
        icon: 'groups',
        href: '/admin/user-management',
        requiredPermissions: [
          'workspace:admin',
          'view_all_users',
          'manage_users',
        ],
      },
      {
        label: 'Role & Permissions',
        description: 'Capabilities guardrails',
        icon: 'workspace_premium',
        href: '/admin/role-permissions',
        requiredPermissions: ['workspace:admin'],
      },
      {
        label: 'Integration',
        description: 'APIs & connectors',
        icon: 'devices',
        href: '/admin/dashboard#integration',
      },
    ],
  },
];

const SUPPORT_ITEMS: AdminSidebarItem[] = [
  {
    label: 'Helpdesk',
    description: 'Raise an issue',
    icon: 'support_agent',
    href: '#helpdesk',
  },
  {
    label: 'System Status',
    description: 'View last 30 days',
    icon: 'devices',
    href: '/admin/dashboard#status',
  },
  {
    label: 'Feedback',
    description: 'Share experience',
    icon: 'feedback',
    href: '#feedback',
  },
];

@Component({
  selector: 'app-admin-sidebar',
  standalone: true,
  imports: [CommonModule, RouterLink],
  templateUrl: './admin-sidebar.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class AdminSidebarComponent {
  @Input() open = false;
  @Output() close = new EventEmitter<void>();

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

  private readonly currentUser = toSignal(this.authService.currentUser$, {
    initialValue: null,
  });

  private readonly expandedSections = signal(new Set<string>(['Main', 'Management']));

  readonly permissionKeys = computed(() => {
    const permissions = this.currentUser()?.permissions ?? [];
    return this.buildPermissionSet(permissions);
  });

  get sections(): AdminSidebarSection[] {
    return NAV_SECTIONS;
  }

  get supportItems(): AdminSidebarItem[] {
    return SUPPORT_ITEMS;
  }

  toggleSection(label: string): void {
    const next = new Set(this.expandedSections().values());
    if (next.has(label)) {
      next.delete(label);
    } else {
      next.add(label);
    }
    this.expandedSections.set(next);
  }

  isSectionExpanded(label: string): boolean {
    return this.expandedSections().has(label);
  }

  isActive(href: string): boolean {
    const url = this.currentUrl();
    return url === href || url.startsWith(href);
  }

  canDisplay(item: AdminSidebarItem): boolean {
    if (!item.requiredPermissions?.length) {
      return true;
    }
    const keys = this.permissionKeys();
    if (!keys.size) {
      return false;
    }
    return item.requiredPermissions.some((permission) =>
      keys.has(permission.toLowerCase())
    );
  }

  closeSidebar(): void {
    this.close.emit();
  }

  private buildPermissionSet(
    permissions?: UserPermission[] | null
  ): Set<string> {
    const keys = new Set<string>();
    if (!permissions?.length) {
      return keys;
    }
    for (const permission of permissions) {
      if (typeof permission === 'string') {
        keys.add(permission.toLowerCase());
        continue;
      }
      const key = permission?.permissionKey ?? permission?.id ?? '';
      if (key) {
        keys.add(key.toLowerCase());
      }
    }
    return keys;
  }
}
