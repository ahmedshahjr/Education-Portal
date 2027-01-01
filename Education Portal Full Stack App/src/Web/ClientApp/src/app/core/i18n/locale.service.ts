import { DOCUMENT } from '@angular/common';
import { inject, Injectable, InjectionToken, signal } from '@angular/core';
import { Observable } from 'rxjs';
import { finalize, map, tap } from 'rxjs/operators';
import { ChangeLanguageCommand, LocalizationClient, LocalizationDto } from '../../web-api-client';
import { APP_LOCALE, LANG_STORAGE_KEY } from './app-locale';

/** Reloads the page. A token, so tests can check the reload without leaving the page. */
export const PAGE_RELOAD = new InjectionToken<() => void>('PAGE_RELOAD', {
  providedIn: 'root',
  factory: () => {
    const document = inject(DOCUMENT);
    return () => document.defaultView?.location.reload();
  },
});

/**
 * The page's language and the school's other languages. Switching saves the choice on the server (a cookie on this
 * school's domain) and reloads, because Angular's translations are loaded once, before the app starts.
 */
@Injectable({ providedIn: 'root' })
export class LocaleService {
  private readonly locale = inject(APP_LOCALE);
  private readonly client = inject(LocalizationClient);
  private readonly reload = inject(PAGE_RELOAD);

  readonly language = this.locale.language;
  readonly culture = this.locale.culture;
  readonly languages = this.locale.languages;
  readonly direction: 'ltr' | 'rtl' = this.locale.isRightToLeft ? 'rtl' : 'ltr';
  readonly timeZone = this.locale.timeZone;
  readonly userTimeZone = this.locale.userTimeZone;
  readonly currencyCode = this.locale.currencyCode;

  /** True while a switch is being saved, so the menu can't be used twice. */
  readonly changing = signal(false);

  /**
   * After sign-in the account's own settings apply: the user's saved language (from any device) and, for a school
   * without its own domain, that school's languages, culture, time zone and currency instead of the portal's. They are
   * loaded once, before the app starts, so returns whether the page must be reloaded to pick them up.
   */
  localeChangedBySignIn(): Observable<boolean> {
    return this.client.getLocalization().pipe(map((current) => this.differsFromPage(current)));
  }

  /** Reloads the page, so a new language's translations load. */
  reloadPage(): void {
    this.reload();
  }

  changeLanguage(code: string): Observable<void> {
    this.changing.set(true);
    return this.client.changeLanguage(new ChangeLanguageCommand({ language: code })).pipe(
      tap(() => {
        try {
          globalThis.localStorage?.setItem(LANG_STORAGE_KEY, code);
        } catch {
          // Storage can be unavailable in private modes.
        }
        this.reload();
      }),
      finalize(() => this.changing.set(false))
    );
  }

  /** Whether the server's settings differ from those this page was started with. */
  private differsFromPage(current: LocalizationDto): boolean {
    const codes = (languages: readonly { code: string }[]) => languages.map((l) => l.code).join();
    return (
      current.language !== this.language ||
      current.culture !== this.culture ||
      current.timeZone !== this.timeZone ||
      (current.currencyCode ?? null) !== this.currencyCode ||
      codes(current.languages) !== codes(this.languages)
    );
  }
}
