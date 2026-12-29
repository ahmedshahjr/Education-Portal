import { HttpRequest, provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { describe, expect, it, vi } from 'vitest';
import { API_BASE_URL, AssessmentKind, AssessmentStatus, EnquiryChannel, EnquiryStatus, FollowUpKind } from '../../../web-api-client';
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

const setup = async (status: EnquiryStatus = EnquiryStatus.Contacted) => {
  TestBed.configureTestingModule({
    imports: [EnquiryDetailComponent],
    providers: [provideHttpClient(), provideHttpClientTesting(), { provide: API_BASE_URL, useValue: '' }],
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

describe('EnquiryDetailComponent', () => {
  it('shows the follow-ups of the enquiry and the assessments it loads', async () => {
    const { fixture, element } = await setup();
    const component = fixture.componentInstance as unknown as { assessments: () => unknown[] };

    expect(element.textContent).toContain('Enquiry ENQ-2026-0001');
    expect(component.assessments()).toHaveLength(1);
  });

  it('adds a follow-up and then reloads the timeline', async () => {
    const { fixture, http } = await setup();
    const component = fixture.componentInstance as unknown as {
      followUpForm: { setValue: (v: { kind: FollowUpKind; note: string; scheduledFor: string }) => void };
      addFollowUp: () => void;
    };
    component.followUpForm.setValue({ kind: FollowUpKind.Email, note: 'Sent the prospectus', scheduledFor: '2027-01-05T10:00' });
    component.addFollowUp();

    const post = http.expectOne((r) => r.method === 'POST' && r.url === `${ENQUIRY}/follow-ups`);
    expect(JSON.parse(post.request.body as string)).toMatchObject({
      kind: FollowUpKind.Email,
      note: 'Sent the prospectus',
      scheduledFor: new Date('2027-01-05T10:00').toISOString(),
    });
    post.flush(null);

    await answer(http, (r) => r.method === 'GET' && r.url === `${ENQUIRY}/follow-ups`, [followUp]);
  });

  it('saves the staff member the enquiry is given to, and tells the page to reload', async () => {
    const { fixture, http } = await setup();
    const changed = vi.fn();
    fixture.componentInstance.changed.subscribe(changed);
    const component = fixture.componentInstance as unknown as {
      officerForm: { setValue: (v: { officerId: string }) => void };
      assignOfficer: () => void;
    };
    component.officerForm.setValue({ officerId: 'staff-1' });
    component.assignOfficer();

    const post = http.expectOne((r) => r.method === 'PUT' && r.url === `${ENQUIRY}/officer`);
    expect(JSON.parse(post.request.body as string)).toMatchObject({ enquiryId: 'e-1', officerId: 'staff-1' });
    post.flush(null);
    await vi.waitFor(() => expect(changed).toHaveBeenCalledOnce());
  });

  it('refuses a score above the maximum marks without sending it', async () => {
    const { fixture, http } = await setup();
    const component = fixture.componentInstance as unknown as {
      resultForm: { setValue: (v: { assessmentId: string; score: number; remarks: string }) => void };
      recordResult: () => void;
      errors: () => readonly string[];
    };
    component.resultForm.setValue({ assessmentId: 'a-1', score: 60, remarks: '' });
    component.recordResult();

    expect(component.errors()).toHaveLength(1);
    expect(http.match((r) => r.method === 'POST')).toHaveLength(0);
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

    const put = http.expectOne((r) => r.method === 'PUT' && r.url === `${ENQUIRY}/status`);
    expect(JSON.parse(put.request.body as string)).toMatchObject({ enquiryId: 'e-1', status: EnquiryStatus.Applied });
  });

  it.each([EnquiryStatus.Closed, EnquiryStatus.Rejected, EnquiryStatus.Enrolled])(
    'offers no form to add to a %s enquiry',
    async (status) => {
      const { element } = await setup(status);

      expect(element.textContent).toContain('nothing more can be added');
      expect(element.textContent).not.toContain('Add follow-up');
      expect(element.querySelector('form')).toBeNull();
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
