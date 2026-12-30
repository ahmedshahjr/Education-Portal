import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { describe, expect, it, vi } from 'vitest';
import { API_BASE_URL } from '../../web-api-client';
import { MyLoansPage } from './my-loans.page';

const json = (body: unknown) => new Blob([JSON.stringify(body)], { type: 'application/json' });

async function render(loans: unknown[], text: string) {
  TestBed.configureTestingModule({
    imports: [MyLoansPage],
    providers: [provideHttpClient(), provideHttpClientTesting(), { provide: API_BASE_URL, useValue: '' }],
  });
  const fixture = TestBed.createComponent(MyLoansPage);
  const http = TestBed.inject(HttpTestingController);
  fixture.detectChanges();
  http.expectOne('/api/EmployeeLoans/my').flush(json(loans));
  await vi.waitFor(() => {
    fixture.detectChanges();
    expect(fixture.nativeElement.textContent).toContain(text);
  });
  http.verify();
  return fixture.nativeElement.textContent as string;
}

describe('MyLoansPage (integration)', () => {
  it('shows each of my loans with its state, balance and schedule', async () => {
    const text = await render(
      [
        {
          id: 'loan-1',
          loanNumber: 'LN-0001-0001',
          principal: 1000,
          remainingBalance: 0,
          status: 'Settled',
          currencyDecimals: 2,
          adjustment: { type: 'EarlySettlement', amount: 400, settledOn: '2026-11-15' },
          installments: [{ number: 1, dueMonth: '2026-11-01', amount: 1000, isRecovered: true }],
        },
      ],
      'LN-0001-0001',
    );

    expect(text).toContain('Settled');
    expect(text).toContain('Remaining balance: 0.00');
    expect(text).toContain('Recovered');
    expect(text).toContain('Early settlement: 400.00');
  });

  it('says so when I have no loans', async () => {
    await render([], 'You have no loans.');
  });
});
