import {
  ChangeDetectionStrategy,
  Component,
  Input,
  OnChanges,
  SimpleChanges,
} from '@angular/core';
import { CommonModule } from '@angular/common';
import { RouterLink } from '@angular/router';
import {
  SidebarMenuItem,
  SidebarSupportItem,
} from '../../models/sidebar-menu.models';
import { UserPermission } from '../../../core/models/user.models';

@Component({
  selector: 'app-sidebar-menu',
  standalone: true,
  imports: [CommonModule, RouterLink],
  templateUrl: './sidebar-menu.component.html',
  styleUrl: './sidebar-menu.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class SidebarMenuComponent implements OnChanges {
  @Input() headerLabel = 'Punjab e-RCS Portal';
  @Input() headerTitle = 'e-RCS Portal';
  @Input() headerSubtitle = 'Dept. of Cooperation, Punjab';
  @Input() navTitle = 'Modules';
  @Input() supportTitle = 'Support';
  @Input() navItems: SidebarMenuItem[] = [];
  @Input() supportItems: SidebarSupportItem[] = [];
  @Input() activeNav: string | null = null;
  @Input() activeSupport: string | null = null;
  @Input() permissions: UserPermission[] | null = null;
  @Input() showActiveBadge = false;
  @Input() footerVisible = true;

  private permissionKeys = new Set<string>();

  ngOnChanges(changes: SimpleChanges): void {
    if ('permissions' in changes) {
      this.permissionKeys = this.buildPermissionSet(this.permissions);
    }
  }

  canDisplay(item: SidebarMenuItem | SidebarSupportItem): boolean {
    if (!item.requiredPermissions?.length) {
      return true;
    }
    if (!this.permissionKeys.size) {
      return false;
    }
    return item.requiredPermissions.some((permission) =>
      this.permissionKeys.has(permission.toLowerCase())
    );
  }

  isNavActive(label: string | null | undefined): boolean {
    if (!label || !this.activeNav) {
      return false;
    }
    return label.toLowerCase() === this.activeNav.toLowerCase();
  }

  isSupportActive(label: string | null | undefined): boolean {
    if (!label || !this.activeSupport) {
      return false;
    }
    return label.toLowerCase() === this.activeSupport.toLowerCase();
  }

  isInternalLink(href?: string | null): boolean {
    return !!href && href.startsWith('/');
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
