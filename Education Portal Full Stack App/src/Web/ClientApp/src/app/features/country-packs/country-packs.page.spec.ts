import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { describe, expect, it, vi } from 'vitest';
import { API_BASE_URL } from '../../web-api-client';
import { CountryPacksPage } from './country-packs.page';
import { filterColumn } from '../../shared/testing/column-filter';

const blob = (body: unknown) => new Blob([JSON.stringify(body)], { type: 'application/json' });

const setup = () => {
  TestBed.configureTestingModule({
    imports: [CountryPacksPage],
    providers: [provideHttpClient(), provideHttpClientTesting(), { provide: API_BASE_URL, useValue: '' }],
  });
  const fixture = TestBed.createComponent(CountryPacksPage);
  return { fixture, http: TestBed.inject(HttpTestingController) };
};

describe('CountryPacksPage', () => {
  it('lists each pack with its code, name, version and status', async () => {
    const { fixture, http } = setup();

    http.expectOne('/api/CountryPacks').flush(
      blob([
        { code: 'PK', name: 'Pakistan', version: 1, isActive: true, boundSchools: 3 },
        { code: 'GLOBAL_DEFAULT', name: 'Global default', version: 2, isActive: false, boundSchools: 0 },
      ]),
    );

    await vi.waitFor(async () => {
      await fixture.whenStable();
      fixture.detectChanges();
      const rows = [...fixture.nativeElement.querySelectorAll('tr.mat-mdc-row')] as HTMLElement[];
      expect(rows).toHaveLength(2);
      expect(rows[0].textContent).toContain('PK');
      expect(rows[0].textContent).toContain('Pakistan');
      expect(rows[0].textContent).toContain('Active');
      expect(rows[0].textContent).toContain('3');
      expect(rows[1].textContent).toContain('GLOBAL_DEFAULT');
      expect(rows[1].textContent).toContain('2');
      expect(rows[1].textContent).toContain('Deprecated');
    });
  });

  it('shows an error with a retry when the packs cannot be loaded', async () => {
    const { fixture, http } = setup();

    http
      .expectOne('/api/CountryPacks')
      .flush(blob({ title: 'Forbidden', status: 403, detail: 'Not allowed.' }), { status: 403, statusText: 'Forbidden' });

    await vi.waitFor(async () => {
      await fixture.whenStable();
      fixture.detectChanges();
      expect(fixture.nativeElement.querySelector('app-empty-state')).not.toBeNull();
      expect(fixture.nativeElement.querySelector('tr.mat-mdc-row')).toBeNull();
    });
  });

  it('shows only the packs of the chosen status', async () => {
    const { fixture, http } = setup();
    http.expectOne('/api/CountryPacks').flush(
      blob([
        { code: 'PK', name: 'Pakistan', version: 1, isActive: true, boundSchools: 3 },
        { code: 'OLD', name: 'Retired', version: 1, isActive: false, boundSchools: 0 },
      ]),
    );
    await fixture.whenStable();

    await vi.waitFor(() => {
      fixture.detectChanges();
      expect(fixture.nativeElement.querySelectorAll('tr.mat-mdc-row')).toHaveLength(2);
    });
    await filterColumn(fixture, 'Status', 'Deprecated');

    await vi.waitFor(async () => {
      await fixture.whenStable();
      fixture.detectChanges();
      const rows = [...fixture.nativeElement.querySelectorAll('tr.mat-mdc-row')] as HTMLElement[];
      expect(rows).toHaveLength(1);
      expect(rows[0].textContent).toContain('OLD');
    });
  });
});
