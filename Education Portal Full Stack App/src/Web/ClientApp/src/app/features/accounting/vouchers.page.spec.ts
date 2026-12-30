import { HttpTestingController, TestRequest } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { RightsService } from '../../core/rights/rights.service';
import { buttonWithText } from '../../shared/testing/http-test-helpers';
import { AccessRight } from '../../web-api-client';
import { ALL_RIGHTS, confirmQuestion, financeProviders, openedDialog } from '../finance-shared/finance-test-helpers';
import { VouchersPage } from './vouchers.page';
import { filterColumn } from '../../shared/testing/column-filter';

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

/** Waits until the page has sent a request to exactly this path. */
async function requestsTo(
  http: HttpTestingController,
  prefix: string,
): Promise<TestRequest[]> {
  let found: TestRequest[] = [];
  await vi.waitFor(() => {
    found = http.match((r) => r.url.split('?')[0] === prefix);
    expect(found.length).toBeGreaterThan(0);
  });
  return found;
}

/** The page loads campuses and vouchers on start; the test answers both. */
async function answerInitialLoad(
  http: HttpTestingController,
  vouchers: unknown[],
): Promise<void> {
  (await requestsTo(http, '/api/Campuses')).forEach((r) => r.flush(json([])));
  (await requestsTo(http, '/api/JournalVouchers')).forEach((r) =>
    r.flush(json(vouchers)),
  );
}

