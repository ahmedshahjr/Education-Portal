import { TestBed } from '@angular/core/testing';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { RightsService } from '../../core/rights/rights.service';
import { buttonWithText, json, moduleRights, mountProfile, openTab, settle } from '../../shared/testing/http-test-helpers';
import { confirmQuestion } from '../finance-shared/finance-test-helpers';
import { PayrollRunPage } from './payroll-run.page';

const CAMPUS = 'campus-1';
const RUN = 'run-1';

const draft = {
  id: RUN,
  campusId: CAMPUS,
  billingMonth: '2027-02-01',
  status: 'Draft',
  employeeCount: 1,
  totalGross: 1000,
  totalDeductions: 171.43,
  totalNet: 828.57,
  canApprove: true,
  approvedAt: null,
  lines: [{ staffId: 'person-1', staffName: 'Hina Staff', basic: 1000, allowances: 0, unpaidLeave: 71.43, loanDeductions: 100, statutoryDeductions: 50, netPay: 778.57 }],
};
const approved = { ...draft, status: 'Approved', canApprove: false, approvedAt: '2027-02-20T09:00:00Z' };

/** The run's page for a user with these rights, with the run and the campuses answered. */
async function render(grants: string[], run: object = draft) {
  const mounted = mountProfile(PayrollRunPage, RUN);
  const { fixture, http } = mounted;
  TestBed.inject(RightsService).load().subscribe();
  http.expectOne('/api/Users/me/rights').flush(json(moduleRights('HrPayroll', ...grants)));
  http.expectOne('/api/Campuses').flush(json([{ id: CAMPUS, name: 'Main campus' }]));
  http.expectOne(`/api/PayrollRuns/${RUN}`).flush(json(run));
  await settle(fixture);
  return mounted;
}

describe('PayrollRunPage (integration)', () => {
  beforeEach(() => TestBed.resetTestingModule());

  afterEach(() => document.querySelectorAll('.cdk-overlay-container').forEach((overlay) => overlay.remove()));

  it('shows the lines, the total deductions, the campus and a link back to the list', async () => {
    const { element } = await render(['View']);

    for (const text of ['Main campus', 'Hina Staff', 'Allowances', 'Unpaid leave', '71.43', 'Statutory deductions', '50.00', '778.57', 'Total deductions: 171.43']) {
      expect(element.textContent).toContain(text);
    }
    expect(element.querySelector('a[href="/payroll-runs"]')).not.toBeNull();
    expect(buttonWithText(element, 'Payslip')).toBeUndefined();
  });

  it('offers each payslip once the run is approved, and asks the server for it', async () => {
    const { element, http } = await render(['View'], approved);

    buttonWithText(element, 'Payslip')!.click();

    expect(http.expectOne(`/api/PayrollRuns/${RUN}/payslips/person-1`).request.method).toBe('GET');
  });

  it('asks first, then reads the run again once it is approved', async () => {
    const { element, http, fixture } = await render(['View', 'Approve']);

    buttonWithText(element, 'Approve run')!.click();
    http.expectNone(`/api/PayrollRuns/${RUN}/approve`);
    expect(await confirmQuestion(fixture, 'Approve run')).toContain('February 2027');
    (await vi.waitFor(() => http.expectOne(`/api/PayrollRuns/${RUN}/approve`))).flush(null);
    await settle(fixture);
    http.expectOne(`/api/PayrollRuns/${RUN}`).flush(json(approved));
    await settle(fixture);

    expect(element.textContent).toContain('Approved');
    expect(buttonWithText(element, 'Approve run')).toBeUndefined();
  });

  it('links to the GL posting voucher once the ledger has posted it', async () => {
    const { element, fixture } = await render(['View'], { ...approved, postingStatus: 'Posted', glVoucherId: 'voucher-1' });
    await openTab(fixture, 'Ledger posting');

    const link = Array.from(element.querySelectorAll('a')).find((a) => a.textContent?.trim() === 'General ledger posting voucher');
    expect(link?.getAttribute('href')).toBe('/journal-vouchers?voucher=voucher-1');
    expect(element.textContent).not.toContain('Not posted yet');
  });

  it('says that a run is not posted yet when it has no GL voucher', async () => {
    const { element, fixture } = await render(['View']);
    await openTab(fixture, 'Ledger posting');

    expect(element.textContent).toContain('Not posted yet');
    expect(Array.from(element.querySelectorAll('a')).some((a) => a.textContent?.trim() === 'General ledger posting voucher')).toBe(false);
  });

  it('says why a run the server refuses is not shown', async () => {
    const { fixture, http, element } = mountProfile(PayrollRunPage, RUN);
    http.expectOne('/api/Campuses').flush(json([]));

    http.expectOne(`/api/PayrollRuns/${RUN}`).flush(new Blob(['{}']), { status: 403, statusText: 'Forbidden' });
    await settle(fixture);

    expect(element.querySelector('[role="alert"]')?.textContent).toContain('permission');
  });
});
