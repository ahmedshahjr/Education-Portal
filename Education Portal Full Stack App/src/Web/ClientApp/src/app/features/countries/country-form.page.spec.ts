import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { ActivatedRoute, convertToParamMap, provideRouter, Router } from '@angular/router';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { API_BASE_URL } from '../../web-api-client';
import { CountryFormPage } from './country-form.page';

const blob = (body: unknown) => new Blob([JSON.stringify(body)], { type: 'application/json' });

const UAE = '0190f3a0-0000-7000-8000-000000000004';
const languages = [
  { code: 'en', englishName: 'English', nativeName: 'English', isRightToLeft: false },
  { code: 'ar', englishName: 'Arabic', nativeName: 'العربية', isRightToLeft: true },
];
const uae = { id: UAE, code: 'AE', name: 'UAE', languages: ['en', 'ar'], defaultLanguage: 'ar', timeZoneId: 'Asia/Dubai', currencyCode: 'AED' };

/** Opens the page to add a country, or to edit the UAE when `countries` (the list) is given. */
async function create(countries?: unknown[]) {
  TestBed.configureTestingModule({
    providers: [
      provideRouter([]),
      provideHttpClient(),
      provideHttpClientTesting(),
      { provide: API_BASE_URL, useValue: '' },
      { provide: ActivatedRoute, useValue: { snapshot: { paramMap: convertToParamMap(countries ? { countryId: UAE } : {}) } } },
    ],
  });
  const navigate = vi.spyOn(TestBed.inject(Router), 'navigate').mockResolvedValue(true);
  const fixture = TestBed.createComponent(CountryFormPage);
  const http = TestBed.inject(HttpTestingController);
  http.expectOne('/api/Countries/languages').flush(blob(languages));
  if (countries) {
    http.expectOne((r) => r.url.startsWith('/api/Countries?')).flush(blob({ items: countries, pageNumber: 1, totalPages: 1, totalCount: countries.length }));
  }
  const page = fixture.componentInstance;
  await vi.waitFor(() => {
    fixture.detectChanges();
    expect(page['languages']()).toHaveLength(2);
  });
  fixture.detectChanges();
  const element = fixture.nativeElement as HTMLElement;
  const submit = () => {
    element.querySelector<HTMLButtonElement>('button[type="submit"]')!.click();
    fixture.detectChanges();
  };
  return { fixture, http, page, form: page['form'], element, navigate, submit };
}

describe('CountryFormPage', () => {
  afterEach(() => TestBed.inject(HttpTestingController).verify());

  it('sends a changed country with its fixed code', async () => {
    const { http, page, form, element, navigate, submit } = await create([uae]);

    expect(element.querySelector<HTMLInputElement>('input[formcontrolname="code"]')!.disabled).toBe(true);
    expect(page.hasUnsavedChanges()).toBe(false);
    form.controls.name.setValue('United Arab Emirates');
    submit();

    const request = http.expectOne({ method: 'PUT', url: `/api/Countries/${UAE}` });
    expect(JSON.parse(request.request.body as string)).toEqual({ ...uae, name: 'United Arab Emirates' });
    request.flush(null, { status: 204, statusText: 'No Content' });
    await vi.waitFor(() => expect(navigate).toHaveBeenCalledWith(['/countries']));
  });

  it('adds a country with its code in upper case, and keeps the input when the server refuses it', async () => {
    const { fixture, http, page, form, element, navigate, submit } = await create();
    form.setValue({ code: 'sa', name: 'Saudi Arabia', languages: ['ar'], defaultLanguage: 'ar', timeZoneId: 'Asia/Riyadh', currencyCode: 'SAR' });
    form.markAsDirty();
    submit();

    const request = http.expectOne({ method: 'POST', url: '/api/Countries' });
    expect(JSON.parse(request.request.body as string)).toEqual({ code: 'SA', name: 'Saudi Arabia', languages: ['ar'], defaultLanguage: 'ar', timeZoneId: 'Asia/Riyadh', currencyCode: 'SAR' });
    request.flush(blob({ errors: { Code: ['This country exists already.'] } }), { status: 400, statusText: 'Bad Request' });

    await vi.waitFor(() => {
      fixture.detectChanges();
      expect(element.querySelector('[role="alert"]')?.textContent).toContain('This country exists already.');
    });
    expect(form.controls.name.value).toBe('Saudi Arabia');
    expect(page.hasUnsavedChanges()).toBe(true);
    expect(navigate).not.toHaveBeenCalled();
  });

  it('sends nothing until the required fields are filled, and says why under each', async () => {
    const { element, submit } = await create();

    submit();

    const errors = [...element.querySelectorAll('mat-error')].map((error) => error.textContent?.trim());
    expect(errors).toEqual([
      "Enter the country's name.",
      'Enter two letters, for example PK.',
      'Choose at least one language.',
      "Choose one of the country's languages.",
      'Choose a time zone.',
      'Choose a currency.',
    ]);
  });

  it('gives every field room for its own hint so long hints never sit under the next row', async () => {
    const { element } = await create();

    const fields = Array.from(element.querySelectorAll('mat-form-field'));
    expect(fields.length).toBe(6);
    for (const field of fields) {
      expect(field.querySelector('.mat-mdc-form-field-subscript-dynamic-size')).not.toBeNull();
    }
  });

  it('takes the default language only from the chosen languages, ignoring case, and clears one the country does not offer, so it is never sent', async () => {
    const { fixture, form, submit } = await create();

    form.controls.languages.setValue(['en', 'ar']);
    form.controls.defaultLanguage.setValue('AR');
    expect(form.controls.defaultLanguage.errors).toBeNull();

    // 'ur' is not among the chosen languages: the form clears it, so it can't be sent.
    form.controls.defaultLanguage.setValue('ur');
    fixture.detectChanges();
    expect(form.controls.defaultLanguage.valid).toBe(false);
    submit();
  });

  it('says so and saves nothing when the country is gone', async () => {
    const { form, element, submit } = await create([]);
    expect(element.textContent).toContain('This country was not found.');
    form.setValue({ code: 'SA', name: 'Saudi Arabia', languages: ['ar'], defaultLanguage: 'ar', timeZoneId: 'Asia/Riyadh', currencyCode: 'SAR' });

    submit();
  });
});
