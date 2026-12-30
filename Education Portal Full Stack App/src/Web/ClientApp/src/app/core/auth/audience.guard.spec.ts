import { Component } from '@angular/core';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter, Router, Routes } from '@angular/router';
import { describe, expect, it } from 'vitest';
import { routes as appRoutes } from '../../app.routes';
import { API_BASE_URL } from '../../web-api-client';
import { BrandingService } from '../branding/branding.service';
import { audienceGuard } from './auth.guards';
import { AuthService } from './auth.service';

@Component({ selector: 'app-stub', template: '' })
class StubPage {}

/** The signed-in screens of the real app, with the pages stubbed and only the audience guard on them. */
const signedIn = appRoutes.find((route) => route.path === '' && route.children !== undefined)!;
const routes: Routes = [
  {
    path: '',
    canActivateChild: signedIn.canActivateChild,
    children: signedIn.children!.map((route) => ({ path: route.path, pathMatch: route.pathMatch, component: StubPage })),
  },
];

const json = (body: unknown) => new Blob([JSON.stringify(body)], { type: 'application/json' });

const settle = async () => {
  for (let i = 0; i < 5; i++) {
    await new Promise((resolve) => setTimeout(resolve));
  }
};

async function signIn(user: { roles?: string[]; isMaster?: boolean; isParent?: boolean; isStudent?: boolean; isStaff?: boolean }): Promise<Router> {
  TestBed.configureTestingModule({
    providers: [provideRouter(routes), provideHttpClient(), provideHttpClientTesting(), { provide: API_BASE_URL, useValue: '' }],
  });
  const http = TestBed.inject(HttpTestingController);
  TestBed.inject(BrandingService).load().subscribe();
  http.expectOne('/api/Branding').flush(json({ schoolName: 'Demo', accentColor: '#000000', isMaster: user.isMaster ?? false }));
  await settle();
  TestBed.inject(AuthService).initialize().subscribe();
  http.expectOne('/api/Users/me').flush(json({ userName: 'user@demo.localhost', roles: user.roles ?? [], mustChangePassword: false }));
  await settle();
  http.expectOne((r) => r.url.startsWith('/api/Modules/enabled')).flush(json([]));
  await settle();
  http.expectOne('/api/Users/me/rights').flush(json({ modules: [], isParent: user.isParent ?? false, isStudent: user.isStudent ?? false, isStaff: user.isStaff ?? false }));
  await settle();
  return TestBed.inject(Router);
}

async function visit(router: Router, url: string): Promise<string> {
  await router.navigateByUrl(url);
  return router.url;
}

describe('audience guard over the real signed-in routes (integration)', () => {
  it('is wired on the signed-in layout', () => {
    expect(signedIn.canActivateChild).toContain(audienceGuard);
  });

  for (const url of ['/students', '/admissions', '/fees/invoices', '/campuses', '/campuses/new', '/people', '/people/1', '/roles', '/audit', '/calendar', '/settings/school-details']) {
    it(`refuses the master portal the school screen ${url}`, async () => {
      const router = await signIn({ roles: ['Administrator'], isMaster: true });

      expect(await visit(router, url)).toBe('/access-denied');
    });
  }

  for (const url of ['/schools', '/schools/1/branding', '/country-packs/AE/1', '/modules', '/invoices', '/settings/branding', '/']) {
    it(`lets the master portal open ${url}`, async () => {
      const router = await signIn({ roles: ['Administrator'], isMaster: true });

      expect(await visit(router, url)).toBe(url);
    });
  }

  for (const url of ['/attendance', '/students', '/exam-terms/1', '/my-teaching-day', '/my-payslips', '/my-loans', '/fees/invoices']) {
    it(`refuses a student and a parent the staff screen ${url}`, async () => {
      const router = await signIn({ isStudent: true });
      expect(await visit(router, url)).toBe('/access-denied');

      TestBed.resetTestingModule();
      const parentRouter = await signIn({ isParent: true });
      expect(await visit(parentRouter, url)).toBe('/access-denied');
    });
  }

  for (const url of ['/my-student-day', '/my-attendance', '/my-borrowed-books', '/calendar', '/']) {
    it(`lets a student open ${url}`, async () => {
      const router = await signIn({ isStudent: true });

      expect(await visit(router, url)).toBe(url);
    });
  }

  it('lets a parent open their children', async () => {
    const router = await signIn({ isParent: true });

    expect(await visit(router, '/my-children')).toBe('/my-children');
  });

  for (const url of ['/my-teaching-day', '/my-payslips']) {
    it(`opens the teacher portal screen ${url} to staff only, not to the school's owner`, async () => {
      const router = await signIn({ roles: ['Administrator'] });
      expect(await visit(router, url)).toBe('/access-denied');

      TestBed.resetTestingModule();
      const staffRouter = await signIn({ isStaff: true });
      expect(await visit(staffRouter, url)).toBe(url);
    });
  }

  it('leaves staff screens to a staff member, whose module and right the route itself checks', async () => {
    const router = await signIn({ roles: [] });

    expect(await visit(router, '/students')).toBe('/students');
    expect(await visit(router, '/schools')).toBe('/access-denied');
  });
});
