import { describe, expect, it, vi } from 'vitest';
import { json, until } from '../../shared/testing/http-test-helpers';
import { renderDialog } from '../../shared/testing/render-dialog';
import { ShiftRoster, StaffAttendanceDto, StaffAttendanceStatus, StaffShiftHoursDto, UserDetailsDto } from '../../web-api-client';
import { StaffMarkDialog } from './staff-mark.dialog';
import { StaffShiftHoursDialog } from './staff-shift-hours.dialog';
import { StaffTimesDialog } from './staff-times.dialog';

const staff = [UserDetailsDto.fromJS({ id: 'staff-1', firstName: 'Ali', lastName: 'Khan' })];
const refused = { status: 400, statusText: 'Bad Request' };

describe('StaffMarkDialog (integration)', () => {
  const URL = '/api/StaffAttendance';
  const day = { campusId: 'campus-1', date: new Date('2026-12-21') };
  const mark = StaffAttendanceDto.fromJS({ id: 'mark-1', staffId: 'staff-1', staffName: 'Ali Khan', campusId: 'campus-1', date: '2026-12-21', status: 'Late', remarks: 'Bus delay' });
  const renderNew = () => renderDialog(StaffMarkDialog, { ...day, staff });
  const renderCorrection = () => renderDialog(StaffMarkDialog, { ...day, staff: [], mark });

  it('does not send a record while no staff member is chosen', () => {
    const { element, http, submit } = renderNew();

    submit();

    expect(element.textContent).toContain('Choose a staff member.');
    http.expectNone(URL);
  });

  it('records a mark without remarks, then closes', async () => {
    const { fixture, http, close, submit } = renderNew();
    fixture.componentInstance['form'].setValue({ staffId: 'staff-1', status: StaffAttendanceStatus.Absent, remarks: ' ' });

    submit();

    const create = http.expectOne({ method: 'POST', url: URL });
    expect(JSON.parse(create.request.body as string)).toEqual({ staffId: 'staff-1', campusId: 'campus-1', date: '2026-12-21', status: 'Absent' });
    create.flush(json('mark-2'));
    await vi.waitFor(() => expect(close).toHaveBeenCalledWith(true));
  });

  it('refuses remarks over 200 characters', () => {
    const { fixture, element, http, type, submit } = renderNew();
    fixture.componentInstance['form'].patchValue({ staffId: 'staff-1' });

    type('remarks', 'a'.repeat(200));
    expect(fixture.componentInstance['form'].valid).toBe(true);
    type('remarks', 'a'.repeat(201));
    submit();

    expect(element.textContent).toContain('Use at most 200 characters.');
    http.expectNone(URL);
  });

  it('names the staff member of a correction and offers no other one', () => {
    const { element } = renderCorrection();

    expect(element.textContent).toContain('Correct a recorded mark');
    expect(element.textContent).toContain('Ali Khan, ');
    expect(element.querySelector('[formcontrolname="staffId"]')).toBeNull();
  });

  it('asks for remarks before changing a recorded status', () => {
    const { fixture, element, http, submit } = renderCorrection();
    fixture.componentInstance['form'].patchValue({ status: StaffAttendanceStatus.Present, remarks: ' ' });

    submit();

    expect(element.textContent).toContain('Write in the remarks why the recorded mark is changed.');
    http.expectNone(URL);
  });

  it('asks again when only the status changes', () => {
    const { status, remarks } = renderCorrection().fixture.componentInstance['form'].controls;

    remarks.setValue('');
    expect(remarks.valid).toBe(true);
    status.setValue(StaffAttendanceStatus.Present);
    expect(remarks.hasError('reasonNeeded')).toBe(true);
  });

  it('shows the server message and keeps what was typed', async () => {
    const { fixture, element, http, close, type, submit } = renderCorrection();

    type('remarks', 'Checked by HR.');
    submit();
    http.expectOne(URL).flush(json({ errors: { date: ['The month is locked.'] } }), refused);

    await until(fixture, () => expect(element.textContent).toContain('The month is locked.'));
    expect(fixture.componentInstance['form'].controls.remarks.value).toBe('Checked by HR.');
    expect(close).not.toHaveBeenCalled();
  });
});

