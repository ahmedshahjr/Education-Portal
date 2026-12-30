import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { describe, expect, it } from 'vitest';
import { RightsService } from '../../core/rights/rights.service';
import { API_BASE_URL } from '../../web-api-client';
import { StaffClearancesPage } from './staff-clearances.page';
import { expectRequestEventually, settle } from '../../shared/testing/http-test-helpers';
import { filterColumn } from '../../shared/testing/column-filter';

const json = (body: unknown) => new Blob([JSON.stringify(body)], { type: 'application/json' });
const CAMPUS = 'campus-1';
const STAFF = 'staff-1';
const CLEARANCE = 'clearance-1';

const clearance = {
  id: CLEARANCE,
  staffId: STAFF,
  staffName: 'Ali Khan',
  campusId: CAMPUS,
  type: 'DrivingLicence',
  status: 'Verified',
  standing: 'ExpiringSoon',
  expiryDate: '2027-01-15',
  employeeCode: 'EMP-0001-0007',
  track: 'NonTeaching',
  department: 'Transport',
};

function rights(...grants: string[]) {
  return {
    modules: [{ module: 'HrPayroll', rights: grants.map((right) => ({ right, allCampuses: true, campusIds: [] })) }],
    isParent: false,
  };
}

const pause = () => new Promise((resolve) => setTimeout(resolve, 20));

async function render(grants: string[], rows: unknown[] = [clearance]) {
  TestBed.configureTestingModule({
    providers: [provideHttpClient(), provideHttpClientTesting(), { provide: API_BASE_URL, useValue: '' }],
  });
  TestBed.inject(RightsService).load().subscribe();
  const http = TestBed.inject(HttpTestingController);
  http.expectOne('/api/Users/me/rights').flush(json(rights(...grants)));
  await pause();
  const fixture = TestBed.createComponent(StaffClearancesPage);
  fixture.detectChanges();
  http.expectOne('/api/Campuses').flush(json([{ id: CAMPUS, name: 'Main campus' }]));
  http.expectOne((r) => r.url.startsWith('/api/UserDetails')).flush(json([{ id: STAFF, firstName: 'Ali', lastName: 'Khan' }]));
  (await expectRequestEventually(http, (r) => r.url.startsWith('/api/StaffClearances'))).flush(json(rows));
  await settle(fixture);
  return { fixture, http };
}

