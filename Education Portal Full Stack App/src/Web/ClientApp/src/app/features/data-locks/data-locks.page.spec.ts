import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting, TestRequest } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { DataLockGroup } from '../../web-api-client';
import { toDateKey } from './data-locks.logic';
import { DataLocksPage } from './data-locks.page';

const json = (body: unknown) => new Blob([JSON.stringify(body)], { type: 'application/json' });
const campuses = [{ id: 'campus-1', name: 'North' }];
const LOCKS_URL = '/api/DataLocks?campusId=campus-1';
const HISTORY_URL = '/api/DataLocks/history?campusId=campus-1';

/** Eighteen sections; the first one has the given cutoff, and it is unlocked when asked and changed by `updatedBy`. */
function sections(cutoff: string | null, unlocked = false, updatedBy: string | null = null) {
  const names = [
    'AdmissionsEnquiries', 'AdmissionsDecisions', 'StudentsJoining', 'StudentsProfile', 'StudentsEnrolments', 'StudentsWithdrawals',
    'AttendanceStudentDaily', 'AttendanceStudentLeaves', 'ExamsMarkSheets', 'ExamsPublishing', 'ExamsPromotions', 'FeesBilling',
    'FeesConcessions', 'FeesCollection', 'AccountingVouchers', 'AccountingReconciliation', 'HrStaffAttendanceAndLeaves', 'HrPayrollRuns',
    'LibraryCirculation', 'InventoryCustody',
  ];
  return names.map((section, index) => ({
    section,
    cutoffDate: index === 0 && cutoff ? `${cutoff}T00:00:00Z` : null,
    isUnlocked: index === 0 && unlocked,
    unlockedUntil: index === 0 && unlocked ? '2099-01-01T00:00:00Z' : null,
    unlockReason: index === 0 && unlocked ? 'Wrong invoice amount' : null,
    lastUpdatedBy: index === 0 ? updatedBy : null,
    lastUpdatedAt: index === 0 && updatedBy ? '2026-01-10T08:00:00Z' : null,
  }));
}

/** The request body as the server receives it (the generated client sends JSON text). */
function bodyOf(request: TestRequest): Record<string, unknown> {
  const body = request.request.body;
  return typeof body === 'string' ? (JSON.parse(body) as Record<string, unknown>) : (body as Record<string, unknown>);
}

/** Answers the lock list and the history the page asks for after a change, once the page has sent them. */
async function answerReload(http: HttpTestingController, cutoff: string | null, unlocked = false, updatedBy: string | null = null) {
  (await waitForRequests(http, LOCKS_URL)).forEach((r) => r.flush(json(sections(cutoff, unlocked, updatedBy))));
  (await waitForRequests(http, HISTORY_URL)).forEach((r) => r.flush(json([])));
}

/** Takes the open requests to a URL once the page has sent them (the matched requests leave the backend). */
async function waitForRequests(http: HttpTestingController, url: string): Promise<TestRequest[]> {
  let found: TestRequest[] = [];
  await vi.waitFor(() => {
    found = http.match((r) => r.urlWithParams === url);
    expect(found.length).toBeGreaterThan(0);
  });
  return found;
}

/** Renders the page with one campus chosen, its locks and history loaded. */
async function render(cutoff: string | null = '2026-01-10', unlocked = false, updatedBy: string | null = null) {
  TestBed.configureTestingModule({
    imports: [DataLocksPage],
    providers: [provideHttpClient(), provideHttpClientTesting()],
  });
  const http = TestBed.inject(HttpTestingController);
  const fixture = TestBed.createComponent(DataLocksPage);
  fixture.detectChanges();
  http.expectOne('/api/Campuses').flush(json(campuses));
  const page = fixture.componentInstance;
  // The page chooses the only campus itself, then loads its locks and history.
  await vi.waitFor(() => expect(page.campusId()).toBe('campus-1'));
  await answerReload(http, cutoff, unlocked, updatedBy);
  const element = fixture.nativeElement as HTMLElement;
  await vi.waitFor(() => {
    fixture.detectChanges();
    expect(element.textContent).toContain('Admissions: enquiries and follow-ups');
  });
  return { fixture, http, element, page };
}

const yesterday = toDateKey(new Date(Date.now() - 24 * 60 * 60 * 1000));
const tomorrow = toDateKey(new Date(Date.now() + 24 * 60 * 60 * 1000));

