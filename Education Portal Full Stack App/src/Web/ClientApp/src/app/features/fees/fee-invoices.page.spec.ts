import { HttpTestingController } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { ALL_RIGHTS, confirmQuestion, financeProviders, openedDialog } from '../finance-shared/finance-test-helpers';
import { AccessRight, ClassLevel } from '../../web-api-client';
import { buttonByText } from './fee-test-helpers';
import { canCollectInvoice } from './fee-invoices.logic';
import { FeeInvoicesPage } from './fee-invoices.page';
import { filterColumn } from '../../shared/testing/column-filter';

const json = (body: unknown) => new Blob([JSON.stringify(body)], { type: 'application/json' });
const INVOICES_URL = '/api/FeeInvoices?CampusId=campus-1';

const invoice = {
  id: 'invoice-1',
  number: 'INV-CAMPUS-202609-0001',
  studentId: 'student-1',
  campusId: 'campus-1',
  academicYear: '2026-2027',
  billingPeriod: '2026-09',
  dueDate: '2026-09-30T00:00:00Z',
  gross: 1000,
  discount: 300,
  tax: 0,
  previousArrears: 0,
  currencyDecimals: 2,
  net: 700,
  lateFine: 0,
  paid: 0,
  balance: 700,
  status: 'Issued',
};

