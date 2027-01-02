import { of } from 'rxjs';
import { MatDialog } from '@angular/material/dialog';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { Router } from '@angular/router';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { openedDialog, removeOverlays, saveDialog } from '../../shared/testing/open-dialog';
import { API_BASE_URL } from '../../web-api-client';
import { CountriesPage } from './countries.page';

const blob = (body: unknown) => new Blob([JSON.stringify(body)], { type: 'application/json' });

describe('CountriesPage', () => {
  afterEach(removeOverlays);

  it('lists each country with its languages, time zone and currency', async () => {
    TestBed.configureTestingModule({
      imports: [CountriesPage],
      providers: [provideHttpClient(), provideHttpClientTesting(), { provide: API_BASE_URL, useValue: '' }],
    });
    const fixture = TestBed.createComponent(CountriesPage);
    const http = TestBed.inject(HttpTestingController);

    http.expectOne((r) => r.url.startsWith('/api/Countries?')).flush(
      blob({
        items: [{ id: '0190f3a0-0000-7000-8000-000000000001', code: 'PK', name: 'Pakistan', languages: ['en', 'ur'], defaultLanguage: 'en', timeZoneId: 'Asia/Karachi', currencyCode: 'PKR', currencyDecimals: 2, feeTaxRate: 0, weekStartDay: 'Monday', weekendDays: ['Sunday'] }],
        pageNumber: 1,
        totalPages: 1,
        totalCount: 1,
      })
    );
    http.expectOne('/api/Countries/languages').flush(
      blob([
        { code: 'en', englishName: 'English', nativeName: 'English', isRightToLeft: false },
        { code: 'ur', englishName: 'Urdu', nativeName: 'اردو', isRightToLeft: true },
      ])
    );

    await vi.waitFor(async () => {
      await fixture.whenStable();
      const row: HTMLElement | null = fixture.nativeElement.querySelector('tr.mat-mdc-row');
      expect(row?.textContent).toContain('Pakistan');
      expect(row?.textContent).toContain('English, Urdu');
      expect(row?.textContent).toContain('Asia/Karachi · PKR');
    });

    // Adding and changing open CountryFormPage in a side-drawer dialog; regional settings remain a dialog.
    const openSpy = vi.spyOn(TestBed.inject(MatDialog), 'open').mockReturnValue({ afterClosed: () => of(false) } as never);
    const element = fixture.nativeElement as HTMLElement;
    [...element.querySelectorAll('button')].find((b) => b.textContent?.includes('Add country'))!.click();
    expect(openSpy).toHaveBeenCalledWith(expect.anything(), expect.objectContaining({ data: {} }));
    element.querySelector<HTMLButtonElement>('[aria-label="Edit Pakistan"]')!.click();
    expect(openSpy).toHaveBeenCalledWith(expect.anything(), expect.objectContaining({ data: { countryId: '0190f3a0-0000-7000-8000-000000000001' } }));
    openSpy.mockRestore();
    element.querySelector<HTMLButtonElement>('[aria-label="Regional settings of Pakistan"]')!.click();
    expect((await openedDialog()).querySelector('.mm-form-dialog__hint')?.textContent).toBe('Pakistan');
    saveDialog();
    const save = http.expectOne((r) => r.method === 'PUT' && r.url.endsWith('/regional-settings'));
    save.flush(null, { status: 204, statusText: 'No Content' });
    await vi.waitFor(() => http.expectOne((r) => r.url.startsWith('/api/Countries?')));
  });

  it('shows an example in the country\'s currency, and no example for a currency the browser does not know', async () => {
    TestBed.configureTestingModule({
      imports: [CountriesPage],
      providers: [provideHttpClient(), provideHttpClientTesting(), { provide: API_BASE_URL, useValue: '' }],
    });
    const fixture = TestBed.createComponent(CountriesPage);
    const http = TestBed.inject(HttpTestingController);
    const country = (id: number, code: string, currencyCode: string) => ({
      id: `0190f3a0-0000-7000-8000-00000000010${id}`,
      code,
      name: code,
      languages: ['en'],
      defaultLanguage: 'en',
      timeZoneId: 'Asia/Karachi',
      currencyCode,
    });

    http.expectOne((r) => r.url.startsWith('/api/Countries?')).flush(
      blob({ items: [country(1, 'PK', 'PKR'), country(2, 'XX', '???')], pageNumber: 1, totalPages: 1, totalCount: 2 })
    );
    http.expectOne('/api/Countries/languages').flush(blob([{ code: 'en', englishName: 'English', nativeName: 'English', isRightToLeft: false }]));

    await vi.waitFor(async () => {
      await fixture.whenStable();
      fixture.detectChanges();
      const rows = [...fixture.nativeElement.querySelectorAll('tr.mat-mdc-row')] as HTMLElement[];
      expect(rows).toHaveLength(2);
      expect(rows[0].textContent).toMatch(/Rs|PKR/);
      expect(rows[1].textContent).not.toMatch(/Rs|PKR/);
    });
  });
});
