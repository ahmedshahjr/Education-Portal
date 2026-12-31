import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { By } from '@angular/platform-browser';
import { provideRouter } from '@angular/router';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { CampusScopeService } from '../../core/campus/campus-scope.service';
import { RightsService } from '../../core/rights/rights.service';
import { closeDialogs } from '../../shared/testing/confirm-question';
import { openedDialog, pickOption, typeInto } from '../../shared/testing/render-dialog';
import { AccessRight, API_BASE_URL, EnquiryChannel, EnquiryStatus } from '../../web-api-client';
import { AdmissionsPage } from './admissions.page';
import { EnquiryFiltersComponent } from './enquiry-filters.component';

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

const ALL = [AccessRight.Create, AccessRight.Edit, AccessRight.Approve];

const setup = (rights: readonly AccessRight[] = ALL, campusId = 'campus-1') => {
  TestBed.configureTestingModule({
    imports: [AdmissionsPage],
    providers: [
      provideHttpClient(),
      provideHttpClientTesting(),
      provideRouter([]),
      { provide: API_BASE_URL, useValue: '' },
      { provide: CampusScopeService, useValue: { selectedId: signal(campusId) } },
      { provide: RightsService, useValue: { can: (_module: unknown, right: AccessRight) => rights.includes(right) } },
    ],
  });
  const fixture = TestBed.createComponent(AdmissionsPage);
  return { fixture, http: TestBed.inject(HttpTestingController) };
};

/** Renders the page with one enquiry in its list, for the tests of its row. */
const setupWithEnquiry = (rights?: readonly AccessRight[], status: EnquiryStatus = EnquiryStatus.New) => {
  const setupResult = setup(rights);
  setupResult.fixture.detectChanges();
  setupResult.http.match((r) => r.url.startsWith('/api/Admissions/officers')).forEach((r) => r.flush(json([])));
  setupResult.http.expectOne('/api/Admissions/enquiries').flush(json([{ ...enquiry, status }]));
  return setupResult;
};

/** Answers the provisional list that every load of the page asks for, then checks that no request is left open. */
const verifyAll = (http: HttpTestingController) => {
  http.match((r) => r.url.startsWith('/api/Admissions/officers')).forEach((r) => r.flush(json([])));
  http.match((r) => r.url.startsWith('/api/Admissions/provisional')).forEach((r) => r.flush(json([])));
  http.verify();
};

/** The "Offer letter" button of the enquiries table, when a row shows one. */
const offerLetterButton = (root: HTMLElement): HTMLButtonElement | undefined =>
  Array.from(root.querySelectorAll('button')).find((b) => b.textContent?.trim() === 'Offer letter');

/** Draws the page until the enquiry of Ali Khan is in the table. */
const drawn = async (view: ReturnType<typeof setup>) => {
  const element = view.fixture.nativeElement as HTMLElement;
  await vi.waitFor(() => {
    view.fixture.detectChanges();
    expect(element.textContent).toContain('Ali Khan');
  });
  return element;
};

const enrolLink = (element: HTMLElement) => element.querySelector('a[aria-label="Approve and enrol Ali Khan"]');
const closeButton = (element: HTMLElement) => element.querySelector<HTMLButtonElement>('button[aria-label="Close or reject the enquiry of Ali Khan"]');

afterEach(closeDialogs);

describe('AdmissionsPage', () => {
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

  it('does not ask for enquiries when the submitted-to date is before the submitted-from date', () => {
    const { fixture, http } = setupWithEnquiry();
    const page = fixture.debugElement.query(By.directive(EnquiryFiltersComponent)).componentInstance as unknown as {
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

  it('opens the record page and the enrol page of a row', async () => {
    const element = await drawn(setupWithEnquiry());

    expect(element.querySelector('a[href="/admissions/new"]')?.textContent).toContain('Record enquiry');
    expect(enrolLink(element)?.getAttribute('href')).toBe('/admissions/e-1/enrol');
    expect(element.querySelector('form [formcontrolname="childName"]')).toBeNull();
  });

  it('offers no way to record an enquiry until a campus is chosen', async () => {
    const { fixture, http } = setup(ALL, '');
    fixture.detectChanges();
    http.expectOne('/api/Admissions/enquiries').flush(json([]));
    await fixture.whenStable();

    expect(fixture.nativeElement.textContent).toContain('Choose a campus');
    expect(fixture.nativeElement.querySelector('a[href="/admissions/new"]')).toBeNull();
  });

  it.each([
    [AccessRight.Create, { record: true, enrol: false, close: false }],
    [AccessRight.Edit, { record: false, enrol: false, close: true }],
    [AccessRight.Approve, { record: false, enrol: true, close: false }],
    [AccessRight.View, { record: false, enrol: false, close: false }],
  ])('offers a user with only the %s right what that right allows', async (right, offered) => {
    const element = await drawn(setupWithEnquiry([right]));

    expect({
      record: element.querySelector('a[href="/admissions/new"]') !== null,
      enrol: enrolLink(element) !== null,
      close: closeButton(element) !== null,
    }).toEqual(offered);
  });

  it.each([EnquiryStatus.Enrolled, EnquiryStatus.Closed, EnquiryStatus.Rejected])('offers no decision on a %s enquiry', async (status) => {
    const element = await drawn(setupWithEnquiry(ALL, status));

    expect(enrolLink(element)).toBeNull();
    expect(closeButton(element)).toBeNull();
  });

  it('closes an enquiry from its row and reloads the list', async () => {
    const view = setupWithEnquiry();
    const element = await drawn(view);

    closeButton(element)!.click();
    const dialog = await openedDialog('app-close-enquiry-dialog');
    expect(dialog.textContent).toContain('Ali Khan');
    await pickOption(dialog, 'outcome', 'Closed: the family withdrew');
    typeInto(dialog, 'reason', 'Moved to another city');
    dialog.querySelector<HTMLButtonElement>('button[type="submit"]')!.click();
    view.http.expectOne({ method: 'PUT', url: '/api/Admissions/enquiries/e-1/status' }).flush(null, { status: 204, statusText: 'No Content' });

    await vi.waitFor(() => view.http.expectOne('/api/Admissions/enquiries').flush(json([])));
    verifyAll(view.http);
  });
});
