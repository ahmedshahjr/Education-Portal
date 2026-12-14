import { TestBed } from '@angular/core/testing';
import { beforeEach, describe, expect, it } from 'vitest';
import { LayoutService } from './layout.service';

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
});
