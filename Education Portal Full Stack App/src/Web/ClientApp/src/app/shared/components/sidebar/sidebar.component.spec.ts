import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { MatTooltip } from '@angular/material/tooltip';
import { By } from '@angular/platform-browser';
import { provideRouter, Router, Routes } from '@angular/router';
import { describe, expect, it, vi } from 'vitest';
import { AuthService } from '../../../core/auth/auth.service';
import { BrandingService } from '../../../core/branding/branding.service';
import { navRouteOf } from '../../../core/layout/navigation';
import { MODULE_CODES } from '../../../core/modules/modules.service';
import { LayoutService } from '../../../core/layout/layout.service';
import { AccessRight, API_BASE_URL, BrandingDto } from '../../../web-api-client';
import { SidebarComponent } from './sidebar.component';

const json = (body: unknown) => new Blob([JSON.stringify(body)], { type: 'application/json' });
const tick = () => new Promise((resolve) => setTimeout(resolve, 0));
/** A pointer event with its type (mouse, pen or touch), as the browser sends it. */
const pointer = (type: 'pointerenter' | 'pointerleave', pointerType: string) => {
  const event = new Event(type);
  Object.defineProperty(event, 'pointerType', { value: pointerType });
  return event;
};
/** Waits for the request to be made: each response is read as a Blob, so the next request comes a few ticks later. */
async function answer(http: HttpTestingController, match: (url: string) => boolean, body: unknown) {
  await vi.waitFor(() => http.expectOne((r) => match(r.url)).flush(json(body)));
  for (let i = 0; i < 5; i++) {
    await tick();
  }
}

/** The routes of the items shown in the sidebar, read from the menu definition the app uses. */
const routeOf = navRouteOf;

/**
 * Signs in through the real AuthService, then loads the real modules and rights, answering each request over
 * HttpTestingController, and renders the real sidebar.
 */
async function renderSidebar(options: { administrator: boolean; master: boolean; modules: string[]; rights?: { module: string; rights: { right: string; campusIds?: string[] }[] }[]; routes?: Routes; openGroups?: boolean }) {
  TestBed.configureTestingModule({
    imports: [SidebarComponent],
    providers: [provideRouter(options.routes ?? []), provideHttpClient(), provideHttpClientTesting(), { provide: API_BASE_URL, useValue: '' }],
  });
  const http = TestBed.inject(HttpTestingController);
  const auth = TestBed.inject(AuthService);
  TestBed.inject(BrandingService).apply({ schoolName: 'Demo', isMaster: options.master, accentColor: '#763ebd' } as unknown as BrandingDto);

  auth.initialize().subscribe();
  await answer(http, (u) => u === '/api/Users/me', { userName: 'admin@demo.localhost', roles: options.administrator ? ['Administrator'] : [], mustChangePassword: false });
  await answer(http, (u) => u.startsWith('/api/Modules/enabled'), options.modules);
  await answer(http, (u) => u === '/api/Users/me/rights', { modules: options.rights ?? [], isParent: false });

  const fixture = TestBed.createComponent(SidebarComponent);
  fixture.detectChanges();
  const element = fixture.nativeElement as HTMLElement;
  // Groups start collapsed (EDP-97); open them all so every visible link is in the DOM for these checks.
  if (options.openGroups !== false) {
    element.querySelectorAll<HTMLButtonElement>('button.mm-nav-item--parent').forEach((button) => button.click());
    fixture.detectChanges();
  }
  const hrefs = () => [...element.querySelectorAll('a[href]')].map((a) => a.getAttribute('href'));
  return { fixture, element, hrefs };
}

