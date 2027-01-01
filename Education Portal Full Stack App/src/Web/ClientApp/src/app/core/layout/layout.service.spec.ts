import { TestBed } from '@angular/core/testing';
import { beforeEach, describe, expect, it, vi } from 'vitest';
import { LayoutService, THEME_SWITCHING_CLASS } from './layout.service';

describe('LayoutService', () => {
  let service: LayoutService;

  beforeEach(() => {
    localStorage.clear();
    TestBed.configureTestingModule({});
    service = TestBed.inject(LayoutService);
  });

  it('starts with the light theme, full sidebar and full container width', () => {
    expect(service.themeMode()).toBe('light');
    expect(service.sidebarMode()).toBe('full');
    expect(service.cardStyle()).toBe('shadow');
    expect(service.containerWidth()).toBe('full');
  });

  it('toggles the dark theme on the html element', () => {
    service.toggleThemeMode();
    TestBed.tick();
    expect(document.documentElement.classList.contains('dark-theme')).toBe(true);

    service.toggleThemeMode();
    TestBed.tick();
    expect(document.documentElement.classList.contains('dark-theme')).toBe(false);
  });

  it('stores the sidebar mode with the user preferences', () => {
    service.setSidebarMode('mini');
    TestBed.tick();

    expect(localStorage.getItem('education_portal_layout_prefs_v1') ?? '').toContain('mini');
  });

  it('persists container width and resets it to full with the display defaults', () => {
    service.setContainerWidth('boxed');
    TestBed.tick();

    expect(service.containerWidth()).toBe('boxed');
    expect(localStorage.getItem('education_portal_layout_prefs_v1') ?? '').toContain('"containerWidth":"boxed"');

    service.resetPreferences();
    TestBed.tick();

    expect(service.containerWidth()).toBe('full');
  });

  it('defaults container width to full when older stored preferences omit it', () => {
    localStorage.setItem(
      'education_portal_layout_prefs_v1',
      JSON.stringify({ themeMode: 'dark', sidebarMode: 'mini', cardStyle: 'border' })
    );
    TestBed.resetTestingModule();
    TestBed.configureTestingModule({});
    const restored = TestBed.inject(LayoutService);

    expect(restored.themeMode()).toBe('dark');
    expect(restored.sidebarMode()).toBe('mini');
    expect(restored.cardStyle()).toBe('border');
    expect(restored.containerWidth()).toBe('full');
  });

  it('switches the theme with transitions off, then removes the class again', () => {
    const html = document.documentElement;
    const toggle = html.classList.toggle.bind(html.classList);
    let switchingWhenThemeChanged = false;
    const spy = vi.spyOn(html.classList, 'toggle').mockImplementation((token: string, force?: boolean) => {
      if (token === 'dark-theme') {
        switchingWhenThemeChanged = html.classList.contains(THEME_SWITCHING_CLASS);
      }
      return toggle(token, force);
    });

    service.toggleThemeMode();
    TestBed.tick();
    spy.mockRestore();

    expect(html.classList.contains('dark-theme')).toBe(true);
    expect(html.classList.contains(THEME_SWITCHING_CLASS)).toBe(false);
    expect(switchingWhenThemeChanged).toBe(true);
  });

  it('toggles the desktop sidebar between full (265px) and mini (80px) and back', () => {
    expect(service.isMiniSidebar()).toBe(false);
    expect(service.effectiveSidebarWidth()).toBe(265);

    service.toggleSidebar();
    TestBed.tick();
    expect(service.sidebarMode()).toBe('mini');
    expect(service.isMiniSidebar()).toBe(true);
    expect(service.effectiveSidebarWidth()).toBe(80);

    service.toggleSidebar();
    TestBed.tick();
    expect(service.sidebarMode()).toBe('full');
    expect(service.isMiniSidebar()).toBe(false);
    expect(service.effectiveSidebarWidth()).toBe(265);
  });

  it('keeps the mobile drawer at full width and never shows the mini rail on mobile', () => {
    service.isMobile.set(true);
    service.setSidebarMode('mini');
    TestBed.tick();

    expect(service.isMiniSidebar()).toBe(false);
    expect(service.effectiveSidebarWidth()).toBe(265);
  });

  it('toggles the mobile drawer, not the saved sidebar mode, on mobile', () => {
    service.isMobile.set(true);
    service.toggleSidebar();

    expect(service.mobileDrawerOpen()).toBe(true);
    expect(service.sidebarMode()).toBe('full');

    service.closeMobileDrawer();
    expect(service.mobileDrawerOpen()).toBe(false);
  });

  it('removes the switching class even when the theme change fails', () => {
    const html = document.documentElement;
    const toggle = html.classList.toggle.bind(html.classList);
    const spy = vi.spyOn(html.classList, 'toggle').mockImplementation((token: string, force?: boolean) => {
      if (token === 'dark-theme') {
        throw new Error('theme change failed');
      }
      return toggle(token, force);
    });

    try {
      service.toggleThemeMode();
      expect(() => TestBed.tick()).toThrow();
    } finally {
      spy.mockRestore();
    }

    expect(html.classList.contains(THEME_SWITCHING_CLASS)).toBe(false);
  });

  it('does not add the switching class when the theme does not change', () => {
    service.setCardStyle('border');
    TestBed.tick();

    expect(document.documentElement.classList.contains(THEME_SWITCHING_CLASS)).toBe(false);
  });

  it('defaults to dark mode on first visit when OS prefers dark colour scheme', () => {
    const originalMatchMedia = globalThis.matchMedia;
    globalThis.matchMedia = vi.fn().mockImplementation((query: string) => ({
      matches: query === '(prefers-color-scheme: dark)',
      media: query,
      onchange: null,
      addListener: vi.fn(),
      removeListener: vi.fn(),
      addEventListener: vi.fn(),
      removeEventListener: vi.fn(),
      dispatchEvent: vi.fn(),
    }));
    try {
      localStorage.clear();
      TestBed.resetTestingModule();
      TestBed.configureTestingModule({});
      const darkDefault = TestBed.inject(LayoutService);
      expect(darkDefault.themeMode()).toBe('dark');

      // Saved light preference wins over OS dark preference
      localStorage.setItem('education_portal_layout_prefs_v1', JSON.stringify({ themeMode: 'light' }));
      TestBed.resetTestingModule();
      TestBed.configureTestingModule({});
      const savedLight = TestBed.inject(LayoutService);
      expect(savedLight.themeMode()).toBe('light');
    } finally {
      globalThis.matchMedia = originalMatchMedia;
    }
  });
});
