import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { FeeConcessionsPage } from './fee-concessions.page';
import { CONCESSION_REASON_MAX_LENGTH } from './fee-concessions.logic';
import { buttonByText } from './fee-test-helpers';

const json = (body: unknown) => new Blob([JSON.stringify(body)], { type: 'application/json' });

/** After a decision the list is read again: students, then concessions. */
const flushReload = async (http: HttpTestingController) => {
  (await waitFor(http, '/api/Students?campusId=campus-1')).flush(json([]));
  (await waitFor(http, '/api/FeeConcessions?CampusId=campus-1')).flush(json([]));
};

/** The campus list is read from a blob, so the next request follows a moment later. */
const waitFor = (http: HttpTestingController, url: string) => vi.waitFor(() => http.expectOne(url));

const concession = {
  id: 'concession-1',
  studentId: 'student-1',
  campusId: 'campus-1',
  academicYear: '2026-27',
  kind: 'Sibling',
  status: 'Pending',
  discountType: 'Percent',
  value: 10,
  validFrom: '2026-04-01T00:00:00Z',
  validTo: '2027-03-31T00:00:00Z',
  reason: 'Second child',
  proposedBy: 'admin',
  feeHeadIds: [],
  feeHeadCodes: [],
};

const tuition = { id: 'head-1', code: 'TUITION', name: 'Tuition', taxClassification: 'ZeroRated', isActive: true };

