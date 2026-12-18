import { provideHttpClient } from '@angular/common/http';
import {
  HttpTestingController,
  provideHttpClientTesting,
  TestRequest,
} from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { VouchersPage } from './vouchers.page';

const json = (body: unknown) =>
  new Blob([JSON.stringify(body)], { type: 'application/json' });

const VOUCHERS = [
  {
    id: 'v-1',
    number: 'JV-2026-0001',
    type: 'Journal',
    entryDate: '2026-12-03',
    campusId: 'c-1',
    narration: 'Opening balance',
    amount: 250,
    source: 'Manual',
    status: 'Posted',
    reversesId: null,
  },
];

/** Waits until the page has sent a request to a URL that starts with the given text. */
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

/** The page loads accounts, campuses and vouchers on start; the test answers all three. */
async function answerInitialLoad(
  http: HttpTestingController,
  vouchers: unknown[],
): Promise<void> {
  (await requestsTo(http, '/api/Accounting/accounts')).forEach((r) =>
    r.flush(json([])),
  );
  (await requestsTo(http, '/api/Campuses')).forEach((r) => r.flush(json([])));
  (await requestsTo(http, '/api/JournalVouchers')).forEach((r) =>
    r.flush(json(vouchers)),
  );
}

describe('VouchersPage', () => {
  let http: HttpTestingController;
  let fixture: ComponentFixture<VouchersPage>;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });
    http = TestBed.inject(HttpTestingController);
    fixture = TestBed.createComponent(VouchersPage);
    fixture.detectChanges();
  });

  afterEach(() => {
    http.verify();
  });

  it('lists the school vouchers and offers a reversal only for posted ones', async () => {
    await answerInitialLoad(http, VOUCHERS);

    await vi.waitFor(() => {
      fixture.detectChanges();
      const text = fixture.nativeElement.textContent as string;
      expect(text).toContain('JV-2026-0001');
      expect(text).toContain('Opening balance');
    });
    const reverse = Array.from(
      fixture.nativeElement.querySelectorAll('button'),
    ).some((b) => (b as HTMLButtonElement).textContent?.trim() === 'Reverse');
    expect(reverse).toBe(true);
  });

  it('refuses an unbalanced voucher before any request is sent', async () => {
    await answerInitialLoad(http, []);

    const page = fixture.componentInstance;
    page['form'].patchValue({
      campusId: 'c-1',
      entryDate: new Date(2026, 11, 3),
      narration: 'Unbalanced',
    });
    page['lines'].controls[0].patchValue({
      accountId: 'a-1',
      debit: 100,
      credit: 0,
    });
    page['lines'].controls[1].patchValue({
      accountId: 'a-2',
      debit: 0,
      credit: 90,
    });
    page['post']();
    fixture.detectChanges();

    expect(page['errors']()[0]).toContain('must be equal');
    http.expectNone((r) => r.method === 'POST');
  });

  it('asks for a reason before a voucher is reversed', async () => {
    await answerInitialLoad(http, VOUCHERS);
    const page = fixture.componentInstance;
    page['reverse'](VOUCHERS[0] as never);

    expect(page['errors']()[0]).toContain('Enter a reason');
    http.expectNone((r) => r.url.includes('/reverse'));
  });
});
