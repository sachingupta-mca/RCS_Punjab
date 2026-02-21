import { Injectable, inject, signal } from '@angular/core';
import { TranslateService } from '@ngx-translate/core';

export type SupportedLang = 'en' | 'pa';

@Injectable({ providedIn: 'root' })
export class TranslationService {
  private readonly translate = inject(TranslateService);
  private readonly STORAGE_KEY = 'rcs_lang';

  /** Currently active language as a reactive signal */
  readonly currentLang = signal<SupportedLang>(this.getSavedLang());

  readonly availableLanguages: {
    code: SupportedLang;
    label: string;
    nativeLabel: string;
  }[] = [
    { code: 'en', label: 'English', nativeLabel: 'EN' },
    { code: 'pa', label: 'Punjabi', nativeLabel: 'ਪੰ' },
  ];

  /**
   * Call once from app.config.ts / APP_INITIALIZER to boot the service.
   * Sets the default fallback and activates the persisted language.
   */
  init(): void {
    this.translate.setFallbackLang('en');
    this.translate.use(this.currentLang());
  }

  /** Switch language at runtime and persist the choice. */
  switchLanguage(lang: SupportedLang): void {
    this.translate.use(lang);
    this.currentLang.set(lang);
    if (typeof localStorage !== 'undefined') {
      localStorage.setItem(this.STORAGE_KEY, lang);
    }
  }

  private getSavedLang(): SupportedLang {
    if (typeof localStorage !== 'undefined') {
      const saved = localStorage.getItem(this.STORAGE_KEY);
      if (saved === 'en' || saved === 'pa') {
        return saved;
      }
    }
    return 'en';
  }
}
