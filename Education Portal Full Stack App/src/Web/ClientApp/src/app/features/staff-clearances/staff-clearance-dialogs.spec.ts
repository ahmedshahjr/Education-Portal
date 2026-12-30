import { describe, expect, it, vi } from 'vitest';
import { json, until } from '../../shared/testing/http-test-helpers';
import { renderDialog } from '../../shared/testing/render-dialog';
import { ClearanceStatus, ClearanceType, StaffClearanceDto, UserDetailsDto } from '../../web-api-client';
import { StaffClearanceRecordDialog } from './staff-clearance-record.dialog';
import { StaffClearanceStatusDialog } from './staff-clearance-status.dialog';

const RECORD_URL = '/api/StaffClearances';
const STATUS_URL = '/api/StaffClearances/clearance-1/status';

describe('StaffClearanceRecordDialog (integration)', () => {
  const render = () =>
    renderDialog(StaffClearanceRecordDialog, {
      campusId: 'campus-1',
      staff: [UserDetailsDto.fromJS({ id: 'staff-1', firstName: 'Ali', lastName: 'Khan' })],
    });

  it('sends nothing and shows the message while no staff member is chosen', () => {
    const { element, http, submit } = render();

    submit();

    expect(element.textContent).toContain('Choose a staff member.');
    http.expectNone(RECORD_URL);
  });

  it('records a clearance for a staff member on the chosen campus, then closes', async () => {
    const { fixture, http, close, submit } = render();
    fixture.componentInstance['form'].setValue({ staffId: 'staff-1', type: ClearanceType.PoliceClearance });

    submit();

    const create = http.expectOne({ method: 'POST', url: RECORD_URL });
    expect(JSON.parse(create.request.body as string)).toMatchObject({ staffId: 'staff-1', campusId: 'campus-1', type: 'PoliceClearance' });
    create.flush(json('clearance-1'));
    await vi.waitFor(() => expect(close).toHaveBeenCalledWith(true));
  });

  it('shows the server message and keeps the choice', async () => {
    const { fixture, element, http, close, submit } = render();
    fixture.componentInstance['form'].setValue({ staffId: 'staff-1', type: ClearanceType.WorkPermit });

    submit();
    http.expectOne(RECORD_URL).flush(json({ errors: { type: ['This clearance is already recorded.'] } }), { status: 400, statusText: 'Bad Request' });

    await until(fixture, () => expect(element.textContent).toContain('This clearance is already recorded.'));
    expect(fixture.componentInstance['form'].getRawValue()).toEqual({ staffId: 'staff-1', type: 'WorkPermit' });
    expect(close).not.toHaveBeenCalled();
  });
});

describe('StaffClearanceStatusDialog (integration)', () => {
  const render = (canVerify = true, status = ClearanceStatus.Pending) =>
    renderDialog(StaffClearanceStatusDialog, {
      clearance: StaffClearanceDto.fromJS({ id: 'clearance-1', staffName: 'Ali Khan', type: 'DrivingLicence', status: 'Pending' }),
      staffName: 'Ali Khan',
      status,
      canVerify,
    });

  it('names the staff member and the clearance', () => {
    expect(render().element.textContent).toContain('Ali Khan · Driving licence');
  });

  it.each(['', '2020-01-01', new Date().toISOString().slice(0, 10)])('refuses to verify with the expiry date "%s", which is not after today', (expiry) => {
    const { fixture, element, http, submit } = render(true, ClearanceStatus.Verified);
    fixture.componentInstance['form'].controls.expiry.setValue(expiry);

    submit();

    expect(element.textContent).toContain('Enter an expiry date after today to verify a clearance.');
    http.expectNone(STATUS_URL);
  });

  it('checks the expiry date again when the status changes', () => {
    const { fixture } = render();
    const { status, expiry } = fixture.componentInstance['form'].controls;
    expect(expiry.valid).toBe(true);

    status.setValue(ClearanceStatus.Verified);
    expect(expiry.hasError('expiryRequired')).toBe(true);

    expiry.setValue('2999-01-01');
    expect(expiry.hasError('expiryRequired')).toBe(false);
  });

  it.each([true, false])('offers Verified to a user only with the Approve right (%s)', (canVerify) => {
    expect(render(canVerify).fixture.componentInstance['statuses'].includes(ClearanceStatus.Verified)).toBe(canVerify);
  });

  it('sends a verified status with its expiry date, then closes', async () => {
    const { fixture, http, close, submit } = render();
    fixture.componentInstance['form'].setValue({ status: ClearanceStatus.Verified, expiry: '2999-06-30' });

    submit();

    const update = http.expectOne({ method: 'PUT', url: STATUS_URL });
    expect(JSON.parse(update.request.body as string)).toMatchObject({ status: 'Verified', expiryDate: '2999-06-30' });
    update.flush(null);
    await vi.waitFor(() => expect(close).toHaveBeenCalledWith(true));
  });

  it('shows the server message and keeps the values', async () => {
    const { fixture, element, http, close, submit } = render();
    fixture.componentInstance['form'].setValue({ status: ClearanceStatus.Failed, expiry: '' });

    submit();
    http.expectOne(STATUS_URL).flush(json({ errors: { status: ['The clearance has changed.'] } }), { status: 400, statusText: 'Bad Request' });

    await until(fixture, () => expect(element.textContent).toContain('The clearance has changed.'));
    expect(fixture.componentInstance['form'].controls.status.value).toBe('Failed');
    expect(close).not.toHaveBeenCalled();
  });
});
