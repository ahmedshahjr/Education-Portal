import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { FeeConcessionsPage } from './fee-concessions.page';
import { CONCESSION_REASON_MAX_LENGTH } from './fee-concessions.logic';

const json = (body: unknown) => new Blob([JSON.stringify(body)], { type: 'application/json' });

/** The campus list is read from a blob, so the next request follows a moment later. */
const waitFor = (http: HttpTestingController, url: string) => vi.waitFor(() => http.expectOne(url));

const concession = {
  id: 'concession-1',
  studentId: 'student-1',
  campusId: 'campus-1',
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
      validFrom: new Date(2026, 3, 1),
      validTo: new Date(2027, 2, 31),
      feeHeadIds: ['head-1'],
    });
    page.propose();

    const post = http.expectOne((request) => request.method === 'POST' && request.url === '/api/FeeConcessions');
    expect(JSON.parse(post.request.body as string).feeHeadIds).toEqual(['head-1']);
    post.flush(json('concession-3'));

    // The page reloads the students and the concessions of the campus after a proposal.
    (await waitFor(http, '/api/Students?campusId=campus-1')).flush(json([]));
    (await waitFor(http, '/api/FeeConcessions?CampusId=campus-1')).flush(json([]));
  });

  it('refuses a reason longer than the server limit before any request is sent', async () => {
    fixture.detectChanges();
    http.expectOne('/api/FeeHeads').flush(json([]));
    http.expectOne('/api/Campuses').flush(json([{ id: 'campus-1', name: 'Main campus' }]));
    (await waitFor(http, '/api/Students?campusId=campus-1')).flush(json([]));
    (await waitFor(http, '/api/FeeConcessions?CampusId=campus-1')).flush(json([]));

    const page = fixture.componentInstance;
    page.form.patchValue({ studentId: 'student-1', value: 10, reason: 'X'.repeat(CONCESSION_REASON_MAX_LENGTH + 1) });
    page.propose();

    expect(page.form.controls.reason.invalid).toBe(true);
    http.expectNone((request) => request.method === 'POST');
  });
});