describe('StaffClearancesPage (integration)', () => {
  it('lists the clearances of the campus with their standing', async () => {
    const { fixture, http } = await render(['View']);

    const text = fixture.nativeElement.textContent as string;
    expect(text).toContain('Ali Khan');
    expect(text).toContain('Driving licence');
    expect(text).toContain('Expiring soon');
    http.verify();
  });

  it('names a removed staff member instead of leaving the cell empty', async () => {
    const { fixture, http } = await render(['View'], [{ ...clearance, staffName: '' }]);

    expect(fixture.nativeElement.textContent).toContain('Removed staff member');
    http.verify();
  });

  it('hides the record and update forms from a user with View only', async () => {
    const { fixture, http } = await render(['View']);

    expect(fixture.nativeElement.querySelectorAll('form').length).toBe(1);
    const actions = Array.from<HTMLButtonElement>(fixture.nativeElement.querySelectorAll('table button'));
    expect(actions.map((b) => b.textContent?.trim())).toEqual(['History']);
    http.verify();
  });

  it('refuses to verify a clearance without an expiry date after today', async () => {
    const { fixture, http } = await render(['View', 'Edit', 'Approve']);
    fixture.componentInstance['select'](fixture.componentInstance['clearances']()[0]);
    fixture.componentInstance['update'].setValue({ status: 'Verified' as never, expiry: '' });

    fixture.componentInstance['save']();

    http.expectNone({ method: 'PUT', url: `/api/StaffClearances/${CLEARANCE}/status` });
    http.verify();
  });

  it('marks the expiry field itself when a verified clearance has no expiry date after today', async () => {
    const { fixture, http } = await render(['View', 'Edit', 'Approve']);
    const page = fixture.componentInstance;
    page['select'](page['clearances']()[0]);
    page['update'].controls.expiry.setValue('');

    page['update'].controls.status.setValue('Verified' as never);
    expect(page['update'].controls.expiry.hasError('expiryRequired')).toBe(true);

    page['update'].controls.expiry.setValue('2999-01-01');
    expect(page['update'].controls.expiry.hasError('expiryRequired')).toBe(false);
    http.verify();
  });

  it('does not offer Verified to a user without the Approve right', async () => {
    const { fixture, http } = await render(['View', 'Edit']);
    fixture.componentInstance['select'](fixture.componentInstance['clearances']()[0]);
    fixture.detectChanges();

    const statuses = fixture.componentInstance['statusChoices']() as string[];
    expect(statuses).not.toContain('Verified');
    http.verify();
  });

  it('sends a verified status with its expiry date and reloads the list', async () => {
    const { fixture, http } = await render(['View', 'Edit', 'Approve']);
    fixture.componentInstance['select'](fixture.componentInstance['clearances']()[0]);
    fixture.componentInstance['update'].setValue({ status: 'Verified' as never, expiry: '2027-06-30' });

    fixture.componentInstance['save']();

    const update = http.expectOne({ method: 'PUT', url: `/api/StaffClearances/${CLEARANCE}/status` });
    expect(JSON.parse(update.request.body as string)).toMatchObject({ status: 'Verified', expiryDate: '2027-06-30' });
    update.flush(null);
    (await expectRequestEventually(http, (r) => r.url.startsWith('/api/StaffClearances'))).flush(json([clearance]));
    http.verify();
  });

  it('records a clearance for a staff member on the chosen campus', async () => {
    const { fixture, http } = await render(['View', 'Create']);
    fixture.componentInstance['form'].setValue({ staffId: STAFF, type: 'PoliceClearance' as never });

    fixture.componentInstance['record']();

    const create = http.expectOne({ method: 'POST', url: '/api/StaffClearances' });
    expect(JSON.parse(create.request.body as string)).toMatchObject({ staffId: STAFF, campusId: CAMPUS, type: 'PoliceClearance' });
    create.flush(json(CLEARANCE));
    (await expectRequestEventually(http, (r) => r.url.startsWith('/api/StaffClearances'))).flush(json([clearance]));
    http.verify();
  });

  it('shows the employee code, campus and track with department', async () => {
    const { fixture, http } = await render(['View']);

    const text = fixture.nativeElement.textContent as string;
    expect(text).toContain('EMP-0001-0007');
    expect(text).toContain('Main campus');
    expect(text).toContain('Non-teaching / Transport');
    http.verify();
  });

  it('filters the loaded clearances from the headers of the Status and Clearance columns, without another request', async () => {
    const permit = { ...clearance, id: 'clearance-2', staffName: 'Sara Malik', type: 'TeachingPermit', standing: 'Verified' };
    const { fixture, http } = await render(['View'], [clearance, permit]);
    const rows = () => [...(fixture.nativeElement as HTMLElement).querySelectorAll('tbody tr')].map((row) => row.textContent ?? '');

    await filterColumn(fixture, 'Status', 'Verified');
    expect(rows()).toHaveLength(1);
    expect(rows()[0]).toContain('Sara Malik');

    await filterColumn(fixture, 'Status');
    await filterColumn(fixture, 'Clearance', 'Driving licence');
    expect(rows()).toHaveLength(1);
    expect(rows()[0]).toContain('Ali Khan');
    http.verify();
  });

  it('offers Verify only with the Approve right, and preselects the verified status', async () => {
    const { fixture, http } = await render(['View', 'Edit']);
    expect(fixture.nativeElement.textContent).not.toContain('Verify');
    http.verify();
    TestBed.resetTestingModule();

    const approver = await render(['View', 'Edit', 'Approve']);
    const verify = Array.from<HTMLButtonElement>(approver.fixture.nativeElement.querySelectorAll('table button'))
      .find((b) => b.textContent?.trim() === 'Verify');
    verify?.click();

    expect(approver.fixture.componentInstance['update'].controls.status.value).toBe('Verified');
    approver.http.verify();
  });

  it('shows who set each status of a clearance', async () => {
    const { fixture, http } = await render(['View']);

    fixture.componentInstance['showHistory'](fixture.componentInstance['clearances']()[0]);
    (await expectRequestEventually(http, (r) => r.url === `/api/StaffClearances/${CLEARANCE}/history`)).flush(
      json([{ occurredAt: '2026-12-01T10:00:00Z', actorName: 'hr@school.test', status: 'Verified', expiryDate: '2027-01-15' }]),
    );
    await settle(fixture);

    const history = fixture.nativeElement.querySelector('.staff-clearances__history') as HTMLElement;
    expect(history.textContent).toContain('hr@school.test');
    expect(history.textContent).toContain('Verified');
    http.verify();
  });
});
