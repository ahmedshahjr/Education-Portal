import { afterEach, describe, expect, it } from 'vitest';
import { expectCancelToAsk, renderFormDialog } from '../../shared/testing/form-test-helpers';
import { json, until } from '../../shared/testing/http-test-helpers';
import { pickOption } from '../../shared/testing/render-dialog';
import { LendCopyDialog } from './lend-copy.dialog';
import { LibraryRulesDialog } from './library-rules.dialog';
import { BARCODE_MAX_LENGTH, REASON_MAX_LENGTH } from './library.logic';
import { LoanBarcodeData, LoanBarcodeDialog } from './loan-barcode.dialog';
import { WriteOffCopyDialog } from './write-off-copy.dialog';

const refused = { status: 400, statusText: 'Bad Request' };
const problem = (message: string) => json({ title: 'Validation', status: 400, errors: { Barcode: [message] } });

afterEach(() => document.querySelectorAll('.cdk-overlay-container').forEach((overlay) => overlay.replaceChildren()));

describe('LendCopyDialog', () => {
  const borrowers = (type: string) => `/api/Library/borrowers?campusId=c-1&borrowerType=${type}`;
  const open = () => renderFormDialog(LendCopyDialog, { campusId: 'c-1' });

  it('lends the copy to the chosen student', async () => {
    const { fixture, http, element, form, submit, close } = open();
    http.expectOne(borrowers('Student')).flush(json([{ id: 'p-1', name: 'Zain Ali' }]));
    form.patchValue({ barcode: ' DUNE-1 ' });
    await pickOption(element, 'borrowerId', 'Zain Ali');

    submit();

    const post = http.expectOne({ method: 'POST', url: '/api/Library/loans' });
    expect(JSON.parse(post.request.body as string)).toEqual({ campusId: 'c-1', barcode: 'DUNE-1', borrowerId: 'p-1', borrowerType: 'Student' });
    post.flush(json('l-1'));
    await until(fixture, () => expect(close).toHaveBeenCalledWith(true));
  });

  it('empties the choice and offers the staff when the borrower is a staff member', async () => {
    const { fixture, http, element, form } = open();
    const late = http.expectOne(borrowers('Student'));
    form.patchValue({ borrowerId: 'p-1' });

    form.patchValue({ borrowerType: 'Staff' });

    expect(form.value.borrowerId).toBe('');
    http.expectOne(borrowers('Staff')).flush(json([]));
    late.flush(json([{ id: 'p-1', name: 'Zain Ali' }]));
    await until(fixture, () => expect(element.textContent).toContain('No borrowers on this campus'));
  });

  it('sends nothing without a barcode and a borrower, and says why', () => {
    const { http, submit, messages } = open();

    submit();

    expect(messages()).toEqual(['Enter the barcode of the copy.', 'Choose who borrows the copy.']);
    http.expectNone({ method: 'POST' });
  });

  it('asks before typed changes are lost', () => expectCancelToAsk(open()));
});

describe('LoanBarcodeDialog', () => {
  const open = (kind: LoanBarcodeData['kind'], barcode = '') => renderFormDialog(LoanBarcodeDialog, { kind, campusId: 'c-1', barcode });

  it.each([
    ['return', 'Take a copy back', '/api/Library/loans/return'],
    ['settleFine', 'Pay an overdue fine', '/api/Library/loans/fine/settle'],
  ] as const)('%s sends the barcode and closes', async (kind, heading, url) => {
    const { fixture, http, element, form, submit, close } = open(kind);
    expect(element.querySelector('h2')!.textContent).toBe(heading);
    form.setValue({ barcode: ' BK-300 ' });

    submit();

    const post = http.expectOne({ method: 'POST', url });
    expect(JSON.parse(post.request.body as string)).toEqual({ campusId: 'c-1', barcode: 'BK-300' });
    post.flush(json(5));
    await until(fixture, () => expect(close).toHaveBeenCalledWith(true));
  });

  it.each(['', '   ', 'x'.repeat(BARCODE_MAX_LENGTH + 1)])('sends nothing for the barcode "%s"', (barcode) => {
    const { http, submit, messages } = open('return', barcode);

    submit();

    expect(messages()).toEqual(['Enter the barcode of the copy.']);
    http.expectNone(() => true);
  });

  it('stays open and shows why when the server refuses', async () => {
    const { fixture, http, submit, messages, close } = open('return', 'BK-1');

    submit();
    http.expectOne('/api/Library/loans/return').flush(problem('This copy is not on loan.'), refused);

    await until(fixture, () => expect(messages()).toEqual(['This copy is not on loan.']));
    expect(close).not.toHaveBeenCalled();
  });
});

