import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { ActivatedRoute, convertToParamMap } from '@angular/router';
import { PaymentMethod } from '../../web-api-client';
import { FeeAgingPage } from './fee-aging.page';

const json = (body: unknown) => new Blob([JSON.stringify(body)], { type: 'application/json' });

const report = {
  buckets: [
    { bucket: '1-30', count: 0, amount: 0 },
    { bucket: '31-60', count: 0, amount: 0 },
    { bucket: 'current', count: 0, amount: 0 },
    { bucket: '61+', count: 1, amount: 1000 },
  ],
  currencyCode: 'PKR',
  currencyDecimals: 2,
  rows: [
    {
      studentId: 'student-1',
      studentNumber: 'A-1001',
      studentName: 'Ali Khan',
      section: 'Grade 1 A',
      current: 0,
      overdue1To30: 0,
      overdue31To60: 0,
      overdue61Plus: 1000,
      total: 1000,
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

  it('shows the four buckets, one row per student and an export link for the chosen campus', async () => {
    fixture.detectChanges();
    http.expectOne('/api/Campuses').flush(json([{ id: 'campus-1', name: 'Main campus' }]));
    const request = await vi.waitFor(() => http.expectOne((r) => r.url.startsWith('/api/FeeAgingReport')));
    request.flush(json(report));

    await vi.waitFor(() => {
      fixture.detectChanges();
      const element = fixture.nativeElement as HTMLElement;
      expect(element.textContent).toContain('61 days or more overdue');
      expect(element.textContent).toContain('A-1001');
      expect(element.textContent).toContain('Ali Khan');
      expect(element.textContent).toContain('PKR 1000.00');
      expect(element.textContent).toContain('Grade 1 A');
      expect(fixture.componentInstance.report()?.buckets.length).toBe(4);
      const link = element.querySelector('a[download]') as HTMLAnchorElement | null;
      expect(link?.getAttribute('href')).toBe('/api/FeeAgingReport/export?campusId=campus-1');
    });
  });

  it('sends the bucket and section filters to the server and to the export link', async () => {
    fixture.detectChanges();
    http.expectOne('/api/Campuses').flush(json([{ id: 'campus-1', name: 'Main campus' }]));
    const first = await vi.waitFor(() => http.expectOne((r) => r.url.startsWith('/api/FeeAgingReport')));
    first.flush(json(report));

    fixture.componentInstance.selectBucket('61+');
    const byBucket = http.expectOne((r) => r.url.startsWith('/api/FeeAgingReport') && r.urlWithParams.includes('Bucket=61%2B'));
    byBucket.flush(json(report));

    fixture.componentInstance.selectSection(' A ');
    const bySection = http.expectOne((r) => r.urlWithParams.includes('Section=A') && r.urlWithParams.includes('Bucket=61%2B'));
    bySection.flush(json(report));
    fixture.detectChanges();
    const link = (fixture.nativeElement as HTMLElement).querySelector('a[download]') as HTMLAnchorElement | null;
    expect(link?.getAttribute('href')).toBe('/api/FeeAgingReport/export?campusId=campus-1&section=A&bucket=61%2B');
  });

  it('sends the due-date window to the server', async () => {
    fixture.detectChanges();
    http.expectOne('/api/Campuses').flush(json([{ id: 'campus-1', name: 'Main campus' }]));
    const first = await vi.waitFor(() => http.expectOne((r) => r.url.startsWith('/api/FeeAgingReport')));
    first.flush(json(report));

    fixture.componentInstance.fromDate.set(new Date(2027, 0, 1));
    fixture.componentInstance.selectDates();
    http
      .expectOne((r) => r.urlWithParams.includes('DueFrom=2027-01-01T00'))
      .flush(json(report));
  });

  it('sends the payment mode of the last receipt to the server', async () => {
    fixture.detectChanges();
    http.expectOne('/api/Campuses').flush(json([{ id: 'campus-1', name: 'Main campus' }]));
    const first = await vi.waitFor(() => http.expectOne((r) => r.url.startsWith('/api/FeeAgingReport')));
    first.flush(json(report));

    fixture.componentInstance.selectMode(PaymentMethod.Cash);
    http.expectOne((r) => r.urlWithParams.includes('Method=Cash')).flush(json(report));
  });

  it('does not call the report until a campus is chosen', () => {
    fixture.detectChanges();
    http.expectOne('/api/Campuses').flush(json([]));
    http.expectNone((r) => r.url.startsWith('/api/FeeAgingReport'));
  });

  it('opens on the campus a dashboard card linked to (EDP-50)', async () => {
    TestBed.resetTestingModule();
    TestBed.configureTestingModule({
      imports: [FeeAgingPage],
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        { provide: ActivatedRoute, useValue: { snapshot: { queryParamMap: convertToParamMap({ campusId: 'campus-2' }) } } },
      ],
    });
    http = TestBed.inject(HttpTestingController);
    fixture = TestBed.createComponent(FeeAgingPage);
    fixture.detectChanges();
    http.expectOne('/api/Campuses').flush(json([{ id: 'campus-1', name: 'Main' }, { id: 'campus-2', name: 'North' }]));

    const request = await vi.waitFor(() => http.expectOne((r) => r.url.startsWith('/api/FeeAgingReport')));

    expect(request.request.urlWithParams).toContain('campus-2');
    request.flush(json(report));
  });
});
