import { ChangeDetectionStrategy, Component, Input } from '@angular/core';
import { CommonModule } from '@angular/common';
import { SidebarMenuComponent } from '../sidebar-menu/sidebar-menu.component';
import {
  SidebarMenuItem,
  SidebarSupportItem,
} from '../../models/sidebar-menu.models';
import { UserPermission } from '../../../core/models/user.models';

const DEFAULT_PORTAL_NAV: SidebarMenuItem[] = [
  {
    label: 'Dashboard',
    icon: 'space_dashboard',
    href: '/dashboard',
  },
  {
    label: 'User Management',
    description: 'Manage users and role mappings',
    icon: 'manage_accounts',
    href: '/admin/user-management',
  },
  {
    label: 'Role Permissions',
    description: 'Assign capabilities per role',
    icon: 'workspace_premium',
    href: '/admin/role-permissions',
  },
];

@Component({
  selector: 'app-portal-sidebar',
  standalone: true,
  imports: [CommonModule, SidebarMenuComponent],
  templateUrl: './portal-sidebar.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class PortalSidebarComponent {
  @Input() headerLabel = 'Punjab e-RCS Portal';
  @Input() headerTitle = 'e-RCS Portal';
  @Input() headerSubtitle = 'Dept. of Cooperation, Punjab';
  @Input() navItems: SidebarMenuItem[] = DEFAULT_PORTAL_NAV;
  @Input() supportItems: SidebarSupportItem[] = [];
  @Input() activeNav: string | null = null;
  @Input() activeSupport: string | null = null;
  @Input() permissions: UserPermission[] | null = null;
  @Input() showActiveBadge = false;
}
