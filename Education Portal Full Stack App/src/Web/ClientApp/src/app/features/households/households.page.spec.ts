import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { provideRouter } from '@angular/router';
import { TestBed } from '@angular/core/testing';
import { describe, expect, it, vi } from 'vitest';
import { API_BASE_URL } from '../../web-api-client';
import { HouseholdsPage } from './households.page';

const json = (body: unknown) => new Blob([JSON.stringify(body)], { type: 'application/json' });
const problem = (body: unknown) => new Blob([JSON.stringify(body)], { type: 'application/problem+json' });

const household = {
  id: 'hh-1',
  code: 'HH-A',
  primaryGuardianName: 'Hina Khan',
  primaryGuardianPhone: '+923001234567',
  linkedStudentsCount: 2,
};

const setup = () => {
  TestBed.configureTestingModule({
    imports: [HouseholdsPage],
    providers: [
      provideHttpClient(),
      provideHttpClientTesting(),
      provideRouter([]),
      { provide: API_BASE_URL, useValue: '' },
    ],
  });
  const fixture = TestBed.createComponent(HouseholdsPage);
  return { fixture, http: TestBed.inject(HttpTestingController), element: fixture.nativeElement as HTMLElement };
};

describe('HouseholdsPage', () => {
  it('lists the households with the primary guardian and the student count', async () => {
    const { fixture, http, element } = setup();
    fixture.detectChanges();
    http.expectOne((r) => r.url === '/api/Households').flush(json([household]));

    // The generated client reads the response as a blob, so the rows arrive after a few ticks.
    await vi.waitFor(async () => {
      await fixture.whenStable();
      fixture.detectChanges();
      const text = element.textContent ?? '';
      expect(text).toContain('HH-A');
      expect(text).toContain('Hina Khan');
      expect(text).toContain('+923001234567');
    });
  });

  it('asks the server for the multi-sibling households when the filter is ticked', () => {
    const { fixture, http } = setup();
    fixture.detectChanges();
    http.expectOne((r) => r.url === '/api/Households').flush(json([]));

    fixture.componentInstance.toggleMultiSiblings(true);

    http.expectOne((r) => r.urlWithParams === '/api/Households?multiSiblingsOnly=true').flush(json([]));
  });

  it('shows the problem message when the list cannot load', async () => {
    const { fixture, http, element } = setup();
    fixture.detectChanges();
    http.expectOne((r) => r.url === '/api/Households').flush(problem({ title: 'Students module is off' }), { status: 403, statusText: 'Forbidden' });

    await vi.waitFor(async () => {
      await fixture.whenStable();
      fixture.detectChanges();
      expect(element.querySelector('[role="alert"]')?.textContent).toContain('You do not have permission to do this.');
    });
  });
});
