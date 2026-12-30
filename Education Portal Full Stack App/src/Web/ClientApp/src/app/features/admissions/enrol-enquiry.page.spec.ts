import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { describe, expect, it, vi } from 'vitest';
import { buttonWithText, json, until } from '../../shared/testing/http-test-helpers';
import { API_BASE_URL, EnquiryChannel, EnquiryStatus } from '../../web-api-client';
import { EnrolEnquiryPage } from './enrol-enquiry.page';

const ENQUIRY = '/api/Admissions/enquiries/e-1';
const ENROL = `${ENQUIRY}/enrol`;
const enquiry = {
  id: 'e-1',
  campusId: 'campus-1',
  campusName: 'Main campus',
  channel: EnquiryChannel.Phone,
  status: EnquiryStatus.New,
  childName: 'Ali Khan',
  parentName: 'Sara Khan',
  phone: '+923001234567',
  submittedAt: '2026-12-16T10:00:00Z',
};
const freeClass = { id: 'o-1', campusId: 'campus-1', academicYear: '2026-27', seatsAvailable: 2 };
const fullClass = { id: 'o-2', campusId: 'campus-1', academicYear: '2026-27', seatsAvailable: 0 };
const otherCampusFull = { id: 'o-3', campusId: 'campus-2', academicYear: '2026-27', seatsAvailable: 0 };
const otherCampusFree = { id: 'o-4', campusId: 'campus-2', academicYear: '2026-27', seatsAvailable: 5 };
/** The admission form (EDP-29): what the enquiry does not hold. */
const rest = { gender: 'Female', dateOfBirth: '2015-04-01', fatherName: 'Imran Khan', nationality: 'Pakistani', address: '1 Test Road', city: 'Lahore' };
const document = (isCritical: boolean) => ({ documentId: 'd-1', name: isCritical ? 'Birth certificate' : 'Previous school report', isCritical, received: false, receivedAt: undefined });

const mount = () => {
  TestBed.configureTestingModule({
    providers: [provideHttpClient(), provideHttpClientTesting(), provideRouter([]), { provide: API_BASE_URL, useValue: '' }],
  });
  const navigate = vi.spyOn(TestBed.inject(Router), 'navigate').mockResolvedValue(true);
  const fixture = TestBed.createComponent(EnrolEnquiryPage);
  fixture.componentRef.setInput('id', 'e-1');
  fixture.detectChanges();
  const element = fixture.nativeElement as HTMLElement;
  const save = () => {
    element.querySelector<HTMLButtonElement>('button[type="submit"]')!.click();
    fixture.detectChanges();
  };
  return { fixture, page: fixture.componentInstance, element, http: TestBed.inject(HttpTestingController), navigate, save };
};

/** Opens the page of the enquiry, with its classes, its document checklist and its household answered. */
const setup = async (offerings: unknown[], documents: unknown[] = [], household: unknown = { matchedHouseholdCount: 0, householdCode: null, childrenInHousehold: 0 }) => {
  const view = mount();
  view.http.expectOne(ENQUIRY).flush(json(enquiry));
  // The generated client reads each response as a blob, so the next requests follow after a few ticks.
  await until(view.fixture, () => view.http.expectOne(`${ENQUIRY}/documents`).flush(json(documents)));
  view.http.expectOne(`${ENQUIRY}/enrolment-preview`).flush(json(household));
  view.http.expectOne((r) => r.url.startsWith('/api/ClassOfferings')).flush(json(offerings));
  await until(view.fixture, () => {
    expect(view.page['offerings']().length + view.page['fullOfferings']().length).toBeGreaterThan(0);
    expect(view.page['householdPreview']()).not.toBeNull();
    expect(view.page['missingCritical']().length + view.page['missingOptional']().length).toBe(documents.length);
  });
  view.page['form'].patchValue(rest);
  return view;
};

