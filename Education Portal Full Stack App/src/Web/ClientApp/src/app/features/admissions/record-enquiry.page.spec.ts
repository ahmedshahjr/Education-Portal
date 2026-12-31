import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { describe, expect, it, vi } from 'vitest';
import { CampusScopeService } from '../../core/campus/campus-scope.service';
import { json, until } from '../../shared/testing/http-test-helpers';
import { API_BASE_URL, ClassLevel, EnquiryChannel } from '../../web-api-client';
import { RecordEnquiryPage } from './record-enquiry.page';

const URL = '/api/Admissions/enquiries';
const yearsAgo = (years: number) => `${new Date().getUTCFullYear() - years}-01-15`;
const filled = {
  channel: EnquiryChannel.Phone as EnquiryChannel,
  childName: ' Ali ',
  dateOfBirth: yearsAgo(8),
  level: ClassLevel.Class1 as ClassLevel | '',
  parentName: 'Sara',
  phone: '+92 300 1234567',
  message: '',
};

const setup = (campusId = 'campus-1') => {
  TestBed.configureTestingModule({
    providers: [
      provideHttpClient(),
      provideHttpClientTesting(),
      provideRouter([]),
      { provide: API_BASE_URL, useValue: '' },
      { provide: CampusScopeService, useValue: { selectedId: signal(campusId) } },
    ],
  });
  const navigate = vi.spyOn(TestBed.inject(Router), 'navigate').mockResolvedValue(true);
  const fixture = TestBed.createComponent(RecordEnquiryPage);
  fixture.detectChanges();
  const element = fixture.nativeElement as HTMLElement;
  const save = () => {
    element.querySelector<HTMLButtonElement>('button[type="submit"]')!.click();
    fixture.detectChanges();
  };
  return { fixture, page: fixture.componentInstance, element, http: TestBed.inject(HttpTestingController), navigate, save };
};

describe('RecordEnquiryPage', () => {
  it('records a phone enquiry on the selected campus and goes back to the list', async () => {
    const { page, http, navigate, save } = setup();
    page['form'].setValue(filled);
    page['form'].markAsDirty();
    expect(page.hasUnsavedChanges()).toBe(true);

    save();

    const post = http.expectOne({ method: 'POST', url: URL });
    expect(JSON.parse(post.request.body as string)).toMatchObject({
      campusId: 'campus-1',
      channel: EnquiryChannel.Phone,
      childName: 'Ali',
      dateOfBirth: yearsAgo(8),
      level: ClassLevel.Class1,
      parentName: 'Sara',
      phone: '+92 300 1234567',
    });
    post.flush(json('e-2'));
    await vi.waitFor(() => expect(navigate).toHaveBeenCalledWith(['/admissions']));
    expect(page.hasUnsavedChanges()).toBe(false);
  });

  it.each([
    ['no child name', { childName: '' }, 'This field is required.'],
    ['no date of birth', { dateOfBirth: '' }, 'This field is required.'],
    ['a child younger than 3', { dateOfBirth: yearsAgo(1) }, 'The child must be 3 to 30 years old.'],
    ['a person older than 30', { dateOfBirth: yearsAgo(33) }, 'The child must be 3 to 30 years old.'],
    ['no grade', { level: '' as const }, 'This field is required.'],
    ['no parent name', { parentName: '' }, 'This field is required.'],
    ['no phone', { phone: '' }, 'This field is required.'],
    ['a wrong phone number', { phone: '12ab' }, 'A phone number has 7 to 15 digits'],
  ])('refuses %s before any request', (_case, change, message) => {
    const { page, element, http, save } = setup();
    page['form'].setValue({ ...filled, ...change });

    save();

    expect(element.querySelector('mat-error')?.textContent).toContain(message);
    http.expectNone(URL);
  });

  it('asks for a campus when none is chosen', () => {
    const { page, element, http, save } = setup('');
    page['form'].setValue(filled);

    save();

    expect(element.querySelector('[role="alert"]')?.textContent).toContain('Choose a campus');
    http.expectNone(URL);
  });

  it('shows the server message and keeps what was typed', async () => {
    const { fixture, page, element, http, navigate, save } = setup();
    page['form'].setValue(filled);
    page['form'].markAsDirty();

    save();
    http.expectOne(URL).flush(json({ errors: { phone: ['An enquiry with this phone is open.'] } }), { status: 400, statusText: 'Bad Request' });

    await until(fixture, () => expect(element.textContent).toContain('An enquiry with this phone is open.'));
    expect(page['form'].getRawValue()).toEqual(filled);
    expect(page.hasUnsavedChanges()).toBe(true);
    expect(navigate).not.toHaveBeenCalled();
  });
});
