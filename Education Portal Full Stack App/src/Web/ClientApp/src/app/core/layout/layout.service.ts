import { BreakpointObserver } from '@angular/cdk/layout';
import { DOCUMENT } from '@angular/common';
import { computed, effect, inject, Injectable, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { APP_LOCALE } from '../i18n/app-locale';
import {
  CardSurfaceStyle,
  ContainerWidth,
  LayoutDirection,
  LayoutPreferences,
  SidebarMode,
  ThemeMode,
} from '../../shared/models/theme.models';

/** Set on <html> for one frame while the colour theme changes; styles turn transitions off for it. */
export const THEME_SWITCHING_CLASS = 'mm-theme-switching';

/** Also read by assets/theme-init.js, which applies the saved mode before the first paint. */
export const LAYOUT_STORAGE_KEY = 'education_portal_layout_prefs_v1';

const DEFAULT_PREFERENCES: LayoutPreferences = {
  themeMode: 'light',
  sidebarMode: 'full',
  cardStyle: 'shadow',
  containerWidth: 'full',
};

/**
 * The theme's layout state (from the MaterialM theme in `Theme Angular`). Light or dark mode, sidebar type and card
 * style are the user's own preferences and are kept in local storage. The accent colour is the school's and is
 * set by BrandingService. The text direction follows the language (right to left for Arabic and Urdu), so it is not a
 * preference either.
 */
@Injectable({ providedIn: 'root' })
export class LayoutService {
  private readonly document = inject(DOCUMENT);
  private readonly breakpointObserver = inject(BreakpointObserver);
  private readonly locale = inject(APP_LOCALE);

  private readonly preferences = signal<LayoutPreferences>(this.loadPreferences());

  readonly isMobile = signal(false);
  readonly isCompactViewport = signal(false);
  readonly mobileDrawerOpen = signal(false);
  readonly customizerOpen = signal(false);

  readonly themeMode = computed(() => this.preferences().themeMode);
  readonly sidebarMode = computed(() => this.preferences().sidebarMode);
  readonly cardStyle = computed(() => this.preferences().cardStyle);
  readonly containerWidth = computed(() => this.preferences().containerWidth);
  readonly direction: LayoutDirection = this.locale.isRightToLeft ? 'rtl' : 'ltr';
  readonly isDark = computed(() => this.themeMode() === 'dark');

  /** Effective desktop mini-rail state (manual mini OR automatic compact <=1180px) */
  readonly isMiniSidebar = computed(
    () => !this.isMobile() && (this.sidebarMode() === 'mini' || this.isCompactViewport())
  );

  readonly effectiveSidebarWidth = computed(() => {
    if (this.isMobile()) return 265;
    return this.isMiniSidebar() ? 80 : 265;
  });

  constructor() {
    this.breakpointObserver
      .observe(['(max-width: 767.98px)', '(max-width: 1180px)'])
      .pipe(takeUntilDestroyed())
      .subscribe((result) => {
        const mobile = result.breakpoints['(max-width: 767.98px)'] ?? false;
        const compact = result.breakpoints['(max-width: 1180px)'] ?? false;
        this.isMobile.set(mobile);
        this.isCompactViewport.set(compact);
        if (!mobile) {
          this.mobileDrawerOpen.set(false);
        }
      });

    effect(() => {
      const prefs = this.preferences();
      this.applyDocumentTheme(prefs);
      this.savePreferences(prefs);
    });

  }

  toggleThemeMode(): void {
    this.setThemeMode(this.isDark() ? 'light' : 'dark');
  }

  setThemeMode(mode: ThemeMode): void {
    this.preferences.update((prev) => ({ ...prev, themeMode: mode }));
  }

  toggleSidebar(): void {
    if (this.isMobile()) {
      this.mobileDrawerOpen.update((open) => !open);
      return;
    }
    const next: SidebarMode = this.isMiniSidebar() ? 'full' : 'mini';
    if (this.isCompactViewport() && next === 'full') {
      // Allow desktop users on ~1024px to explicitly expand if toggled
      this.isCompactViewport.set(false);
    }
    this.preferences.update((prev) => ({ ...prev, sidebarMode: next }));
  }

  setSidebarMode(mode: SidebarMode): void {
    if (mode === 'full') {
      this.isCompactViewport.set(false);
    }
    this.preferences.update((prev) => ({ ...prev, sidebarMode: mode }));
  }

  setCardStyle(cardStyle: CardSurfaceStyle): void {
    this.preferences.update((prev) => ({ ...prev, cardStyle }));
  }

  setContainerWidth(containerWidth: ContainerWidth): void {
    this.preferences.update((prev) => ({ ...prev, containerWidth }));
  }

  closeMobileDrawer(): void {
    this.mobileDrawerOpen.set(false);
  }

  toggleCustomizer(open?: boolean): void {
    this.customizerOpen.update((curr) => (open !== undefined ? open : !curr));
  }

  resetPreferences(): void {
    this.preferences.set(DEFAULT_PREFERENCES);
  }

  private applyDocumentTheme(prefs: LayoutPreferences): void {
    const html = this.document.documentElement;
    const nextDark = prefs.themeMode === 'dark';
    if (html.classList.contains('dark-theme') !== nextDark) {
      this.swapThemeWithoutTransition(html, () => html.classList.toggle('dark-theme', nextDark));
    }
    html.classList.toggle('card-bordered', prefs.cardStyle === 'border');
  }

  /**
   * Flips the colour theme in one frame. Without this, every element transitions its colours over 200 ms from the old
   * theme to the new one, so the page looks desynced during the switch. The no-transition class is removed in
   * `finally`, so a failure can never leave transitions disabled.
   */
  private swapThemeWithoutTransition(html: HTMLElement, change: () => void): void {
    html.classList.add(THEME_SWITCHING_CLASS);
    try {
      change();
      // Force a style recalculation while transitions are off, so the new colours are applied at once.
      void html.offsetHeight;
    } finally {
      html.classList.remove(THEME_SWITCHING_CLASS);
    }
  }

  private detectPreferredThemeMode(): ThemeMode {
    try {
      return globalThis.matchMedia?.('(prefers-color-scheme: dark)').matches ? 'dark' : 'light';
    } catch {
      return 'light';
    }
  }

  private loadPreferences(): LayoutPreferences {
    const initialThemeMode = this.detectPreferredThemeMode();
    try {
      const raw = globalThis.localStorage?.getItem(LAYOUT_STORAGE_KEY);
      if (!raw) return { ...DEFAULT_PREFERENCES, themeMode: initialThemeMode };
      const { themeMode, sidebarMode, cardStyle, containerWidth } = JSON.parse(raw) as Partial<LayoutPreferences>;
      // Only the known fields are kept; an older version also stored the direction, which now follows the language.
      return {
        themeMode: themeMode ?? initialThemeMode,
        sidebarMode: sidebarMode ?? DEFAULT_PREFERENCES.sidebarMode,
        cardStyle: cardStyle ?? DEFAULT_PREFERENCES.cardStyle,
        containerWidth: containerWidth ?? DEFAULT_PREFERENCES.containerWidth,
      };
    } catch {
      // Storage can be unavailable (private mode) or hold an old value; the defaults then apply.
      return { ...DEFAULT_PREFERENCES, themeMode: initialThemeMode };
    }
  }

  private savePreferences(prefs: LayoutPreferences): void {
    try {
      globalThis.localStorage?.setItem(LAYOUT_STORAGE_KEY, JSON.stringify(prefs));
    } catch {
      // Storage can be unavailable (private mode); the preferences then last for this visit only.
    }
  }
}
