import {
  ChangeDetectionStrategy,
  Component,
  EventEmitter,
  Input,
  Output,
  inject,
} from '@angular/core';
import { CommonModule } from '@angular/common';
import { TranslateModule } from '@ngx-translate/core';
import { UserPermission } from '../../../core/models/user.models';
import { LanguageSwitcherComponent } from '../language-switcher/language-switcher.component';

type PortalUser = {
  name?: string | null;
  email?: string | null;
  mobile?: string | null;
  permissions?: UserPermission[] | null;
  roles?: { roleName?: string | null }[] | null;
};

@Component({
  selector: 'app-portal-header',
  standalone: true,
  imports: [CommonModule, TranslateModule, LanguageSwitcherComponent],
  templateUrl: './portal-header.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class PortalHeaderComponent {
  @Input() title = 'Dashboard';
  @Input() strapline = 'Punjab e-RCS Portal';
  @Input() user: PortalUser | null = null;
  @Input() userMenuOpen = false;
  @Input() logoutProcessing = false;

  @Output() toggleUserMenu = new EventEmitter<MouseEvent>();
  @Output() closeUserMenu = new EventEmitter<void>();
  @Output() navigateProfile = new EventEmitter<void>();
  @Output() navigateResetPassword = new EventEmitter<void>();
  @Output() navigateBilling = new EventEmitter<void>();
  @Output() navigateSettings = new EventEmitter<void>();
  @Output() logout = new EventEmitter<void>();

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

  getPrimaryRole(user: PortalUser | null): string {
    const role = user?.roles?.[0]?.roleName?.trim();
    return role || 'Applicant';
  }
}
