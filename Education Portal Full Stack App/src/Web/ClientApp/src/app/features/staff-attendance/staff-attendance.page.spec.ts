import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting, TestRequest } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { FormGroupDirective } from '@angular/forms';
import { By } from '@angular/platform-browser';
import { describe, expect, it, vi } from 'vitest';
import { RightsService } from '../../core/rights/rights.service';
import { API_BASE_URL } from '../../web-api-client';
import { StaffAttendancePage } from './staff-attendance.page';

const json = (body: unknown) => new Blob([JSON.stringify(body)], { type: 'application/json' });
const CAMPUS = 'campus-1';
const STAFF = 'staff-1';

const mark = {
  id: 'mark-1',
  staffId: STAFF,
  staffName: 'Ali Khan',
  campusId: CAMPUS,
  date: '2026-12-21',
  status: 'Late',
  remarks: 'Bus delay',
};

function rights(...grants: string[]) {
  return {
    modules: [{ module: 'HrPayroll', rights: grants.map((right) => ({ right, allCampuses: true, campusIds: [] })) }],
    isParent: false,
  };
}

/** Waits until the page shows the text: a response body is read asynchronously, so the text arrives after the flush. */
async function settle(fixture: ComponentFixture<StaffAttendancePage>, text: string): Promise<void> {
  await vi.waitFor(() => {
    fixture.detectChanges();
    expect(fixture.nativeElement.textContent).toContain(text);
  });
}

/** Waits until the page has sent a request that matches, then returns it. */
async function expectRequest(http: HttpTestingController, match: Parameters<HttpTestingController['expectOne']>[0]): Promise<TestRequest> {
  let request: TestRequest | undefined;
  await vi.waitFor(() => {
    request = http.expectOne(match);
  });
  return request!;
}

/** Answers the request for the staff still to be marked, which the page sends to a user with the Create right. */
function flushRoster(http: HttpTestingController, people: unknown[] = []): void {
  http.match((r) => r.url.split('?')[0] === '/api/StaffAttendance/roster').forEach((request) => request.flush(json(people)));
}

async function render(grants: string[], marks: unknown[] = [mark], people: unknown[] = []) {
  TestBed.configureTestingModule({
    providers: [provideHttpClient(), provideHttpClientTesting(), { provide: API_BASE_URL, useValue: '' }],
  });
  TestBed.inject(RightsService).load().subscribe();
  const http = TestBed.inject(HttpTestingController);
  http.expectOne('/api/Users/me/rights').flush(json(rights(...grants)));
  const fixture = TestBed.createComponent(StaffAttendancePage);
  fixture.detectChanges();
  (await expectRequest(http, '/api/Campuses')).flush(json([{ id: CAMPUS, name: 'Main campus' }]));
  (await expectRequest(http, (r) => r.url.startsWith('/api/UserDetails'))).flush(json([{ id: STAFF, firstName: 'Ali', lastName: 'Khan' }]));
  (await expectRequest(http, (r) => r.url.split('?')[0] === '/api/StaffAttendance')).flush(json(marks));
  http.match((r) => r.url.split('?')[0] === '/api/StaffAttendance/shift-hours').forEach((request) => request.flush(json([])));
  flushRoster(http, people);
  await settle(fixture, 'Ali Khan');
  return { fixture, http };
}

function recordForm(fixture: ComponentFixture<StaffAttendancePage>): FormGroupDirective {
  return fixture.debugElement
    .queryAll(By.directive(FormGroupDirective))
    .map((element) => element.injector.get(FormGroupDirective))
    .find((directive) => directive.form === fixture.componentInstance['form'])!;
}

