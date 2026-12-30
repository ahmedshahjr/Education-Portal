import { describe, expect, it, vi } from 'vitest';
import { refusal, renderFormDialog } from '../finance-shared/finance-test-helpers';
import { LoanSettlementDialog } from './loan-settlement.dialog';

const isSettlement = (r: { url: string }) => r.url.startsWith('/api/EmployeeLoans/loan-1/settlement');
const typed = { type: 'EarlySettlement', settledOn: '2026-01-15', note: 'Receipt 12' };
const render = () => renderFormDialog(LoanSettlementDialog, { id: 'loan-1', loanNumber: 'LN-1', staffName: 'Ali Khan', remainingBalance: 1200 });

describe('LoanSettlementDialog (integration)', () => {
  it('names the loan with its balance, records the settlement and closes as saved', async () => {
    const { http, element, form, submit, close } = render();
    for (const text of ['LN-1', 'Ali Khan', '1200']) {
      expect(element.textContent).toContain(text);
    }
    form.setValue({ ...typed, type: 'FinalExitDeduction', note: ' Receipt 12 ' });
    submit();

    const post = http.expectOne(isSettlement);
    expect(JSON.parse(post.request.body as string)).toEqual(expect.objectContaining({ loanId: 'loan-1', type: 'FinalExitDeduction', note: 'Receipt 12' }));
    post.flush(null);
    await vi.waitFor(() => expect(close).toHaveBeenCalledWith(true));
  });

  it.each([
    ['no note', { note: '' }, 'Enter how the balance was repaid.'],
    ['a blank note', { note: '   ' }, 'Enter how the balance was repaid.'],
    ['a note longer than the server limit', { note: 'x'.repeat(501) }, 'Enter how the balance was repaid.'],
    ['no date', { settledOn: '' }, 'This field is required.'],
    ['a date in the future', { settledOn: '2999-01-01' }, 'The date cannot be in the future.'],
  ])('refuses %s before any request is sent', async (_, wrong, message) => {
    const { http, form, submit, shows } = render();
    form.setValue({ ...typed, ...wrong });

    submit();

    await shows(message);
    http.expectNone(isSettlement);
  });

  it('shows why the server refused the settlement and keeps what was typed', async () => {
    const { http, form, submit, shows, close } = render();
    form.setValue(typed);
    submit();

    http.expectOne(isSettlement).flush(...refusal('The payroll period is locked.'));

    await shows('The payroll period is locked.');
    expect(form.value).toEqual(typed);
    expect(close).not.toHaveBeenCalled();
  });
});
