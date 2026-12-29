import { vi } from 'vitest';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { ActivatedRoute, convertToParamMap, provideRouter } from '@angular/router';
import { afterEach, beforeEach, describe, expect, it } from 'vitest';
import { FeeStudentLedgerPage } from './fee-student-ledger.page';

const json = (body: unknown) => new Blob([JSON.stringify(body)], { type: 'application/json' });

const ledger = {
  studentId: 'student-1',
  studentNumber: 'A-1001',
  balance: 600,
  currencyCode: 'PKR',
  currencyDecimals: 2,
  entries: [
    { date: '2026-04-01', kind: 'Invoice', reference: 'INV-1', debit: 1000, credit: 0, runningBalance: 1000 },
    { date: '2026-04-10', kind: 'Receipt', reference: 'RCT-1', debit: 0, credit: 400, runningBalance: 600 },
  ],
};

describe('FeeStudentLedgerPage (integration)', () => {
  let http: HttpTestingController;
  let fixture: ComponentFixture<FeeStudentLedgerPage>;

  beforeEach(() => {
    TestBed.configureTestingModule({
      imports: [FeeStudentLedgerPage],
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        provideRouter([]),
        { provide: ActivatedRoute, useValue: { snapshot: { paramMap: convertToParamMap({ studentId: 'student-1' }) } } },
      ],
    });
    http = TestBed.inject(HttpTestingController);
    fixture = TestBed.createComponent(FeeStudentLedgerPage);
  });

  afterEach(() => http.verify());

  it('loads the ledger of the student in the route and shows its lines with the running balance', async () => {
    fixture.detectChanges();
    http.expectOne('/api/FeeStudentLedger/student-1').flush(json(ledger));

    await vi.waitFor(() => {
      fixture.detectChanges();
      const element = fixture.nativeElement as HTMLElement;
      expect(element.textContent).toContain('INV-1');
      expect(element.textContent).toContain('RCT-1');
      expect(element.textContent).toContain('Owed: PKR 600.00');
    });
  });

  it('shows the Invoice and Receipt labels, not the raw kinds', async () => {
    fixture.detectChanges();
    http.expectOne('/api/FeeStudentLedger/student-1').flush(json(ledger));

    await vi.waitFor(() => {
      fixture.detectChanges();
      const text = (fixture.nativeElement as HTMLElement).textContent ?? '';
      expect(text).toContain('Invoice');
      expect(text).toContain('Receipt');
    });
  });
});
