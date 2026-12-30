import { ActivatedRoute, convertToParamMap } from '@angular/router';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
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
      providers: [provideHttpClient(), provideHttpClientTesting(), { provide: ActivatedRoute, useValue: { snapshot: { get queryParamMap() { return convertToParamMap(requestedCampus ? { campusId: requestedCampus } : {}); } } } }],
    });
    http = TestBed.inject(HttpTestingController);
    fixture = TestBed.createComponent(FeeReceiptsPage);
  });

  afterEach(() => http.verify());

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

    const page = fixture.componentInstance;
    await vi.waitFor(() => {
      fixture.detectChanges();
      expect(page.reversible().map((r) => r.id)).toEqual(['b']);
      expect((fixture.nativeElement as HTMLElement).textContent).toContain('Reversed');
    });
  });

  it('refuses a reason longer than the server limit before any request is sent', async () => {
    fixture.detectChanges();
    http.expectOne('/api/Campuses').flush(json([{ id: 'campus-1', name: 'Main campus' }]));
    const request = await vi.waitFor(() => http.expectOne((r) => r.url.startsWith('/api/FeeReceipts')));
    request.flush(json([receipt('b', false)]));

    const page = fixture.componentInstance;
    page.form.patchValue({ receiptId: 'b', reason: 'X'.repeat(REVERSAL_REASON_MAX_LENGTH + 1) });
    page.reverse();

    expect(page.form.controls.reason.invalid).toBe(true);
    http.expectNone((r) => r.method === 'POST');
  });

  it('starts a reversal from a row and leaves no field in red once it is saved', async () => {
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

    const page = fixture.componentInstance;
    buttonByText(element, 'Reverse')!.click();
    expect(page.form.controls.receiptId.value).toBe('b');

    page.form.controls.reason.setValue('Entered twice');
    buttonByText(element, 'Reverse receipt')!.click();
    (await vi.waitFor(() => http.expectOne((r) => r.method === 'POST'))).flush(null, { status: 204, statusText: 'No Content' });
    (await vi.waitFor(() => http.expectOne((r) => r.url.startsWith('/api/FeeReceipts?')))).flush(json([receipt('c', false)]));
    fixture.detectChanges();

    expect(element.querySelector('.fee-receipts__form .mat-form-field-invalid')).toBeNull();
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
