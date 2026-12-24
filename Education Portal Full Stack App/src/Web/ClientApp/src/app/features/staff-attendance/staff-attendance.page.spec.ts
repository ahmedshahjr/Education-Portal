import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { describe, expect, it } from 'vitest';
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

async function settle(fixture: ComponentFixture<StaffAttendancePage>): Promise<void> {
  await new Promise((resolve) => setTimeout(resolve, 20));
  fixture.detectChanges();
}

async function render(grants: string[], marks: unknown[] = [mark]) {
  TestBed.configureTestingModule({
    providers: [provideHttpClient(), provideHttpClientTesting(), { provide: API_BASE_URL, useValue: '' }],
  });
  TestBed.inject(RightsService).load().subscribe();
  const http = TestBed.inject(HttpTestingController);
  http.expectOne('/api/Users/me/rights').flush(json(rights(...grants)));
  await new Promise((resolve) => setTimeout(resolve, 20));
  const fixture = TestBed.createComponent(StaffAttendancePage);
  fixture.detectChanges();
  http.expectOne('/api/Campuses').flush(json([{ id: CAMPUS, name: 'Main campus' }]));
  http.expectOne((r) => r.url.startsWith('/api/UserDetails')).flush(json([{ id: STAFF, firstName: 'Ali', lastName: 'Khan' }]));
  await new Promise((resolve) => setTimeout(resolve, 20));
  http.expectOne((r) => r.url.startsWith('/api/StaffAttendance')).flush(json(marks));
  await settle(fixture);
  return { fixture, http };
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

  it('hides the record form from a user without the Create right', async () => {
    const { fixture, http } = await render(['View']);

    expect(fixture.nativeElement.querySelectorAll('form').length).toBe(1);
    http.verify();
  });

  it('does not send a record while no staff member is chosen', async () => {
    const { fixture, http } = await render(['View', 'Create']);

    fixture.componentInstance['record']();

    http.expectNone({ method: 'POST', url: '/api/StaffAttendance' });
    http.verify();
  });

  it('sends the mark to the server and reloads the register', async () => {
    const { fixture, http } = await render(['View', 'Create']);
    fixture.componentInstance['form'].setValue({ staffId: STAFF, status: 'Present' as never, remarks: '' });

    fixture.componentInstance['record']();

    const create = http.expectOne({ method: 'POST', url: '/api/StaffAttendance' });
    expect(JSON.parse(create.request.body as string)).toMatchObject({ staffId: STAFF, campusId: CAMPUS, status: 'Present' });
    create.flush(json('mark-2'));
    await new Promise((resolve) => setTimeout(resolve, 20));
    http.expectOne((r) => r.url.startsWith('/api/StaffAttendance')).flush(json([mark]));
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
    const month = http.expectOne((r) => r.url.startsWith('/api/StaffAttendance'));
    expect(month.request.urlWithParams).toContain('from=');
    month.flush(json([mark, present]));
    await settle(fixture);
    expect(fixture.nativeElement.textContent).toContain('Monthly attendance: Ali Khan');
    expect(fixture.nativeElement.textContent).toContain('Late: 1');
  });

  it('loads the register from the Date to the To date', async () => {
    const { fixture, http } = await render(['View']);

    fixture.componentInstance['view'].patchValue({ date: '2026-12-21', to: '2026-12-23' });
    const range = http.expectOne((r) => r.url.startsWith('/api/StaffAttendance'));
    expect(range.request.urlWithParams).toContain('from=');
    expect(range.request.urlWithParams).toContain('to=');
    range.flush(json([mark]));
    await settle(fixture);
    expect(fixture.nativeElement.textContent).toContain('Ali Khan');
    http.verify();
  });

  it('refuses a To date before the Date and sends no request', async () => {
    const { fixture, http } = await render(['View']);

    fixture.componentInstance['view'].patchValue({ date: '2026-12-21', to: '2026-12-20' });
    fixture.detectChanges();

    http.expectNone((r) => r.url.startsWith('/api/StaffAttendance'));
    expect(fixture.nativeElement.querySelector('[role="alert"]')).not.toBeNull();
    http.verify();
  });

  it('refuses a range longer than 62 days and sends no request', async () => {
    const { fixture, http } = await render(['View']);

    fixture.componentInstance['view'].patchValue({ date: '2026-12-01', to: '2027-03-01' });
    fixture.detectChanges();

    http.expectNone((r) => r.url.startsWith('/api/StaffAttendance'));
    expect(fixture.nativeElement.querySelector('[role="alert"]')).not.toBeNull();
    http.verify();
  });
});
