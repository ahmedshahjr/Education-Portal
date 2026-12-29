import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { beforeEach, describe, expect, it } from 'vitest';
import { RightsService } from '../../core/rights/rights.service';
import { buttonWithText, json, moduleRights, settle } from '../../shared/testing/http-test-helpers';
import { API_BASE_URL, PayrollRunStatus } from '../../web-api-client';
import { PayrollRunsPage } from './payroll-runs.page';

const CAMPUS = 'campus-1';
const RUN = 'run-1';

/** A run as the list shows it. `canApprove` is the server's answer for the signed-in user (false for the preparer). */
function run(overrides: Partial<Record<string, unknown>> = {}) {
  return {
    id: RUN,
    campusId: CAMPUS,
    billingMonth: '2027-02-01',
    status: 'Draft',
    employeeCount: 2,
    totalGross: 1500,
    totalDeductions: 100,
    totalNet: 1400,
    canApprove: true,
    approvedAt: null,
    preparedByName: 'Pia Preparer',
    approvedByName: null,
    ...overrides,
  };
}

async function render(grants: string[], runs: unknown[] = [run()]) {
  TestBed.configureTestingModule({
    providers: [provideRouter([]), provideHttpClient(), provideHttpClientTesting(), { provide: API_BASE_URL, useValue: '' }],
  });
  TestBed.inject(RightsService).load().subscribe();
  const http = TestBed.inject(HttpTestingController);
  http.expectOne('/api/Users/me/rights').flush(json(moduleRights('HrPayroll', ...grants)));
  await new Promise((resolve) => setTimeout(resolve, 20));
  const fixture = TestBed.createComponent(PayrollRunsPage);
  fixture.detectChanges();
  http.expectOne('/api/Campuses').flush(json([{ id: CAMPUS, name: 'Main campus' }]));
  // The campuses answer is read asynchronously, and only then is the list of runs requested for the first campus.
  await settle(fixture);
  http.expectOne((r) => r.url.startsWith('/api/PayrollRuns')).flush(json(runs));
  await settle(fixture);
  return { fixture, http, element: fixture.nativeElement as HTMLElement };
}

