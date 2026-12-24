import { HttpRequest, provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { Type } from '@angular/core';
import { RightsService } from '../../core/rights/rights.service';
import { API_BASE_URL } from '../../web-api-client';
import { vi } from 'vitest';
import { settle } from './http-test-helpers';

/** A JSON response body for HttpTestingController.flush. */
export const json = (body: unknown) => new Blob([JSON.stringify(body)], { type: 'application/json' });

/** The rights payload of /api/Users/me/rights with the given HR & Payroll grants on every campus. */
export function hrRights(...grants: string[]) {
  return {
    modules: [{ module: 'HrPayroll', rights: grants.map((right) => ({ right, allCampuses: true, campusIds: [] })) }],
    isParent: false,
  };
}

/**
 * Renders an HR page with the campus and staff lookups answered and its list answered from `listUrlPrefix`.
 * Returns the fixture and the HTTP controller so a spec can check what was requested.
 */
export async function renderHrPage<T>(page: Type<T>, grants: string[], listUrlPrefix: string, rows: unknown[], campusId: string) {
  TestBed.configureTestingModule({
    providers: [provideHttpClient(), provideHttpClientTesting(), { provide: API_BASE_URL, useValue: '' }],
  });
  TestBed.inject(RightsService).load().subscribe();
  const http = TestBed.inject(HttpTestingController);
  http.expectOne('/api/Users/me/rights').flush(json(hrRights(...grants)));
  const fixture: ComponentFixture<T> = TestBed.createComponent(page);
  fixture.detectChanges();
  await answerWhenRequested(http, (r) => r.url === '/api/Campuses', json([{ id: campusId, name: 'Main campus' }]));
  await answerWhenRequested(http, (r) => r.url.startsWith('/api/UserDetails'), json([{ id: 'staff-1', firstName: 'Ali', lastName: 'Khan' }]));
  await answerWhenRequested(http, (r) => r.url.startsWith(listUrlPrefix), json(rows));
  await settle(fixture);
  return { fixture, http };
}

/**
 * Answers the request the page makes once it has run its start-up code. A fixed wait is not enough under a loaded test run,
 * so this waits until the request exists, then flushes it with the body.
 */
export async function answerWhenRequested(http: HttpTestingController, match: (req: HttpRequest<unknown>) => boolean, body: unknown): Promise<void> {
  await vi.waitFor(() => {
    const requests = http.match(match);
    if (requests.length === 0) {
      throw new Error('request not made yet');
    }
    requests.forEach((request) => request.flush(body));
  });
}
