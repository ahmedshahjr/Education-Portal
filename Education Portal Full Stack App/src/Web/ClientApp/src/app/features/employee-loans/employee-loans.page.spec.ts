import { describe, expect, it } from 'vitest';
import { hrRights, json, renderHrPage } from '../../shared/testing/hr-page-test-helpers';
import { EmployeeLoansPage } from './employee-loans.page';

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
    const buttons = Array.from(fixture.nativeElement.querySelectorAll('button') as NodeListOf<HTMLButtonElement>).map((b) => b.textContent?.trim());
    expect(buttons).toEqual(['Schedule']);
    http.verify();
  });

  it('shows approve and reject only for a pending loan to a user with Approve', async () => {
    const { fixture, http } = await renderLoans(['View', 'Approve'], [loan, { ...loan, id: 'loan-2', status: 'Active' }]);

    const buttons = Array.from(fixture.nativeElement.querySelectorAll('button') as NodeListOf<HTMLButtonElement>).map((b) => b.textContent?.trim());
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
    const selects = fixture.nativeElement.querySelectorAll('.mat-mdc-select-trigger') as NodeListOf<HTMLElement>;

    selects[selects.length - 1].click();
    fixture.detectChanges();

    const options = Array.from(document.querySelectorAll('mat-option')).map((o) => o.textContent?.trim());
    expect(options).toEqual(['Ali Khan']);
    http.verify();
  });
});
