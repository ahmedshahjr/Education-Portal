import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { describe, expect, it, vi } from 'vitest';
import { API_BASE_URL, IdentityDocumentType } from '../../web-api-client';
import { StudentAdmissionPage } from './student-admission.page';

const blob = (body: unknown) => new Blob([JSON.stringify(body)], { type: 'application/json' });

const setup = () => {
  TestBed.configureTestingModule({
    imports: [StudentAdmissionPage],
    providers: [provideHttpClient(), provideHttpClientTesting(), { provide: API_BASE_URL, useValue: '' }],
  });
  const fixture = TestBed.createComponent(StudentAdmissionPage);
  return { fixture, http: TestBed.inject(HttpTestingController) };
};

describe('StudentAdmissionPage identity document', () => {
  it('offers the documents of the school country pack and shows a wrong number for the chosen document', async () => {
    const { fixture, http } = setup();
    fixture.detectChanges();
    http.expectOne('/api/CountryPacks/current').flush(
      blob({ code: 'PK', name: 'Pakistan', version: 1, identityDocuments: ['Cnic'] }),
    );

    await vi.waitFor(async () => {
      await fixture.whenStable();
      fixture.detectChanges();
      expect(fixture.nativeElement.textContent).toContain('Identity number');
    });

    const form = fixture.componentInstance['form'];
    form.controls.identityDocument.setValue(IdentityDocumentType.Cnic);
    form.controls.identityNumber.setValue('3520212345671');
    form.controls.identityNumber.markAsTouched();
    fixture.detectChanges();

    expect(form.controls.identityNumber.hasError('identityNumber')).toBe(true);
    expect(fixture.nativeElement.textContent).toContain('The number is not in the format of this document.');

    form.controls.identityNumber.setValue('35202-1234567-1');
    fixture.detectChanges();

    expect(form.controls.identityNumber.valid).toBe(true);
  });

  it('asks for a document when a number is typed, and refuses the UAE Iqama while its format is not confirmed', async () => {
    const { fixture, http } = setup();
    fixture.detectChanges();
    http.expectOne('/api/CountryPacks/current').flush(
      blob({ code: 'AE', name: 'United Arab Emirates', version: 1, identityDocuments: ['EmiratesId', 'UaeIqama'] }),
    );

    await vi.waitFor(async () => {
      await fixture.whenStable();
      fixture.detectChanges();
      expect(fixture.nativeElement.textContent).toContain('Identity number');
    });

    const form = fixture.componentInstance['form'];
    form.controls.identityNumber.setValue('784-1990-1234567-1');
    expect(form.controls.identityNumber.hasError('documentRequired')).toBe(true);

    form.controls.identityDocument.setValue(IdentityDocumentType.EmiratesId);
    expect(form.controls.identityNumber.valid).toBe(true);

    form.controls.identityDocument.setValue(IdentityDocumentType.UaeIqama);
    expect(form.controls.identityNumber.hasError('notConfirmed')).toBe(true);
  });

  it('shows no identity fields when the school has no country pack document', async () => {
    const { fixture, http } = setup();
    fixture.detectChanges();
    http.expectOne('/api/CountryPacks/current').flush(null, { status: 204, statusText: 'No Content' });

    await vi.waitFor(async () => {
      await fixture.whenStable();
      fixture.detectChanges();
      expect(fixture.nativeElement.textContent).not.toContain('Identity number');
    });
  });
});
