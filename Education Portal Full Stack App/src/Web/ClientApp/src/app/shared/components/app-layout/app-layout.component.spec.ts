import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { afterEach, beforeEach, describe, expect, it } from 'vitest';
import { LayoutService } from '../../../core/layout/layout.service';
import { API_BASE_URL } from '../../../web-api-client';
import { AppLayoutComponent } from './app-layout.component';

/** The desktop shell of the layout: the sidebar is the start-edge sidenav and the page keeps room for a mini rail. */
describe('AppLayoutComponent (integration)', () => {
  let fixture: ComponentFixture<AppLayoutComponent>;
  let layout: LayoutService;
  let http: HttpTestingController;

  beforeEach(() => {
    localStorage.clear();
    TestBed.configureTestingModule({
      imports: [AppLayoutComponent],
      providers: [provideRouter([]), provideHttpClient(), provideHttpClientTesting(), { provide: API_BASE_URL, useValue: '' }],
    });
    fixture = TestBed.createComponent(AppLayoutComponent);
    layout = TestBed.inject(LayoutService);
    http = TestBed.inject(HttpTestingController);
    layout.isMobile.set(false);
    layout.isCompactViewport.set(false);
    fixture.detectChanges();
  });

  afterEach(() => http.match(() => true));

  const sidenav = () => (fixture.nativeElement as HTMLElement).querySelector('.mm-shell__sidenav') as HTMLElement;
  const content = () => (fixture.nativeElement as HTMLElement).querySelector('.mm-shell__content') as HTMLElement;

  it('keeps the full sidebar beside the page, with no overlay', () => {
    layout.setSidebarMode('full');
    fixture.detectChanges();

    expect(sidenav().classList.contains('is-mini')).toBe(false);
    expect(content().classList.contains('mm-shell__content--rail')).toBe(false);
  });

  it('shows the mini rail as an overlay and keeps room for it on the page', () => {
    layout.setSidebarMode('mini');
    fixture.detectChanges();

    expect(sidenav().classList.contains('is-mini')).toBe(true);
    expect(content().classList.contains('mm-shell__content--rail')).toBe(true);
  });

  it('removes the room for the rail when the sidebar is expanded again', () => {
    layout.setSidebarMode('mini');
    fixture.detectChanges();
    layout.toggleSidebar();
    fixture.detectChanges();

    expect(content().classList.contains('mm-shell__content--rail')).toBe(false);
  });
});