describe('VouchersPage', () => {
  let http: HttpTestingController;
  let fixture: ComponentFixture<VouchersPage>;

  beforeEach(() => createPage());

  function createPage(rights: readonly AccessRight[] = ALL_RIGHTS): void {
    TestBed.resetTestingModule();
    TestBed.configureTestingModule({ providers: financeProviders(rights) });
    http = TestBed.inject(HttpTestingController);
    fixture = TestBed.createComponent(VouchersPage);
    fixture.detectChanges();
  }

  afterEach(() => {
    http.match((r) => r.url.endsWith('/attachments'));
    http.verify();
    document.querySelectorAll('.cdk-overlay-container').forEach((overlay) => overlay.remove());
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

  it('links to the page that posts a voucher', async () => {
    await answerInitialLoad(http, VOUCHERS);

    const link = Array.from((fixture.nativeElement as HTMLElement).querySelectorAll('a')).find((a) => a.textContent?.trim() === 'Post a voucher');
    expect(link?.getAttribute('href')).toBe('/journal-vouchers/new');
  });

  it('offers no posting and no reversal to a person who may only view', async () => {
    http.match(() => true);
    createPage([AccessRight.View]);
    await answerInitialLoad(http, VOUCHERS);
    const element = fixture.nativeElement as HTMLElement;
    await vi.waitFor(() => {
      fixture.detectChanges();
      expect(buttonWithText(element, 'Details')).toBeDefined();
    });

    expect(element.textContent).not.toContain('Post a voucher');
    expect(buttonWithText(element, 'Reverse')).toBeUndefined();
  });

  /** Presses Reverse on the row of the only voucher, and returns the dialog it opens. */
  async function askToReverse() {
    await vi.waitFor(() => {
      fixture.detectChanges();
      expect(buttonWithText(fixture.nativeElement, 'Reverse')).toBeDefined();
    });
    buttonWithText(fixture.nativeElement, 'Reverse')!.click();
    return openedDialog(fixture);
  }

  it('asks for a reason before a voucher is reversed', async () => {
    await answerInitialLoad(http, VOUCHERS);
    const dialog = await askToReverse();
    expect(dialog.element.textContent).toContain('JV-2026-0001');

    dialog.submit();

    await dialog.shows('Enter a reason');
    http.expectNone((r) => r.url.includes('/reverse'));
  });

  it('filters the list by search text, source and date range', async () => {
    const feeReceipt = {
      ...VOUCHERS[0],
      id: 'v-2',
      number: 'JV-2026-0002',
      narration: 'Fee receipt 77',
      entryDate: '2026-11-01',
      source: 'Fees',
    };
    await answerInitialLoad(http, [...VOUCHERS, feeReceipt]);
    const page = fixture.componentInstance;

    await vi.waitFor(() => {
      fixture.detectChanges();
      expect(fixture.nativeElement.textContent).toContain('JV-2026-0002');
    });

    const search = fixture.nativeElement.querySelector('app-search-input input') as HTMLInputElement;
    const typeSearch = (text: string) => {
      search.value = text;
      search.dispatchEvent(new Event('input'));
      fixture.detectChanges();
    };
    typeSearch('fee receipt');
    await vi.waitFor(() => {
      fixture.detectChanges();
      expect(fixture.nativeElement.textContent).not.toContain('JV-2026-0001');
    });
    expect(fixture.nativeElement.textContent).toContain('JV-2026-0002');

    typeSearch('');
    await filterColumn(fixture, 'Source', 'Manual');
    await vi.waitFor(() => {
      fixture.detectChanges();
      expect(fixture.nativeElement.textContent).toContain('JV-2026-0001');
    });
    expect(fixture.nativeElement.textContent).not.toContain('JV-2026-0002');

    await filterColumn(fixture, 'Source');
    page['fromDate'].set('2026-12-01');
    fixture.detectChanges();
    expect(fixture.nativeElement.textContent).toContain('JV-2026-0001');
    expect(fixture.nativeElement.textContent).not.toContain('JV-2026-0002');

    page['fromDate'].set('2027-01-01');
    fixture.detectChanges();
    expect(fixture.nativeElement.textContent).toContain('No matching rows');
  });

  it('clears the open voucher when another voucher fails to load', async () => {
    await answerInitialLoad(http, VOUCHERS);
    await vi.waitFor(() => {
      fixture.detectChanges();
      expect(fixture.nativeElement.textContent).toContain('JV-2026-0001');
    });
    // A voucher is open; opening a different one fails, so the old one must not stay on screen.
    fixture.componentInstance['detail'].set({
      voucher: VOUCHERS[0],
      lines: [],
      audit: { postedAt: '2026-12-10T08:00:00Z', reversalReason: null, reversedByVoucherId: null },
    } as never);

    fixture.componentInstance['openById']('v-missing');
    (await requestsTo(http, '/api/JournalVouchers/v-missing')).forEach((r) =>
      r.flush(json({ title: 'Not found' }), { status: 404, statusText: 'Not Found' }),
    );

    await vi.waitFor(() => {
      fixture.detectChanges();
      expect(fixture.componentInstance['errors']().length).toBeGreaterThan(0);
    });
    expect(fixture.componentInstance['detail']()).toBeNull();
  });

  it('reloads the open voucher after it is reversed, so its details are not stale', async () => {
    await answerInitialLoad(http, VOUCHERS);
    await vi.waitFor(() => {
      fixture.detectChanges();
      expect(fixture.nativeElement.textContent).toContain('JV-2026-0001');
    });
    // Open the voucher's details directly, so the test starts from the open state.
    fixture.componentInstance['detail'].set({
      voucher: VOUCHERS[0],
      lines: [],
      audit: { postedAt: '2026-12-10T08:00:00Z', reversalReason: null, reversedByVoucherId: null },
    } as never);

    const dialog = await askToReverse();
    dialog.form.setValue({ reason: 'Wrong account' });
    dialog.submit();
    const post = http.expectOne((r) => r.method === 'POST' && r.url.startsWith('/api/JournalVouchers/v-1/reverse'));
    expect(JSON.parse(post.request.body as string)).toEqual(expect.objectContaining({ reason: 'Wrong account' }));
    post.flush(json({}));

    // After the reversal the page reloads the open voucher, so the reversal shows at once.
    await vi.waitFor(() => {
      const reloads = http.match((r) => r.method === 'GET' && r.url === '/api/JournalVouchers/v-1');
      expect(reloads.length).toBe(1);
      reloads.forEach((r) =>
        r.flush(json({ voucher: VOUCHERS[0], lines: [], audit: { postedAt: '2026-12-10T08:00:00Z', reversalReason: 'Wrong account', reversedByVoucherId: 'v-9' } })),
      );
    });

    // The reversal also reloads the list, which the test answers too.
    await answerInitialLoad(http, VOUCHERS);
  });

  it('opens a voucher with its lines and totals', async () => {
    await answerInitialLoad(http, VOUCHERS);

    await vi.waitFor(() => {
      fixture.detectChanges();
      expect(fixture.nativeElement.textContent).toContain('JV-2026-0001');
    });
    const details = Array.from(
      fixture.nativeElement.querySelectorAll('button'),
    ).find((b) => (b as HTMLButtonElement).textContent?.trim() === 'Details') as HTMLButtonElement;
    details.click();

    (await requestsTo(http, '/api/JournalVouchers/v-1')).forEach((r) =>
      r.flush(
        json({
          voucher: VOUCHERS[0],
          lines: [
            { accountId: 'a-1', accountCode: '1101', accountName: 'Cash', debit: 250, credit: 0 },
            { accountId: 'a-2', accountCode: '4101', accountName: 'Fees', debit: 0, credit: 250 },
          ],
          audit: {
            postedAt: '2026-12-10T08:00:00Z',
            reversalReason: null,
            reversedByVoucherId: 'v-9',
            reversedByNumber: 'JV-2026-0009',
            reversedAt: '2026-12-11T08:00:00Z',
          },
        }),
      ),
    );

    await vi.waitFor(() => {
      fixture.detectChanges();
      const text = fixture.nativeElement.textContent as string;
      expect(text).toContain('Voucher JV-2026-0001');
      expect(text).toContain('1101 Cash');
      expect(text).toContain('4101 Fees');
      expect(text).toContain('Totals');
      expect(text).toContain('250.00');
      for (const label of ['Posted', 'Reversed by', 'JV-2026-0009']) {
        expect(text).toContain(label);
      }
    });
  });

  describe('approval (EDP-90)', () => {
    const detail = (audit: object, voucher: object = {}) => ({
      voucher: { ...VOUCHERS[0], approvedAt: null, ...voucher },
      lines: [],
      audit: { postedAt: '2026-12-03T10:00:00Z', postedByMe: false, ...audit },
    });

    async function openVoucher(body: unknown, mayApprove: boolean): Promise<void> {
      vi.spyOn(TestBed.inject(RightsService), 'can').mockReturnValue(mayApprove);
      await answerInitialLoad(http, VOUCHERS);
      fixture.componentInstance['openById']('v-1');
      (await requestsTo(http, '/api/JournalVouchers/v-1')).forEach((r) => r.flush(json(body)));
      await vi.waitFor(() => {
        fixture.detectChanges();
        expect(fixture.nativeElement.textContent).toContain('Approval');
        expect(fixture.nativeElement.querySelector('.vouchers-page__details')).not.toBeNull();
      });
    }

    const approveButton = () => fixture.nativeElement.querySelector('.vouchers-page__approve') as HTMLButtonElement | null;

    it('asks first, then approves a voucher another person posted and reloads it', async () => {
      await openVoucher(detail({}), true);
      approveButton()!.click();
      http.expectNone((r) => r.url.includes('/approve'));
      expect(await confirmQuestion(fixture, 'Approve voucher')).toContain('JV-2026-0001');

      const [post] = await requestsTo(http, '/api/JournalVouchers/v-1/approve');
      expect(post.request.method).toBe('POST');
      post.flush(new Blob([]), { status: 204, statusText: 'No Content' });

      // The page reloads the list and the open voucher. The list URL is a prefix of the voucher's, so each is matched exactly.
      (await requestsTo(http, '/api/Campuses')).forEach((r) => r.flush(json([])));
      let list: TestRequest[] = [];
      let opened: TestRequest[] = [];
      await vi.waitFor(() => {
        list = list.concat(http.match((r) => r.url === '/api/JournalVouchers'));
        opened = opened.concat(http.match((r) => r.url === '/api/JournalVouchers/v-1'));
        expect(list.length + opened.length).toBe(2);
      });
      list.forEach((r) => r.flush(json(VOUCHERS)));
      opened.forEach((r) => r.flush(json(detail({}, { approvedAt: '2026-12-04T10:00:00Z' }))));
      await vi.waitFor(() => {
        fixture.detectChanges();
        expect(fixture.nativeElement.textContent).toContain('Approved on');
        expect(approveButton()).toBeNull();
      });
    });

    it('offers no approve button to the poster', async () => {
      await openVoucher(detail({ postedByMe: true }), true);
      expect(approveButton()).toBeNull();
    });

    it('offers no approve button without the right', async () => {
      await openVoucher(detail({}), false);
      expect(approveButton()).toBeNull();
    });
  });
});
