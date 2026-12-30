import { describe, expect, it, vi } from 'vitest';
import { json } from '../../shared/testing/http-test-helpers';
import { renderDialog } from '../../shared/testing/render-dialog';
import { StaffSecureDetailsDialog } from './staff-secure-details.dialog';

const URL = '/api/StaffProfiles/staff-3/secure-details';
const open = () => renderDialog(StaffSecureDetailsDialog, { staffId: 'staff-3' });

describe('StaffSecureDetailsDialog', () => {
  it('sends the staff id and the bank account, and closes with saved', async () => {
    const { http, close, type, submit } = open();
    type('regionalStaffId', 'EMP-77');
    type('iban', 'GB82 WEST 1234 5698 7654 32');

    submit();

    const request = http.expectOne(URL);
    expect(JSON.parse(request.request.body as string)).toEqual({ id: 'staff-3', regionalStaffId: 'EMP-77', iban: 'GB82 WEST 1234 5698 7654 32' });
    request.flush(null);
    await vi.waitFor(() => expect(close).toHaveBeenCalledWith(true));
  });

  it('leaves out the value of an empty field', () => {
    const { http, type, submit } = open();
    type('regionalStaffId', 'EMP-77');

    submit();

    expect(JSON.parse(http.expectOne(URL).request.body as string)).toEqual({ id: 'staff-3', regionalStaffId: 'EMP-77' });
  });

  it.each([
    ['iban', 'DE00 1234', 'Enter a valid IBAN'],
    ['regionalStaffId', 'EMP 77!', 'Use letters, digits and dashes'],
  ])('sends nothing for a wrong %s and says why', (field, value, message) => {
    const { http, element, type, submit } = open();
    type(field, value);

    submit();

    http.expectNone(URL);
    expect(element.querySelector('mat-error')!.textContent).toContain(message);
  });

  it('sends nothing when both fields are empty and says so', () => {
    const { http, element, submit } = open();

    submit();

    http.expectNone(URL);
    expect(element.querySelector('[role="alert"]')!.textContent).toContain('Enter a staff ID or a bank account.');
  });

  it('shows why the server refused and keeps what was typed', async () => {
    const { fixture, http, close, element, type, submit } = open();
    type('regionalStaffId', 'EMP-77');
    submit();

    http.expectOne(URL).flush(json({ errors: { RegionalStaffId: ['This staff ID is already used.'] } }), { status: 400, statusText: 'Bad Request' });

    await vi.waitFor(() => {
      fixture.detectChanges();
      expect(element.querySelector('[role="alert"]')?.textContent).toContain('This staff ID is already used.');
    });
    expect(element.querySelector('input')!.value).toBe('EMP-77');
    expect(close).not.toHaveBeenCalled();
  });
});