describe('PayrollRunsPage (integration)', () => {
  beforeEach(() => {
    TestBed.resetTestingModule();
  });

  it('lists each run with its status and net total', async () => {
    const { element } = await render(['View']);

    expect(element.textContent).toContain('Main campus');
    expect(element.textContent).toContain('Draft');
    expect(element.textContent).toContain('1,400.00');
  });

  it('shows every column of the run list in order', async () => {
    const { element } = await render(['View']);

    const headers = Array.from(element.querySelectorAll('thead th')).map((th) => th.textContent?.trim());
    expect(headers).toEqual([
      'Billing month',
      'Campus',
      'Employee count',
      'Total gross',
      'Total deductions',
      'Total net',
      'Prepared by',
      'Approved by',
      'Status',
      'Actions',
    ]);
    const cells = Array.from(element.querySelectorAll('tbody tr td')).map((td) => td.textContent?.trim());
    expect(cells).toContain('2');
    expect(cells).toContain('1,500.00');
    expect(cells).toContain('100.00');
    expect(cells).toContain('1,400.00');
  });

  it('shows who prepared and who approved a run, and says when it is not approved yet', async () => {
    const draft = await render(['View']);
    expect(draft.element.textContent).toContain('Pia Preparer');
    expect(draft.element.textContent).toContain('Not approved yet');
    draft.fixture.destroy();

    TestBed.resetTestingModule();
    const approved = await render(['View'], [run({ status: 'Approved', canApprove: false, approvedByName: 'Adil Approver', approvedAt: '2027-02-20T09:00:00Z' })]);
    expect(approved.element.textContent).toContain('Adil Approver');
    expect(approved.element.textContent).not.toContain('Not approved yet');
  });

  it('asks the server for the runs of the chosen state and billing month, and clears them again', async () => {
    const { fixture, http, element } = await render(['View']);
    const page = fixture.componentInstance as unknown as { filterForm: { controls: { status: { setValue(v: unknown): void }; month: { setValue(v: unknown): void } } } };

    page.filterForm.controls.status.setValue(PayrollRunStatus.Approved);
    http.expectOne((r) => r.url.startsWith('/api/PayrollRuns') && r.urlWithParams.includes('status=Approved')).flush(json([]));
    await settle(fixture);

    page.filterForm.controls.month.setValue(new Date(2027, 1, 15));
    const byMonth = http.expectOne((r) => r.url.startsWith('/api/PayrollRuns') && r.urlWithParams.includes('status=Approved'));
    expect(byMonth.request.urlWithParams).toContain(`month=${encodeURIComponent('2027-02-01T00:00:00.000Z')}`);
    byMonth.flush(json([]));
    await settle(fixture);

    buttonWithText(element, 'Clear filters')!.click();
    const cleared = http.expectOne((r) => r.url.startsWith('/api/PayrollRuns'));
    expect(cleared.request.urlWithParams).not.toContain('status=');
    expect(cleared.request.urlWithParams).not.toContain('month=');
    cleared.flush(json([]));
    await settle(fixture);
  });

  it('offers approval of a run prepared by someone else when the user has the Approve right', async () => {
    const { element } = await render(['View', 'Approve']);

    expect(buttonWithText(element, 'Approve run')).toBeDefined();
  });

  it('hides approval from the person who prepared the run', async () => {
    const { element } = await render(['View', 'Approve'], [run({ canApprove: false })]);

    expect(buttonWithText(element, 'Approve run')).toBeUndefined();
  });

  it('hides the bank file of a draft run, and offers it for an approved run with the Export right', async () => {
    const draft = await render(['View', 'Export']);
    expect(buttonWithText(draft.element, 'Download bank file')).toBeUndefined();
    draft.fixture.destroy();

    TestBed.resetTestingModule();
    const approved = await render(['View', 'Export'], [run({ status: 'Approved', canApprove: false, approvedAt: '2027-02-20T09:00:00Z' })]);
    expect(buttonWithText(approved.element, 'Download bank file')).toBeDefined();
  });

  it('asks the server for the bank file in the GlobalDefault format', async () => {
    TestBed.resetTestingModule();
    const { element, http } = await render(['View', 'Export'], [run({ status: 'Approved', canApprove: false, approvedAt: '2027-02-20T09:00:00Z' })]);

    buttonWithText(element, 'Download bank file')!.click();

    const request = http.expectOne((r) => r.url.startsWith(`/api/PayrollRuns/${RUN}/bank-file`));
    expect(request.request.method).toBe('GET');
    expect(request.request.urlWithParams).toContain('format=GlobalDefault');
  });

  it('offers one ZIP of all payslips for an approved run with the View right, and asks the server for it', async () => {
    const draft = await render(['View']);
    expect(buttonWithText(draft.element, 'Download all payslips')).toBeUndefined();
    draft.fixture.destroy();

    TestBed.resetTestingModule();
    const { element, http } = await render(['View'], [run({ status: 'Approved', canApprove: false, approvedAt: '2027-02-20T09:00:00Z' })]);
    buttonWithText(element, 'Download all payslips')!.click();

    const request = http.expectOne(`/api/PayrollRuns/${RUN}/payslips`);
    expect(request.request.method).toBe('GET');
    request.flush(new Blob(['zip'], { type: 'application/zip' }));
  });

  it('shows the payroll lines of an opened run and a payslip button for each person once it is approved', async () => {
    const approved = run({ status: 'Approved', canApprove: false, approvedAt: '2027-02-20T09:00:00Z' });
    const { fixture, element, http } = await render(['View'], [approved]);

    buttonWithText(element, 'View')!.click();
    http.expectOne(`/api/PayrollRuns/${RUN}`).flush(
      json({
        ...approved,
        lines: [{ staffId: 'person-1', staffName: 'Hina Staff', basic: 1000, loanDeductions: 100, netPay: 900 }],
      }),
    );
    await settle(fixture);

    expect(element.textContent).toContain('Hina Staff');
    expect(element.textContent).toContain('900.00');
    expect(buttonWithText(element, 'Payslip')).toBeDefined();
  });

  it('shows the allowances, unpaid leave and loan deductions of each line, and the total deductions of the run', async () => {
    const draft = run({ totalDeductions: 171.43, totalNet: 1328.57 });
    const { fixture, element, http } = await render(['View'], [draft]);

    buttonWithText(element, 'View')!.click();
    http.expectOne(`/api/PayrollRuns/${RUN}`).flush(
      json({
        ...draft,
        lines: [
          { staffId: 'person-1', staffName: 'Hina Staff', basic: 1000, allowances: 0, unpaidLeave: 71.43, loanDeductions: 100, statutoryDeductions: 50, netPay: 778.57 },
        ],
      }),
    );
    await settle(fixture);

    expect(element.textContent).toContain('Allowances');
    expect(element.textContent).toContain('Unpaid leave');
    expect(element.textContent).toContain('71.43');
    expect(element.textContent).toContain('Statutory deductions');
    expect(element.textContent).toContain('50.00');
    expect(element.textContent).toContain('778.57');
    expect(element.textContent).toContain('Total deductions: 171.43');
  });

  it('offers Mark as disbursed for an approved run only, with the Export right', async () => {
    const approved = await render(['View', 'Export'], [run({ status: 'Approved', canApprove: false, approvedAt: '2027-02-20T09:00:00Z' })]);
    expect(buttonWithText(approved.element, 'Mark as disbursed')).toBeDefined();
    approved.fixture.destroy();

    TestBed.resetTestingModule();
    const draft = await render(['View', 'Export']);
    expect(buttonWithText(draft.element, 'Mark as disbursed')).toBeUndefined();
    draft.fixture.destroy();

    TestBed.resetTestingModule();
    const withoutExport = await render(['View'], [run({ status: 'Approved', canApprove: false, approvedAt: '2027-02-20T09:00:00Z' })]);
    expect(buttonWithText(withoutExport.element, 'Mark as disbursed')).toBeUndefined();
  });

  it('shows the Disbursed badge and no Mark as disbursed button once the run is disbursed', async () => {
    const disbursed = await render(['View', 'Export'], [run({ status: 'Disbursed', canApprove: false, approvedAt: '2027-02-20T09:00:00Z' })]);

    expect(disbursed.element.textContent).toContain('Disbursed');
    expect(buttonWithText(disbursed.element, 'Mark as disbursed')).toBeUndefined();
    expect(buttonWithText(disbursed.element, 'Download bank file')).toBeDefined();
  });

  it('sends the disbursement of an approved run to the server', async () => {
    const approved = await render(['View', 'Export'], [run({ status: 'Approved', canApprove: false, approvedAt: '2027-02-20T09:00:00Z' })]);

    buttonWithText(approved.element, 'Mark as disbursed')!.click();

    const request = approved.http.expectOne(`/api/PayrollRuns/${RUN}/disburse`);
    expect(request.request.method).toBe('POST');
    request.flush(null);
    await settle(approved.fixture);
  });

  it('hides the prepare form from a user without the Create right', async () => {
    const { element } = await render(['View']);

    expect(element.querySelector('form.mm-payroll__form')).toBeNull();
  });

  it('shows the prepare form to a user with the Create right', async () => {
    const { element } = await render(['View', 'Create']);

    expect(element.querySelector('form.mm-payroll__form')).not.toBeNull();
  });

  it('links an opened run to its GL posting voucher once the ledger has posted it', async () => {
    const approved = run({ status: 'Approved', canApprove: false, approvedAt: '2027-02-20T09:00:00Z' });
    const { fixture, element, http } = await render(['View'], [approved]);

    buttonWithText(element, 'View')!.click();
    http.expectOne(`/api/PayrollRuns/${RUN}`).flush(json({ ...approved, postingStatus: 'Posted', glVoucherId: 'voucher-1', lines: [] }));
    await settle(fixture);

    const link = Array.from(element.querySelectorAll('a')).find((a) => a.textContent?.trim() === 'GL posting voucher');
    expect(link).toBeDefined();
    expect(link!.getAttribute('href')).toBe('/journal-vouchers?voucher=voucher-1');
    expect(element.textContent).not.toContain('Not posted yet');
  });

  it('says that a run is not posted yet when it has no GL voucher', async () => {
    const { fixture, element, http } = await render(['View']);

    buttonWithText(element, 'View')!.click();
    http.expectOne(`/api/PayrollRuns/${RUN}`).flush(json({ ...run(), postingStatus: null, glVoucherId: null, lines: [] }));
    await settle(fixture);

    expect(element.textContent).toContain('Not posted yet');
    expect(Array.from(element.querySelectorAll('a')).some((a) => a.textContent?.trim() === 'GL posting voucher')).toBe(false);
  });

  it('does not show the month as missing after a run is prepared', async () => {
    const { fixture, element, http } = await render(['View', 'Create']);
    fixture.componentInstance['prepareForm'].patchValue({ billingMonth: new Date(2027, 1, 1) });

    buttonWithText(element, 'Prepare run')!.click();
    http.expectOne((r) => r.method === 'POST' && r.url === '/api/PayrollRuns').flush(json(RUN));
    await settle(fixture);

    expect(element.textContent).not.toContain('Choose the billing month.');
    expect(element.querySelector('form.mm-payroll__form .mat-form-field-invalid')).toBeNull();
  });
});
