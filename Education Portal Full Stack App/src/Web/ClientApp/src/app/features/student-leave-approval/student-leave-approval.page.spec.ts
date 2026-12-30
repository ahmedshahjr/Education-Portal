import { ComponentFixture, TestBed } from '@angular/core/testing';
import { HttpTestingController } from '@angular/common/http/testing';
import { afterEach, describe, expect, it } from 'vitest';
import { json, mountWithRights, screenText } from '../../shared/testing/http-test-helpers';
import { StudentLeaveApprovalPage } from './student-leave-approval.page';
import { filterColumn } from '../../shared/testing/column-filter';

const STUDENT = 'student-1';

const request = {
  id: 'leave-1',
  studentId: STUDENT,
  startDate: '2027-01-10',
  endDate: '2027-01-12',
  reason: 'Family wedding',
  status: 'Pending',
  decisionRemarks: null,
};

/** Mounts the page with the rights granted and answers its staff and request lists. */
function render(grants: string[], rows: unknown[] = [request]) {
  return mountWithRights(StudentLeaveApprovalPage, 'ParentCommunication', grants, (http) => {
    http.expectOne((r) => r.url.startsWith('/api/UserDetails')).flush(json([{ id: STUDENT, firstName: 'Ali', lastName: 'Khan' }]));
    http.expectOne((r) => r.url.startsWith('/api/StudentLeaveRequests')).flush(json(rows));
  });
}

const rowButtons = (fixture: ComponentFixture<StudentLeaveApprovalPage>) =>
  [...(fixture.nativeElement as HTMLElement).querySelectorAll('td button')].map((button) => button.textContent?.trim());
const firstRow = (fixture: ComponentFixture<StudentLeaveApprovalPage>) => fixture.componentInstance['requests']()[0];

afterEach(() => TestBed.inject(HttpTestingController).verify());

describe('StudentLeaveApprovalPage (integration)', () => {
  it('shows the requests with the student name, dates, reason and status', async () => {
    const { fixture } = await render(['View']);

    const text = screenText(fixture);
    expect(text).toContain('Ali Khan');
    expect(text).toContain('Family wedding');
    expect(text).toContain('Pending');
  });

  it('hides the decision remarks and buttons from a user with View only', async () => {
    const { fixture } = await render(['View']);

    expect(rowButtons(fixture)).toEqual([]);
    expect(fixture.nativeElement.querySelector('input[matinput]')).toBeNull();
  });

  it('shows approve and reject only for a pending request to a user with Approve', async () => {
    const { fixture } = await render(['View', 'Approve'], [request, { ...request, id: 'leave-2', status: 'Approved' }]);

    expect(rowButtons(fixture)).toEqual(['Approve', 'Reject']);
  });

  it('opens on the pending requests and shows the others when Status is changed on the column header', async () => {
    const { fixture } = await render(['View'], [request, { ...request, id: 'leave-2', reason: 'Dentist', status: 'Approved' }]);
    expect(screenText(fixture)).toContain('Family wedding');
    expect(screenText(fixture)).not.toContain('Dentist');

    await filterColumn(fixture, 'Status', 'Approved');
    expect(screenText(fixture)).toContain('Dentist');
    expect(screenText(fixture)).not.toContain('Family wedding');

    await filterColumn(fixture, 'Status');
    expect(screenText(fixture)).toContain('Dentist');
    expect(screenText(fixture)).toContain('Family wedding');
  });

  it('sends an approval with the remarks typed', async () => {
    const { fixture, http } = await render(['View', 'Approve']);
    fixture.componentInstance['remarks'].setValue('  Enjoy the trip  ');

    fixture.componentInstance['decide'](firstRow(fixture), true);

    const decide = http.expectOne({ method: 'POST', url: '/api/StudentLeaveRequests/leave-1/decision' });
    expect(JSON.parse(decide.request.body as string)).toMatchObject({ leaveId: 'leave-1', approve: true, remarks: 'Enjoy the trip' });
    decide.flush(null);
    http.expectOne((r) => r.url.startsWith('/api/StudentLeaveRequests')).flush(json([]));
  });

  it('does not send a decision whose remarks are longer than the server allows', async () => {
    const { fixture, http } = await render(['View', 'Approve']);
    fixture.componentInstance['remarks'].setValue('x'.repeat(501));

    fixture.componentInstance['decide'](firstRow(fixture), false);

    http.expectNone({ method: 'POST', url: '/api/StudentLeaveRequests/leave-1/decision' });
    expect(fixture.componentInstance['remarks'].hasError('maxlength')).toBe(true);
  });
});