describe('EnrolEnquiryPage', () => {
  it('names the child and shows the household the child would join before the approval', async () => {
    const { element } = await setup([freeClass], [], { matchedHouseholdCount: 1, householdCode: 'HH-7', childrenInHousehold: 2 });

    expect(element.textContent).toContain('Ali Khan');
    expect(element.textContent).toContain('HH-7');
    expect(element.textContent).toContain('2 child(ren)');
  });

  it('enrols the child in a class with a free seat on the same campus', async () => {
    const { page, http, navigate, save } = await setup([freeClass, fullClass, otherCampusFree]);

    // Only the campus's classes that still have a seat are offered.
    expect(page['offerings']().map((o) => o.id)).toEqual(['o-1']);
    expect(page['form'].getRawValue()).toMatchObject({ firstName: 'Ali', lastName: 'Khan', guardianPhone: '+923001234567' });
    expect(page.hasUnsavedChanges()).toBe(false);

    page['form'].patchValue({ classOfferingId: 'o-1' });
    save();

    const post = http.expectOne({ method: 'POST', url: ENROL });
    expect(JSON.parse(post.request.body as string)).toMatchObject({ enquiryId: 'e-1', classOfferingId: 'o-1', firstName: 'Ali', lastName: 'Khan', ...rest });
    post.flush(json('s-1'));
    await vi.waitFor(() => expect(navigate).toHaveBeenCalledWith(['/admissions']));
    http.verify();
  });

  it.each([
    ['classOfferingId', '', 'Choose a class.'],
    ['firstName', '', 'This field is required.'],
    ['lastName', '', 'This field is required.'],
    ['dateOfBirth', '', 'This field is required.'],
    ['gender', '', 'This field is required.'],
    ['fatherName', '', 'This field is required.'],
    ['nationality', '', 'This field is required.'],
    ['address', '', 'This field is required.'],
    ['city', '', 'This field is required.'],
    ['guardianPhone', '', 'This field is required.'],
    ['guardianPhone', '12ab', '7 to 15 digits'],
  ])('sends nothing while %s is "%s"', async (field, value, message) => {
    const { page, element, http, save } = await setup([freeClass]);
    page['form'].patchValue({ classOfferingId: 'o-1', [field]: value });

    save();

    expect(element.querySelector(`mat-form-field:has([formcontrolname="${field}"]) mat-error`)?.textContent).toContain(message);
    http.expectNone(ENROL);
  });

  it('asks for a deadline and sends it when a non-critical document is still missing', async () => {
    const { page, element, http, save } = await setup([freeClass], [document(false)]);
    expect(element.textContent).toContain('Still missing: Previous school report');

    page['form'].patchValue({ classOfferingId: 'o-1', provisionalUntil: '2099-01-31' });
    save();

    const post = http.expectOne({ method: 'POST', url: ENROL });
    expect(JSON.parse(post.request.body as string)).toMatchObject({ classOfferingId: 'o-1', provisionalUntil: '2099-01-31' });
  });

  it.each([
    ['is missing', '', 'Set the date by which the missing documents must arrive.'],
    ['is not after today', '2000-01-01', 'The date must be after today.'],
  ])('sends no approval while a non-critical document is missing and the deadline %s', async (_case, provisionalUntil, message) => {
    const { page, element, http, save } = await setup([freeClass], [document(false)]);

    page['form'].patchValue({ classOfferingId: 'o-1', provisionalUntil });
    save();

    expect(element.textContent).toContain(message);
    http.expectNone(ENROL);
  });

  it('blocks the enrolment and sends nothing while a critical document is missing', async () => {
    const { page, element, http, save } = await setup([freeClass], [document(true)]);

    page['form'].patchValue({ classOfferingId: 'o-1' });
    save();

    expect(element.querySelector('[role="alert"]')?.textContent).toContain('Birth certificate');
    http.expectNone(ENROL);
  });

  it('shows the server message and keeps what was typed', async () => {
    const { fixture, page, element, http, navigate, save } = await setup([freeClass]);
    page['form'].patchValue({ classOfferingId: 'o-1' });
    page['form'].markAsDirty();

    save();
    http.expectOne(ENROL).flush(json({ errors: { classOfferingId: ['The class is full.'] } }), { status: 400, statusText: 'Bad Request' });

    await until(fixture, () => expect(element.textContent).toContain('The class is full.'));
    expect(page['form'].getRawValue()).toMatchObject({ ...rest, classOfferingId: 'o-1' });
    expect(page.hasUnsavedChanges()).toBe(true);
    expect(navigate).not.toHaveBeenCalled();
  });

  it('puts the child on the waitlist of a full class on the same campus', async () => {
    const { fixture, page, element, http, navigate } = await setup([fullClass, otherCampusFull]);

    // Only the enquiry's campus is offered, and only classes with no seat left.
    expect(page['fullOfferings']().map((o) => o.id)).toEqual(['o-2']);
    expect(buttonWithText(element, 'Join waitlist')!.disabled).toBe(true);

    page['form'].patchValue({ waitlistClassId: 'o-2' });
    fixture.changeDetectorRef.markForCheck();
    fixture.detectChanges();
    buttonWithText(element, 'Join waitlist')!.click();

    const post = http.expectOne({ method: 'POST', url: `${ENQUIRY}/waitlist` });
    expect(JSON.parse(post.request.body as string)).toMatchObject({ enquiryId: 'e-1', classOfferingId: 'o-2' });
    post.flush(json(null));
    await vi.waitFor(() => expect(navigate).toHaveBeenCalledWith(['/admissions']));
  });

  it('shows the waiting children of the picked full class in line order', async () => {
    const { fixture, page, element, http } = await setup([fullClass]);

    page['pickWaitlistClass']('o-2');

    http.expectOne('/api/Admissions/classes/o-2/waitlist').flush(
      json([
        { enquiryId: 'e-2', childName: 'Sara Ali', parentName: 'Parent Two', position: 1, joinedAt: '2026-12-20T09:00:00Z' },
        { enquiryId: 'e-1', childName: 'Ali Khan', parentName: 'Parent One', position: 2, joinedAt: '2026-12-21T09:00:00Z' },
      ]),
    );
    await until(fixture, () => expect([...element.querySelectorAll('ol.mm-adm__hint li')].map((li) => li.textContent)).toEqual(['Sara Ali (Parent Two)', 'Ali Khan (Parent One)']));
  });

  it('shows no form for an enquiry that is already finished', async () => {
    const { fixture, element, http, save } = mount();
    http.expectOne(ENQUIRY).flush(json({ ...enquiry, status: EnquiryStatus.Enrolled }));

    await until(fixture, () => expect(element.textContent).toContain('This enquiry is finished'));
    expect(element.querySelector('[formcontrolname]')).toBeNull();
    save();
    http.verify();
  });
});
