import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { FeeInvoicesPage } from './fee-invoices.page';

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
  net: 700,
  lateFine: 0,
  paid: 0,
  balance: 700,
  status: 'Issued',
};

describe('FeeInvoicesPage (integration)', () => {
  let http: HttpTestingController;
  let fixture: ComponentFixture<FeeInvoicesPage>;

  beforeEach(() => {
    TestBed.configureTestingModule({
      imports: [FeeInvoicesPage],
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });
    http = TestBed.inject(HttpTestingController);
    fixture = TestBed.createComponent(FeeInvoicesPage);
  });

  afterEach(() => http.verify());

  it('loads the only campus, then shows its invoices with the status in words', async () => {
    fixture.detectChanges();
    http.expectOne('/api/Campuses').flush(json([{ id: 'campus-1', name: 'North' }]));
    await vi.waitFor(() => expect(fixture.componentInstance.campusId()).toBe('campus-1'));
    http.expectOne(INVOICES_URL).flush(json([invoice]));

    const element = fixture.nativeElement as HTMLElement;
    await vi.waitFor(() => {
      fixture.detectChanges();
      expect(element.textContent).toContain('INV-CAMPUS-202609-0001');
      expect(element.textContent).toContain('Issued');
    });
  });

  it('refuses a billing period that is not YYYY-MM before any request is sent', async () => {
    fixture.detectChanges();
    http.expectOne('/api/Campuses').flush(json([{ id: 'campus-1', name: 'North' }]));
    await vi.waitFor(() => expect(fixture.componentInstance.campusId()).toBe('campus-1'));
    http.expectOne(INVOICES_URL).flush(json([]));

    const page = fixture.componentInstance;
    page.billForm.controls.academicYear.setValue('2026-2027');
    page.billForm.controls.billingPeriod.setValue('2026-13');
    page.bill();

    expect(page.billForm.controls.billingPeriod.invalid).toBe(true);
    http.expectNone('/api/FeeInvoices/bill');
  });

  it('refuses an academic year longer than the server limit', async () => {
    fixture.detectChanges();
    http.expectOne('/api/Campuses').flush(json([{ id: 'campus-1', name: 'North' }]));
    await vi.waitFor(() => expect(fixture.componentInstance.campusId()).toBe('campus-1'));
    http.expectOne(INVOICES_URL).flush(json([]));

    const page = fixture.componentInstance;
    page.billForm.controls.academicYear.setValue('2026-20277');
    page.billForm.controls.billingPeriod.setValue('2026-09');
    page.bill();

    expect(page.billForm.controls.academicYear.invalid).toBe(true);
    http.expectNone('/api/FeeInvoices/bill');
  });
});
