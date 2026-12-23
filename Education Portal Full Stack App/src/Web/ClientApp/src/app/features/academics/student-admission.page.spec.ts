import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { describe, expect, it, vi } from 'vitest';
import { API_BASE_URL, Gender, IdentityDocumentType } from '../../web-api-client';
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

describe('StudentAdmissionPage masked identity number (EDP-27)', () => {
  it('shows the masked number of the admitted student, never the full number', async () => {
    const { fixture, http } = setup();
    fixture.detectChanges();
    http.expectOne('/api/CountryPacks/current').flush(
      blob({ code: 'PK', name: 'Pakistan', version: 1, identityDocuments: ['Cnic'] }),
    );
    const id = '11111111-1111-1111-1111-111111111111';
    const form = fixture.componentInstance['form'];
    form.patchValue({
      firstName: 'Ali',
      lastName: 'Khan',
      gender: Gender.Female,
      dateOfBirth: new Date(2015, 3, 1),
      fatherName: 'Test Father',
      guardianPhone: '+15555550100',
      nationality: 'Pakistani',
      address: '1 Test Road',
      city: 'Lahore',
      classApplied: 'Class 1',
      admissionDate: new Date(),
      identityDocument: IdentityDocumentType.Cnic,
      identityNumber: '35202-1234567-1',
    });

    fixture.componentInstance['save']();
    http.expectOne('/api/StudentAdmissions').flush(blob(id), { status: 201, statusText: 'Created' });
    // The create response is read from its blob asynchronously, so the follow-up read is issued after a tick.
    await vi.waitFor(() => {
      http.expectOne(`/api/StudentAdmissions/${id}`).flush(blob({ identityNumberMasked: '***********67-1' }));
    });
    await vi.waitFor(() => {
      fixture.detectChanges();
      expect(fixture.nativeElement.textContent).toContain('***********67-1');
    });
    expect(fixture.nativeElement.textContent).not.toContain('35202-1234567-1');
  });
});
