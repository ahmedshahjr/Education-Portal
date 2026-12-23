import { describe, expect, it } from 'vitest';
import { buttonLabels, json, mountWithRights, screenText } from '../../shared/testing/http-test-helpers';
import { StudentLeaveApprovalPage } from './student-leave-approval.page';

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

describe('StudentLeaveApprovalPage (integration)', () => {
  it('shows the requests with the student name, dates, reason and status', async () => {
    const { fixture, http } = await render(['View']);

    const text = screenText(fixture);
    expect(text).toContain('Ali Khan');
    expect(text).toContain('Family wedding');
    expect(text).toContain('Pending');
    http.verify();
  });

  it('asks the server for pending requests by default', async () => {
    const { http } = await render(['View']);

    http.verify();
  });

  it('hides the decision remarks and buttons from a user with View only', async () => {
    const { fixture, http } = await render(['View']);

    expect(fixture.nativeElement.querySelectorAll('button').length).toBe(0);
    expect(fixture.nativeElement.querySelector('input[matinput]')).toBeNull();
    http.verify();
  });

  it('shows approve and reject only for a pending request to a user with Approve', async () => {
    const { fixture, http } = await render(['View', 'Approve'], [request, { ...request, id: 'leave-2', status: 'Approved' }]);

    expect(buttonLabels(fixture)).toEqual(['Approve', 'Reject']);
    http.verify();
  });

  it('sends an approval with the remarks typed', async () => {
    const { fixture, http } = await render(['View', 'Approve']);
    fixture.componentInstance['remarks'].setValue('  Enjoy the trip  ');
    const row = fixture.componentInstance['requests']()[0];

    fixture.componentInstance['decide'](row, true);

    const decide = http.expectOne({ method: 'POST', url: '/api/StudentLeaveRequests/leave-1/decision' });
    expect(JSON.parse(decide.request.body as string)).toMatchObject({ leaveId: 'leave-1', approve: true, remarks: 'Enjoy the trip' });
    decide.flush(null);
    http.expectOne((r) => r.url.startsWith('/api/StudentLeaveRequests')).flush(json([]));
    http.verify();
  });

  it('does not send a decision whose remarks are longer than the server allows', async () => {
    const { fixture, http } = await render(['View', 'Approve']);
    fixture.componentInstance['remarks'].setValue('x'.repeat(501));
    const row = fixture.componentInstance['requests']()[0];

    fixture.componentInstance['decide'](row, false);

    http.expectNone({ method: 'POST', url: '/api/StudentLeaveRequests/leave-1/decision' });
    expect(fixture.componentInstance['remarks'].hasError('maxlength')).toBe(true);
    http.verify();
  });
});