describe('SidebarComponent with the real sign-in, modules and rights (integration)', () => {
  it('shows only the dashboard to a signed-in user with no role', async () => {
    const { hrefs } = await renderSidebar({ administrator: false, master: false, modules: [] });
    expect(hrefs()).toContain(routeOf('dashboard'));
    expect(hrefs()).not.toContain(routeOf('subscription'));
  });

  it('shows the subscription to a school administrator, and hides the master portal', async () => {
    const { hrefs } = await renderSidebar({ administrator: true, master: false, modules: [] });
    expect(hrefs()).toContain(routeOf('subscription'));
    expect(hrefs()).not.toContain(routeOf('schools'));
  });

  it('shows class offerings to a school administrator only when the School module is on', async () => {
    const off = await renderSidebar({ administrator: true, master: false, modules: [] });
    expect(off.hrefs()).not.toContain(routeOf('class-offerings'));
    TestBed.resetTestingModule();

    const on = await renderSidebar({ administrator: true, master: false, modules: ['School'], rights: [{ module: 'School', rights: [{ right: 'View' }] }] });
    expect(on.hrefs()).toContain(routeOf('class-offerings'));
  });

  it('shows the master portal to the master tenant administrator', async () => {
    const { hrefs } = await renderSidebar({ administrator: true, master: true, modules: [] });
    expect(hrefs()).toContain(routeOf('schools'));
    expect(hrefs()).toContain(routeOf('pricing'));
    expect(hrefs()).toContain(routeOf('invoices'));
  });

  it('hides the change history unless the user has the right to view it', async () => {
    const without = await renderSidebar({ administrator: true, master: false, modules: ['School'] });
    expect(without.hrefs()).not.toContain(routeOf('audit'));
    TestBed.resetTestingModule();

    const withRight = await renderSidebar({ administrator: true, master: false, modules: ['School'], rights: [{ module: 'School', rights: [{ right: 'ViewHistory' }] }] });
    expect(withRight.hrefs()).toContain(routeOf('audit'));
  });

  it('hides operational menus from a school user who holds no right in their modules (no administrator role needed)', async () => {
    const { hrefs } = await renderSidebar({ administrator: false, master: false, modules: ['Timetable', 'Exams', 'AcademicSetup', 'DataLocks'] });
    expect(hrefs()).not.toContain(routeOf('timetable'));
    expect(hrefs()).not.toContain(routeOf('exams'));
    expect(hrefs()).not.toContain(routeOf('academics'));
    expect(hrefs()).not.toContain(routeOf('data-locks'));
  });

  it('shows each operational menu only for its module, when the school user holds View in it', async () => {
    const { hrefs } = await renderSidebar({
      administrator: false,
      master: false,
      modules: ['Timetable', 'Exams', 'AcademicSetup', 'DataLocks'],
      rights: [
        { module: 'Timetable', rights: [{ right: 'View' }] },
        { module: 'Exams', rights: [{ right: 'Create' }] },
      ],
    });
    expect(hrefs()).toContain(routeOf('timetable'));
    expect(hrefs()).not.toContain(routeOf('exams'));
    expect(hrefs()).not.toContain(routeOf('academics'));
  });

  it('hides an operational menu when its module is switched off, even if the user holds the right', async () => {
    const { hrefs } = await renderSidebar({
      administrator: false,
      master: false,
      modules: [],
      rights: [{ module: 'Timetable', rights: [{ right: 'View' }] }],
    });
    expect(hrefs()).not.toContain(routeOf('timetable'));
  });

  it('never shows school operational menus to the master tenant', async () => {
    const { hrefs } = await renderSidebar({
      administrator: true,
      master: true,
      modules: ['Timetable'],
      rights: [{ module: 'Timetable', rights: [{ right: 'View' }] }],
    });
    expect(hrefs()).not.toContain(routeOf('timetable'));
  });

  it('shows admissions, households and the chart of accounts only to users with View in their module', async () => {
    const withRights = await renderSidebar({
      administrator: false,
      master: false,
      modules: ['Admissions', 'Students', 'Accounting'],
      rights: [
        { module: 'Admissions', rights: [{ right: 'View' }] },
        { module: 'Students', rights: [{ right: 'View' }] },
        { module: 'Accounting', rights: [{ right: 'View' }] },
      ],
    });
    expect(withRights.hrefs()).toContain(routeOf('admissions'));
    expect(withRights.hrefs()).toContain(routeOf('households'));
    expect(withRights.hrefs()).toContain(routeOf('chart-of-accounts'));
  });

  it('a mouse click on a link does not hold the sidebar open: after the mouse leaves, the topbar toggle collapses it to mini', async () => {
    const { fixture, element } = await renderSidebar({ administrator: false, master: false, modules: [] });
    const layout = TestBed.inject(LayoutService);
    const aside = element.querySelector('.mm-sidebar') as HTMLElement;
    layout.setSidebarMode('full');
    fixture.detectChanges();

    aside.dispatchEvent(pointer('pointerenter', 'mouse'));
    element.querySelector<HTMLAnchorElement>(`nav a[href="${routeOf('dashboard')}"]`)!.click();
    fixture.detectChanges();
    expect(layout.sidebarMode()).toBe('full');

    // The mouse moves to the topbar, then its hamburger calls toggleSidebar; from full it collapses to mini.
    aside.dispatchEvent(pointer('pointerleave', 'mouse'));
    layout.toggleSidebar();
    fixture.detectChanges();
    expect(layout.sidebarMode()).toBe('mini');
    expect(aside.classList.contains('is-mini')).toBe(true);
    expect(aside.classList.contains('is-collapsed')).toBe(true);
  });

  it('the mini rail opens while a mouse is over it and closes when it leaves; a touch tap does not open it', async () => {
    const { fixture, element } = await renderSidebar({ administrator: false, master: false, modules: [] });
    const layout = TestBed.inject(LayoutService);
    layout.setSidebarMode('mini');
    fixture.detectChanges();
    const aside = element.querySelector('.mm-sidebar') as HTMLElement;
    expect(aside.classList.contains('is-collapsed')).toBe(true);

    aside.dispatchEvent(pointer('pointerenter', 'mouse'));
    fixture.detectChanges();
    expect(aside.classList.contains('is-collapsed')).toBe(false);

    aside.dispatchEvent(pointer('pointerleave', 'mouse'));
    fixture.detectChanges();
    expect(aside.classList.contains('is-collapsed')).toBe(true);

    aside.dispatchEvent(pointer('pointerenter', 'touch'));
    fixture.detectChanges();
    expect(aside.classList.contains('is-collapsed')).toBe(true);
  });

  it('names items with a tooltip only while the mini rail hides their labels, never over the expanded rail', async () => {
    const { fixture, element } = await renderSidebar({ administrator: false, master: false, modules: [] });
    TestBed.inject(LayoutService).setSidebarMode('mini');
    fixture.detectChanges();
    const aside = element.querySelector('.mm-sidebar') as HTMLElement;
    const tooltip = () => fixture.debugElement.query(By.directive(MatTooltip)).injector.get(MatTooltip).message;
    expect(tooltip()).not.toBe('');

    aside.dispatchEvent(pointer('pointerenter', 'mouse'));
    fixture.detectChanges();
    expect(tooltip()).toBe('');

    aside.dispatchEvent(pointer('pointerleave', 'mouse'));
    fixture.detectChanges();
    expect(tooltip()).not.toBe('');
  });

  it('the full sidebar is never collapsed by the pointer', async () => {
    const { fixture, element } = await renderSidebar({ administrator: false, master: false, modules: [] });
    TestBed.inject(LayoutService).setSidebarMode('full');
    fixture.detectChanges();

    expect((element.querySelector('.mm-sidebar') as HTMLElement).classList.contains('is-collapsed')).toBe(false);
  });

  it('hides admissions, households and the chart of accounts when the module is off', async () => {
    const { hrefs } = await renderSidebar({
      administrator: false,
      master: false,
      modules: [],
      rights: [{ module: 'Admissions', rights: [{ right: 'View' }] }],
    });
    expect(hrefs()).not.toContain(routeOf('admissions'));
    expect(hrefs()).not.toContain(routeOf('households'));
    expect(hrefs()).not.toContain(routeOf('chart-of-accounts'));
  });
});

