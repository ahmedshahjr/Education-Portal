import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { signal, Type } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { By } from '@angular/platform-browser';
import { provideRouter } from '@angular/router';
import { describe, expect, it, vi } from 'vitest';
import { CampusScopeService } from '../../core/campus/campus-scope.service';
import { API_BASE_URL, ClassLevel, EnquiryChannel, EnquiryStatus } from '../../web-api-client';
import { AdmissionsPage } from './admissions.page';
import { CloseEnquiryComponent } from './close-enquiry.component';
import { EnquiryFiltersComponent } from './enquiry-filters.component';
import { EnrolEnquiryComponent } from './enrol-enquiry.component';
import { RecordEnquiryComponent } from './record-enquiry.component';

const json = (body: unknown) => new Blob([JSON.stringify(body)], { type: 'application/json' });

const enquiry = {
  id: 'e-1',
  campusId: 'campus-1',
  campusName: 'Main campus',
  level: undefined,
  channel: EnquiryChannel.Phone,
  status: EnquiryStatus.New,
  childName: 'Ali Khan',
  parentName: 'Sara Khan',
  phone: '+923001234567',
  email: undefined,
  message: undefined,
  submittedAt: '2026-12-16T10:00:00Z',
  contactedAt: undefined,
  closedAt: undefined,
};

/** Draws the page again and returns the panel or part of it that is now on the screen. */
function child<T>(fixture: ComponentFixture<unknown>, component: Type<T>): T {
  fixture.detectChanges();
  return fixture.debugElement.query(By.directive(component)).componentInstance as T;
}

const startPanel = (fixture: ComponentFixture<AdmissionsPage>, start: 'startAdd' | 'startEnrol' | 'startReject') => fixture.componentInstance[start]();

const addPanel = (fixture: ComponentFixture<AdmissionsPage>) => (startPanel(fixture, 'startAdd'), child(fixture, RecordEnquiryComponent));
const enrolPanel = (fixture: ComponentFixture<AdmissionsPage>) => (startPanel(fixture, 'startEnrol'), child(fixture, EnrolEnquiryComponent));
const closePanel = (fixture: ComponentFixture<AdmissionsPage>) => (startPanel(fixture, 'startReject'), child(fixture, CloseEnquiryComponent));

const setup = () => {
  TestBed.configureTestingModule({
    imports: [AdmissionsPage],
    providers: [
      provideHttpClient(),
      provideHttpClientTesting(),
      provideRouter([]),
      { provide: API_BASE_URL, useValue: '' },
      { provide: CampusScopeService, useValue: { selectedId: signal('campus-1') } },
    ],
  });
  const fixture = TestBed.createComponent(AdmissionsPage);
  return { fixture, http: TestBed.inject(HttpTestingController) };
};

/** Renders the page with one enquiry in its list, for the close-enquiry tests. */
const setupWithEnquiry = () => {
  const setupResult = setup();
  setupResult.fixture.detectChanges();
  setupResult.http.match((r) => r.url.startsWith('/api/Admissions/officers')).forEach((r) => r.flush(json([])));
  setupResult.http.expectOne('/api/Admissions/enquiries').flush(json([enquiry]));
  return setupResult;
};

/** Answers the provisional list that every load of the page asks for, then checks that no request is left open. */
const verifyAll = (http: HttpTestingController) => {
  http.match((r) => r.url.startsWith('/api/Admissions/officers')).forEach((r) => r.flush(json([])));
  http.match((r) => r.url.startsWith('/api/Admissions/provisional')).forEach((r) => r.flush(json([])));
  // Choosing an enquiry asks for its household preview; the tests that do not check it answer it with no match.
  http.match((r) => r.url.endsWith('/enrolment-preview')).forEach((r) => r.flush(json({ matchedHouseholdCount: 0, householdCode: null, childrenInHousehold: 0 })));
  http.verify();
};

/** The "Offer letter" button of the enquiries table, when a row shows one. */
const offerLetterButton = (root: HTMLElement): HTMLButtonElement | undefined =>
  Array.from(root.querySelectorAll('button')).find((b) => b.textContent?.trim() === 'Offer letter');

/**
 * Opens the enrol card for the one enquiry, with the class list answered by the given offerings and the checklist answered by
 * the given documents.
 */