describe('WriteOffCopyDialog', () => {
  const open = (onLoan: boolean) => renderFormDialog(WriteOffCopyDialog, { campusId: 'c-1', barcode: 'DUNE-1', onLoan });

  it.each([
    ['a lost loan', true, '/api/Library/loans/lost', {}],
    ['a copy on the shelf, with its condition', false, '/api/Library/copies/write-off', { status: 'Damaged' }],
  ])('writes off %s', async (_, onLoan, url, extra) => {
    const { fixture, http, element, form, submit, close } = open(onLoan);
    expect(element.textContent).toContain('DUNE-1');
    expect(element.querySelector('mat-select') === null).toBe(onLoan);
    form.patchValue({ reason: ' Water damage ' });

    submit();

    const post = http.expectOne({ method: 'POST', url });
    expect(JSON.parse(post.request.body as string)).toEqual({ campusId: 'c-1', barcode: 'DUNE-1', reason: 'Water damage', ...extra });
    post.flush(onLoan ? json(12) : null);
    await until(fixture, () => expect(close).toHaveBeenCalledWith(true));
  });

  it.each(['', '   ', 'x'.repeat(REASON_MAX_LENGTH + 1)])('sends nothing for the reason "%s"', (reason) => {
    const { http, form, submit, messages } = open(true);
    form.patchValue({ reason });

    submit();

    expect(messages()).toEqual(['Enter the reason for the write-off.']);
    http.expectNone(() => true);
  });

  it('asks before typed changes are lost', () => expectCancelToAsk(open(false)));
});

describe('LibraryRulesDialog', () => {
  const URL = '/api/Library/settings';
  const rules = { maxStudentLoans: 2, maxStaffLoans: 5, loanDays: 14, dailyFine: 1, fineCap: 20 };
  const open = async () => {
    const dialog = renderFormDialog(LibraryRulesDialog, null);
    dialog.http.expectOne(URL).flush(json(rules));
    await until(dialog.fixture, () => expect(dialog.form.value).toEqual(rules));
    return dialog;
  };

  it('shows the rules of the school and sends the changed ones', async () => {
    const { fixture, http, form, submit, close } = await open();
    form.patchValue({ loanDays: 7, dailyFine: 2 });

    submit();

    const put = http.expectOne({ method: 'PUT', url: URL });
    expect(JSON.parse(put.request.body as string)).toEqual({ ...rules, loanDays: 7, dailyFine: 2 });
    put.flush(null);
    await until(fixture, () => expect(close).toHaveBeenCalledWith(true));
  });

  it.each([
    ['no loans for a student', { maxStudentLoans: 0 }, 'Enter a number from 1 to 50.'],
    ['too many loans for staff', { maxStaffLoans: 51 }, 'Enter a number from 1 to 50.'],
    ['a period over the limit', { loanDays: 91 }, 'Enter a number from 1 to 90.'],
    ['a negative fine', { dailyFine: -1 }, 'Enter a number from 0 to 1000.'],
    ['an emptied cap', { fineCap: null }, 'Enter a number from 0 to 10000.'],
  ])('sends nothing for %s and says why', async (_, wrong, message) => {
    const { http, form, submit, messages } = await open();
    form.patchValue(wrong);

    submit();

    expect(messages()).toEqual([message]);
    http.expectNone({ method: 'PUT' });
  });

  it('saves nothing over rules it could not read', async () => {
    const { fixture, http, form, submit, messages } = renderFormDialog(LibraryRulesDialog, null);
    http.expectOne(URL).flush(problem('Not available.'), refused);
    await until(fixture, () => expect(messages()).toEqual(['Not available.']));
    form.setValue(rules);

    submit();

    http.expectNone({ method: 'PUT' });
  });
});
