import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { expectRequestEventually, settle } from '../../shared/testing/http-test-helpers';
import { describe, expect, it } from 'vitest';
import { RightsService } from '../../core/rights/rights.service';
import { API_BASE_URL } from '../../web-api-client';
import { StaffLeavePage } from './staff-leave.page';
import { answerWhenRequested } from '../../shared/testing/hr-page-test-helpers';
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

describe('StaffLeavePage (integration)', () => {
  it('shows the leave applications of the campus with their days and status', async () => {
    const { fixture, http } = await render(['View']);

    const text = fixture.nativeElement.textContent as string;
    expect(text).toContain('Ali Khan');
    expect(text).toContain('Fever');
    expect(text).toContain('Pending');
    http.verify();
  });

  it('hides the apply form and the decision column from a user with View only', async () => {
    const { fixture, http } = await render(['View']);

    expect(fixture.nativeElement.querySelectorAll('form').length).toBe(2);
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

  it('opens the detail of a leave with its day breakdown, and cancels an approved leave only with a reason', async () => {
    const approved = { ...leave, id: 'leave-2', status: 'Approved', decisionRemarks: 'Covered.', track: undefined, unpaidDays: 0 } as never;
    const { fixture, http } = await render(['View', 'Approve'], [approved]);
    const page = fixture.componentInstance as unknown as { cancelReason: { setValue(v: string): void }; cancel(row: unknown): void };

    fixture.componentInstance['openDetail'](approved);
    const detail = await expectRequestEventually(http, (r) => r.url === '/api/Leave/leave-2');
    detail.flush(json({ leave: approved, calendarDays: 2, weekendDays: 0, holidayDays: 0, sandwichedDays: 0, cancellationReason: null, remainingDays: 6 }));
    await settle(fixture);
    expect(fixture.nativeElement.textContent).toContain('Calendar days');
    expect(fixture.nativeElement.textContent).toContain('Unpaid days');
    expect(fixture.nativeElement.textContent).toContain('Decided by');
    expect(fixture.nativeElement.textContent).toContain('Paid days left this year');
    expect(Array.from(fixture.nativeElement.querySelectorAll('.mm-data-table th') as NodeListOf<HTMLElement>, (th) => th.textContent?.trim())).toContain('Campus');

    page.cancelReason.setValue('   ');
    page.cancel(approved);
    http.expectNone((r) => r.url.includes('/cancel'));

    page.cancelReason.setValue('Returned early.');
    page.cancel(approved);
    const cancel = http.expectOne({ method: 'POST', url: '/api/Leave/leave-2/cancel' });
    expect(JSON.parse(cancel.request.body as string)).toMatchObject({ leaveId: 'leave-2', reason: 'Returned early.' });
    cancel.flush(null);
    await settle(fixture);
    http.match((r) => r.url.startsWith('/api/Leave')).forEach((request) => request.flush(json([])));
    http.verify();
  });

  it('does not send an application whose last day is before its first day', async () => {
    const { fixture, http } = await render(['View', 'Create']);
    fixture.componentInstance['form'].setValue({ staffId: STAFF, type: 'Sick' as never, startDate: '2026-12-22', endDate: '2026-12-20', reason: 'Fever' });

    fixture.componentInstance['apply']();

    http.expectNone({ method: 'POST', url: '/api/Leave' });
    expect(fixture.componentInstance['form'].hasError('endsBeforeStart')).toBe(true);
    http.verify();
  });

  it('sends the application to the server and reloads the list', async () => {
    const { fixture, http } = await render(['View', 'Create']);
    fixture.componentInstance['form'].setValue({ staffId: STAFF, type: 'Sick' as never, startDate: '2026-12-21', endDate: '2026-12-22', reason: ' Fever ' });

    fixture.componentInstance['apply']();

    const create = http.expectOne({ method: 'POST', url: '/api/Leave' });
    expect(JSON.parse(create.request.body as string)).toMatchObject({ staffId: STAFF, campusId: CAMPUS, type: 'Sick', reason: 'Fever' });
    create.flush(json('leave-2'));
    (await expectRequestEventually(http, (r) => r.url.startsWith('/api/Leave'))).flush(json([leave]));
    http.verify();
  });

  it('sends an approval with the remarks typed for a pending application', async () => {
    const { fixture, http } = await render(['View', 'Approve']);
    fixture.componentInstance['remarks'].setValue('Covered by the deputy');
    const row = fixture.componentInstance['applications']()[0];

    fixture.componentInstance['decide'](row, true);

    const decide = http.expectOne({ method: 'POST', url: '/api/Leave/leave-1/decision' });
    expect(JSON.parse(decide.request.body as string)).toMatchObject({ leaveId: 'leave-1', approve: true, remarks: 'Covered by the deputy' });
    decide.flush(null);
    await new Promise((resolve) => setTimeout(resolve, 20));
    http.expectOne((r) => r.url.startsWith('/api/Leave')).flush(json([]));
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
    fixture.componentInstance.allowanceForm.controls.days.setValue(25);
    await settle(fixture);

    const save = [...fixture.nativeElement.querySelectorAll('button')].find((b) => (b as HTMLElement).textContent?.includes('Save allowance')) as HTMLButtonElement;
    save.click();
    await settle(fixture);
    const put = http.expectOne((r) => r.url.startsWith('/api/Leave/allowance'));
    expect(put.request.method).toBe('PUT');
    expect(JSON.parse(put.request.body as string)).toMatchObject({ staffId: STAFF, campusId: CAMPUS, type: 'Annual', days: 25 });
    put.flush(json('allowance-1'));
    await answerWhenRequested(http, (r) => r.url.startsWith('/api/Leave/balance'), json([{ type: 'Annual', allowance: 25, used: 0, remaining: 25 }]));
    await settle(fixture);
    expect(fixture.nativeElement.textContent).toContain('25');
    http.verify();
  });

  it('hides the allowance form from a user without the Edit right', async () => {
    const { fixture, http } = await render(['View']);

    fixture.componentInstance.view.controls.staffId.setValue(STAFF);
    await answerWhenRequested(http, (r) => r.url.startsWith('/api/Leave?'), json([leave]));
    await answerWhenRequested(http, (r) => r.url.startsWith('/api/Leave/balance'), json([]));
    await settle(fixture);

    expect(fixture.nativeElement.textContent).not.toContain('Save allowance');
    http.verify();
  });
});
