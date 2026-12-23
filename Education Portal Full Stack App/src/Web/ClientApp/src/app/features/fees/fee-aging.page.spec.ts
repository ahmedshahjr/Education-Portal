import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { FeeAgingPage } from './fee-aging.page';

const json = (body: unknown) => new Blob([JSON.stringify(body)], { type: 'application/json' });

const report = {
  buckets: [
    { bucket: '1-30', count: 0, amount: 0 },
    { bucket: '31-60', count: 0, amount: 0 },
    { bucket: 'current', count: 0, amount: 0 },
    { bucket: '61+', count: 1, amount: 1000 },
  ],
  rows: [
    {
      invoiceId: 'invoice-1',
      invoiceNumber: 'INV-1',
      campusId: 'campus-1',
      dueDate: '2026-04-30',
      daysPastDue: 236,
      balance: 1000,
      bucket: '61+',
    },
  ],
};

describe('FeeAgingPage (integration)', () => {
  let http: HttpTestingController;
  let fixture: ComponentFixture<FeeAgingPage>;

  beforeEach(() => {
    TestBed.configureTestingModule({
      imports: [FeeAgingPage],
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });
    http = TestBed.inject(HttpTestingController);
    fixture = TestBed.createComponent(FeeAgingPage);
  });

  afterEach(() => http.verify());

  it('shows the four buckets, the overdue invoices and an export link for the chosen campus', async () => {
    fixture.detectChanges();
    http.expectOne('/api/Campuses').flush(json([{ id: 'campus-1', name: 'Main campus' }]));
    const request = await vi.waitFor(() => http.expectOne((r) => r.url.startsWith('/api/FeeAgingReport')));
    request.flush(json(report));

    await vi.waitFor(() => {
      fixture.detectChanges();
      const element = fixture.nativeElement as HTMLElement;
      expect(element.textContent).toContain('61 days or more overdue');
      expect(element.textContent).toContain('INV-1');
      expect(fixture.componentInstance.report()?.buckets.length).toBe(4);
      const link = element.querySelector('a[download]') as HTMLAnchorElement | null;
      expect(link?.getAttribute('href')).toBe('/api/FeeAgingReport/export?campusId=campus-1');
    });
  });

  it('does not call the report until a campus is chosen', () => {
    fixture.detectChanges();
    http.expectOne('/api/Campuses').flush(json([]));
    http.expectNone((r) => r.url.startsWith('/api/FeeAgingReport'));
  });
});
