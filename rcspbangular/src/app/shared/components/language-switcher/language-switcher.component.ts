import { Component, inject } from '@angular/core';
import { CommonModule } from '@angular/common';
import {
  TranslationService,
  SupportedLang,
} from '../../../core/services/translation.service';

@Component({
  selector: 'app-language-switcher',
  standalone: true,
  imports: [CommonModule],
  template: `
    <div class="lang-switcher" role="group" aria-label="Language selection">
      @for (lang of translationService.availableLanguages; track lang.code) {
        <button
          type="button"
          class="lang-btn"
          [class.active]="translationService.currentLang() === lang.code"
          (click)="switchLang(lang.code)"
          [attr.aria-pressed]="translationService.currentLang() === lang.code"
          [attr.aria-label]="'Switch to ' + lang.label"
          [title]="lang.label"
        >
          {{ lang.nativeLabel }}
        </button>
      }
    </div>
  `,
  styles: [
    `
      .lang-switcher {
        display: flex;
        align-items: center;
        gap: 2px;
        background: rgba(255, 255, 255, 0.1);
        border-radius: 6px;
        padding: 2px;
      }

      .lang-btn {
        background: transparent;
        border: none;
        cursor: pointer;
        border-radius: 4px;
        padding: 4px 10px;
        font-size: 0.78rem;
        font-weight: 600;
        letter-spacing: 0.02em;
        color: inherit;
        opacity: 0.65;
        transition:
          background 0.18s ease,
          opacity 0.18s ease;
        line-height: 1.4;
      }

      .lang-btn:hover {
        opacity: 1;
        background: rgba(255, 255, 255, 0.15);
      }

      .lang-btn.active {
        opacity: 1;
        background: rgba(255, 255, 255, 0.25);
        color: inherit;
      }
    `,
  ],
})
export class LanguageSwitcherComponent {
  readonly translationService = inject(TranslationService);

  switchLang(code: SupportedLang): void {
    this.translationService.switchLanguage(code);
  }
}
