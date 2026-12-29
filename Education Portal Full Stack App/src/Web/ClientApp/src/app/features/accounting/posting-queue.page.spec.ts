import { provideHttpClient } from '@angular/common/http';
import {
  HttpTestingController,
  provideHttpClientTesting,
  TestRequest,
} from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { FeePostingStatus } from '../../web-api-client';
import { PostingQueuePage } from './posting-queue.page';

const json = (body: unknown) =>
  new Blob([JSON.stringify(body)], { type: 'application/json' });

const CAMPUSES = [{ id: 'c-1', name: 'Main Campus' }];

const FAILED = {
  id: 'p-1',
  source: 'Fees',
  eventType: 'Invoice',
  campusId: 'c-1',
  createdAt: '2026-12-03T06:00:00Z',
  amount: 1000,
  status: 'Failed',
  attempts: 1,
  lastError: 'The chart of accounts has no 1201 or 4101 account',
  voucherNumber: null,
  voucherId: null,
};

/** Waits until the page has sent a request to a URL that starts with the given text, and takes those requests. */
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

/** The page loads the campuses and the queue on start; the test answers both. */
async function answerInitialLoad(
  http: HttpTestingController,
  postings: unknown[],
): Promise<void> {
  (await requestsTo(http, '/api/Campuses')).forEach((r) => r.flush(json(CAMPUSES)));
  (await requestsTo(http, '/api/PostingQueue')).forEach((r) => r.flush(json(postings)));
}

describe('PostingQueuePage', () => {
  let http: HttpTestingController;
  let fixture: ComponentFixture<PostingQueuePage>;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting(), provideRouter([])],
    });
    http = TestBed.inject(HttpTestingController);
    fixture = TestBed.createComponent(PostingQueuePage);
    fixture.detectChanges();
  });

  afterEach(() => {
    http.verify();
  });

  it('links a posted voucher and asks the server for one source module', async () => {
    await answerInitialLoad(http, [{ ...FAILED, status: 'Posted', voucherId: 'v-1', voucherNumber: 'JV-2026-0001' }]);

    await vi.waitFor(() => {
      fixture.detectChanges();
      const link = fixture.nativeElement.querySelector('a') as HTMLAnchorElement | null;
      expect(link?.textContent).toContain('JV-2026-0001');
      expect(link?.getAttribute('href')).toBe('/journal-vouchers?voucher=v-1');
    });

    const page = fixture.componentInstance;
    page['sourceFilter'].set(page['feesSource']);
    page['load']();
    const [filtered] = await requestsTo(http, '/api/PostingQueue');
    expect(filtered.request.urlWithParams).toContain('source=Fees');
    filtered.flush(json([]));
  });

  it('lists the postings with their campus, status and retries, and shows the reason in the details', async () => {
    await answerInitialLoad(http, [FAILED]);

    await vi.waitFor(() => {
      fixture.detectChanges();
      const text = fixture.nativeElement.textContent as string;
      expect(text).toContain('Main Campus');
      expect(text).toContain('Invoice');
      expect(text).toContain('Failed');
    });
    const details = Array.from(fixture.nativeElement.querySelectorAll('button')).find(
      (b) => (b as HTMLButtonElement).textContent?.trim() === 'Details',
    ) as HTMLButtonElement;
    details.click();

    await vi.waitFor(() => {
      fixture.detectChanges();
      expect(fixture.nativeElement.textContent).toContain(
        'The chart of accounts has no 1201 or 4101 account',
      );
    });
  });

  it('posts the failed postings again and shows the result', async () => {
    await answerInitialLoad(http, [FAILED]);
    await vi.waitFor(() => {
      fixture.detectChanges();
      expect(fixture.nativeElement.textContent).toContain('Invoice');
    });

    const retry = Array.from(fixture.nativeElement.querySelectorAll('button')).find(
      (b) => (b as HTMLButtonElement).textContent?.trim() === 'Retry failed',
    ) as HTMLButtonElement;
    retry.click();

    (await requestsTo(http, '/api/PostingQueue/retry-failed')).forEach((r) => {
      expect(r.request.method).toBe('POST');
      r.flush(json({ posted: 1, failed: 0 }));
    });
    (await requestsTo(http, '/api/PostingQueue')).forEach((r) =>
      r.flush(json([{ ...FAILED, status: 'Posted', attempts: 1, lastError: null, voucherNumber: 'JV-2026-0007', voucherId: 'v-7' }])),
    );

    await vi.waitFor(() => {
      fixture.detectChanges();
      const text = fixture.nativeElement.textContent as string;
      expect(text).toContain('Posted 1 and failed 0.');
      expect(text).toContain('JV-2026-0007');
    });
  });

  it('sends the status and the date range to the server, with each date as UTC midnight', async () => {
    await answerInitialLoad(http, []);
    const page = fixture.componentInstance;

    page['statusFilter'].set(FeePostingStatus.Failed);
    page['fromDate'].set('2026-12-01');
    page['toDate'].set('2026-12-31');
    page['load']();

    const [request] = await requestsTo(http, '/api/PostingQueue?');
    const url = decodeURIComponent(request.request.url);
    expect(url).toContain('status=Failed');
    expect(url).toContain('from=2026-12-01T00:00:00.000Z');
    expect(url).toContain('to=2026-12-31T00:00:00.000Z');
    request.flush(json([]));
  });
});
