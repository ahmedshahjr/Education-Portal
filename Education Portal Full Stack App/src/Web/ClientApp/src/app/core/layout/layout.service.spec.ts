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

  it('does not add the switching class when the theme does not change', () => {
    service.setCardStyle('border');
    TestBed.tick();

    expect(document.documentElement.classList.contains(THEME_SWITCHING_CLASS)).toBe(false);
  });
});
