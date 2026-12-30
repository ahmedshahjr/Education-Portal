import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { describe, expect, it, vi } from 'vitest';
import { RightsService } from '../../../core/rights/rights.service';
import { json, until } from '../../../shared/testing/http-test-helpers';
import { typeInto } from '../../../shared/testing/render-dialog';
import { API_BASE_URL, AccessRight } from '../../../web-api-client';
import { StudentProfileEditPage } from './student-profile-edit.page';

const URL = '/api/Students/stu-1';
const profile = {
  id: 'stu-1',
  firstName: 'Ali',
  lastName: 'Khan',
  dateOfBirth: '2019-03-02',
  gender: 'Male',
  fatherName: 'Imran Khan',
  nationality: 'Pakistani',
  address: 'House 4',
  city: 'Lahore',
  guardianPhone: '+923001234567',
  admissionDate: '2026-12-17',
};

const setup = async (rights: readonly AccessRight[] = [AccessRight.Edit, AccessRight.Approve]) => {
  TestBed.configureTestingModule({
    providers: [
      provideHttpClient(),
      provideHttpClientTesting(),
      provideRouter([]),
      { provide: API_BASE_URL, useValue: '' },
      { provide: RightsService, useValue: { can: (_module: unknown, right: AccessRight) => rights.includes(right) } },
    ],
  });
  const navigate = vi.spyOn(TestBed.inject(Router), 'navigate').mockResolvedValue(true);
  const fixture = TestBed.createComponent(StudentProfileEditPage);
  fixture.componentRef.setInput('id', 'stu-1');
  fixture.detectChanges();
  const http = TestBed.inject(HttpTestingController);
  const element = fixture.nativeElement as HTMLElement;
  http.expectOne(URL).flush(json(profile));
  await until(fixture, () => expect(element.querySelector('[formcontrolname="city"]')).not.toBeNull());
  const save = () => {
    element.querySelector<HTMLButtonElement>('button[type="submit"]')!.click();
    fixture.detectChanges();
  };
  return { fixture, page: fixture.componentInstance, element, http, navigate, save };
};

describe('StudentProfileEditPage', () => {
  it('starts with the saved values and nothing to lose', async () => {
    const { page, element } = await setup();

    expect(element.textContent).toContain('Ali Khan');
    expect(element.querySelector<HTMLInputElement>('[formcontrolname="fatherName"]')!.value).toBe('Imran Khan');
    expect(page.hasUnsavedChanges()).toBe(false);
  });

  it('locks the date of birth for a user without the Approve right, and still sends it unchanged', async () => {
    const { page, http, save } = await setup([AccessRight.Edit]);
    expect(page['form'].controls.dateOfBirth.disabled).toBe(true);

    save();

    const request = http.expectOne({ method: 'PUT', url: URL });
    expect(JSON.parse(request.request.body as string).dateOfBirth).toBe('2019-03-02');
  });

  it('saves the corrected values and goes back to the student', async () => {
    const { page, element, http, navigate, save } = await setup();
    typeInto(element, 'city', ' Karachi ');
    expect(page.hasUnsavedChanges()).toBe(true);

    save();
    const request = http.expectOne({ method: 'PUT', url: URL });
    expect(JSON.parse(request.request.body as string)).toEqual(expect.objectContaining({ city: 'Karachi', studentId: 'stu-1' }));
    request.flush(new Blob([]), { status: 204, statusText: 'No Content' });

    await vi.waitFor(() => expect(navigate).toHaveBeenCalledWith(['/students', 'stu-1']));
    expect(page.hasUnsavedChanges()).toBe(false);
  });

  it.each([
    ['firstName', ' ', 'Fill in this field.'],
    ['lastName', '   ', 'Fill in this field.'],
    ['fatherName', '', 'Fill in this field.'],
    ['nationality', '', 'Fill in this field.'],
    ['address', '', 'Fill in this field.'],
    ['city', '', 'Fill in this field.'],
    ['guardianPhone', '', 'Fill in this field.'],
    ['guardianPhone', '12', 'Enter a phone number with 7 to 15 digits.'],
    ['phone', '12', 'Enter a phone number with 7 to 15 digits.'],
  ])('sends nothing while %s is "%s"', async (field, value, message) => {
    const { element, http, save } = await setup();
    typeInto(element, field, value);

    save();

    expect(element.querySelector(`mat-form-field:has([formcontrolname="${field}"]) mat-error`)?.textContent).toContain(message);
    http.expectNone({ method: 'PUT', url: URL });
  });

  it('shows the server message and keeps what was typed', async () => {
    const { fixture, page, element, http, navigate, save } = await setup();
    typeInto(element, 'city', 'Karachi');

    save();
    http.expectOne({ method: 'PUT', url: URL }).flush(json({ errors: { studentId: ['The month is locked.'] } }), { status: 400, statusText: 'Bad Request' });

    await until(fixture, () => expect(element.textContent).toContain('The month is locked.'));
    expect(page['form'].controls.city.value).toBe('Karachi');
    expect(page.hasUnsavedChanges()).toBe(true);
    expect(navigate).not.toHaveBeenCalled();
  });
});
