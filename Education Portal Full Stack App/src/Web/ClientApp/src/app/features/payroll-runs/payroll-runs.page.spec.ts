import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { beforeEach, describe, expect, it } from 'vitest';
import { RightsService } from '../../core/rights/rights.service';
import { buttonWithText, json, moduleRights, settle } from '../../shared/testing/http-test-helpers';
import { API_BASE_URL } from '../../web-api-client';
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
    totalBasic: 1500,
    totalDeductions: 100,
    totalNet: 1400,
    canApprove: true,
    approvedAt: null,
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

    expect(element.querySelector('form')).toBeNull();
  });

  it('shows the prepare form to a user with the Create right', async () => {
    const { element } = await render(['View', 'Create']);

    expect(element.querySelector('form')).not.toBeNull();
  });

  it('links an opened run to its GL posting voucher once the ledger has posted it', async () => {
    const approved = run({ status: 'Approved', canApprove: false, approvedAt: '2027-02-20T09:00:00Z' });
    const { fixture, element, http } = await render(['View'], [approved]);

    buttonWithText(element, 'View')!.click();
    http.expectOne(`/api/PayrollRuns/${RUN}`).flush(json({ ...approved, postingStatus: 'Posted', glVoucherId: 'voucher-1', lines: [] }));
    await settle(fixture);

    const link = Array.from(element.querySelectorAll('a')).find((a) => a.textContent?.trim() === 'GL posting voucher');
    expect(link).toBeDefined();
    expect(link!.getAttribute('href')).toBe('/journal-vouchers');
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
});
