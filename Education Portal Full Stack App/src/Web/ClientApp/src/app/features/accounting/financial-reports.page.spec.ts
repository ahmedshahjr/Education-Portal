import { provideHttpClient } from '@angular/common/http';
import {
  HttpTestingController,
  provideHttpClientTesting,
  TestRequest,
} from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { ActivatedRoute, convertToParamMap, provideRouter } from '@angular/router';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { FinancialReportsPage } from './financial-reports.page';

const json = (body: unknown) =>
  new Blob([JSON.stringify(body)], { type: 'application/json' });

const TRIAL = {
  kind: 'TrialBalance',
  from: '2026-12-01',
  to: '2026-12-31',
  rows: [
    {
      accountId: 'a-5101',
      code: '5101',
      name: 'Utilities',
      type: 'Expense',
      tier: 2,
      debit: 500,
      credit: 0,
      balance: 500,
    },
    {
      accountId: 'a-1101',
      code: '1101',
      name: 'Cash',
      type: 'Asset',
      tier: 2,
      debit: 1000,
      credit: 500,
      balance: 500,
    },
  ],
  totalDebit: 1500,
  totalCredit: 500,
  netProfit: undefined,
  totalAssets: undefined,
  totalLiabilitiesAndEquity: undefined,
  balanced: false,
};

/** Waits for the statement request to leave the page, then takes it so that it is answered once. */
async function statementRequests(
  http: HttpTestingController,
): Promise<TestRequest[]> {
  let found: TestRequest[] = [];
  await vi.waitFor(() => {
    found = http.match((r) => r.url.startsWith('/api/FinancialStatements'));
    expect(found.length).toBeGreaterThan(0);
  });
  return found;
}

describe('FinancialReportsPage', () => {
  let http: HttpTestingController;
  let fixture: ComponentFixture<FinancialReportsPage>;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting(), provideRouter([])],
    });
    http = TestBed.inject(HttpTestingController);
    fixture = TestBed.createComponent(FinancialReportsPage);
    fixture.detectChanges();
    http
      .match((r) => r.url.startsWith('/api/Campuses'))
      .forEach((r) => r.flush(json([])));
  });

  afterEach(() => {
    http.verify();
  });

  it('shows a trial balance that does not balance, with the warning', async () => {
    const page = fixture.componentInstance;
    page['form'].patchValue({
      kind: 'TrialBalance' as never,
      from: new Date(2026, 11, 1),
      to: new Date(2026, 11, 31),
    });
    page['run']();

    const pending = await statementRequests(http);
    pending.forEach((r) => r.flush(json(TRIAL)));

    await vi.waitFor(() => {
      fixture.detectChanges();
      const text = fixture.nativeElement.textContent as string;
      expect(text).toContain('Utilities');
      expect(text).toContain('Not balanced');
    });
  });

  it('asks for both dates instead of failing silently', async () => {
    fixture.componentInstance['run']();
    await fixture.whenStable();
    fixture.detectChanges();

    const text = fixture.nativeElement.textContent as string;
    expect(text.match(/Choose a date\./g)?.length).toBe(2);
  });

  it('shows no net profit or balance line when the statement has none', async () => {
    const page = fixture.componentInstance;
    page['form'].patchValue({ from: new Date(2026, 11, 1), to: new Date(2026, 11, 31) });
    page['run']();
    (await statementRequests(http)).forEach((r) =>
      r.flush(json({ ...TRIAL, netProfit: null, balanced: null })),
    );

    await vi.waitFor(() => {
      fixture.detectChanges();
      expect(fixture.nativeElement.textContent).toContain('Utilities');
    });
    const text = fixture.nativeElement.textContent as string;
    expect(text).not.toContain('Net profit');
    expect(text).not.toContain('Not balanced');
  });

  it('shows a parent account as a group with last year and no ledger button', async () => {
    const page = fixture.componentInstance;
    page['form'].patchValue({ from: new Date(2026, 11, 1), to: new Date(2026, 11, 31) });
    page['run']();
    const group = { ...TRIAL.rows[0], accountId: 'a-5000', code: '5000', name: 'Expenses', tier: 1, isGroup: true, comparativeBalance: 420 };
    (await statementRequests(http)).forEach((r) => r.flush(json({ ...TRIAL, rows: [group, TRIAL.rows[0]] })));

    await vi.waitFor(() => {
      fixture.detectChanges();
      expect(fixture.nativeElement.textContent).toContain('Expenses');
    });
    const rows = fixture.nativeElement.querySelectorAll('tbody tr') as NodeListOf<HTMLTableRowElement>;
    expect(rows[0].classList).toContain('reports-page__group');
    expect(rows[0].textContent).toContain('420.00');
    expect(rows[0].querySelector('button')).toBeNull();
    expect(rows[1].querySelector('button')).not.toBeNull();
  });

  it('refuses a period that ends before it starts without sending it', async () => {
    const page = fixture.componentInstance;
    page['form'].patchValue({
      from: new Date(2026, 11, 31),
      to: new Date(2026, 11, 1),
    });
    page['run']();
    fixture.detectChanges();

    expect(page['errors']()).toEqual(['The end date must be on or after the start date.']);
    http.expectNone((r) => r.url.includes('/api/FinancialStatements'));
  });

  it('downloads the statement as CSV for the chosen period, sent as UTC days', async () => {
    const page = fixture.componentInstance;
    page['form'].patchValue({
      kind: 'TrialBalance' as never,
      from: new Date(2026, 11, 1),
      to: new Date(2026, 11, 31),
    });
    const createObjectURL = vi.spyOn(URL, 'createObjectURL').mockReturnValue('blob:csv');
    const revokeObjectURL = vi.spyOn(URL, 'revokeObjectURL').mockImplementation(() => undefined);

    page['exportCsv']();

    let exports: TestRequest[] = [];
    await vi.waitFor(() => {
      exports = http.match((r) => r.url.startsWith('/api/FinancialStatements/export'));
      expect(exports.length).toBe(1);
    });
    const url = decodeURIComponent(exports[0].request.urlWithParams);
    expect(url).toContain('kind=TrialBalance');
    expect(url).toContain('from=2026-12-01T00:00:00.000Z');
    expect(url).toContain('to=2026-12-31T00:00:00.000Z');
    exports[0].flush(new Blob(['Code,Name\r\n'], { type: 'text/csv' }));

    await vi.waitFor(() => expect(createObjectURL).toHaveBeenCalledTimes(1));
    expect(revokeObjectURL).toHaveBeenCalledWith('blob:csv');
    createObjectURL.mockRestore();
    revokeObjectURL.mockRestore();
  });

  it.each([
    ['exportPdf', 'export/pdf'],
    ['exportExcel', 'export/excel'],
  ] as const)('downloads the statement through %s from the %s route', async (method, route) => {
    const page = fixture.componentInstance;
    page['form'].patchValue({
      kind: 'TrialBalance' as never,
      from: new Date(2026, 11, 1),
      to: new Date(2026, 11, 31),
    });
    const createObjectURL = vi.spyOn(URL, 'createObjectURL').mockReturnValue('blob:file');
    const revokeObjectURL = vi.spyOn(URL, 'revokeObjectURL').mockImplementation(() => undefined);

    page[method]();

    let requests: TestRequest[] = [];
    await vi.waitFor(() => {
      requests = http.match((r) => r.url.startsWith(`/api/FinancialStatements/${route}`));
      expect(requests.length).toBe(1);
    });
    const url = decodeURIComponent(requests[0].request.urlWithParams);
    expect(url).toContain('kind=TrialBalance');
    expect(url).toContain('from=2026-12-01T00:00:00.000Z');
    requests[0].flush(new Blob(['%PDF-1.4'], { type: 'application/octet-stream' }));

    await vi.waitFor(() => expect(createObjectURL).toHaveBeenCalledTimes(1));
    expect(revokeObjectURL).toHaveBeenCalledWith('blob:file');
    createObjectURL.mockRestore();
    revokeObjectURL.mockRestore();
  });
});

