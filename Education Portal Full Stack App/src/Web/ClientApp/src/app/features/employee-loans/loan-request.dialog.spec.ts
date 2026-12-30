import { signal } from '@angular/core';
import { describe, expect, it, vi } from 'vitest';
import { json } from '../../shared/testing/http-test-helpers';
import { refusal, renderFormDialog } from '../finance-shared/finance-test-helpers';
import { LoanRequestDialog } from './loan-request.dialog';

const URL = '/api/EmployeeLoans';
const typed = { staffId: 'staff-1', principal: 1000, installmentCount: 12, startMonth: '2027-01', reason: 'Travel' };
const render = () =>
  renderFormDialog(LoanRequestDialog, { campusId: 'campus-1', campusName: 'Main campus', staff: signal([{ id: 'staff-1', firstName: 'Ali', lastName: 'Khan' }]) });

describe('LoanRequestDialog (integration)', () => {
  it('requests the loan on the campus with its trimmed reason and closes as saved', async () => {
    const { http, element, form, submit, close } = render();
    expect(element.textContent).toContain('Main campus');
    form.setValue({ ...typed, reason: ' Travel ' });
    submit();
    submit();

    const post = http.expectOne(URL);
    const body = JSON.parse(post.request.body as string);
    expect(body).toEqual(expect.objectContaining({ campusId: 'campus-1', staffId: 'staff-1', principal: 1000, installmentCount: 12, reason: 'Travel' }));
    expect(body.startRecoveryMonth).toContain('2027-01-01');
    post.flush(json('loan-2'));
    await vi.waitFor(() => expect(close).toHaveBeenCalledWith(true));
  });

  it.each([
    ['no staff member', { staffId: '' }, 'This field is required.'],
    ['a zero principal', { principal: 0 }, 'Enter an amount above zero.'],
    ['a principal above the server limit', { principal: 10_000_001 }, 'The principal is too large.'],
    ['no instalment', { installmentCount: 0 }, 'Enter 1 to 120 instalments.'],
    ['more than 120 instalments', { installmentCount: 121 }, 'Enter 1 to 120 instalments.'],
    ['no first month', { startMonth: '' }, 'This field is required.'],
    ['no reason', { reason: '' }, 'This field is required.'],
    ['a reason longer than the server limit', { reason: 'x'.repeat(501) }, 'This field is required.'],
  ])('refuses %s before any request is sent', async (_, wrong, message) => {
    const { http, form, submit, shows } = render();
    form.setValue({ ...typed, ...wrong });

    submit();

    await shows(message);
    http.expectNone(URL);
  });

  it('shows why the server refused the loan and keeps what was typed', async () => {
    const { http, form, submit, shows, close } = render();
    form.setValue(typed);
    submit();

    http.expectOne(URL).flush(...refusal('The staff member already has a pending loan.'));

    await shows('The staff member already has a pending loan.');
    expect(form.value).toEqual(typed);
    expect(close).not.toHaveBeenCalled();
  });
});
