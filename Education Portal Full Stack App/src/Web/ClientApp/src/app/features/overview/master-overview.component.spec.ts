import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { API_BASE_URL, CampusKind } from '../../web-api-client';
import { MasterOverviewComponent } from './master-overview.component';

const json = (body: unknown) => new Blob([JSON.stringify(body)], { type: 'application/json' });

describe('MasterOverviewComponent (integration)', () => {
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      imports: [MasterOverviewComponent],
      providers: [provideHttpClient(), provideHttpClientTesting(), { provide: API_BASE_URL, useValue: '' }],
    });
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    http.verify();
    TestBed.resetTestingModule();
  });

  it('renders real KPI summary counts from the loaded schools and campuses', async () => {
    const fixture = TestBed.createComponent(MasterOverviewComponent);
    fixture.detectChanges();

    http.expectOne('/api/Overview/schools').flush(
      json([
        {
          id: '11111111-1111-1111-1111-111111111111',
          name: 'Alpha School',
          domain: 'alpha.localhost',
          countryName: 'Pakistan',
          isActive: true,
          campuses: [
            { id: 'c1', name: 'Main Campus', code: 'ALP-1', kind: CampusKind.Main, stateName: 'Sindh', cityName: 'Karachi' },
            { id: 'c2', name: 'North Campus', code: 'ALP-2', kind: CampusKind.Main, stateName: 'Sindh', cityName: 'Karachi' },
          ],
        },
        {
          id: '22222222-2222-2222-2222-222222222222',
          name: 'Beta Academy',
          domain: 'beta.localhost',
          countryName: 'United Arab Emirates',
          isActive: false,
          campuses: [
            { id: 'c3', name: 'Dubai Campus', code: 'BET-1', kind: CampusKind.Main, stateName: 'Dubai', cityName: 'Dubai' },
          ],
        },
      ])
    );

    await vi.waitFor(() => {
      fixture.detectChanges();
      const values = [...(fixture.nativeElement as HTMLElement).querySelectorAll('.mm-kpi-card__value')].map((el) =>
        el.textContent?.trim()
      );
      expect(values).toEqual(['2', '1', '3', '2']);
    });
  });

  it('shows the error empty state when the overview request fails', async () => {
    const fixture = TestBed.createComponent(MasterOverviewComponent);
    fixture.detectChanges();

    http
      .expectOne('/api/Overview/schools')
      .flush(new Blob([JSON.stringify({ detail: 'Overview unavailable.' })], { type: 'application/problem+json' }), {
        status: 500,
        statusText: 'Server Error',
      });

    await vi.waitFor(() => {
      fixture.detectChanges();
      const el = fixture.nativeElement as HTMLElement;
      expect(el.textContent ?? '').toContain('Schools could not be loaded');
      expect(el.querySelectorAll('.mm-kpi-card').length).toBe(0);
    });
  });
});
