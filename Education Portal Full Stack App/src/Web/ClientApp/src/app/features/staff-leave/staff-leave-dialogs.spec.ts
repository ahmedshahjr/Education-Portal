import { describe, expect, it, vi } from 'vitest';
import { json, until } from '../../shared/testing/http-test-helpers';
import { renderDialog } from '../../shared/testing/render-dialog';
import { LeaveApplicationDto, LeaveType, UserDetailsDto } from '../../web-api-client';
import { StaffLeaveAllowanceDialog } from './staff-leave-allowance.dialog';
import { LeaveAnswer, StaffLeaveAnswerDialog } from './staff-leave-answer.dialog';
import { StaffLeaveApplyDialog } from './staff-leave-apply.dialog';

const refused = { status: 400, statusText: 'Bad Request' };

describe('StaffLeaveApplyDialog (integration)', () => {
  const render = () =>
    renderDialog(StaffLeaveApplyDialog, {
      campusId: 'campus-1',
      staff: [UserDetailsDto.fromJS({ id: 'staff-1', firstName: 'Ali', lastName: 'Khan' })],
    });
  const filled = { staffId: 'staff-1', type: LeaveType.Sick, startDate: '2026-12-21', endDate: '2026-12-22', reason: ' Fever ' };

  it.each([
    ['no staff member', { staffId: '' }, 'Choose a staff member.'],
    ['no first day', { startDate: '' }, 'Choose a day.'],
    ['no last day', { endDate: '' }, 'Choose a day.'],
    ['a last day before the first day', { startDate: '2026-12-22', endDate: '2026-12-20' }, 'The last day cannot be before the first day.'],
    ['no reason', { reason: '' }, 'Enter the reason.'],
  ])('does not send an application with %s', async (_case, change, message) => {
    const { fixture, element, http, submit } = render();
    fixture.componentInstance['form'].setValue({ ...filled, ...change });

    submit();

    await until(fixture, () => expect(element.textContent).toContain(message));
    http.expectNone('/api/Leave');
  });

  it('checks the last day again when the first day changes', () => {
    const { fixture } = render();
    const form = fixture.componentInstance['form'];
    form.setValue(filled);

    form.controls.startDate.setValue('2026-12-23');
    expect(form.controls.endDate.hasError('endsBeforeStart')).toBe(true);

    form.controls.startDate.setValue('2026-12-22');
    expect(form.valid).toBe(true);
  });

  it('refuses a reason over 500 characters', () => {
    const reason = render().fixture.componentInstance['form'].controls.reason;

    reason.setValue('a'.repeat(500));
    expect(reason.valid).toBe(true);
    reason.setValue('a'.repeat(501));
    expect(reason.valid).toBe(false);
  });

  it('sends the application of the campus, then closes', async () => {
    const { fixture, http, close, submit } = render();
    fixture.componentInstance['form'].setValue(filled);

    submit();

    const create = http.expectOne({ method: 'POST', url: '/api/Leave' });
    expect(JSON.parse(create.request.body as string)).toMatchObject({ staffId: 'staff-1', campusId: 'campus-1', type: 'Sick', startDate: '2026-12-21', endDate: '2026-12-22', reason: 'Fever' });
    create.flush(json('leave-2'));
    await vi.waitFor(() => expect(close).toHaveBeenCalledWith(true));
  });

  it('shows the server message and keeps what was typed', async () => {
    const { fixture, element, http, close, submit } = render();
    fixture.componentInstance['form'].setValue(filled);

    submit();
    http.expectOne('/api/Leave').flush(json({ errors: { startDate: ['The leave overlaps another one.'] } }), refused);

    await until(fixture, () => expect(element.textContent).toContain('The leave overlaps another one.'));
    expect(fixture.componentInstance['form'].getRawValue()).toEqual(filled);
    expect(close).not.toHaveBeenCalled();
  });
});

