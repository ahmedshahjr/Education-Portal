import { provideRouter } from '@angular/router';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { FeeCounterPage } from './fee-counter.page';

const json = (body: unknown) => new Blob([JSON.stringify(body)], { type: 'application/json' });

const invoice = (id: string, balance: number) => ({
  id,
  number: `INV-${id}`,
  studentId: 'student-1',
  campusId: 'campus-1',
  academicYear: '2026-27',
  billingPeriod: '2026-04',
  dueDate: '2026-04-05T00:00:00Z',
  gross: 1000,
  discount: 0,
  net: 1000,
  paid: 1000 - balance,
  balance,
  status: balance === 0 ? 'Paid' : 'Issued',
});

describe('FeeCounterPage (integration)', () => {
  let http: HttpTestingController;
  let fixture: ComponentFixture<FeeCounterPage>;

  beforeEach(() => {
    TestBed.configureTestingModule({
      imports: [FeeCounterPage],
      providers: [provideHttpClient(), provideHttpClientTesting(), provideRouter([])],
    });
    http = TestBed.inject(HttpTestingController);
    fixture = TestBed.createComponent(FeeCounterPage);
  });

  afterEach(() => http.verify());

  it('lists only invoices that still owe money', async () => {
    fixture.detectChanges();
    http.expectOne('/api/Campuses').flush(json([{ id: 'campus-1', name: 'Main campus' }]));
    const request = await vi.waitFor(() => http.expectOne((r) => r.url.startsWith('/api/FeeInvoices')));
    request.flush(json([invoice('a', 600), invoice('b', 0)]));

    const page = fixture.componentInstance;
    await vi.waitFor(() => {
      fixture.detectChanges();
      expect(page.openInvoices().map((i) => i.id)).toEqual(['a']);
    });
  });

  it('refuses an amount above the balance before any payment request is sent', async () => {
    fixture.detectChanges();
    http.expectOne('/api/Campuses').flush(json([{ id: 'campus-1', name: 'Main campus' }]));
    const request = await vi.waitFor(() => http.expectOne((r) => r.url.startsWith('/api/FeeInvoices')));
    request.flush(json([invoice('a', 600)]));

    const page = fixture.componentInstance;
    page.form.patchValue({ invoiceId: 'a', amount: 700, receivedOn: new Date(2026, 3, 10) });
    page.collect();
    fixture.detectChanges();

    http.expectNone((r) => r.method === 'POST');
    await vi.waitFor(() => {
      fixture.detectChanges();
      expect(fixture.nativeElement.textContent).toContain('more than the balance');
    });
  });

  it('sends a valid payment once and shows the receipt number', async () => {
    fixture.detectChanges();
    http.expectOne('/api/Campuses').flush(json([{ id: 'campus-1', name: 'Main campus' }]));
    const listed = await vi.waitFor(() => http.expectOne((r) => r.url.startsWith('/api/FeeInvoices')));
    listed.flush(json([invoice('a', 600)]));

    const page = fixture.componentInstance;
    await vi.waitFor(() => expect(page.openInvoices().map((i) => i.id)).toEqual(['a']));
    page.form.patchValue({ invoiceId: 'a', amount: 250, receivedOn: new Date(2026, 3, 10) });
    page.collect();

    const payment = await vi.waitFor(() => http.expectOne((r) => r.method === 'POST'));
    const sent = JSON.parse(payment.request.body as string);
    expect(sent).toMatchObject({ invoiceId: 'a', amount: 250, method: 'Cash' });
    expect(sent.idempotencyKey).toBeTruthy();
    payment.flush(json({ number: 'RCPT-0001' }));

    await vi.waitFor(() => {
      fixture.detectChanges();
      expect(fixture.nativeElement.textContent).toContain('RCPT-0001');
    });
    const reload = await vi.waitFor(() => http.expectOne((r) => r.url.startsWith('/api/FeeInvoices')));
    reload.flush(json([invoice('a', 350)]));
    fixture.detectChanges();

    // The emptied required fields must not be left in red after the payment (EDP-42 QA).
    expect((fixture.nativeElement as HTMLElement).querySelector('.mat-form-field-invalid')).toBeNull();
  });
});