describe('StaffShiftHoursDialog (integration)', () => {
  const URL = '/api/StaffAttendance/shift-hours';
  const render = () =>
    renderDialog(StaffShiftHoursDialog, { campusId: 'campus-1', hours: [StaffShiftHoursDto.fromJS({ shift: 'Night', startTime: '20:00:00', endTime: '04:00:00' })] });

  it.each([
    ['08:00', '08:00', 'The shift cannot start and end at the same time.'],
    ['', '13:00', 'Enter a time.'],
    ['08:00', '', 'Enter a time.'],
  ])('refuses a shift from "%s" to "%s"', (start, end, message) => {
    const { element, http, type, submit } = render();

    type('end', end);
    type('start', start);
    submit();

    expect(element.textContent).toContain(message);
    http.expectNone(URL);
  });

  it('starts from the hours a shift has now', () => {
    const page = render().fixture.componentInstance;

    page['showHours'](ShiftRoster.Night);

    expect(page['form'].getRawValue()).toMatchObject({ start: '20:00', end: '04:00' });
  });

  it('saves the hours of the campus, then closes', async () => {
    const { http, close, type, submit } = render();

    type('start', '07:30');
    submit();

    const put = http.expectOne({ method: 'PUT', url: URL });
    expect(JSON.parse(put.request.body as string)).toEqual({ campusId: 'campus-1', shift: 'Morning', startTime: '07:30:00', endTime: '13:00:00' });
    put.flush(null);
    await vi.waitFor(() => expect(close).toHaveBeenCalledWith(true));
  });

  it('shows the server message and keeps the hours', async () => {
    const { fixture, element, http, close, type, submit } = render();

    type('start', '07:30');
    submit();
    http.expectOne(URL).flush(json({ errors: { campusId: ['You cannot change this campus.'] } }), refused);

    await until(fixture, () => expect(element.textContent).toContain('You cannot change this campus.'));
    expect(fixture.componentInstance['form'].controls.start.value).toBe('07:30');
    expect(close).not.toHaveBeenCalled();
  });
});

describe('StaffTimesDialog (integration)', () => {
  const URL = '/api/StaffAttendance/times';
  const render = () => renderDialog(StaffTimesDialog, { campusId: 'campus-1', date: '2026-12-21', staff });

  it.each([
    ['no staff member', { staffId: '', checkIn: '08:00', checkOut: '' }, 'Choose a staff member.'],
    ['a check-out before the check-in', { staffId: 'staff-1', checkIn: '09:00', checkOut: '08:00' }, 'The check-out cannot be before the check-in.'],
    ['no time at all', { staffId: 'staff-1', checkIn: '', checkOut: '' }, 'Enter a check-in or a check-out time.'],
  ])('refuses %s', (_case, value, message) => {
    const { fixture, element, http, submit } = render();
    fixture.componentInstance['form'].setValue(value);

    submit();

    expect(element.textContent).toContain(message);
    http.expectNone(URL);
  });

  it('records one time alone, then closes', async () => {
    const { fixture, http, close, submit } = render();
    fixture.componentInstance['form'].setValue({ staffId: 'staff-1', checkIn: '', checkOut: '14:30' });

    submit();

    const post = http.expectOne({ method: 'POST', url: URL });
    expect(JSON.parse(post.request.body as string)).toEqual({ staffId: 'staff-1', campusId: 'campus-1', date: '2026-12-21', checkOutTime: '14:30:00' });
    post.flush(null);
    await vi.waitFor(() => expect(close).toHaveBeenCalledWith(true));
  });

  it('shows the server message and keeps the times', async () => {
    const { fixture, element, http, close, submit } = render();
    fixture.componentInstance['form'].setValue({ staffId: 'staff-1', checkIn: '08:00', checkOut: '14:30' });

    submit();
    http.expectOne(URL).flush(json({ errors: { staffId: ['Record the attendance first.'] } }), refused);

    await until(fixture, () => expect(element.textContent).toContain('Record the attendance first.'));
    expect(fixture.componentInstance['form'].controls.checkIn.value).toBe('08:00');
    expect(close).not.toHaveBeenCalled();
  });
});
