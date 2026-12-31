import { ActivatedRoute, convertToParamMap } from '@angular/router';
import { HttpTestingController } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { AccessRight } from '../../web-api-client';
import { financeProviders, openedDialog } from '../finance-shared/finance-test-helpers';
import { buttonByText } from './fee-test-helpers';
import { FeeReceiptsPage } from './fee-receipts.page';
import { REVERSAL_REASON_MAX_LENGTH } from './fee-receipts.logic';
import { filterColumn } from '../../shared/testing/column-filter';

/** The campus a dashboard drill-down names in the URL; null when none. Set by a test before the page is created. */
let requestedCampus: string | null = null;

const json = (body: unknown) => new Blob([JSON.stringify(body)], { type: 'application/json' });

const receipt = (id: string, reversed: boolean) => ({
  id,
  number: `RCP-${id}`,
  invoiceId: 'invoice-1',
  invoiceNumber: 'INV-1',
  campusId: 'campus-1',
  amount: 300,
  method: 'Cash',
  receivedOn: '2026-04-10T00:00:00Z',
  reference: null,
  reversed,
});

describe('FeeReceiptsPage (integration)', () => {
  let http: HttpTestingController;
  let fixture: ComponentFixture<FeeReceiptsPage>;

  beforeEach(() => {
    TestBed.configureTestingModule({
      imports: [FeeReceiptsPage],
      providers: [...financeProviders(), { provide: ActivatedRoute, useValue: { snapshot: { get queryParamMap() { return convertToParamMap(requestedCampus ? { campusId: requestedCampus } : {}); } } } }],
    });
    http = TestBed.inject(HttpTestingController);
    fixture = TestBed.createComponent(FeeReceiptsPage);
  });

  afterEach(() => {
    http.verify();
    document.querySelectorAll('.cdk-overlay-container').forEach((overlay) => overlay.remove());
  });

  it('asks the server for the receipts of the chosen section', async () => {
    fixture.detectChanges();
    http.expectOne('/api/Campuses').flush(json([{ id: 'campus-1', name: 'Main campus' }]));
    await vi.waitFor(() => http.expectOne((r) => r.url.startsWith('/api/FeeReceipts')).flush(json([])));

    fixture.componentInstance.sectionFilter.setValue('A');
    fixture.componentInstance.selectSection();

    const requests = http.match((r) => r.url.startsWith('/api/FeeReceipts'));
    requests.forEach((r) => r.flush(json([])));
    expect(requests.at(-1)?.request.urlWithParams).toContain('Section=A');
  });

  it('shows only the receipts of the payment modes ticked on the column header', async () => {
    fixture.detectChanges();
    http.expectOne('/api/Campuses').flush(json([{ id: 'campus-1', name: 'Main campus' }]));
    await vi.waitFor(() =>
      http.expectOne((r) => r.url.startsWith('/api/FeeReceipts')).flush(json([receipt('1', false), { ...receipt('CHEQUE', false), method: 'Cheque' }])),
    );
    const element = fixture.nativeElement as HTMLElement;
    await vi.waitFor(() => {
      fixture.detectChanges();
      expect(element.querySelectorAll('tr.mat-mdc-row')).toHaveLength(2);
    });

    await filterColumn(fixture, 'Method', 'Cheque');

    const rows = [...element.querySelectorAll('tr.mat-mdc-row')];
    expect(rows).toHaveLength(1);
    expect(rows[0].textContent).toContain('RCP-CHEQUE');
  });

  it('refuses a section name longer than the server limit before any request is sent', async () => {
    fixture.detectChanges();
    http.expectOne('/api/Campuses').flush(json([{ id: 'campus-1', name: 'Main campus' }]));
    await vi.waitFor(() => http.expectOne((r) => r.url.startsWith('/api/FeeReceipts')).flush(json([])));

    fixture.componentInstance.sectionFilter.setValue('x'.repeat(51));
    fixture.componentInstance.selectSection();

    expect(fixture.componentInstance.sectionFilter.invalid).toBe(true);
    http.expectNone((r) => r.urlWithParams.includes('Section='));
  });

  it('shows reversed receipts as reversed and offers only the active ones to reverse', async () => {
    fixture.detectChanges();
    http.expectOne('/api/Campuses').flush(json([{ id: 'campus-1', name: 'Main campus' }]));
    const request = await vi.waitFor(() => http.expectOne((r) => r.url.startsWith('/api/FeeReceipts')));
    request.flush(json([receipt('a', true), receipt('b', false)]));

    const element = fixture.nativeElement as HTMLElement;
    await vi.waitFor(() => {
      fixture.detectChanges();
      expect(element.textContent).toContain('Reversed');
    });
    const offered = [...element.querySelectorAll<HTMLElement>('tr.mat-mdc-row')].filter((row) => buttonByText(row, 'Reverse'));
    expect(offered.map((row) => row.textContent?.includes('RCP-b'))).toEqual([true]);
  });

  it('refuses a reason longer than the server limit before any request is sent', async () => {
    fixture.detectChanges();
    http.expectOne('/api/Campuses').flush(json([{ id: 'campus-1', name: 'Main campus' }]));
    const request = await vi.waitFor(() => http.expectOne((r) => r.url.startsWith('/api/FeeReceipts')));
    request.flush(json([receipt('b', false)]));

    const element = fixture.nativeElement as HTMLElement;
    await vi.waitFor(() => {
      fixture.detectChanges();
      buttonByText(element, 'Reverse')!.click();
    });
    const dialog = await openedDialog(fixture);
    dialog.form.setValue({ reason: 'X'.repeat(REVERSAL_REASON_MAX_LENGTH + 1) });
    dialog.submit();

    expect(dialog.form.invalid).toBe(true);
    http.expectNone((r) => r.method === 'POST');
  });

  it('reverses a receipt from its row with a reason, then reloads the list', async () => {
    fixture.detectChanges();
    http.expectOne('/api/Campuses').flush(json([{ id: 'campus-1', name: 'Main campus' }]));
    const request = await vi.waitFor(() => http.expectOne((r) => r.url.startsWith('/api/FeeReceipts')));
    request.flush(json([{ ...receipt('b', false), section: 'Rose' }]));

    const element = fixture.nativeElement as HTMLElement;
    await vi.waitFor(() => {
      fixture.detectChanges();
      expect(element.textContent).toContain('Rose');
      expect(buttonByText(element, 'Reverse')).toBeDefined();
    });

    buttonByText(element, 'Reverse')!.click();
    const dialog = await openedDialog(fixture);
    expect(dialog.element.textContent).toContain('RCP-b');
    dialog.form.setValue({ reason: 'Entered twice' });
    dialog.submit();

    const post = http.expectOne((r) => r.method === 'POST');
    expect(JSON.parse(post.request.body as string)).toEqual({ receiptId: 'b', reason: 'Entered twice' });
    post.flush(null, { status: 204, statusText: 'No Content' });
    (await vi.waitFor(() => http.expectOne((r) => r.url.startsWith('/api/FeeReceipts?')))).flush(json([receipt('c', false)]));
  });

  it('offers no reversal to a person without the Approve right', async () => {
    TestBed.resetTestingModule();
    TestBed.configureTestingModule({ imports: [FeeReceiptsPage], providers: financeProviders([AccessRight.View, AccessRight.Create]) });
    http = TestBed.inject(HttpTestingController);
    fixture = TestBed.createComponent(FeeReceiptsPage);
    fixture.detectChanges();
    http.expectOne('/api/Campuses').flush(json([{ id: 'campus-1', name: 'Main campus' }]));
    (await vi.waitFor(() => http.expectOne((r) => r.url.startsWith('/api/FeeReceipts')))).flush(json([receipt('b', false)]));

    const element = fixture.nativeElement as HTMLElement;
    await vi.waitFor(() => {
      fixture.detectChanges();
      expect(buttonByText(element, 'Print')).toBeDefined();
    });
    expect(buttonByText(element, 'Reverse')).toBeUndefined();
  });

  it('keeps the row actions in view while the table scrolls sideways', async () => {
    fixture.detectChanges();
    http.expectOne('/api/Campuses').flush(json([{ id: 'campus-1', name: 'Main campus' }]));
    const request = await vi.waitFor(() => http.expectOne((r) => r.url.startsWith('/api/FeeReceipts')));
    request.flush(json([receipt('b', false)]));

    const element = fixture.nativeElement as HTMLElement;
    await vi.waitFor(() => {
      fixture.detectChanges();
      expect(element.querySelector('td.mat-column-actions')?.classList).toContain('mat-mdc-table-sticky');
    });
  });

  it('opens the campus that the dashboard drill-down names', () => {
    requestedCampus = 'campus-2';
    try {
      const second = TestBed.createComponent(FeeReceiptsPage);
      second.detectChanges();
      http.match('/api/Campuses').forEach((r) => r.flush(json([{ id: 'campus-1', name: 'Main campus' }, { id: 'campus-2', name: 'North campus' }])));
      const receipts = http.expectOne((r) => r.url.startsWith('/api/FeeReceipts'));
      expect(receipts.request.urlWithParams).toContain('campus-2');
      receipts.flush(json([]));
    } finally {
      requestedCampus = null;
    }
  });

  it('shows the student and the collector, and prints a receipt as its PDF', async () => {
    fixture.detectChanges();
    http.expectOne('/api/Campuses').flush(json([{ id: 'campus-1', name: 'Main campus' }]));
    const request = await vi.waitFor(() => http.expectOne((r) => r.url.startsWith('/api/FeeReceipts')));
    request.flush(json([{ ...receipt('a', false), studentName: 'Ali Khan', collectedBy: 'Clerk One' }]));

    const element = fixture.nativeElement as HTMLElement;
    await vi.waitFor(() => {
      fixture.detectChanges();
      expect(element.textContent).toContain('Ali Khan');
      expect(element.textContent).toContain('Clerk One');
    });

    fixture.componentInstance.printReceipt(fixture.componentInstance.rows()![0]);
    http.expectOne('/api/FeeReceipts/a/pdf').flush(new Blob(['%PDF-1.4'], { type: 'application/pdf' }));
  });
});