describe('FeeInvoicesPage (integration)', () => {
  let http: HttpTestingController;
  let fixture: ComponentFixture<FeeInvoicesPage>;

  beforeEach(() => createPage());

  function createPage(rights: readonly AccessRight[] = ALL_RIGHTS): void {
    TestBed.resetTestingModule();
    TestBed.configureTestingModule({ imports: [FeeInvoicesPage], providers: financeProviders(rights) });
    http = TestBed.inject(HttpTestingController);
    fixture = TestBed.createComponent(FeeInvoicesPage);
  }

  afterEach(() => {
    http.verify();
    document.querySelectorAll('.cdk-overlay-container').forEach((overlay) => overlay.remove());
  });

  /** Opens the page with one campus, so the campus is chosen and its invoices are loaded. */
  async function openPage(invoices: unknown[]): Promise<void> {
    fixture.detectChanges();
    http.expectOne('/api/CountryPacks/current').flush(null, { status: 204, statusText: 'No Content' });
    http.expectOne('/api/Campuses').flush(json([{ id: 'campus-1', name: 'North' }]));
    await vi.waitFor(() => expect(fixture.componentInstance.campusId()).toBe('campus-1'));
    http.expectOne(INVOICES_URL).flush(json(invoices));
  }

  it('loads the only campus, then shows its invoices with the status in words', async () => {
    await openPage([invoice]);

    const element = fixture.nativeElement as HTMLElement;
    await vi.waitFor(() => {
      fixture.detectChanges();
      expect(element.textContent).toContain('INV-CAMPUS-202609-0001');
      expect(element.textContent).toContain('Issued');
    });
  });

  it('keeps the row actions in view while the table scrolls sideways', async () => {
    await openPage([invoice]);
    const element = fixture.nativeElement as HTMLElement;
    await vi.waitFor(() => {
      fixture.detectChanges();
      expect(element.querySelector('td.mat-column-actions')?.classList).toContain('mat-mdc-table-sticky');
    });
  });

  it('downloads an invoice as a PDF file named after its number', async () => {
    const createObjectUrl = vi.fn(() => 'blob:invoice');
    const revoke = vi.fn();
    vi.stubGlobal('URL', Object.assign(URL, { createObjectURL: createObjectUrl, revokeObjectURL: revoke }));
    const click = vi.spyOn(HTMLAnchorElement.prototype, 'click').mockImplementation(() => undefined);

    try {
      await openPage([invoice]);
      const element = fixture.nativeElement as HTMLElement;
      await vi.waitFor(() => {
        fixture.detectChanges();
        const button = Array.from(element.querySelectorAll('button')).find((b) => b.textContent?.includes('Download PDF'));
        expect(button).toBeDefined();
        button!.click();
      });

      http.expectOne('/api/FeeInvoices/invoice-1/pdf').flush(new Blob(['%PDF-1.4'], { type: 'application/pdf' }));
      await vi.waitFor(() => expect(click).toHaveBeenCalled());
      expect(createObjectUrl).toHaveBeenCalled();
      expect(revoke).toHaveBeenCalledWith('blob:invoice');
    } finally {
      click.mockRestore();
      vi.unstubAllGlobals();
    }
  });

  it('shows the gross, discount and paid amounts of each invoice', async () => {
    await openPage([{ ...invoice, paid: 200, balance: 500 }]);

    const element = fixture.nativeElement as HTMLElement;
    await vi.waitFor(() => {
      fixture.detectChanges();
      expect(element.textContent).toContain('Gross');
      expect(element.textContent).toContain('Discount');
      expect(element.textContent).toContain('1000.00');
      expect(element.textContent).toContain('300.00');
      expect(element.textContent).toContain('200.00');
    });
  });

  it('shows amounts with the decimals of the school currency', async () => {
    await openPage([{ ...invoice, currencyDecimals: 3, gross: 1000.125 }]);

    const element = fixture.nativeElement as HTMLElement;
    await vi.waitFor(() => {
      fixture.detectChanges();
      expect(element.textContent).toContain('1000.125');
      expect(element.textContent).toContain('700.000');
    });
  });

  it('shows only the invoices of the statuses ticked on the column header, without a request', async () => {
    await openPage([invoice, { ...invoice, id: 'invoice-2', number: 'INV-OVERDUE', status: 'Overdue' }]);
    await vi.waitFor(() => {
      fixture.detectChanges();
      expect((fixture.nativeElement as HTMLElement).querySelectorAll('tr.mat-mdc-row')).toHaveLength(2);
    });

    await filterColumn(fixture, 'Status', 'Overdue');

    const rows = [...(fixture.nativeElement as HTMLElement).querySelectorAll('tr.mat-mdc-row')];
    expect(rows).toHaveLength(1);
    expect(rows[0].textContent).toContain('INV-OVERDUE');
  });

  it('asks the server for only the overdue invoices when the overdue filter is on', async () => {
    await openPage([invoice]);

    fixture.componentInstance.selectOverdueOnly(true);

    http
      .expectOne((request) => request.urlWithParams === '/api/FeeInvoices?CampusId=campus-1&OverdueOnly=true')
      .flush(json([]));
    await vi.waitFor(() => expect(fixture.componentInstance.rows()).toEqual([]));
  });

  it('asks the server for the invoices of the typed billing period', async () => {
    await openPage([invoice]);

    fixture.componentInstance.periodFilter.setValue('2026-10');
    fixture.componentInstance.selectBillingPeriod();

    http
      .expectOne((request) => request.urlWithParams === '/api/FeeInvoices?CampusId=campus-1&BillingPeriod=2026-10')
      .flush(json([]));
    await vi.waitFor(() => expect(fixture.componentInstance.rows()).toEqual([]));
  });

  it('refuses a billing period filter that is not YYYY-MM before any request is sent', async () => {
    await openPage([invoice]);

    fixture.componentInstance.periodFilter.setValue('2026-13');
    fixture.componentInstance.selectBillingPeriod();

    expect(fixture.componentInstance.periodFilter.invalid).toBe(true);
    http.expectNone((request) => request.url === '/api/FeeInvoices');
  });

  it('asks the server for the invoices of the typed section', async () => {
    await openPage([invoice]);

    fixture.componentInstance.sectionFilter.setValue('A');
    fixture.componentInstance.selectSection();

    http
      .expectOne((request) => request.urlWithParams === '/api/FeeInvoices?CampusId=campus-1&Section=A')
      .flush(json([]));
    await vi.waitFor(() => expect(fixture.componentInstance.rows()).toEqual([]));
  });

  it('refuses a section name longer than the server limit before any request is sent', async () => {
    await openPage([invoice]);

    fixture.componentInstance.sectionFilter.setValue('x'.repeat(51));
    fixture.componentInstance.selectSection();

    expect(fixture.componentInstance.sectionFilter.invalid).toBe(true);
    http.expectNone((request) => request.url === '/api/FeeInvoices' || request.urlWithParams.includes('Section='));
  });

  /** Clicks the first button with this text, and returns the dialog it opens. */
  async function clickAction(label: string) {
    await vi.waitFor(() => {
      fixture.detectChanges();
      expect(buttonByText(fixture.nativeElement as HTMLElement, label)).toBeDefined();
    });
    buttonByText(fixture.nativeElement as HTMLElement, label)!.click();
    return openedDialog(fixture);
  }

  it('offers void only for an invoice with no payment', async () => {
    await openPage([{ ...invoice, paid: 100, balance: 600 }]);

    await vi.waitFor(() => {
      fixture.detectChanges();
      expect(buttonByText(fixture.nativeElement as HTMLElement, 'Collect')).toBeDefined();
    });
    expect(buttonByText(fixture.nativeElement as HTMLElement, 'Void invoice')).toBeUndefined();
  });

  it('refuses a void without a reason before any request is sent', async () => {
    await openPage([invoice]);
    const dialog = await clickAction('Void invoice');

    dialog.form.setValue({ reason: '   ' });
    dialog.submit();

    expect(dialog.form.invalid).toBe(true);
    http.expectNone('/api/FeeInvoices/invoice-1/void');
  });

  it('sends the void with its reason, then reloads the list', async () => {
    await openPage([invoice]);
    const dialog = await clickAction('Void invoice');

    dialog.form.setValue({ reason: 'Billed to the wrong class' });
    dialog.submit();

    const request = await vi.waitFor(() => http.expectOne('/api/FeeInvoices/invoice-1/void'));
    expect(request.request.method).toBe('POST');
    expect(JSON.parse(request.request.body as string)).toEqual(expect.objectContaining({ reason: 'Billed to the wrong class' }));
    request.flush(null);
    await vi.waitFor(() => http.expectOne(INVOICES_URL).flush(json([])));
  });

  it('waives the late fine of an overdue invoice with a reason', async () => {
    await openPage([{ ...invoice, lateFine: 50, balance: 750, status: 'Overdue' }]);
    const dialog = await clickAction('Waive fine');

    dialog.form.setValue({ reason: 'Bank was closed' });
    dialog.submit();

    const request = await vi.waitFor(() => http.expectOne('/api/FeeInvoices/invoice-1/late-fine-waiver'));
    expect(JSON.parse(request.request.body as string)).toEqual(expect.objectContaining({ reason: 'Bank was closed' }));
    request.flush(null);
    await vi.waitFor(() => http.expectOne(INVOICES_URL).flush(json([])));
  });

  it('offers split only for an issued invoice', async () => {
    await openPage([{ ...invoice, status: 'Paid', balance: 0, paid: 700 }]);

    await vi.waitFor(() => {
      fixture.detectChanges();
      expect(buttonByText(fixture.nativeElement as HTMLElement, 'Details')).toBeDefined();
    });
    expect(buttonByText(fixture.nativeElement as HTMLElement, 'Split invoice')).toBeUndefined();
  });

  it('refuses a split into 7 installments before any request is sent', async () => {
    await openPage([invoice]);
    const dialog = await clickAction('Split invoice');

    dialog.form.setValue({ count: 7 });
    dialog.submit();

    expect(dialog.form.invalid).toBe(true);
    http.expectNone('/api/FeeInvoices/invoice-1/installments');
  });

  it('sends the split with its count, then reloads the list', async () => {
    await openPage([invoice]);
    const dialog = await clickAction('Split invoice');

    dialog.form.setValue({ count: 3 });
    dialog.submit();

    const request = await vi.waitFor(() => http.expectOne('/api/FeeInvoices/invoice-1/installments'));
    expect(JSON.parse(request.request.body as string)).toEqual(expect.objectContaining({ count: 3 }));
    request.flush(null);
    await vi.waitFor(() => http.expectOne(INVOICES_URL).flush(json([])));
  });

  it('bills only the chosen grade and section, then lists the billed period', async () => {
    await openPage([]);

    const dialog = await clickAction('Bill a period');
    expect(dialog.element.textContent).toContain('North');
    dialog.form.setValue({ academicYear: '2026-2027', billingPeriod: '2026-09', level: ClassLevel.Class1, section: ' A ' });
    dialog.submit();

    const request = http.expectOne('/api/FeeInvoices/bill');
    expect(JSON.parse(request.request.body as string)).toEqual(expect.objectContaining({ campusId: 'campus-1', level: 'Class1', section: 'A' }));
    request.flush(json({ created: 0, skipped: 0 }));
    await vi.waitFor(() => http.expectOne(`${INVOICES_URL}&BillingPeriod=2026-09`).flush(json([])));
  });

  it('asks before it accrues late fines, then reloads the list', async () => {
    await openPage([invoice]);
    fixture.detectChanges();

    buttonByText(fixture.nativeElement as HTMLElement, 'Accrue late fines')!.click();
    http.expectNone('/api/FeeInvoices/late-fines');
    await confirmQuestion(fixture, 'Accrue late fines');

    (await vi.waitFor(() => http.expectOne((r) => r.method === 'POST'))).flush(json(2));
    await vi.waitFor(() => http.expectOne(INVOICES_URL).flush(json([])));
  });

  it('offers no step that changes an invoice to a person who may only view', async () => {
    createPage([AccessRight.View]);
    await openPage([{ ...invoice, lateFine: 50, balance: 750 }]);

    const element = fixture.nativeElement as HTMLElement;
    await vi.waitFor(() => {
      fixture.detectChanges();
      expect(buttonByText(element, 'Details')).toBeDefined();
    });
    const hidden = ['Bill a period', 'Accrue late fines', 'Split invoice', 'Waive fine', 'Void invoice'];
    expect(hidden.filter((label) => buttonByText(element, label))).toEqual([]);
  });

  it('shows the student name of each invoice', async () => {
    await openPage([{ ...invoice, studentName: 'Ali Khan' }]);

    const element = fixture.nativeElement as HTMLElement;
    await vi.waitFor(() => {
      fixture.detectChanges();
      expect(element.textContent).toContain('Ali Khan');
    });
  });

  it('offers collection only while a balance is owed', async () => {
    await openPage([invoice]);

    expect(canCollectInvoice(invoice as never)).toBe(true);
    expect(canCollectInvoice({ ...invoice, balance: 0 } as never)).toBe(false);
  });

  it('opens the details of an invoice with its lines and receipts', async () => {
    await openPage([invoice]);

    fixture.componentInstance.openDetail(invoice as never);
    http.expectOne('/api/FeeInvoices/invoice-1').flush(
      json({
        id: 'invoice-1',
        number: 'INV-CAMPUS-202609-0001',
        studentName: 'Ali Khan',
        academicYear: '2026-2027',
        billingPeriod: '2026-09',
        dueDate: '2026-09-30T00:00:00Z',
        gross: 1000,
        discount: 300,
        net: 700,
        lateFine: 0,
        paid: 400,
        balance: 300,
        status: 'PartiallyPaid',
        tax: 35,
        taxRate: 5,
        previousArrears: 120,
        countryPackCode: 'AE',
        countryPackVersion: 1,
        installments: [{ sequence: 1, amount: 367.5, dueDate: '2026-09-30T00:00:00Z' }],
        lateFineLog: [{ changedAt: '2026-10-05T01:00:00Z', from: 0, to: 55 }],
        lines: [{ feeHeadName: 'Tuition', amount: 1000, discount: 300, net: 735, lateFine: 0, taxRate: 5, tax: 35 }],
        receipts: [
          { id: 'r-1', number: 'RCP-0001', amount: 400, method: 'Cash', receivedOn: '2026-09-05', reference: null, collectedBy: 'Clerk' },
        ],
      }),
    );

    const element = fixture.nativeElement as HTMLElement;
    await vi.waitFor(() => {
      fixture.detectChanges();
      expect(element.textContent).toContain('Tuition');
      expect(element.textContent).toContain('RCP-0001');
      expect(element.textContent).toContain('Ali Khan');
    });
    const shownTaxArrearsAndInstallment = ['35.00', '120.00', '367.50'].filter((amount) => element.textContent?.includes(amount));
    expect(shownTaxArrearsAndInstallment).toEqual(['35.00', '120.00', '367.50']);
    expect(element.textContent).toContain('55.00');
    expect(element.textContent).toContain('Preview PDF');
  });

  it('downloads the batch PDF for the chosen campus and billing period', async () => {
    await openPage([invoice]);

    const page = fixture.componentInstance;
    page.periodFilter.setValue('2026-09');
    page.downloadBatchPdf();

    http
      .expectOne((r) => r.url.startsWith('/api/FeeInvoices/pdf?') && r.url.includes('CampusId=campus-1') && r.url.includes('BillingPeriod=2026-09'))
      .flush(new Blob(['%PDF-1.4'], { type: 'application/pdf' }));
  });

  it('refuses a batch PDF when the billing period is not YYYY-MM', async () => {
    await openPage([invoice]);

    const page = fixture.componentInstance;
    page.periodFilter.setValue('2026-13');
    page.downloadBatchPdf();

    http.expectNone((r) => r.url.startsWith('/api/FeeInvoices/pdf'));
  });

  it('asks for a billing period before it downloads the batch PDF', async () => {
    await openPage([invoice]);

    const page = fixture.componentInstance;
    page.downloadBatchPdf();
    await vi.waitFor(() => {
      fixture.detectChanges();
      expect((fixture.nativeElement as HTMLElement).textContent).toContain('Use the form YYYY-MM');
    });

    http.expectNone((r) => r.url.startsWith('/api/FeeInvoices/pdf'));
  });
});
