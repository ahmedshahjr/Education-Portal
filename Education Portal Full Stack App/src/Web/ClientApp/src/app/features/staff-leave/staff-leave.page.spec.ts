import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { buttonWithText, expectRequestEventually, settle } from '../../shared/testing/http-test-helpers';
import { afterEach, describe, expect, it } from 'vitest';
import { RightsService } from '../../core/rights/rights.service';
import { API_BASE_URL } from '../../web-api-client';
import { StaffLeavePage } from './staff-leave.page';
import { answerWhenRequested } from '../../shared/testing/hr-page-test-helpers';
import { closeDialogs } from '../../shared/testing/confirm-question';
import { openedDialog, pickOption, typeInto } from '../../shared/testing/render-dialog';
import { filterColumn } from '../../shared/testing/column-filter';

const json = (body: unknown) => new Blob([JSON.stringify(body)], { type: 'application/json' });
const CAMPUS = 'campus-1';
const STAFF = 'staff-1';

const leave = {
  id: 'leave-1',
  staffId: STAFF,
  staffName: 'Ali Khan',
  campusId: CAMPUS,
  type: 'Sick',
  startDate: '2026-12-21',
  endDate: '2026-12-22',
  billableDays: 2,
  reason: 'Fever',
  status: 'Pending',
  decisionRemarks: null,
};

function rights(...grants: string[]) {
  return {
    modules: [{ module: 'HrPayroll', rights: grants.map((right) => ({ right, allCampuses: true, campusIds: [] })) }],
    isParent: false,
  };
}

async function render(grants: string[], rows: unknown[] = [leave]) {
  TestBed.configureTestingModule({
    providers: [provideHttpClient(), provideHttpClientTesting(), { provide: API_BASE_URL, useValue: '' }],
  });
  TestBed.inject(RightsService).load().subscribe();
  const http = TestBed.inject(HttpTestingController);
  http.expectOne('/api/Users/me/rights').flush(json(rights(...grants)));
  const fixture = TestBed.createComponent(StaffLeavePage);
  fixture.detectChanges();
  await answerWhenRequested(http, (r) => r.url === '/api/Campuses', json([{ id: CAMPUS, name: 'Main campus' }]));
  await answerWhenRequested(http, (r) => r.url.startsWith('/api/UserDetails'), json([{ id: STAFF, firstName: 'Ali', lastName: 'Khan' }]));
  await answerWhenRequested(http, (r) => r.url.startsWith('/api/Leave'), json(rows));
  await settle(fixture);
  return { fixture, http };
}

afterEach(closeDialogs);

