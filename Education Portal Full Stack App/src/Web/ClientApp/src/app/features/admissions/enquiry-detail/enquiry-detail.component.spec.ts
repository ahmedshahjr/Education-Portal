import { HttpRequest, provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { RightsService } from '../../../core/rights/rights.service';
import { answerYes, closeDialogs } from '../../../shared/testing/confirm-question';
import { buttonWithText, openTab } from '../../../shared/testing/http-test-helpers';
import { openedDialog, pickOption, typeInto } from '../../../shared/testing/render-dialog';
import { AccessRight, API_BASE_URL, AssessmentKind, AssessmentStatus, EnquiryChannel, EnquiryStatus, FollowUpKind } from '../../../web-api-client';
import { EnquiryDetailComponent } from './enquiry-detail.component';

const json = (body: unknown) => new Blob([JSON.stringify(body)], { type: 'application/json' });

const ENQUIRY = '/api/Admissions/enquiries/e-1';

const enquiry = {
  id: 'e-1',
  code: 'ENQ-2026-0001',
  campusId: 'campus-1',
  level: undefined,
  channel: EnquiryChannel.Phone,
  status: EnquiryStatus.Contacted,
  childName: 'Ali Khan',
  parentName: 'Sara Khan',
  phone: '+923001234567',
  email: undefined,
  message: undefined,
  submittedAt: '2026-12-16T10:00:00Z',
  contactedAt: undefined,
  closedAt: undefined,
  assignedOfficerId: undefined,
  nextFollowUpAt: undefined,
};

const followUp = { kind: FollowUpKind.Call, note: 'Asked about the fee plan', occurredAt: '2026-12-20T09:00:00Z' };
const assessment = {
  id: 'a-1',
  kind: AssessmentKind.Test,
  status: AssessmentStatus.Scheduled,
  scheduledAt: '2026-12-28T09:00:00Z',
  maxMarks: 50,
  score: undefined,
  interviewerRemarks: undefined,
};

/** The client reads each response asynchronously, so the spec waits for the request to be made before it answers it. */
const answer = async (http: HttpTestingController, match: (r: HttpRequest<unknown>) => boolean, body: unknown = []) => {
  const request = await vi.waitFor(() => http.expectOne(match));
  request.flush(body instanceof Blob ? body : json(body));
};

const setup = async (status: EnquiryStatus = EnquiryStatus.Contacted, rights: readonly AccessRight[] = [AccessRight.Create, AccessRight.Edit]) => {
  TestBed.configureTestingModule({
    imports: [EnquiryDetailComponent],
    providers: [
      provideHttpClient(),
      provideHttpClientTesting(),
      { provide: API_BASE_URL, useValue: '' },
      { provide: RightsService, useValue: { can: (_module: unknown, right: AccessRight, campusId: string) => campusId === 'campus-1' && rights.includes(right) } },
    ],
  });
  const fixture: ComponentFixture<EnquiryDetailComponent> = TestBed.createComponent(EnquiryDetailComponent);
  fixture.componentRef.setInput('enquiry', { ...enquiry, status });
  const http = TestBed.inject(HttpTestingController);
  fixture.detectChanges();

  await answer(http, (r) => r.method === 'GET' && r.url === `${ENQUIRY}/follow-ups`, [followUp]);
  await answer(http, (r) => r.method === 'GET' && r.url === `${ENQUIRY}/visits`, []);
  await answer(http, (r) => r.method === 'GET' && r.url === `${ENQUIRY}/assessments`, [assessment]);
  await answer(http, (r) => r.method === 'GET' && r.url.startsWith('/api/Admissions/officers'), [{ id: 'staff-1', name: 'Hina Ali' }]);
  // The Overview tab opens first, so the follow-ups are read from their own tab.
  const followUpsTab = Array.from<HTMLElement>(fixture.nativeElement.querySelectorAll('[role="tab"]')).find((t) => t.textContent?.includes('Follow-ups'));
  followUpsTab?.click();
  await vi.waitFor(() => {
    fixture.detectChanges();
    expect(fixture.nativeElement.textContent).toContain('Asked about the fee plan');
  });
  return { fixture, http, element: fixture.nativeElement as HTMLElement };
};

const save = (dialog: HTMLElement) => dialog.querySelector<HTMLButtonElement>('button[type="submit"]')!.click();

afterEach(closeDialogs);

describe('EnquiryDetailComponent', () => {
  it('shows the follow-ups of the enquiry and the assessments it loads', async () => {
    const { fixture, element } = await setup();
    const component = fixture.componentInstance as unknown as { assessments: () => unknown[] };

    expect(element.textContent).toContain('Enquiry ENQ-2026-0001');
    expect(component.assessments()).toHaveLength(1);
  });

  it('adds a follow-up and then reloads the timeline', async () => {
    const { http, element } = await setup();

    buttonWithText(element, 'Add follow-up')!.click();
    const dialog = await openedDialog('app-enquiry-follow-up-dialog');
    typeInto(dialog, 'note', 'Sent the prospectus');
    save(dialog);
    http.expectOne((r) => r.method === 'POST' && r.url === `${ENQUIRY}/follow-ups`).flush(null);

    await answer(http, (r) => r.method === 'GET' && r.url === `${ENQUIRY}/follow-ups`, [followUp]);
  });

  it('saves the staff member the enquiry is given to, and tells the page to reload', async () => {
    const { fixture, http, element } = await setup();
    const changed = vi.fn();
    fixture.componentInstance.changed.subscribe(changed);
    await openTab(fixture, 'Overview');

    buttonWithText(element, 'Assign an officer')!.click();
    const dialog = await openedDialog('app-enquiry-officer-dialog');
    await pickOption(dialog, 'officerId', 'Hina Ali');
    save(dialog);
    http.expectOne((r) => r.method === 'PUT' && r.url === `${ENQUIRY}/officer`).flush(null);

    await vi.waitFor(() => expect(changed).toHaveBeenCalledOnce());
  });

  it('requests a visit and then reloads the visits', async () => {
    const { fixture, http, element } = await setup();
    await openTab(fixture, 'Campus visits');

    buttonWithText(element, 'Request visit')!.click();
    const dialog = await openedDialog('app-enquiry-visit-dialog');
    typeInto(dialog, 'scheduledAt', '2027-01-05T10:00');
    save(dialog);
    http.expectOne((r) => r.method === 'POST' && r.url === `${ENQUIRY}/visits`).flush(null);

    await answer(http, (r) => r.method === 'GET' && r.url === `${ENQUIRY}/visits`);
  });

  it('schedules an assessment, and records the result of one that waits for it', async () => {
    const { fixture, http, element } = await setup();
    await openTab(fixture, 'Assessment');

    buttonWithText(element, 'Schedule assessment')!.click();
    const schedule = await openedDialog('app-enquiry-assessment-dialog');
    typeInto(schedule, 'scheduledAt', '2027-01-05T10:00');
    save(schedule);
    http.expectOne((r) => r.method === 'POST' && r.url === `${ENQUIRY}/assessments`).flush(null);
    await answer(http, (r) => r.method === 'GET' && r.url === `${ENQUIRY}/assessments`, [assessment]);

    buttonWithText(element, 'Record result')!.click();
    const result = await openedDialog('app-enquiry-result-dialog');
    typeInto(result, 'score', '40');
    save(result);
    http.expectOne((r) => r.method === 'POST' && r.url === '/api/Admissions/assessments/a-1/result').flush(null);
    await answer(http, (r) => r.method === 'GET' && r.url === `${ENQUIRY}/assessments`, [{ ...assessment, status: AssessmentStatus.Completed, score: 40 }]);

    await vi.waitFor(() => {
      fixture.detectChanges();
      expect(element.textContent).toContain('40 / 50');
    });
    expect(buttonWithText(element, 'Record result')).toBeUndefined();
  });

  it.each([
    [AccessRight.Edit, ['Add follow-up'], ['Record result']],
    [AccessRight.Create, [], ['Schedule assessment']],
    [AccessRight.View, [], []],
  ])('offers a user with only the %s right what that right allows', async (right, followUps, assessments) => {
    const { fixture, element } = await setup(EnquiryStatus.Contacted, [right]);
    const offered = () => ['Add follow-up', 'Schedule assessment', 'Record result'].filter((text) => buttonWithText(element, text));
    expect(offered()).toEqual(followUps);

    await openTab(fixture, 'Assessment');

    expect(offered()).toEqual(expect.arrayContaining(assessments));
    expect(offered().filter((text) => text !== 'Add follow-up')).toEqual(assessments);
  });

  it('offers only the steps ahead and moves the enquiry on', async () => {
    const { fixture, http, element } = await setup();
    const overview = Array.from<HTMLElement>(element.querySelectorAll('[role="tab"]')).find((t) => t.textContent?.includes('Overview'));
    overview?.click();
    let applied: HTMLButtonElement | undefined;
    await vi.waitFor(() => {
      fixture.detectChanges();
      applied = Array.from(element.querySelectorAll('button')).find((b) => b.textContent?.trim() === 'Mark as applied');
      expect(applied).toBeDefined();
    });
    expect(element.textContent).not.toContain('Mark as contacted');

    applied?.click();
    // An enquiry only moves forward, so the page asks first.
    expect(http.match((r) => r.method === 'PUT')).toHaveLength(0);
    await answerYes('Ali Khan');

    const put = await vi.waitFor(() => http.expectOne((r) => r.method === 'PUT' && r.url === `${ENQUIRY}/status`));
    expect(JSON.parse(put.request.body as string)).toMatchObject({ enquiryId: 'e-1', status: EnquiryStatus.Applied });
  });

  it.each([EnquiryStatus.Closed, EnquiryStatus.Rejected, EnquiryStatus.Enrolled])(
    'offers nothing to add to a %s enquiry',
    async (status) => {
      const { element } = await setup(status);

      expect(element.textContent).toContain('nothing more can be added');
      expect(element.textContent).not.toContain('Add follow-up');
      expect([...element.querySelectorAll('mat-tab-body button')]).toEqual([]);
    },
  );

  it('offers the test step after applied', async () => {
    const { fixture, element } = await setup(EnquiryStatus.Applied);
    Array.from<HTMLElement>(element.querySelectorAll('[role="tab"]')).find((t) => t.textContent?.includes('Overview'))?.click();

    await vi.waitFor(() => {
      fixture.detectChanges();
      expect(element.textContent).toContain('Mark test as scheduled');
    });
  });
});