describe('FinancialReportsPage opened from a chart account', () => {
  let http: HttpTestingController;
  let fixture: ComponentFixture<FinancialReportsPage>;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        provideRouter([]),
        {
          provide: ActivatedRoute,
          useValue: {
            snapshot: { queryParamMap: convertToParamMap({ account: 'a-5101' }) },
          },
        },
      ],
    });
    http = TestBed.inject(HttpTestingController);
    fixture = TestBed.createComponent(FinancialReportsPage);
    fixture.detectChanges();
    http
      .match((r) => r.url.startsWith('/api/Campuses'))
      .forEach((r) => r.flush(json([])));
  });

  afterEach(() => {
    http.verify();
  });

  it('runs the statement and opens the ledger of the account the chart asked for', async () => {
    (await statementRequests(http)).forEach((r) => r.flush(json(TRIAL)));

    let ledger: TestRequest[] = [];
    await vi.waitFor(() => {
      ledger = http.match((r) =>
        r.url.startsWith('/api/FinancialStatements/accounts/a-5101/ledger'),
      );
      expect(ledger.length).toBeGreaterThan(0);
    });
    ledger.forEach((r) =>
      r.flush(
        json({
          accountId: 'a-5101',
          code: '5101',
          name: 'Utilities',
          type: 'Expense',
          from: '2026-12-01',
          to: '2026-12-31',
          openingBalance: 0,
          rows: [],
          closingBalance: 500,
        }),
      ),
    );

    await vi.waitFor(() => {
      fixture.detectChanges();
      expect(fixture.nativeElement.textContent).toContain('5101 Utilities');
    });
  });

  it('links each ledger voucher number to its voucher on the journal vouchers screen', async () => {
    (await statementRequests(http)).forEach((r) => r.flush(json(TRIAL)));
    let ledger: TestRequest[] = [];
    await vi.waitFor(() => {
      ledger = http.match((r) => r.url.startsWith('/api/FinancialStatements/accounts/a-5101/ledger'));
      expect(ledger.length).toBeGreaterThan(0);
    });
    ledger.forEach((r) =>
        r.flush(
          json({
            accountId: 'a-5101',
            code: '5101',
            name: 'Utilities',
            type: 'Expense',
            from: '2026-12-01',
            to: '2026-12-31',
            openingBalance: 0,
            rows: [
              {
                voucherId: 'b7c1e2a0-0000-4000-8000-000000000001',
                voucherNumber: 'JV-0042',
                entryDate: '2026-12-05',
                narration: 'Power bill',
                debit: 500,
                credit: 0,
                balance: 500,
              },
            ],
            closingBalance: 500,
          }),
        ),
      );

    await vi.waitFor(() => {
      fixture.detectChanges();
      const link = fixture.nativeElement.querySelector('a[href*="journal-vouchers"]') as HTMLAnchorElement | null;
      expect(link?.textContent?.trim()).toBe('JV-0042');
      expect(link?.getAttribute('href')).toContain('voucher=b7c1e2a0-0000-4000-8000-000000000001');
    });
  });
});

