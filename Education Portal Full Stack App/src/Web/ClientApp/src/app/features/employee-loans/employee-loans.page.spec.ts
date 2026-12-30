import { afterEach, describe, expect, it, vi } from 'vitest';
import { buttonWithText } from '../../shared/testing/http-test-helpers';
import { confirmQuestion, openedDialog } from '../finance-shared/finance-test-helpers';
import { hrRights, json, renderHrPage } from '../../shared/testing/hr-page-test-helpers';
import { EmployeeLoansPage } from './employee-loans.page';
import { filterColumn } from '../../shared/testing/column-filter';

const CAMPUS = 'campus-1';

const loan = {
  id: 'loan-1',
  staffId: 'staff-1',
  staffName: 'Ali Khan',
  campusId: CAMPUS,
  principal: 1200,
  installmentCount: 2,
  startRecoveryMonth: '2027-01-01',
  reason: 'Medical',
  status: 'Pending',
  remainingBalance: 1200,
  installments: [
    { number: 1, dueMonth: '2027-01-01', amount: 600, isRecovered: false },
    { number: 2, dueMonth: '2027-02-01', amount: 600, isRecovered: false },
  ],
};

const renderLoans = (grants: string[], rows: unknown[] = [loan]) =>
  renderHrPage(EmployeeLoansPage, grants, '/api/EmployeeLoans', rows, CAMPUS);

afterEach(() => document.querySelectorAll('.cdk-overlay-container').forEach((overlay) => overlay.remove()));

