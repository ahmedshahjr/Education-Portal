import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { beforeEach, describe, expect, it } from 'vitest';
import { RightsService } from '../../core/rights/rights.service';
import { API_BASE_URL } from '../../web-api-client';
import { PayrollRunsPage } from './payroll-runs.page';

const json = (body: unknown) => new Blob([JSON.stringify(body)], { type: 'application/json' });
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

/** The signed-in user's rights in the HR & Payroll module, on every campus. */
function rights(...grants: string[]) {
  return {
    modules: [{ module: 'HrPayroll', rights: grants.map((right) => ({ right, allCampuses: true, campusIds: [] })) }],
    isParent: false,
  };
}

async function render(grants: string[], runs: unknown[] = [run()]) {
  TestBed.configureTestingModule({
    providers: [provideHttpClient(), provideHttpClientTesting(), { provide: API_BASE_URL, useValue: '' }],
  });
  TestBed.inject(RightsService).load().subscribe();
  const http = TestBed.inject(HttpTestingController);
  http.expectOne('/api/Users/me/rights').flush(json(rights(...grants)));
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

/** The generated client reads each response asynchronously; let that finish, then draw the screen. */
async function settle(fixture: ComponentFixture<unknown>): Promise<void> {
  await fixture.whenStable();
  await new Promise((resolve) => setTimeout(resolve, 20));
  fixture.detectChanges();
}

function buttonWithText(element: HTMLElement, text: string): HTMLButtonElement | undefined {
  return Array.from(element.querySelectorAll<HTMLButtonElement>('button')).find((b) => b.textContent?.trim() === text);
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

  it('hides the prepare form from a user without the Create right', async () => {
    const { element } = await render(['View']);

    expect(element.querySelector('form')).toBeNull();
  });

  it('shows the prepare form to a user with the Create right', async () => {
    const { element } = await render(['View', 'Create']);

    expect(element.querySelector('form')).not.toBeNull();
  });
});
