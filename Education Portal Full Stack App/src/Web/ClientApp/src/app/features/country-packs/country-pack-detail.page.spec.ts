import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { provideRouter, ActivatedRoute } from '@angular/router';
import { TestBed } from '@angular/core/testing';
import { describe, expect, it, vi } from 'vitest';
import { API_BASE_URL } from '../../web-api-client';
import { CountryPackDetailPage } from './country-pack-detail.page';

const blob = (body: unknown) => new Blob([JSON.stringify(body)], { type: 'application/json' });

const setup = () => {
  TestBed.configureTestingModule({
    imports: [CountryPackDetailPage],
    providers: [
      provideHttpClient(),
      provideHttpClientTesting(),
      provideRouter([]),
      { provide: API_BASE_URL, useValue: '' },
      {
        provide: ActivatedRoute,
        useValue: { snapshot: { paramMap: { get: (key: string) => (key === 'code' ? 'PK' : '1') } } },
      },
    ],
  });
  const fixture = TestBed.createComponent(CountryPackDetailPage);
  return { fixture, http: TestBed.inject(HttpTestingController) };
};

describe('CountryPackDetailPage', () => {
  it('shows the identity documents and terms, and marks the sections without data as not configured', async () => {
    const { fixture, http } = setup();
    fixture.detectChanges();

    http.expectOne('/api/CountryPacks/PK/1').flush(
      blob({
        code: 'PK',
        name: 'Pakistan',
        version: 1,
        isActive: true,
        boundSchools: 2,
        identityDocuments: ['Cnic'],
        terminology: ['FeeChallan'],
      }),
    );

    await vi.waitFor(() => {
      fixture.detectChanges();
      http.match('/api/CountryPacks/PK/clearance-requirements').forEach((request) => request.flush(blob([])));
      const text = (fixture.nativeElement as HTMLElement).textContent ?? '';
      expect(text).toContain('CNIC (Pakistan)');
      expect(text).toContain('Fee Challan');
      expect(text).toContain('Bound schools');
      expect(text.match(/Not configured/g)).toHaveLength(3);
    });
  });
});
