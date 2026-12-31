import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { afterEach, describe, expect, it } from 'vitest';
import { RightsService } from '../../core/rights/rights.service';
import { API_BASE_URL } from '../../web-api-client';
import { StaffClearancesPage } from './staff-clearances.page';
import { buttonWithText, expectRequestEventually, settle } from '../../shared/testing/http-test-helpers';
import { closeDialogs } from '../../shared/testing/confirm-question';
import { openedDialog, pickOption } from '../../shared/testing/render-dialog';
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

afterEach(closeDialogs);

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

  it('offers no record or update to a user with View only', async () => {
    const { fixture, http } = await render(['View']);

    expect(fixture.nativeElement.textContent).not.toContain('Record clearance');
    const actions = Array.from<HTMLButtonElement>(fixture.nativeElement.querySelectorAll('table button'));
    expect(actions.map((b) => b.textContent?.trim())).toEqual(['History']);
    http.verify();
  });

  it('opens the record dialog for the campus and reloads the list after it is saved', async () => {
    const { fixture, http } = await render(['View', 'Create']);
    expect(document.querySelector('app-form-dialog')).toBeNull();

    buttonWithText(fixture.nativeElement, 'Record clearance')!.click();
    const dialog = await openedDialog('app-staff-clearance-record-dialog');
    await pickOption(dialog, 'staffId', 'Ali Khan');
    dialog.querySelector<HTMLButtonElement>('button[type="submit"]')!.click();

    const create = http.expectOne({ method: 'POST', url: '/api/StaffClearances' });
    expect(JSON.parse(create.request.body as string)).toMatchObject({ staffId: STAFF, campusId: CAMPUS });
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

  it('offers Verify only with the Approve right, and starts the dialog with the verified status', async () => {
    const { fixture, http } = await render(['View', 'Edit']);
    expect(fixture.nativeElement.textContent).not.toContain('Verify');
    expect(fixture.nativeElement.querySelector('button[aria-label="Update Driving licence of Ali Khan"]')).not.toBeNull();
    http.verify();
    TestBed.resetTestingModule();

    const approver = await render(['View', 'Edit', 'Approve']);
    buttonWithText(approver.fixture.nativeElement, 'Verify')!.click();
    const dialog = await openedDialog('app-staff-clearance-status-dialog');

    expect(dialog.querySelector('mat-select')?.textContent).toContain('Verified');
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
