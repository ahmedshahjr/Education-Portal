import { describe, expect, it, vi } from 'vitest';
import { json } from '../../shared/testing/http-test-helpers';
import { refusal, renderFormDialog } from '../finance-shared/finance-test-helpers';
import { BankPayoutDialog } from './bank-payout.dialog';

const URL = '/api/Accounting/payouts';
const typed = { campusId: 'c-1', reference: 'GW-0001', paidOn: new Date(2026, 11, 10), amount: 300 };
const render = () => renderFormDialog(BankPayoutDialog, { campuses: [{ id: 'c-1', name: 'Main campus' }], campusId: '' });

describe('BankPayoutDialog (integration)', () => {
  it('records the payout with its trimmed reference and closes as saved', async () => {
    const { http, form, submit, close } = render();
    form.setValue({ ...typed, reference: ' GW-0001 ' });
    submit();

    const post = http.expectOne(URL);
    expect(JSON.parse(post.request.body as string)).toEqual(expect.objectContaining({ campusId: 'c-1', reference: 'GW-0001', amount: 300 }));
    post.flush(json('p-1'));
    await vi.waitFor(() => expect(close).toHaveBeenCalledWith(true));
  });

  it.each([
    ['no campus', { campusId: '' }, 'Choose a campus.'],
    ['no reference', { reference: '' }, 'Enter the reference from the statement.'],
    ['a reference longer than the server limit', { reference: 'x'.repeat(61) }, 'The reference is at most 60 characters.'],
    ['no date', { paidOn: null }, 'Choose a date.'],
    ['a zero amount', { amount: 0 }, 'The amount must be more than zero.'],
  ])('refuses %s before any request is sent', async (_, wrong, message) => {
    const { http, form, submit, shows } = render();
    form.setValue({ ...typed, ...wrong });

    submit();

    await shows(message);
    http.expectNone(URL);
  });

  it('shows the server message when a duplicate reference is refused, and keeps what was typed', async () => {
    const { http, form, submit, shows, close } = render();
    form.setValue(typed);
    submit();

    http.expectOne(URL).flush(...refusal('A payout with this reference is already recorded for the school.'));

    await shows('already recorded');
    expect(form.value).toEqual(typed);
    expect(close).not.toHaveBeenCalled();
  });
});