const enrolCardWith = async (offerings: unknown[], documents: unknown[] = []) => {
  const { fixture, http } = setupWithEnquiry();
  // The generated client reads the response as a blob, so the lists arrive after a few ticks.
  await vi.waitFor(() => expect(fixture.componentInstance['openEnquiries']().map((e: { id: string }) => e.id)).toEqual(['e-1']));
  const page = enrolPanel(fixture);
  page['pickEnquiry']('e-1');
  // The admission form (EDP-29): the rest of the child's form, which the enquiry does not hold.
  page['enrolForm'].patchValue({ gender: 'Female', dateOfBirth: '2015-04-01', fatherName: 'Imran Khan', nationality: 'Pakistani', address: '1 Test Road', city: 'Lahore', guardianPhone: '+923001234567' });
  http.expectOne('/api/Admissions/enquiries/e-1/documents').flush(json(documents));
  http.expectOne((req) => req.url.startsWith('/api/ClassOfferings')).flush(json(offerings));
  await vi.waitFor(() => expect(page['offerings']().length + page['fullOfferings']().length).toBeGreaterThan(0));
  return { page, http };
};

const eightYearsAgo = `${new Date().getUTCFullYear() - 8}-01-15`;

describe('AdmissionsPage', () => {
  it('refuses a missing grade or an age outside 3 to 30 before any request', () => {
    const { fixture, http } = setup();
    fixture.detectChanges();
    http.expectOne('/api/Admissions/enquiries').flush(json([]));

    const panel = addPanel(fixture);
    const form = panel['form'];
    form.patchValue({ childName: 'Ali', parentName: 'Sara', phone: '+923001234567', dateOfBirth: `${new Date().getUTCFullYear() - 1}-01-15` });
    panel['save']();

    expect(form.controls.dateOfBirth.hasError('childAge')).toBe(true);
    expect(form.controls.level.hasError('required')).toBe(true);
    http.expectNone({ method: 'POST', url: '/api/Admissions/enquiries' });
    verifyAll(http);
  });

  it('lists the enquiries the server returns for the campus', async () => {
    const { fixture, http } = setup();
    fixture.detectChanges();
    http.match((r) => r.url.startsWith('/api/Admissions/officers')).forEach((r) => r.flush(json([])));
    http.expectOne('/api/Admissions/enquiries').flush(json([enquiry]));

    // The generated client reads the response as a blob, so the rows arrive after a few ticks.
    await vi.waitFor(async () => {
      await fixture.whenStable();
      fixture.detectChanges();
      http.match((r) => r.url.startsWith('/api/Admissions/officers')).forEach((r) => r.flush(json([])));
      expect(fixture.nativeElement.textContent).toContain('Ali Khan');
      expect(fixture.nativeElement.textContent).toContain('Sara Khan');
    });
    verifyAll(http);
  });

  it('shows a wrong phone number before any request is sent', () => {
    const { fixture, http } = setup();
    fixture.detectChanges();
    http.match((r) => r.url.startsWith('/api/Admissions/officers')).forEach((r) => r.flush(json([])));
    http.expectOne('/api/Admissions/enquiries').flush(json([]));

    const panel = addPanel(fixture);
    const form = panel['form'];
    form.patchValue({ childName: 'Ali', parentName: 'Sara', phone: '12ab' });
    form.controls.phone.markAsTouched();
    panel['save']();
    fixture.detectChanges();
    http.match((r) => r.url.startsWith('/api/Admissions/officers')).forEach((r) => r.flush(json([])));

    expect(form.controls.phone.hasError('phone')).toBe(true);
    expect(fixture.nativeElement.textContent).toContain('A phone number has 7 to 15 digits');
    http.expectNone({ method: 'POST', url: '/api/Admissions/enquiries' });
    verifyAll(http);
  });

  it('shows the household the child would join before the approval', async () => {
    const { fixture, http } = setup();
    fixture.detectChanges();
    http.match((r) => r.url.startsWith('/api/Admissions/officers')).forEach((r) => r.flush(json([])));
    http.expectOne('/api/Admissions/enquiries').flush(json([enquiry]));

    enrolPanel(fixture)['pickEnquiry']('e-1');
    http.expectOne('/api/Admissions/enquiries/e-1/enrolment-preview').flush(json({ matchedHouseholdCount: 1, householdCode: 'HH-7', childrenInHousehold: 2 }));
    // The response is read as a blob, so the text arrives after the next turn.
    await vi.waitFor(() => {
      fixture.detectChanges();
      expect(fixture.nativeElement.textContent).toContain('HH-7');
    });
    expect(fixture.nativeElement.textContent).toContain('2 child(ren)');
  });

  it('records a phone enquiry on the selected campus', async () => {
    const { fixture, http } = setup();
    fixture.detectChanges();
    http.match((r) => r.url.startsWith('/api/Admissions/officers')).forEach((r) => r.flush(json([])));
    http.expectOne('/api/Admissions/enquiries').flush(json([]));

    const panel = addPanel(fixture);
    const form = panel['form'];
    form.patchValue({ childName: ' Ali ', dateOfBirth: eightYearsAgo, level: ClassLevel.Class1, parentName: 'Sara', phone: '+92 300 1234567' });
    panel['save']();

    const post = http.expectOne({ method: 'POST', url: '/api/Admissions/enquiries' });
    expect(JSON.parse(post.request.body as string)).toMatchObject({
      campusId: 'campus-1',
      channel: EnquiryChannel.Phone,
      childName: 'Ali',
      dateOfBirth: eightYearsAgo,
      level: ClassLevel.Class1,
      parentName: 'Sara',
      phone: '+92 300 1234567',
    });
    post.flush(json('e-2'));
    // The reply is read asynchronously, then the toast shows and the enquiries reload; wait for the reload before the test ends.
    await vi.waitFor(() => http.expectOne('/api/Admissions/enquiries').flush(json([])));
    verifyAll(http);
  });

  it('enrols the child in a class with a free seat on the same campus', async () => {
    const { page, http } = await enrolCardWith([
      { id: 'o-1', campusId: 'campus-1', academicYear: '2026-27', seatsAvailable: 2 },
      { id: 'o-2', campusId: 'campus-1', academicYear: '2026-27', seatsAvailable: 0 },
      { id: 'o-3', campusId: 'campus-2', academicYear: '2026-27', seatsAvailable: 5 },
    ]);

    // Only the campus's classes that still have a seat are offered.
    expect(page['offerings']().map((o: { id: string }) => o.id)).toEqual(['o-1']);
    expect(page['enrolForm'].getRawValue()).toMatchObject({ firstName: 'Ali', lastName: 'Khan' });

    page['enrolForm'].patchValue({ classOfferingId: 'o-1' });
    page['enrol']();

    const post = http.expectOne({ method: 'POST', url: '/api/Admissions/enquiries/e-1/enrol' });
    expect(JSON.parse(post.request.body as string)).toMatchObject({ classOfferingId: 'o-1', firstName: 'Ali', lastName: 'Khan' });
    post.flush(json('s-1'));
    await vi.waitFor(() => http.expectOne('/api/Admissions/enquiries').flush(json([])));
    verifyAll(http);
  });

  it('lists the provisional children of the campus with their deadline and status', async () => {
    const { fixture, http } = setup();
    fixture.detectChanges();
    http.match((r) => r.url.startsWith('/api/Admissions/officers')).forEach((r) => r.flush(json([])));
    http.expectOne('/api/Admissions/enquiries').flush(json([]));
    http.expectOne((r) => r.url.startsWith('/api/Admissions/provisional')).flush(
      json([{ enrolmentId: 'en-1', studentId: 'st-1', studentName: 'Ali Khan', academicYear: '2026-27', provisionalUntil: '2099-01-31', isOverdue: false }]),
    );

    await vi.waitFor(() => expect(fixture.nativeElement.textContent).toContain('Ali Khan'));
    expect(fixture.nativeElement.textContent).toContain('2099-01-31');
    expect(fixture.nativeElement.textContent).toContain('Open');
    verifyAll(http);
  });

  it('asks for a deadline and sends it when a non-critical document is still missing', async () => {
    const { page, http } = await enrolCardWith(
      [{ id: 'o-1', campusId: 'campus-1', academicYear: '2026-27', seatsAvailable: 2 }],
      [{ documentId: 'd-1', name: 'Previous school report', isCritical: false, received: false, receivedAt: undefined }],
    );

    expect(page['provisionalRequired']()).toBe(true);
    page['enrolForm'].patchValue({ classOfferingId: 'o-1', provisionalUntil: '2099-01-31' });
    page['enrol']();

    const post = http.expectOne({ method: 'POST', url: '/api/Admissions/enquiries/e-1/enrol' });
    expect(JSON.parse(post.request.body as string)).toMatchObject({ classOfferingId: 'o-1', provisionalUntil: '2099-01-31' });
    post.flush(json('s-1'));
    await vi.waitFor(() => http.expectOne('/api/Admissions/enquiries').flush(json([])));
    verifyAll(http);
  });

  it('sends no approval without a deadline while a non-critical document is missing', async () => {
    const { page, http } = await enrolCardWith(
      [{ id: 'o-1', campusId: 'campus-1', academicYear: '2026-27', seatsAvailable: 2 }],
      [{ documentId: 'd-1', name: 'Previous school report', isCritical: false, received: false, receivedAt: undefined }],
    );

    page['enrolForm'].patchValue({ classOfferingId: 'o-1' });
    page['enrol']();

    expect(page['enrolForm'].controls.provisionalUntil.hasError('required')).toBe(true);
    http.expectNone({ method: 'POST', url: '/api/Admissions/enquiries/e-1/enrol' });
  });

  it('sends no approval when the deadline is not after today', async () => {
    const { page, http } = await enrolCardWith(
      [{ id: 'o-1', campusId: 'campus-1', academicYear: '2026-27', seatsAvailable: 2 }],
      [{ documentId: 'd-1', name: 'Previous school report', isCritical: false, received: false, receivedAt: undefined }],
    );

    page['enrolForm'].patchValue({ classOfferingId: 'o-1', provisionalUntil: '2000-01-01' });
    page['enrol']();

    expect(page['enrolForm'].controls.provisionalUntil.hasError('past')).toBe(true);
    http.expectNone({ method: 'POST', url: '/api/Admissions/enquiries/e-1/enrol' });
  });

  it('blocks the enrolment and sends nothing while a critical document is missing', async () => {
    const { page, http } = await enrolCardWith(
      [{ id: 'o-1', campusId: 'campus-1', academicYear: '2026-27', seatsAvailable: 2 }],
      [{ documentId: 'd-0', name: 'Birth certificate', isCritical: true, received: false, receivedAt: undefined }],
    );

    page['enrolForm'].patchValue({ classOfferingId: 'o-1' });
    page['enrol']();

    expect(page['enrolErrors']().join(' ')).toContain('Birth certificate');
    http.expectNone({ method: 'POST', url: '/api/Admissions/enquiries/e-1/enrol' });
  });

  it('puts the child on the waitlist of a full class on the same campus', async () => {
    const { page, http } = await enrolCardWith([
      { id: 'o-2', campusId: 'campus-1', academicYear: '2026-27', seatsAvailable: 0 },
      { id: 'o-3', campusId: 'campus-2', academicYear: '2026-27', seatsAvailable: 0 },
    ]);

    // Only the enquiry's campus is offered, and only classes with no seat left.
    expect(page['fullOfferings']().map((o: { id: string }) => o.id)).toEqual(['o-2']);

    page['enrolForm'].patchValue({ waitlistClassId: 'o-2' });
    page['joinWaitlist']();

    const post = http.expectOne({ method: 'POST', url: '/api/Admissions/enquiries/e-1/waitlist' });
    expect(JSON.parse(post.request.body as string)).toMatchObject({ enquiryId: 'e-1', classOfferingId: 'o-2' });
    post.flush(json(null));
    await vi.waitFor(() => http.expectOne('/api/Admissions/enquiries').flush(json([])));
    verifyAll(http);
  });

  it('shows the waiting children of the picked full class in line order', async () => {
    const { page, http } = await enrolCardWith([
      { id: 'o-2', campusId: 'campus-1', academicYear: '2026-27', seatsAvailable: 0 },
    ]);

    page['enrolForm'].patchValue({ waitlistClassId: 'o-2' });
    page['pickWaitlistClass']('o-2');

    http.expectOne('/api/Admissions/classes/o-2/waitlist').flush(
      json([
        { enquiryId: 'e-2', childName: 'Sara Ali', parentName: 'Parent Two', position: 1, joinedAt: '2026-12-20T09:00:00Z' },
        { enquiryId: 'e-1', childName: 'Ali Khan', parentName: 'Parent One', position: 2, joinedAt: '2026-12-21T09:00:00Z' },
      ]),
    );
    await vi.waitFor(() => expect(page['waitlist']().map((w: { position: number }) => w.position)).toEqual([1, 2]));
    verifyAll(http);
  });

  it('saves the offer letter of an enrolled child as a PDF', async () => {
    const { fixture, http } = setup();
    fixture.detectChanges();
    http.match((r) => r.url.startsWith('/api/Admissions/officers')).forEach((r) => r.flush(json([])));
    http.expectOne('/api/Admissions/enquiries').flush(json([{ ...enquiry, status: EnquiryStatus.Enrolled }]));
    // The generated client reads the response as a blob, so the row and its button arrive after a few ticks.
    let button: HTMLButtonElement | undefined;
    await vi.waitFor(() => {
      fixture.detectChanges();
      http.match((r) => r.url.startsWith('/api/Admissions/officers')).forEach((r) => r.flush(json([])));
      button = offerLetterButton(fixture.nativeElement as HTMLElement);
      expect(button).toBeDefined();
    });
    const createUrl = vi.spyOn(URL, 'createObjectURL').mockReturnValue('blob:offer');
    const revokeUrl = vi.spyOn(URL, 'revokeObjectURL').mockImplementation(() => undefined);
    const click = vi.spyOn(HTMLAnchorElement.prototype, 'click').mockImplementation(() => undefined);

    button?.click();

    http
      .expectOne('/api/Admissions/enquiries/e-1/offer-letter')
      .flush(new Blob(['%PDF-1.4'], { type: 'application/pdf' }));
    expect(createUrl).toHaveBeenCalledOnce();
    expect(click).toHaveBeenCalledOnce();
    expect(revokeUrl).toHaveBeenCalledWith('blob:offer');
  });

  it('does not offer an offer letter for an enquiry that is not enrolled', async () => {
    const { fixture, http } = setupWithEnquiry();

    // Wait until the row is drawn, so the check below means the row has no button.
    await vi.waitFor(() => {
      fixture.detectChanges();
      http.match((r) => r.url.startsWith('/api/Admissions/officers')).forEach((r) => r.flush(json([])));
      expect(fixture.nativeElement.textContent).toContain('Ali Khan');
    });
    expect(offerLetterButton(fixture.nativeElement as HTMLElement)).toBeUndefined();
  });

  it('does not send a close request without a reason', () => {
    const { fixture, http } = setupWithEnquiry();

    const panel = closePanel(fixture);
    panel['rejectForm'].patchValue({ enquiryId: 'e-1', outcome: EnquiryStatus.Rejected, reason: '   ' });
    panel['reject']();

    http.expectNone((req) => req.method === 'PUT');
    verifyAll(http);
  });

  it('rejects the enquiry and sends the trimmed reason to the server', () => {
    const { fixture, http } = setupWithEnquiry();

    const panel = closePanel(fixture);
    panel['rejectForm'].patchValue({ enquiryId: 'e-1', outcome: EnquiryStatus.Rejected, reason: '  No place this year  ' });
    panel['reject']();

    const req = http.expectOne((r) => r.method === 'PUT' && r.url === '/api/Admissions/enquiries/e-1/status');
    expect(JSON.parse(req.request.body as string)).toEqual({
      enquiryId: 'e-1',
      status: EnquiryStatus.Rejected,
      closingReason: 'No place this year',
    });
    req.flush(null, { status: 204, statusText: 'No Content' });
    // The page reloads the list after a successful close.
    http.match((r) => r.url.startsWith('/api/Admissions/officers')).forEach((r) => r.flush(json([])));
    http.expectOne('/api/Admissions/enquiries').flush(json([]));
    verifyAll(http);
  });
  it('does not ask for enquiries when the submitted-to date is before the submitted-from date', () => {
    const { fixture, http } = setupWithEnquiry();
    const page = child(fixture, EnquiryFiltersComponent) as unknown as {
      filterForm: { patchValue: (v: object) => void };
      apply: () => void;
      rangeInvalid: () => boolean;
    };
    page.filterForm.patchValue({ from: '2026-12-20', to: '2026-12-10' });
    page.apply();
    fixture.detectChanges();
    http.match((r) => r.url.startsWith('/api/Admissions/officers')).forEach((r) => r.flush(json([])));

    expect(page.rangeInvalid()).toBe(true);
    expect(http.match((r) => r.url.startsWith('/api/Admissions/enquiries'))).toHaveLength(0);
    verifyAll(http);
  });
});