describe('StaffAttendancePage (integration)', () => {
  it('shows the register of the chosen campus and day with each mark', async () => {
    const { fixture, http } = await render(['View']);

    const text = fixture.nativeElement.textContent as string;
    expect(text).toContain('Ali Khan');
    expect(text).toContain('Late');
    expect(text).toContain('Bus delay');
    http.verify();
  });

  it('shows the employee code and the check-in and check-out times, or blanks when none were recorded', async () => {
    const timed = { ...mark, id: 'mark-2', employeeCode: 'EMP-0007', checkIn: '08:05:00', checkOut: '14:30:00' };
    const untimed = { ...mark, id: 'mark-3', staffName: 'Sara Ali', employeeCode: 'EMP-0008' };
    const { fixture, http } = await render(['View'], [timed, untimed]);

    const rows = Array.from<HTMLTableRowElement>(fixture.nativeElement.querySelectorAll('tbody tr'));
    const cells = rows.map((row) => Array.from(row.querySelectorAll('td'), (cell) => cell.textContent?.trim()));
    const withCode = cells.find((row) => row.includes('EMP-0007'));
    const without = cells.find((row) => row.includes('EMP-0008'));
    expect(withCode).toContain('08:05');
    expect(withCode).toContain('14:30');
    expect(withCode).not.toContain('08:05:00');
    expect(without?.filter((value) => value === '').length).toBeGreaterThanOrEqual(2);
    http.verify();
  });

  it('hides the record form from a user without the Create right', async () => {
    const { fixture, http } = await render(['View']);

    expect(fixture.nativeElement.querySelectorAll('form').length).toBe(1);
    http.verify();
  });

  it('lets a user with only the Edit right correct a recorded mark, without offering a new mark', async () => {
    const { fixture, http } = await render(['View', 'Edit']);
    const text = (): string => fixture.nativeElement.textContent;
    expect(text()).not.toContain('Record attendance');

    const correct = [...fixture.nativeElement.querySelectorAll('button')].find((b) => (b as HTMLButtonElement).textContent?.trim() === 'Correct') as HTMLButtonElement;
    correct.click();
    fixture.detectChanges();
    expect(text()).toContain('Correct a recorded mark');
    expect(text()).not.toContain('Record attendance');

    fixture.componentInstance['correctForm'].setValue({ status: 'Late' as never, remarks: 'Checked by HR.' });
    fixture.componentInstance['saveCorrection']();

    const post = http.expectOne({ method: 'POST', url: '/api/StaffAttendance' });
    expect(JSON.parse(post.request.body as string)).toMatchObject({ staffId: STAFF, campusId: CAMPUS, status: 'Late', remarks: 'Checked by HR.' });
    post.flush(json(mark.id));
    (await expectRequest(http, (r) => r.url.split('?')[0] === '/api/StaffAttendance')).flush(json([mark]));
    http.match((r) => r.url.split('?')[0] === '/api/StaffAttendance/shift-hours').forEach((request) => request.flush(json([])));
    await settle(fixture, 'Ali Khan');
    http.verify();
  });

  it('says a staff record was removed instead of showing a blank row, and offers no action on it', async () => {
    const removed = { ...mark, id: 'mark-9', staffId: '00000000-0000-0000-0000-000000000000', staffName: '' };
    const { fixture } = await render(['View', 'Edit'], [mark, removed]);

    const row = Array.from<HTMLTableRowElement>(fixture.nativeElement.querySelectorAll('tbody tr')).find((r) => r.textContent?.includes('Staff record removed'));
    expect(row).toBeDefined();
    expect(row!.querySelectorAll('button').length).toBe(0);
  });

  it('asks for remarks before changing a recorded status', async () => {
    const { fixture, http } = await render(['View', 'Edit']);
    const button = (label: string) =>
      [...fixture.nativeElement.querySelectorAll('button')].find((b) => (b as HTMLButtonElement).textContent?.trim() === label) as HTMLButtonElement;
    button('Correct').click();
    fixture.componentInstance['correctForm'].setValue({ status: 'Present' as never, remarks: ' ' });
    fixture.detectChanges();
    button('Save correction').click();

    await settle(fixture, 'Write in the remarks why the recorded mark is changed.');
    http.expectNone({ method: 'POST', url: '/api/StaffAttendance' });
    http.verify();
  });

  it('lists the staff not marked yet and saves the whole register in one request', async () => {
    const people = [
      { staffId: 'staff-2', staffName: 'Sara Khan', employeeCode: 'EMP-2', shift: 'Morning', onLeave: false },
      { staffId: 'staff-3', staffName: 'Omar Aziz', employeeCode: 'EMP-3', shift: null, onLeave: true },
    ];
    const { fixture, http } = await render(['View', 'Create'], [mark], people);
    await settle(fixture, 'Omar Aziz');
    fixture.componentInstance['setRosterStatus']('staff-2', 'Absent' as never);

    fixture.componentInstance['saveRegister']();

    const post = http.expectOne({ method: 'POST', url: '/api/StaffAttendance/register' });
    expect(JSON.parse(post.request.body as string).entries).toEqual([
      { staffId: 'staff-2', status: 'Absent' },
      { staffId: 'staff-3', status: 'OnLeave' },
    ]);
    post.flush(null);
    (await expectRequest(http, (r) => r.url.split('?')[0] === '/api/StaffAttendance')).flush(json([mark]));
    http.match((r) => r.url.split('?')[0] === '/api/StaffAttendance/shift-hours').forEach((request) => request.flush(json([])));
    flushRoster(http);
  });

  it('does not send a record while no staff member is chosen', async () => {
    const { fixture, http } = await render(['View', 'Create']);

    fixture.componentInstance['record'](recordForm(fixture));

    http.expectNone({ method: 'POST', url: '/api/StaffAttendance' });
    http.verify();
  });

  it('sends the mark to the server and reloads the register', async () => {
    const { fixture, http } = await render(['View', 'Create']);
    fixture.componentInstance['form'].setValue({ staffId: STAFF, status: 'Present' as never, remarks: '' });

    fixture.componentInstance['record'](recordForm(fixture));

    const create = http.expectOne({ method: 'POST', url: '/api/StaffAttendance' });
    expect(JSON.parse(create.request.body as string)).toMatchObject({ staffId: STAFF, campusId: CAMPUS, status: 'Present' });
    create.flush(json('mark-2'));
    (await expectRequest(http, (r) => r.url.split('?')[0] === '/api/StaffAttendance')).flush(json([mark]));
    flushRoster(http);
    http.match((r) => r.url.split('?')[0] === '/api/StaffAttendance/shift-hours').forEach((request) => request.flush(json([])));
    await settle(fixture, 'Ali Khan');
    http.verify();
  });

  it('filters the register by status and shows one staff member\'s month with its totals', async () => {
    const present = { id: 'mark-2', staffId: 'staff-2', staffName: 'Sara Khan', campusId: CAMPUS, date: '2026-12-21', status: 'Present', remarks: null };
    const { fixture, http } = await render(['View'], [mark, present]);
    const page = fixture.componentInstance as unknown as {
      statusFilter: { set(v: string | null): void };
      viewMonth(row: unknown): void;
    };

    page.statusFilter.set('Present');
    fixture.detectChanges();
    expect(fixture.nativeElement.textContent).toContain('Sara Khan');
    expect(fixture.nativeElement.textContent).not.toContain('Bus delay');

    page.viewMonth(mark);
    const month = http.expectOne((r) => r.url.split('?')[0] === '/api/StaffAttendance');
    expect(month.request.urlWithParams).toContain('from=');
    month.flush(json([mark, present]));
    await settle(fixture, 'Late: 1');
    expect(fixture.nativeElement.textContent).toContain('Monthly attendance: Ali Khan');
    expect(fixture.nativeElement.textContent).toContain('Late: 1');
  });

  it('shows the track, department, campus and shift, and filters by track and department', async () => {
    const teacher = { ...mark, status: 'Present', track: 'Teaching', department: null, shift: 'Afternoon', campusName: 'Main campus' };
    const clerk = { id: 'mark-2', staffId: 'staff-2', staffName: 'Sara Khan', campusId: CAMPUS, campusName: 'Main campus', date: '2026-12-21', status: 'Present', remarks: null, track: 'NonTeaching', department: 'Accounts', shift: 'Morning' };
    const { fixture } = await render(['View'], [teacher, clerk]);
    const page = fixture.componentInstance as unknown as {
      trackFilter: { set(v: string | null): void };
      departmentFilter: { set(v: string | null): void };
    };
    const text = (): string => fixture.nativeElement.textContent;

    expect(text()).toContain('Accounts');
    expect(text()).toContain('Morning');
    expect(text()).toContain('Main campus');
    expect(text()).toContain('Non-teaching');
    expect(text()).not.toContain('NonTeaching');

    page.trackFilter.set('NonTeaching');
    fixture.detectChanges();
    expect(text()).toContain('Sara Khan');
    expect(text()).not.toContain('Bus delay');

    page.trackFilter.set(null);
    page.departmentFilter.set('Accounts');
    fixture.detectChanges();
    expect(text()).toContain('Sara Khan');
    expect(text()).not.toContain('Bus delay');
  });

  it('shows the chosen staff member\'s month as a calendar with each day\'s status', async () => {
    const { fixture, http } = await render(['View']);
    const page = fixture.componentInstance as unknown as { viewMonth(row: unknown): void };

    page.viewMonth(mark);
    http.expectOne((r) => r.url.split('?')[0] === '/api/StaffAttendance').flush(json([mark]));
    await settle(fixture, 'Late: 1');
    const cells = fixture.nativeElement.querySelectorAll('.staff-attendance__cell:not(.staff-attendance__cell--blank)');
    expect(cells.length).toBe(31);
    expect(cells[20].textContent).toContain('21');
    expect(cells[20].textContent).toContain('Late');
    expect(cells[0].textContent).not.toContain('Late');
  });

  it('refuses a shift that starts and ends at the same time, and a check-out before the check-in, before sending them', async () => {
    const { fixture, http } = await render(['View', 'Create', 'Edit']);
    const page = fixture.componentInstance as unknown as {
      shiftForm: { setValue(v: { shift: string; start: string; end: string }): void };
      timesForm: { patchValue(v: { staffId: string; checkIn: string; checkOut: string }): void };
      setShiftHours(): void;
      recordTimes(): void;
    };

    page.shiftForm.setValue({ shift: 'Morning', start: '08:00', end: '08:00' });
    page.setShiftHours();
    expect(fixture.componentInstance['shiftForm'].controls.end.hasError('sameTime')).toBe(true);
    http.expectNone({ method: 'PUT', url: '/api/StaffAttendance/shift-hours' });

    page.timesForm.patchValue({ staffId: STAFF, checkIn: '09:00', checkOut: '08:00' });
    page.recordTimes();
    expect(fixture.componentInstance['timesForm'].controls.checkOut.hasError('beforeCheckIn')).toBe(true);
    http.expectNone({ method: 'POST', url: '/api/StaffAttendance/times' });
    http.match((r) => r.url.split('?')[0] === '/api/StaffAttendance/shift-hours').forEach((request) => request.flush(json([])));
  });

  it('shows the register of every campus when All campuses is chosen', async () => {
    const { fixture, http } = await render(['View']);

    fixture.componentInstance['view'].patchValue({ campusId: '' });
    const all = http.expectOne((r) => r.url.split('?')[0] === '/api/StaffAttendance');
    expect(all.request.urlWithParams).not.toContain('campusId=');
    all.flush(json([mark]));
    http.match((r) => r.url.split('?')[0] === '/api/StaffAttendance/shift-hours').forEach((request) => request.flush(json([])));
    await settle(fixture, 'Ali Khan');
  });

  it('loads the register from the Date to the To date', async () => {
    const { fixture, http } = await render(['View']);

    fixture.componentInstance['view'].patchValue({ date: '2026-12-21', to: '2026-12-23' });
    const range = http.expectOne((r) => r.url.split('?')[0] === '/api/StaffAttendance');
    expect(range.request.urlWithParams).toContain('from=');
    expect(range.request.urlWithParams).toContain('to=');
    range.flush(json([mark]));
    http.match((r) => r.url.split('?')[0] === '/api/StaffAttendance/shift-hours').forEach((request) => request.flush(json([])));
    await settle(fixture, 'Ali Khan');
    expect(fixture.nativeElement.textContent).toContain('Ali Khan');
    http.verify();
  });

  it.each([
    ['a To date before the Date', '2026-12-21', '2026-12-20'],
    ['a range over 62 days', '2026-12-01', '2027-03-01'],
  ])('refuses %s and sends no request', async (_case, date, to) => {
    const { fixture, http } = await render(['View']);

    fixture.componentInstance['view'].patchValue({ date, to });
    fixture.detectChanges();

    http.expectNone((r) => r.url.split('?')[0] === '/api/StaffAttendance');
    expect(fixture.nativeElement.querySelector('[role="alert"]')).not.toBeNull();
    http.verify();
  });
});
