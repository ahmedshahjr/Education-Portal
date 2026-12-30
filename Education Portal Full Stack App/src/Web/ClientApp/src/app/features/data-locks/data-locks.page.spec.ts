import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting, TestRequest } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { openedDialog, provideRights } from '../../shared/testing/form-test-helpers';
import { buttonWithText, json } from '../../shared/testing/http-test-helpers';
import { typeInto } from '../../shared/testing/render-dialog';
import { AccessRight } from '../../web-api-client';
import { DataLocksPage } from './data-locks.page';
import { filterColumn } from '../../shared/testing/column-filter';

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
async function render(cutoff: string | null = '2026-01-10', unlocked = false, updatedBy: string | null = null, rights: readonly AccessRight[] = Object.values(AccessRight)) {
  TestBed.configureTestingModule({
    imports: [DataLocksPage],
    providers: [provideHttpClient(), provideHttpClientTesting(), provideRights(...rights)],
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

describe('DataLocksPage', () => {
  beforeEach(() => TestBed.resetTestingModule());
  afterEach(() => TestBed.inject(HttpTestingController).verify());

  it('shows the campus and who last changed each section, and when', async () => {
    const { element } = await render('2026-01-10', false, 'user-42');

    expect(element.textContent).toContain('Last updated by');
    expect(element.textContent).toContain('Last updated at');
    expect(element.textContent).toContain('user-42');
    expect(element.textContent).toContain('North');
  });

  it('filters the list by module group and by state, and shows when a temporary unlock ends', async () => {
    const { fixture, element } = await render('2026-01-10', true);

    await filterColumn(fixture, 'Module group', 'Admissions');
    expect(element.textContent).toContain('Admissions: enquiries and follow-ups');
    expect(element.textContent).not.toContain('Fees: schedules and invoices');

    await filterColumn(fixture, 'Module group');
    await filterColumn(fixture, 'Status', 'Temp unlocked');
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

  /** Presses a row or list button, fills the dialog it opens and saves. */
  async function fillAndSave(element: HTMLElement, button: string, selector: string, reason: string) {
    buttonWithText(element, button).click();
    const dialog = await openedDialog(selector);
    typeInto(dialog, 'reason', reason);
    dialog.querySelector<HTMLButtonElement>('button[type="submit"]')!.click();
  }

  it('saves the cutoff of the row it was opened from, then reads the locks again', async () => {
    const { http, element } = await render('2026-01-10');

    await fillAndSave(element, 'Set cutoff', 'app-data-lock-cutoff-dialog', 'Term closed');

    const request = http.expectOne({ method: 'PUT', url: '/api/DataLocks/cutoff' });
    expect(bodyOf(request)).toEqual({ campusId: 'campus-1', section: 'AdmissionsEnquiries', cutoffDate: '2026-01-10', reason: 'Term closed' });
    request.flush(null);
    await answerReload(http, '2026-01-10');
  });

  it('opens the section of the row for a time, then reads the locks again', async () => {
    const { http, element } = await render();

    await fillAndSave(element, 'Open for a time', 'app-data-lock-unlock-dialog', 'Wrong invoice amount');

    const request = http.expectOne({ method: 'POST', url: '/api/DataLocks/unlock' });
    expect(bodyOf(request)).toEqual({ campusId: 'campus-1', section: 'AdmissionsEnquiries', reason: 'Wrong invoice amount', durationHours: 24 });
    request.flush(json('2099-01-01T00:00:00Z'));
    await answerReload(http, '2026-01-10', true);
  });

  it('opens the group form without a section', async () => {
    const { element } = await render();
    buttonWithText(element, 'Lock group').click();

    expect((await openedDialog('app-data-lock-cutoff-dialog')).textContent).toContain('Module group');
  });

  it('closes an open section again, and says so when the server refuses', async () => {
    const { http, element } = await render('2026-01-10', true);
    buttonWithText(element, 'Close again').click();

    http.expectOne({ method: 'POST', url: '/api/DataLocks/relock' }).flush(json({ status: 403 }), { status: 403, statusText: 'Forbidden' });

    await vi.waitFor(() => expect(document.body.textContent).toContain('You do not have permission to do this.'));
  });

  it.each([
    ['only View', [AccessRight.View], []],
    ['Edit', [AccessRight.View, AccessRight.Edit], ['Lock group', 'Set cutoff']],
    ['Approve', [AccessRight.View, AccessRight.Approve], ['Open for a time', 'Close again']],
  ])('offers a user with %s what the server allows them', async (_, rights, offered) => {
    const { element } = await render('2026-01-10', true, null, rights);
    const buttons = new Set([...element.querySelectorAll('button')].map((button) => button.textContent!.trim()));

    expect(['Lock group', 'Set cutoff', 'Open for a time', 'Close again'].filter((text) => buttons.has(text))).toEqual(offered);
  });
});