describe('StaffLeavePage (integration)', () => {
  it('shows the leave applications of the campus with their days and status', async () => {
    const { fixture, http } = await render(['View']);

    const text = fixture.nativeElement.textContent as string;
    expect(text).toContain('Ali Khan');
    expect(text).toContain('Fever');
    expect(text).toContain('Pending');
    http.verify();
  });

  it('offers no application and no decision column from a user with View only', async () => {
    const { fixture, http } = await render(['View']);

    expect(fixture.nativeElement.textContent).not.toContain('Apply for leave');
    const buttons = Array.from(fixture.nativeElement.querySelectorAll('td button') as NodeListOf<HTMLButtonElement>).map((b) => b.textContent?.trim());
    expect(buttons).toEqual(['Details']);
    http.verify();
  });

  it('shows approve and reject only for a pending application to a user with Approve', async () => {
    const { fixture, http } = await render(['View', 'Approve'], [leave, { ...leave, id: 'leave-2', status: 'Approved' }]);

    const buttons = Array.from(fixture.nativeElement.querySelectorAll('td button') as NodeListOf<HTMLButtonElement>).map((b) => b.textContent?.trim());
    expect(buttons.filter((text) => text === 'Approve' || text === 'Reject')).toEqual(['Approve', 'Reject']);
    http.verify();
  });

  it('filters the loaded leave by status and type from the column headers, and asks the server only for other dates', async () => {
    const annual = { ...leave, id: 'leave-2', staffName: 'Sara Malik', type: 'Annual', status: 'Approved' };
    const { fixture, http } = await render(['View'], [leave, annual]);
    const rows = () => [...(fixture.nativeElement as HTMLElement).querySelectorAll('tbody tr')].map((row) => row.textContent ?? '');

    await filterColumn(fixture, 'Status', 'Approved');
    expect(rows()).toHaveLength(1);
    expect(rows()[0]).toContain('Sara Malik');
    await filterColumn(fixture, 'Type', 'Sick');
    expect(rows()).toHaveLength(0);
    http.verify();

    fixture.componentInstance['filters'].patchValue({ from: '2026-12-01' });
    const byDate = http.expectOne((r) => r.url.split('?')[0] === '/api/Leave');
    expect(byDate.request.urlWithParams).toContain('2026-12-01');
    byDate.flush(json([]));
    http.verify();
  });

  it('opens the detail of a leave with its day breakdown, and cancels an approved leave from there', async () => {
    const approved = { ...leave, id: 'leave-2', status: 'Approved', decisionRemarks: 'Covered.', track: undefined, unpaidDays: 0 } as never;
    const { fixture, http } = await render(['View', 'Approve'], [approved]);

    fixture.componentInstance['openDetail'](approved);
    const detail = await expectRequestEventually(http, (r) => r.url === '/api/Leave/leave-2');
    detail.flush(json({ leave: approved, calendarDays: 2, weekendDays: 0, holidayDays: 0, sandwichedDays: 0, cancellationReason: null, remainingDays: 6 }));
    await settle(fixture);
    expect(fixture.nativeElement.textContent).toContain('Calendar days');
    expect(fixture.nativeElement.textContent).toContain('Unpaid days');
    expect(fixture.nativeElement.textContent).toContain('Decided by');
    expect(fixture.nativeElement.textContent).toContain('Paid days left this year');
    expect(Array.from(fixture.nativeElement.querySelectorAll('.mm-data-table th') as NodeListOf<HTMLElement>, (th) => th.textContent?.trim())).toContain('Campus');

    buttonWithText(fixture.nativeElement, 'Cancel leave')!.click();
    const dialog = await openedDialog('app-staff-leave-answer-dialog');
    typeInto(dialog, 'text', 'Returned early.');
    dialog.querySelector<HTMLButtonElement>('button[type="submit"]')!.click();
    const cancel = http.expectOne({ method: 'POST', url: '/api/Leave/leave-2/cancel' });
    expect(JSON.parse(cancel.request.body as string)).toMatchObject({ leaveId: 'leave-2', reason: 'Returned early.' });
    cancel.flush(null);
    await settle(fixture);
    http.match((r) => r.url.startsWith('/api/Leave')).forEach((request) => request.flush(json([])));
    http.verify();
  });

  it('opens the application dialog for the campus and reloads the list after it is saved', async () => {
    const { fixture, http } = await render(['View', 'Create']);

    buttonWithText(fixture.nativeElement, 'Apply for leave')!.click();
    const dialog = await openedDialog('app-staff-leave-apply-dialog');
    await pickOption(dialog, 'staffId', 'Ali Khan');
    typeInto(dialog, 'reason', 'Fever');
    dialog.querySelector<HTMLButtonElement>('button[type="submit"]')!.click();

    const create = http.expectOne({ method: 'POST', url: '/api/Leave' });
    expect(JSON.parse(create.request.body as string)).toMatchObject({ staffId: STAFF, campusId: CAMPUS, reason: 'Fever' });
    create.flush(json('leave-2'));
    (await expectRequestEventually(http, (r) => r.url.startsWith('/api/Leave'))).flush(json([leave]));
    http.verify();
  });

  it('asks for the remarks when a pending application is approved, and reloads the list', async () => {
    const { fixture, http } = await render(['View', 'Approve']);

    buttonWithText(fixture.nativeElement, 'Approve')!.click();
    const dialog = await openedDialog('app-staff-leave-answer-dialog');
    http.expectNone('/api/Leave/leave-1/decision');
    dialog.querySelector<HTMLButtonElement>('button[type="submit"]')!.click();

    const decide = http.expectOne({ method: 'POST', url: '/api/Leave/leave-1/decision' });
    expect(JSON.parse(decide.request.body as string)).toMatchObject({ leaveId: 'leave-1', approve: true });
    decide.flush(null);
    (await expectRequestEventually(http, (r) => r.url.startsWith('/api/Leave'))).flush(json([]));
    http.verify();
  });

  it('shows the leave balance of the staff member picked, by leave type', async () => {
    const { fixture, http } = await render(['View']);

    fixture.componentInstance.view.controls.staffId.setValue(STAFF);
    await answerWhenRequested(http, (r) => r.url.startsWith('/api/Leave?'), json([leave]));
    await answerWhenRequested(http, (r) => r.url.startsWith('/api/Leave/balance'), json([
      { type: 'Annual', allowance: 20, used: 3, remaining: 17 },
      { type: 'Sick', allowance: null, used: 0, remaining: null },
    ]));
    await settle(fixture);

    const text = fixture.nativeElement.textContent as string;
    expect(text).toContain('Leave balance');
    expect(text).toContain('Annual');
    expect(text).toContain('17');
    http.verify();
  });

  it('saves a leave allowance for the staff member picked, with the days typed', async () => {
    const { fixture, http } = await render(['View', 'Edit']);

    fixture.componentInstance.view.controls.staffId.setValue(STAFF);
    await answerWhenRequested(http, (r) => r.url.startsWith('/api/Leave?'), json([leave]));
    await answerWhenRequested(http, (r) => r.url.startsWith('/api/Leave/balance'), json([]));
    await settle(fixture);
    buttonWithText(fixture.nativeElement, 'Set allowance')!.click();
    const dialog = await openedDialog('app-staff-leave-allowance-dialog');
    typeInto(dialog, 'days', '25');
    dialog.querySelector<HTMLButtonElement>('button[type="submit"]')!.click();
    const put = http.expectOne((r) => r.url.startsWith('/api/Leave/allowance'));
    expect(put.request.method).toBe('PUT');
    expect(JSON.parse(put.request.body as string)).toMatchObject({ staffId: STAFF, campusId: CAMPUS, type: 'Annual', days: 25 });
    put.flush(json('allowance-1'));
    await answerWhenRequested(http, (r) => r.url.startsWith('/api/Leave/balance'), json([{ type: 'Annual', allowance: 25, used: 0, remaining: 25 }]));
    await settle(fixture);
    expect(fixture.nativeElement.textContent).toContain('25');
    http.verify();
  });

  it('hides the allowance button from a user without the Edit right', async () => {
    const { fixture, http } = await render(['View']);

    fixture.componentInstance.view.controls.staffId.setValue(STAFF);
    await answerWhenRequested(http, (r) => r.url.startsWith('/api/Leave?'), json([leave]));
    await answerWhenRequested(http, (r) => r.url.startsWith('/api/Leave/balance'), json([]));
    await settle(fixture);

    expect(fixture.nativeElement.textContent).not.toContain('Set allowance');
    http.verify();
  });
});