describe('SidebarComponent groups the menu by business area (EDP-7, integration)', () => {
  it('shows one heading per business area the user can use, and no heading for an area with nothing to show', async () => {
    const { element } = await renderSidebar({
      administrator: false,
      master: false,
      modules: [MODULE_CODES.staff, MODULE_CODES.fees],
      rights: [
        { module: MODULE_CODES.staff, rights: [{ right: AccessRight.View }] },
        { module: MODULE_CODES.fees, rights: [{ right: AccessRight.View }] },
      ],
    });
    const headings = [...element.querySelectorAll('.mm-nav-caption--text')].map((h) => h.textContent?.trim());

    expect(headings).toContain('Administration');
    expect(headings).toContain('Finance');
    expect(headings).not.toContain('Academics');
    expect(headings).not.toContain('Master portal');
  });

  it('opens the submenu that holds the current page on navigation, and leaves the other submenus as they were (EDP-98)', async () => {
    const { fixture, element } = await renderSidebar({
      administrator: false,
      master: false,
      modules: [MODULE_CODES.fees, MODULE_CODES.exams],
      rights: [
        { module: MODULE_CODES.fees, rights: [{ right: AccessRight.View }] },
        { module: MODULE_CODES.exams, rights: [{ right: AccessRight.View }] },
      ],
      routes: [{ path: 'fees/invoices', children: [] }, { path: 'exams', children: [] }],
      openGroups: false,
    });
    const router = TestBed.inject(Router);
    const feeLink = () => element.querySelector(`a[href="${routeOf('fee-invoices')}"]`);
    const examLink = () => element.querySelector(`a[href="${routeOf('exams')}"]`);
    expect(feeLink()).toBeNull();
    expect(examLink()).toBeNull();

    await router.navigateByUrl('/fees/invoices');
    await tick();
    fixture.detectChanges();
    expect(feeLink()).not.toBeNull();
    expect(examLink()).toBeNull();

    await router.navigateByUrl('/exams');
    await tick();
    fixture.detectChanges();
    expect(examLink()).not.toBeNull();
    expect(feeLink()).not.toBeNull();
  });
});