describe('DataLocksPage', () => {
  beforeEach(() => TestBed.resetTestingModule());
  afterEach(() => TestBed.inject(HttpTestingController).verify());

  it('locks every section of a module group to one date with the group form', async () => {
    const { fixture, http, page } = await render('2026-01-10');

    page.groupForm.patchValue({ group: DataLockGroup.Fees, cutoffDate: yesterday, reason: '' });
    fixture.detectChanges();
    page.lockGroup();
    const request = http.expectOne((r) => r.url === '/api/DataLocks/cutoff/group');
    expect(request.request.method).toBe('PUT');
    expect(bodyOf(request)).toMatchObject({ campusId: 'campus-1', group: 'Fees', cutoffDate: yesterday });
    request.flush(json(3));
    await answerReload(http, yesterday);
    await vi.waitFor(() => expect(page.groupForm.getRawValue().group).toBe(''));
  });

  it('shows the campus and who last changed each section, and when', async () => {
    const { element } = await render('2026-01-10', false, 'user-42');

    expect(element.textContent).toContain('Last updated by');
    expect(element.textContent).toContain('Last updated at');
    expect(element.textContent).toContain('user-42');
    expect(element.textContent).toContain('North');
  });

  it('filters the list by module group and by state, and shows when a temporary unlock ends', async () => {
    const { fixture, page, element } = await render('2026-01-10', true);
    const controls = page as unknown as { groupFilter: { set(v: string | null): void }; stateFilter: { set(v: string): void } };

    controls.groupFilter.set('Admissions');
    fixture.detectChanges();
    expect(element.textContent).toContain('Admissions: enquiries and follow-ups');
    expect(element.textContent).not.toContain('Fees: schedules and invoices');

    controls.groupFilter.set(null);
    controls.stateFilter.set('open');
    fixture.detectChanges();
    expect(element.textContent).toContain('Temp unlocked until');
    expect(element.textContent).not.toContain('Students: admission and joining date');
  });

  it('lists every section of the campus with its cutoff and open state', async () => {
    const { element } = await render('2026-01-10', true);
    expect(element.textContent).toContain('Admissions: enquiries and follow-ups');
    expect(element.textContent).toContain('2026-01-10');
    expect(element.textContent).toContain('Open for a time');
    expect(element.textContent).toContain('Close again');
  });

  it('asks for a campus first and sends no request for the lock list when there are several', async () => {
    TestBed.configureTestingModule({ imports: [DataLocksPage], providers: [provideHttpClient(), provideHttpClientTesting()] });
    const http = TestBed.inject(HttpTestingController);
    const fixture = TestBed.createComponent(DataLocksPage);
    fixture.detectChanges();
    http.expectOne('/api/Campuses').flush(json([...campuses, { id: 'campus-2', name: 'South' }]));
    await vi.waitFor(() => fixture.detectChanges());
    http.expectNone((r) => r.url === '/api/DataLocks');
    expect((fixture.nativeElement as HTMLElement).textContent).toContain('Choose a campus');
  });

  it('refuses a cutoff date in the future and sends nothing', async () => {
    const { page, http } = await render();
    page.startCutoff(page.rows()[1]);
    page.cutoffForm.patchValue({ cutoffDate: tomorrow });
    page.saveCutoff();
    expect(page.cutoffForm.controls.cutoffDate.hasError('future')).toBe(true);
    http.expectNone((r) => r.url === '/api/DataLocks/cutoff');
  });

  it('needs a reason to move a cutoff backward, and sends it when given', async () => {
    const { page, http } = await render('2026-01-10');
    page.startCutoff(page.rows()[0]);
    page.cutoffForm.patchValue({ cutoffDate: '2025-12-01', reason: '  ' });
    page.saveCutoff();
    expect(page.cutoffForm.controls.reason.hasError('required')).toBe(true);
    http.expectNone((r) => r.url === '/api/DataLocks/cutoff');

    page.cutoffForm.patchValue({ reason: 'Parent appeal on a closed term' });
    page.saveCutoff();
    const request = http.expectOne((r) => r.url === '/api/DataLocks/cutoff' && r.method === 'PUT');
    expect(bodyOf(request)).toMatchObject({ campusId: 'campus-1', section: 'AdmissionsEnquiries', reason: 'Parent appeal on a closed term' });
    request.flush(null);
    await answerReload(http, '2025-12-01');
  });

  it('saves a forward cutoff without a reason', async () => {
    const { page, http } = await render(null);
    page.startCutoff(page.rows()[0]);
    page.cutoffForm.patchValue({ cutoffDate: yesterday });
    page.saveCutoff();
    const request = http.expectOne((r) => r.url === '/api/DataLocks/cutoff' && r.method === 'PUT');
    expect(bodyOf(request)).toMatchObject({ campusId: 'campus-1', section: 'AdmissionsEnquiries' });
    expect(bodyOf(request).reason).toBeUndefined();
    request.flush(null);
    await answerReload(http, yesterday);
  });

  it('refuses an unlock without a reason or outside 1 to 72 hours', async () => {
    const { page, http } = await render();
    page.startUnlock(page.rows()[0]);
    page.unlockForm.patchValue({ reason: '', hours: 24 });
    page.saveUnlock();
    expect(page.unlockForm.controls.reason.hasError('required')).toBe(true);

    page.unlockForm.patchValue({ reason: 'Correction', hours: 73 });
    page.saveUnlock();
    expect(page.unlockForm.controls.hours.hasError('max')).toBe(true);
    http.expectNone((r) => r.url === '/api/DataLocks/unlock');
  });

  it('opens a section for 24 hours by default and sends the reason', async () => {
    const { page, http } = await render();
    page.startUnlock(page.rows()[0]);
    page.unlockForm.patchValue({ reason: 'Wrong invoice amount' });
    page.saveUnlock();
    const request = http.expectOne((r) => r.url === '/api/DataLocks/unlock' && r.method === 'POST');
    expect(bodyOf(request)).toMatchObject({ campusId: 'campus-1', section: 'AdmissionsEnquiries', reason: 'Wrong invoice amount', durationHours: 24 });
    request.flush(json('2099-01-01T00:00:00Z'));
    await answerReload(http, '2026-01-10', true);
  });
});
