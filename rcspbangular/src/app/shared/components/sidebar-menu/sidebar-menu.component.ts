import {
  ChangeDetectionStrategy,
  ChangeDetectorRef,
  Component,
  Input,
  OnChanges,
  OnInit,
  SimpleChanges,
} from '@angular/core';
import { CommonModule } from '@angular/common';
import { RouterLink, RouterLinkActive } from '@angular/router';
import { TranslatePipe } from '@ngx-translate/core';
import {
  DashboardMenuItem,
  SidebarMenuItem,
  SidebarSupportItem,
} from '../../models/sidebar-menu.models';
import { UserPermission } from '../../../core/models/user.models';
import { PermissionService } from '../../../core/services/permission.service';
import { Permission } from '../../../core/models/permission.models';

@Component({
  selector: 'app-sidebar-menu',
  standalone: true,
  imports: [CommonModule, RouterLink, RouterLinkActive, TranslatePipe],
  templateUrl: './sidebar-menu.component.html',
  styleUrl: './sidebar-menu.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class SidebarMenuComponent implements OnInit {
  @Input() headerLabel = 'Punjab e-RCS Portal';
  @Input() headerTitle = 'e-RCS Portal';
  @Input() headerSubtitle = 'Dept. of Cooperation, Punjab';
  @Input() navTitle = 'Modules';
  @Input() supportTitle = 'Support';
  @Input() dashboardnavItems: DashboardMenuItem[] = [];
  @Input() navItems: SidebarMenuItem[] = [];
  @Input() supportItems: SidebarSupportItem[] = [];
  @Input() activeNav: string | null = null;
  @Input() activeSupport: string | null = null;
  @Input() permissions: UserPermission[] | null = null;
  @Input() showActiveBadge = false;
  @Input() footerVisible = true;
  IsServiceCalled = false;

  permissionData: Permission[] = [];
  permissionDataUpdate: Permission[] = [];

  private permissionKeys = new Set<string>();

  private readonly expandedParents = new Set<string>();

  constructor(
    private readonly permissionService: PermissionService,
    private readonly cdr: ChangeDetectorRef,
  ) {}

  ngOnChanges(changes: SimpleChanges): void {
    if ('permissions' in changes) {
      this.permissionKeys = this.buildPermissionSet(this.permissions);
    }
    if ('navItems' in changes || 'activeNav' in changes) {
      this.syncExpandedState();
    }
  }

  ngOnInit(): void {
    if (!this.permissionKeys.size) {
      this.permissionKeys = this.buildPermissionSet(this.permissions);
    }
    this.syncExpandedState();
  }

  canDisplay(item: SidebarMenuItem | SidebarSupportItem): boolean {
    // debugger;
    if (this.IsServiceCalled) {
      if (item.hasOwnProperty('isVisible')) {
        return (item as any).isVisible;
      }
    }

    return false;
    // if (!item.requiredPermissions?.length) {
    //   return true;
    // }
    // if (!this.permissionKeys.size) {
    //   return false;
    // }
    // return item.requiredPermissions.some((permission) =>
    //   this.permissionKeys.has(permission.toLowerCase())
    // );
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

  toggleSubmenu(item: SidebarMenuItem): void {
    if (!item.children?.length) {
      return;
    }
    if (this.expandedParents.has(item.label)) {
      this.expandedParents.delete(item.label);
    } else {
      this.expandedParents.add(item.label);
    }
    this.cdr.markForCheck();
  }

  isExpanded(item: SidebarMenuItem): boolean {
    return !!item.children?.length && this.expandedParents.has(item.label);
  }

  isParentActive(item: SidebarMenuItem): boolean {
    if (this.isNavActive(item.label)) {
      return true;
    }
    return (
      item.children?.some((child) => this.matchesActive(child.label)) ?? false
    );
  }

  private buildPermissionSet(
    permissions?: UserPermission[] | null,
  ): Set<string> {
    const keys = new Set<string>();
    const source =
      permissions?.length && permissions[0]
        ? permissions
        : this.permissionService.currentUser?.permissions;

    if (!source?.length) {
      return keys;
    }

    for (const permission of source) {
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

  private syncExpandedState(): void {
    this.expandedParents.clear();
    if (!this.navItems?.length) {
      return;
    }
    for (const item of this.navItems) {
      if (!item.children?.length) {
        continue;
      }
      const isParentActive = this.matchesActive(item.label);
      const hasActiveChild = item.children.some((child) =>
        this.matchesActive(child.label),
      );
      if (hasActiveChild || isParentActive) {
        this.expandedParents.add(item.label);
      }
    }
  }

  private matchesActive(label?: string | null): boolean {
    if (!label || !this.activeNav) {
      return false;
    }
    return label.toLowerCase() === this.activeNav.toLowerCase();
  }
}