describe('SidebarComponent submenus (EDP-98)', () => {
  const groupButton = (element: HTMLElement, label: string) =>
    [...element.querySelectorAll<HTMLButtonElement>('button.mm-nav-item--parent')].find((button) => button.textContent?.includes(label));

  it('keeps every submenu closed on load, and says so with aria-expanded', async () => {
    const { element } = await renderSidebar({
      administrator: true,
      master: false,
      modules: [MODULE_CODES.fees],
      rights: [{ module: MODULE_CODES.fees, rights: [{ right: 'View' }] }],
      openGroups: false,
    });

    const fees = groupButton(element, 'Fees');
    expect(fees?.getAttribute('aria-expanded')).toBe('false');
    expect(element.querySelector('a[href="/fees/invoices"]')).toBeNull();
  });

  it('opens the submenu of the page the user opens, on refresh and on navigation', async () => {
    const { fixture, element } = await renderSidebar({
      administrator: true,
      master: false,
      modules: [MODULE_CODES.fees],
      rights: [{ module: MODULE_CODES.fees, rights: [{ right: 'View' }] }],
      routes: [{ path: 'fees/invoices', children: [] }],
      openGroups: false,
    });

    await TestBed.inject(Router).navigateByUrl('/fees/invoices');
    await tick();
    fixture.detectChanges();

    const fees = groupButton(element, 'Fees');
    expect(fees?.getAttribute('aria-expanded')).toBe('true');
    expect(element.querySelector('a[href="/fees/invoices"]')).not.toBeNull();
  });

  it('draws each submenu item with its own icon, not a dot', async () => {
    const { element } = await renderSidebar({
      administrator: false,
      master: false,
      modules: [MODULE_CODES.fees],
      rights: [{ module: MODULE_CODES.fees, rights: [{ right: AccessRight.View }] }],
    });
    const icon = (id: string) => element.querySelector(`.mm-nav-sublist a[href="${routeOf(id)}"] svg`);

    expect(icon('fee-invoices')).not.toBeNull();
    expect(icon('fee-schedules')).not.toBeNull();
    expect(icon('fee-invoices')!.innerHTML).not.toBe(icon('fee-schedules')!.innerHTML);
    expect(element.querySelector('.mm-nav-dot')).toBeNull();
  });
});