describe('FeeConcessionsPage (integration)', () => {
  let http: HttpTestingController;
  let fixture: ComponentFixture<FeeConcessionsPage>;

  beforeEach(() => {
    TestBed.configureTestingModule({
      imports: [FeeConcessionsPage],
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });
    http = TestBed.inject(HttpTestingController);
    fixture = TestBed.createComponent(FeeConcessionsPage);
  });

  afterEach(() => http.verify());

  it('shows the concessions of the only campus with the kind and status in words', async () => {
    fixture.detectChanges();
    http.expectOne('/api/FeeHeads').flush(json([tuition]));
    http.expectOne('/api/Campuses').flush(json([{ id: 'campus-1', name: 'Main campus' }]));
    (await waitFor(http, '/api/Students?campusId=campus-1')).flush(
      json([{ id: 'student-1', firstName: 'Ali', lastName: 'Khan', classApplied: 'Class 3' }]),
    );
    (await waitFor(http, '/api/FeeConcessions?CampusId=campus-1')).flush(
      json([concession, { ...concession, id: 'concession-2', feeHeadIds: ['head-1'], feeHeadCodes: ['TUITION'] }]),
    );

    const element = fixture.nativeElement as HTMLElement;
    await vi.waitFor(() => {
      fixture.detectChanges();
      expect(element.textContent).toContain('Ali Khan');
      expect(element.textContent).toContain('Sibling');
      expect(element.textContent).toContain('Pending');
      expect(element.textContent).toContain('Applicable heads');
      expect(element.textContent).toContain('All');
      expect(element.textContent).toContain('TUITION');
    });
  });

  it('sends the fee heads a concession names with the proposal, and none when left empty', async () => {
    fixture.detectChanges();
    http.expectOne('/api/FeeHeads').flush(json([tuition]));
    http.expectOne('/api/Campuses').flush(json([{ id: 'campus-1', name: 'Main campus' }]));
    (await waitFor(http, '/api/Students?campusId=campus-1')).flush(json([]));
    (await waitFor(http, '/api/FeeConcessions?CampusId=campus-1')).flush(json([]));

    const page = fixture.componentInstance;
    page.form.patchValue({
      studentId: 'student-1',
      value: 10,
      reason: 'Second child',
      academicYear: '2026-27',
      validFrom: new Date(2026, 3, 1),
      validTo: new Date(2027, 2, 31),
      feeHeadIds: ['head-1'],
    });
    page.propose();

    const post = http.expectOne((request) => request.method === 'POST' && request.url === '/api/FeeConcessions');
    expect(JSON.parse(post.request.body as string)).toEqual(expect.objectContaining({ feeHeadIds: ['head-1'], academicYear: '2026-27' }));
    post.flush(json('concession-3'));

    // The page reloads the students and the concessions of the campus after a proposal.
    (await waitFor(http, '/api/Students?campusId=campus-1')).flush(json([]));
    (await waitFor(http, '/api/FeeConcessions?CampusId=campus-1')).flush(json([]));
  });

  it('refuses an academic year longer than the server limit before any request is sent', async () => {
    fixture.detectChanges();
    http.expectOne('/api/FeeHeads').flush(json([]));
    http.expectOne('/api/Campuses').flush(json([{ id: 'campus-1', name: 'Main campus' }]));
    (await waitFor(http, '/api/Students?campusId=campus-1')).flush(json([]));
    (await waitFor(http, '/api/FeeConcessions?CampusId=campus-1')).flush(json([]));

    const page = fixture.componentInstance;
    page.form.patchValue({ studentId: 'student-1', value: 10, reason: 'Merit', academicYear: '2026-2027X' });
    expect(page.form.controls.academicYear.invalid).toBe(true);
    page.propose();

    expect(http.match((request) => request.method === 'POST').length).toBe(0);
  });

  it('filters the concessions by academic year', async () => {
    const element = await loadCampus([concession, { ...concession, id: 'concession-2', academicYear: '2025-26', reason: 'Last year' }]);
    fixture.componentInstance.yearFilter.set('2025-26');
    fixture.detectChanges();
    expect(element.textContent).toContain('Last year');
    expect(element.textContent).not.toContain('Second child');
  });

  it('refuses a reason longer than the server limit before any request is sent', async () => {
    fixture.detectChanges();
    http.expectOne('/api/FeeHeads').flush(json([]));
    http.expectOne('/api/Campuses').flush(json([{ id: 'campus-1', name: 'Main campus' }]));
    await flushReload(http);

    const page = fixture.componentInstance;
    page.form.patchValue({ studentId: 'student-1', value: 10, reason: 'X'.repeat(CONCESSION_REASON_MAX_LENGTH + 1) });
    page.propose();

    expect(page.form.controls.reason.invalid).toBe(true);
    http.expectNone((request) => request.method === 'POST');
  });

  /** Loads one campus with the given concessions and waits until the table is drawn. */
  async function loadCampus(concessions: object[]): Promise<HTMLElement> {
    fixture.detectChanges();
    http.expectOne('/api/Campuses').flush(json([{ id: 'campus-1', name: 'Main campus' }]));
    http.expectOne('/api/FeeHeads').flush(json([tuition]));
    (await waitFor(http, '/api/Students?campusId=campus-1')).flush(json([]));
    (await waitFor(http, '/api/FeeConcessions?CampusId=campus-1')).flush(json(concessions));
    const element = fixture.nativeElement as HTMLElement;
    await vi.waitFor(() => {
      fixture.detectChanges();
      expect(element.textContent).toContain('Sibling');
    });
    return element;
  }

  it('approves a pending concession only with a reason, and then reloads the list', async () => {
    const element = await loadCampus([concession]);
    fixture.componentInstance.decisionReason.setValue('Verified sibling admission');
    buttonByText(element, 'Approve')!.click();

    const decision = http.expectOne('/api/FeeConcessions/concession-1/decision');
    expect(decision.request.method).toBe('POST');
    expect(JSON.parse(decision.request.body as string)).toEqual(expect.objectContaining({ decision: 'Approve', reason: 'Verified sibling admission' }));
    decision.flush(null);
    await flushReload(http);
  });

  it('does not send an approval when the reason is empty', async () => {
    const element = await loadCampus([concession]);
    buttonByText(element, 'Approve')!.click();

    expect(fixture.componentInstance.decisionReason.invalid).toBe(true);
    http.expectNone((request) => request.method === 'POST');
  });

  it('revokes an approved concession and offers no approve or reject button', async () => {
    const element = await loadCampus([{ ...concession, status: 'Approved' }]);
    expect(buttonByText(element, 'Approve')).toBeUndefined();
    expect(buttonByText(element, 'Reject')).toBeUndefined();

    fixture.componentInstance.decisionReason.setValue('Family moved away');
    buttonByText(element, 'Revoke')!.click();

    const revoke = http.expectOne('/api/FeeConcessions/concession-1/revoke');
    expect(JSON.parse(revoke.request.body as string)).toEqual(expect.objectContaining({ reason: 'Family moved away' }));
    revoke.flush(null);
    await flushReload(http);
  });

  it('does not send a revocation for a concession that has not started', async () => {
    const element = await loadCampus([{ ...concession, status: 'Approved', validFrom: '2999-04-01T00:00:00Z', validTo: '2999-12-31T00:00:00Z' }]);
    fixture.componentInstance.decisionReason.setValue('Family moved away');
    buttonByText(element, 'Revoke')!.click();

    http.expectNone((request) => request.method === 'POST');
    await vi.waitFor(() => expect(document.body.textContent).toContain('A concession can be revoked only after its first valid day.'));
  });

  it('filters the rows by status without a request', async () => {
    const element = await loadCampus([concession, { ...concession, id: 'concession-2', status: 'Approved', reason: 'Scholarship' }]);
    fixture.componentInstance.statusFilter.set('Approved' as never);
    fixture.detectChanges();

    expect(element.textContent).toContain('Scholarship');
    expect(element.textContent).not.toContain('Second child');
  });

  it('opens the details with the sibling rank and a discount preview of the sample fee', async () => {
    const element = await loadCampus([concession]);

    buttonByText(element, 'Details')!.click();
    fixture.detectChanges();
    (await waitFor(http, '/api/FeeConcessions/siblings/student-1')).flush(json({ studentId: 'student-1', rank: 2, householdSize: 3 }));

    await vi.waitFor(() => {
      fixture.detectChanges();
      expect(element.textContent).toContain('Concession details');
      expect(element.textContent).toContain('sibling 2 of 3');
      expect(element.textContent).toContain('takes 100 off this fee');
    });

    fixture.componentInstance.sampleFee.setValue(2500);
    fixture.detectChanges();
    expect(element.textContent).toContain('takes 250 off this fee');
  });

  it('shows the admission number with the name and an approved concession past its last day as Expired', async () => {
    fixture.detectChanges();
    http.expectOne('/api/FeeHeads').flush(json([tuition]));
    http.expectOne('/api/Campuses').flush(json([{ id: 'campus-1', name: 'Main campus' }]));
    (await waitFor(http, '/api/Students?campusId=campus-1')).flush(
      json([{ id: 'student-1', firstName: 'Ali', lastName: 'Khan', classApplied: 'Class 3', admissionNumber: 'ADM-7' }]),
    );
    (await waitFor(http, '/api/FeeConcessions?CampusId=campus-1')).flush(
      json([{ ...concession, status: 'Approved', validFrom: '2020-04-01T00:00:00Z', validTo: '2021-03-31T00:00:00Z' }]),
    );

    const element = fixture.nativeElement as HTMLElement;
    await vi.waitFor(() => {
      fixture.detectChanges();
      expect(element.textContent).toContain('Ali Khan (ADM-7)');
      expect(element.querySelector('.fee-concessions__status--expired')?.textContent).toContain('Expired');
    });

    fixture.componentInstance.statusFilter.set('Expired');
    fixture.detectChanges();
    expect(element.textContent).toContain('Ali Khan (ADM-7)');
  });
});
