import { readFileSync } from 'node:fs';
import { join } from 'node:path';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { Component } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { Router, provideRouter } from '@angular/router';
import { describe, expect, it, vi } from 'vitest';
import { routes } from '../../app.routes';
import { ModulesService, MODULE_CODES } from '../../core/modules/modules.service';
import { RightsService } from '../../core/rights/rights.service';
import { API_BASE_URL, AccessRight, ModuleCode } from '../../web-api-client';

@Component({ template: '' })
class ScreenStub {}

const blob = (body: unknown) => new Blob([JSON.stringify(body)], { type: 'application/json' });

/** The real transport route from app.routes.ts, with its real guards, pointed at a stub screen. */
function transportRoute() {
  const layout = routes.find((route) => route.path === '' && route.children !== undefined);
  const route = layout?.children?.find((child) => child.path === 'transport');
  if (!route) {
    throw new Error('the transport route is missing from app.routes.ts');
  }
  return route;
}

async function setup(moduleCodes: ModuleCode[], grantView: boolean) {
  TestBed.configureTestingModule({
    providers: [
      provideHttpClient(),
      provideHttpClientTesting(),
      { provide: API_BASE_URL, useValue: '' },
      provideRouter([
        { path: '', component: ScreenStub },
        { path: 'access-denied', component: ScreenStub },
        { path: 'transport', canActivate: transportRoute().canActivate, component: ScreenStub },
      ]),
    ],
  });
  TestBed.inject(ModulesService).set(moduleCodes);
  const rights = TestBed.inject(RightsService);
  const http = TestBed.inject(HttpTestingController);
  rights.load().subscribe();
  http.expectOne('/api/Users/me/rights').flush(
    blob({
      isParent: false,
      modules: grantView ? [{ module: ModuleCode.Transport, rights: [{ right: AccessRight.View, allCampuses: true, campusIds: [] }] }] : [],
    }),
  );
  await vi.waitFor(() => expect(rights.loaded()).toBe(true));
  return TestBed.inject(Router);
}

describe('transport route guard', () => {
  it('opens the transport screen when the module is on and the user can view it', async () => {
    const router = await setup([ModuleCode.Transport], true);

    await router.navigateByUrl('/transport');

    expect(router.url).toBe('/transport');
  });

  it('sends the user to access denied when the Transport module is off for the school', async () => {
    const router = await setup([ModuleCode.School], true);

    await router.navigateByUrl('/transport');

    expect(router.url).toBe('/access-denied');
  });

  it('sends the user to access denied when they have no View right in Transport', async () => {
    const router = await setup([ModuleCode.Transport], false);

    await router.navigateByUrl('/transport');

    expect(router.url).toBe('/access-denied');
  });

  it('is guarded by the Transport module code', () => {
    expect(MODULE_CODES.transport).toBe(ModuleCode.Transport);
  });
});

describe('transport screens use logical CSS only', () => {
  it('has no physical left or right rules in its styles', () => {
    for (const file of ['transport.page.css', 'transport-form.dialog.css']) {
      const css = readFileSync(join(process.cwd(), 'src', 'app', 'features', 'transport', file), 'utf-8').replace(/\/\*[\s\S]*?\*\//g, '');
      expect(css, file).not.toMatch(/\b(left|right)\s*:/);
    }
  });
});