describe('StaffLeaveAllowanceDialog (integration)', () => {
  const render = () => renderDialog(StaffLeaveAllowanceDialog, { staffId: 'staff-1', staffName: 'Ali Khan', campusId: 'campus-1', year: 2026 });

  it.each(['', '-1', '367'])('refuses "%s" days', (days) => {
    const { element, http, type, submit } = render();

    type('days', days);
    submit();

    expect(element.textContent).toContain('Enter 0 to 366 days.');
    http.expectNone('/api/Leave/allowance');
  });

  it.each([0, 366])('saves %d days for the staff member, then closes', async (days) => {
    const { element, http, close, type, submit } = render();
    expect(element.textContent).toContain('Ali Khan · 2026');

    type('days', String(days));
    submit();

    const put = http.expectOne({ method: 'PUT', url: '/api/Leave/allowance' });
    expect(JSON.parse(put.request.body as string)).toMatchObject({ staffId: 'staff-1', campusId: 'campus-1', type: 'Annual', year: 2026, days });
    put.flush(json('allowance-1'));
    await vi.waitFor(() => expect(close).toHaveBeenCalledWith(true));
  });

  it('shows the server message and keeps the days', async () => {
    const { fixture, element, http, close, type, submit } = render();

    type('days', '25');
    submit();
    http.expectOne('/api/Leave/allowance').flush(json({ errors: { days: ['The year is closed.'] } }), refused);

    await until(fixture, () => expect(element.textContent).toContain('The year is closed.'));
    expect(fixture.componentInstance['form'].controls.days.value).toBe(25);
    expect(close).not.toHaveBeenCalled();
  });
});

describe('StaffLeaveAnswerDialog (integration)', () => {
  const render = (answer: LeaveAnswer) =>
    renderDialog(StaffLeaveAnswerDialog, { leave: LeaveApplicationDto.fromJS({ id: 'leave-1', staffName: 'Ali Khan', type: 'Sick' }), answer });

  it.each([
    ['approve', 'Approve this leave', true],
    ['reject', 'Reject this leave', false],
  ] as const)('sends the decision to %s with the remarks typed', async (answer, heading, approve) => {
    const { element, http, close, type, submit } = render(answer);
    expect(element.textContent).toContain(heading);
    expect(element.textContent).toContain('Ali Khan · Sick');

    type('text', ' Covered by the deputy ');
    submit();

    const decide = http.expectOne({ method: 'POST', url: '/api/Leave/leave-1/decision' });
    expect(JSON.parse(decide.request.body as string)).toEqual({ leaveId: 'leave-1', approve, remarks: 'Covered by the deputy' });
    decide.flush(null);
    await vi.waitFor(() => expect(close).toHaveBeenCalledWith(true));
  });

  it('decides without remarks', () => {
    const { http, submit } = render('approve');

    submit();

    expect(JSON.parse(http.expectOne('/api/Leave/leave-1/decision').request.body as string)).toEqual({ leaveId: 'leave-1', approve: true });
  });

  it.each(['', '   '])('does not cancel with the reason "%s"', (reason) => {
    const { element, http, type, submit } = render('cancel');

    type('text', reason);
    submit();

    expect(element.textContent).toContain('A reason is needed to cancel the leave.');
    http.expectNone('/api/Leave/leave-1/cancel');
  });

  it('cancels an approved leave with its reason', async () => {
    const { http, close, type, submit } = render('cancel');

    type('text', 'Returned early.');
    submit();

    const cancel = http.expectOne({ method: 'POST', url: '/api/Leave/leave-1/cancel' });
    expect(JSON.parse(cancel.request.body as string)).toEqual({ leaveId: 'leave-1', reason: 'Returned early.' });
    cancel.flush(null);
    await vi.waitFor(() => expect(close).toHaveBeenCalledWith(true));
  });

  it('shows the server message and keeps the reason', async () => {
    const { fixture, element, http, close, type, submit } = render('cancel');

    type('text', 'Returned early.');
    submit();
    http.expectOne('/api/Leave/leave-1/cancel').flush(json({ errors: { leaveId: ['The month is locked.'] } }), refused);

    await until(fixture, () => expect(element.textContent).toContain('The month is locked.'));
    expect(fixture.componentInstance['form'].controls.text.value).toBe('Returned early.');
    expect(close).not.toHaveBeenCalled();
  });
});