describe('EmployeeLoansPage (integration)', () => {
  it('shows the loans of the campus with their balance and status', async () => {
    const { fixture, http } = await renderLoans(['View']);

    const text = fixture.nativeElement.textContent as string;
    expect(text).toContain('Ali Khan');
    expect(text).toContain('1200');
    expect(text).toContain('Pending');
    expect(text).toContain('Main campus');
    http.verify();
  });

  it('hides the request button and the decision buttons from a user with View only', async () => {
    const { fixture, http } = await renderLoans(['View']);

    expect(buttonWithText(fixture.nativeElement, 'Request loan')).toBeUndefined();
    const buttons = Array.from(fixture.nativeElement.querySelectorAll('td button') as NodeListOf<HTMLButtonElement>).map((b) => b.textContent?.trim());
    expect(buttons).toEqual(['Schedule']);
    http.verify();
  });

  it('shows approve and reject only for a pending loan to a user with Approve', async () => {
    const { fixture, http } = await renderLoans(['View', 'Approve'], [loan, { ...loan, id: 'loan-2', status: 'Active' }]);

    const buttons = Array.from(fixture.nativeElement.querySelectorAll('td button') as NodeListOf<HTMLButtonElement>).map((b) => b.textContent?.trim());
    expect(buttons).toEqual(['Schedule', 'Approve', 'Reject', 'Schedule']);
    http.verify();
  });

  it('requests a loan on the campus of the list for one of its staff, then reloads the list', async () => {
    const { fixture, http } = await renderLoans(['View', 'Create']);

    buttonWithText(fixture.nativeElement, 'Request loan')!.click();
    const dialog = await openedDialog(fixture);
    expect(dialog.element.textContent).toContain('Main campus');
    dialog.element.querySelector<HTMLElement>('mat-select[formcontrolname="staffId"] .mat-mdc-select-trigger')!.click();
    fixture.detectChanges();
    const options = Array.from(document.querySelectorAll('mat-option')).map((o) => o.textContent?.trim());
    expect(options).toEqual(['Ali Khan']);
    dialog.form.patchValue({ staffId: 'staff-1', principal: 1000, reason: 'Travel' });
    dialog.submit();

    const post = http.expectOne((r) => r.method === 'POST' && r.url === '/api/EmployeeLoans');
    expect(JSON.parse(post.request.body as string)).toEqual(expect.objectContaining({ campusId: CAMPUS, staffId: 'staff-1' }));
    post.flush(json('loan-2'));
    (await vi.waitFor(() => http.expectOne((r) => r.method === 'GET' && r.url.startsWith('/api/EmployeeLoans')))).flush(json([loan]));
    http.verify();
  });

  it.each([
    ['Approve', true],
    ['Reject', false],
  ])('asks first, then sends the decision: %s', async (label, approve) => {
    const { fixture, http } = await renderLoans(['View', 'Approve'], [{ ...loan, loanNumber: 'LN-1' }]);

    buttonWithText(fixture.nativeElement, label)!.click();
    http.expectNone((r) => r.method === 'POST');
    const question = await confirmQuestion(fixture, label);
    expect(question).toContain('LN-1');
    expect(question).toContain('Ali Khan');

    const post = await vi.waitFor(() => http.expectOne((r) => r.method === 'POST' && r.url.startsWith('/api/EmployeeLoans/loan-1/decision')));
    expect(JSON.parse(post.request.body as string)).toEqual({ loanId: 'loan-1', approve });
    post.flush(null);
    (await vi.waitFor(() => http.expectOne((r) => r.method === 'GET' && r.url.startsWith('/api/EmployeeLoans')))).flush(json([]));
    http.verify();
  });

  it('settles an active loan for a user with Approve, then reloads the list', async () => {
    const { fixture, http } = await renderLoans(['View', 'Approve'], [{ ...loan, loanNumber: 'LN-1', status: 'Active' }]);
    const element = fixture.nativeElement as HTMLElement;
    element.querySelector<HTMLButtonElement>('td button')!.click();
    fixture.detectChanges();

    buttonWithText(element, 'Settle balance')!.click();
    const dialog = await openedDialog(fixture);
    expect(dialog.element.textContent).toContain('LN-1');
    dialog.form.patchValue({ note: 'Receipt 12' });
    dialog.submit();

    http.expectOne((r) => r.method === 'POST' && r.url.startsWith('/api/EmployeeLoans/loan-1/settlement')).flush(null);
    (await vi.waitFor(() => http.expectOne((r) => r.method === 'GET' && r.url.startsWith('/api/EmployeeLoans')))).flush(json([]));
    http.verify();
  });

  it('offers no settlement of an active loan to a user with View only', async () => {
    const { fixture, http } = await renderLoans(['View'], [{ ...loan, status: 'Active' }]);
    const element = fixture.nativeElement as HTMLElement;
    element.querySelector<HTMLButtonElement>('td button')!.click();
    fixture.detectChanges();

    expect(element.textContent).toContain('Schedule of loan');
    expect(buttonWithText(element, 'Settle balance')).toBeUndefined();
    http.verify();
  });

  it('shows no settlement button for a settled loan and lists the recorded settlement', async () => {
    const settled = {
      ...loan,
      status: 'Settled',
      remainingBalance: 0,
      adjustment: { type: 'EarlySettlement', amount: 1200, settledOn: '2027-01-15', note: 'Receipt 12' },
    };
    const { fixture, http } = await renderLoans(['View', 'Approve'], [settled]);
    const element = fixture.nativeElement as HTMLElement;

    element.querySelector<HTMLButtonElement>('td button')!.click();
    fixture.detectChanges();

    expect(buttonWithText(element, 'Settle balance')).toBeUndefined();
    expect(element.textContent).toContain('Early settlement');
    expect(element.textContent).toContain('Receipt 12');
    http.verify();
  });

  it('filters the loans by employee and status from the column headers', async () => {
    const { fixture, http } = await renderLoans(['View'], [loan, { ...loan, id: 'loan-2', staffName: 'Sara Malik', status: 'Active' }]);
    const rows = () => [...(fixture.nativeElement as HTMLElement).querySelectorAll('tbody tr')].map((row) => row.textContent ?? '');

    await filterColumn(fixture, 'Status', 'Active');
    expect(rows()).toHaveLength(1);
    expect(rows()[0]).toContain('Sara Malik');

    await filterColumn(fixture, 'Employee', 'Ali Khan');
    expect(rows()).toHaveLength(0);
    http.verify();
  });

  it('settles the loan whose schedule is open', async () => {
    const active = { ...loan, loanNumber: 'LN-1', status: 'Active' };
    const { fixture, http } = await renderLoans(['View', 'Approve'], [active, { ...active, id: 'loan-2', loanNumber: 'LN-2' }]);
    const element = fixture.nativeElement as HTMLElement;
    const schedules = [...element.querySelectorAll<HTMLButtonElement>('button')].filter((b) => b.textContent?.trim() === 'Schedule');

    schedules[0].click();
    fixture.detectChanges();
    expect(element.textContent).toContain('Schedule of loan LN-1');

    schedules[1].click();
    fixture.detectChanges();
    expect(element.textContent).toContain('Schedule of loan LN-2');
    expect(element.textContent).not.toContain('Schedule of loan LN-1');
    buttonWithText(element, 'Settle balance')!.click();
    const dialog = await openedDialog(fixture);
    expect(dialog.element.textContent).toContain('LN-2');
    expect(dialog.form.get('note')?.value).toBe('');
    http.verify();
  });
});
