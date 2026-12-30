import { describe, expect, it } from 'vitest';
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

  it('hides the request form and the decision buttons from a user with View only', async () => {
    const { fixture, http } = await renderLoans(['View']);

    expect(fixture.nativeElement.querySelectorAll('form').length).toBe(1);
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

  it('does not send a loan with more than 120 instalments', async () => {
    const { fixture, http } = await renderLoans(['View', 'Create']);

    const page = fixture.componentInstance;
    page['form'].patchValue({ staffId: 'staff-1', principal: 1000, installmentCount: 121, reason: 'Travel' });
    page['request']();
    fixture.detectChanges();

    http.expectNone((r) => r.method === 'POST' && r.url.startsWith('/api/EmployeeLoans'));
    expect(page['form'].controls.installmentCount.invalid).toBe(true);
    http.verify();
  });

  it('lists the staff in the dropdown of the request form', async () => {
    const { fixture, http } = await renderLoans(['View', 'Create']);
    
    (fixture.nativeElement as HTMLElement).querySelector<HTMLElement>('mat-select[formcontrolname="staffId"] .mat-mdc-select-trigger')!.click();
    fixture.detectChanges();

    const options = Array.from(document.querySelectorAll('mat-option')).map((o) => o.textContent?.trim());
    expect(options).toEqual(['Ali Khan']);
    http.verify();
  });

  it('offers to settle an active loan to a user with Approve only, and checks the note before sending', async () => {
    const active = { ...loan, status: 'Active' };
    const { fixture, http } = await renderLoans(['View', 'Approve'], [active]);
    const element = fixture.nativeElement as HTMLElement;

    element.querySelector<HTMLButtonElement>('td button')!.click();
    fixture.detectChanges();
    element.querySelector<HTMLButtonElement>('app-loan-settlement-form button[type="submit"]')!.click();
    fixture.detectChanges();

    http.expectNone((r) => r.method === 'POST');
    expect(element.textContent).toContain('Enter how the balance was repaid.');
    http.verify();
  });

  it('shows no settlement form to a user with View only and lists a recorded settlement', async () => {
    const settled = {
      ...loan,
      status: 'Settled',
      remainingBalance: 0,
      adjustment: { type: 'EarlySettlement', amount: 1200, settledOn: '2027-01-15', note: 'Receipt 12' },
    };
    const { fixture, http } = await renderLoans(['View'], [settled]);
    const element = fixture.nativeElement as HTMLElement;

    element.querySelector<HTMLButtonElement>('td button')!.click();
    fixture.detectChanges();

    expect(element.querySelector('app-loan-settlement-form')).toBeNull();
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

  it('starts an empty settlement form when another loan is opened', async () => {
    const active = { ...loan, loanNumber: 'LN-1', status: 'Active' };
    const { fixture, http } = await renderLoans(['View', 'Approve'], [active, { ...active, id: 'loan-2', loanNumber: 'LN-2' }]);
    const element = fixture.nativeElement as HTMLElement;
    const schedules = [...element.querySelectorAll<HTMLButtonElement>('button')].filter((b) => b.textContent?.trim() === 'Schedule');
    const note = () => element.querySelector<HTMLInputElement>('app-loan-settlement-form [formcontrolname="note"]')!;

    schedules[0].click();
    fixture.detectChanges();
    expect(element.textContent).toContain('Schedule of loan LN-1');
    note().value = 'Receipt of the first loan';
    note().dispatchEvent(new Event('input'));

    schedules[1].click();
    fixture.detectChanges();
    expect(element.textContent).toContain('Schedule of loan LN-2');
    expect(note().value).toBe('');
    http.verify();
  });
});
