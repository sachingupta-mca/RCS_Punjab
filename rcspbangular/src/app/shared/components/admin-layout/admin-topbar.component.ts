import {
  ChangeDetectionStrategy,
  Component,
  EventEmitter,
  Output,
  signal,
} from '@angular/core';
import { CommonModule } from '@angular/common';
import { RouterLink } from '@angular/router';
import { TranslateModule } from '@ngx-translate/core';
import { LanguageSwitcherComponent } from '../language-switcher/language-switcher.component';

@Component({
  selector: 'app-admin-topbar',
  standalone: true,
  imports: [
    CommonModule,
    RouterLink,
    TranslateModule,
    LanguageSwitcherComponent,
  ],
  templateUrl: './admin-topbar.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class AdminTopbarComponent {
  @Output() toggleSidebar = new EventEmitter<void>();

  readonly searchOpen = signal(false);
  readonly userMenuOpen = signal(false);

  toggleSearch(): void {
    this.searchOpen.update((open) => !open);
  }

  toggleUserMenu(): void {
    this.userMenuOpen.update((open) => !open);
  }

  closeMenu(): void {
    this.userMenuOpen.set(false);
  }
}
