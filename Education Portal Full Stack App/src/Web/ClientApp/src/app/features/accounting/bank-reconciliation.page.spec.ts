import { provideHttpClient } from '@angular/common/http';
import {
  HttpTestingController,
  provideHttpClientTesting,
  TestRequest,
} from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { BankReconciliationPage } from './bank-reconciliation.page';

const json = (body: unknown) =>
  new Blob([JSON.stringify(body)], { type: 'application/json' });

/** Waits for a request to leave the page, then takes it so that it is answered once. */
async function requestsTo(
  http: HttpTestingController,
  prefix: string,
): Promise<TestRequest[]> {
  let found: TestRequest[] = [];
  await vi.waitFor(() => {
    found = http.match((r) => r.url.startsWith(prefix));
    expect(found.length).toBeGreaterThan(0);
  });
  return found;
}

describe('BankReconciliationPage', () => {
  let http: HttpTestingController;
  let fixture: ComponentFixture<BankReconciliationPage>;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });
    http = TestBed.inject(HttpTestingController);
    fixture = TestBed.createComponent(BankReconciliationPage);
    fixture.detectChanges();
    http
      .match((r) => r.url.startsWith('/api/Campuses'))
      .forEach((r) => r.flush(json([])));
  });

  afterEach(() => {
    http.verify();
  });

  it('shows a drift and says it is not reconciled', async () => {
    const page = fixture.componentInstance;
    page['checkForm'].patchValue({ asAt: new Date(2026, 11, 31) });
    page['check']();

    const pending = await requestsTo(http, '/api/Accounting/reconciliation');
    pending.forEach((r) =>
      r.flush(
        json({
          bookedPayouts: 300,
          recordedPayouts: 200,
          drift: 100,
          reconciled: false,
        }),
      ),
    );

    await vi.waitFor(() => {
      fixture.detectChanges();
      const text = fixture.nativeElement.textContent as string;
      expect(text).toContain('100.00');
      expect(text).toContain('Not reconciled');
      expect(text).toContain('Discrepancy');
      expect(text).toContain('All campuses');
      expect(text).toContain('1102');
    });
  });

  it('shows the server message when a duplicate reference is refused', async () => {
    const page = fixture.componentInstance;
    page['payoutForm'].patchValue({
      campusId: 'c-1',
      reference: 'GW-0001',
      paidOn: new Date(2026, 11, 10),
      amount: 300,
    });
    page['recordPayout']();

    const pending = await requestsTo(http, '/api/Accounting/payouts');
    pending.forEach((r) =>
      r.flush(
        json({
          title: 'Validation failed',
          errors: {
            Reference: [
              'A payout with this reference is already recorded for the school.',
            ],
          },
        }),
        { status: 400, statusText: 'Bad Request' },
      ),
    );

    await vi.waitFor(() => {
      fixture.detectChanges();
      const text = fixture.nativeElement.textContent as string;
      expect(text).toContain('already recorded');
    });
  });

  it('refuses to send a payout with an empty reference or a zero amount', () => {
    const page = fixture.componentInstance;
    page['payoutForm'].patchValue({
      campusId: 'c-1',
      reference: '',
      paidOn: new Date(2026, 11, 10),
      amount: 0,
    });
    page['recordPayout']();

    http.expectNone((r) => r.url.startsWith('/api/Accounting/payouts'));
    expect(page['payoutForm'].controls.reference.invalid).toBe(true);
    expect(page['payoutForm'].controls.amount.invalid).toBe(true);
  });

  it('asks for the day instead of failing silently', async () => {
    fixture.componentInstance['check']();

    await vi.waitFor(() => {
      fixture.detectChanges();
      const error = fixture.nativeElement.querySelector('mat-error') as HTMLElement | null;
      expect(error?.textContent).toContain('Choose a date.');
    });
    http.expectNone((r) => r.url.startsWith('/api/Accounting/reconciliation'));
  });
});
