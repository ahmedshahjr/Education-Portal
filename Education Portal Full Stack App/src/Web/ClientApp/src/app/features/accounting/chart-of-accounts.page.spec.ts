import { HttpTestingController, TestRequest } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { buttonWithText } from '../../shared/testing/http-test-helpers';
import { AccessRight } from '../../web-api-client';
import { financeProviders, openedDialog } from '../finance-shared/finance-test-helpers';
import { ChartOfAccountsPage } from './chart-of-accounts.page';

const json = (body: unknown) =>
  new Blob([JSON.stringify(body)], { type: 'application/json' });

const ACCOUNTS = [
  {
    id: 'a-1000',
    parentId: null,
    tier: 1,
    code: '1000',
    name: 'Assets',
    type: 'Asset',
    isSystemControl: false,
    isActive: true,
    isPostingLeaf: false,
    balance: 0,
  },
  {
    id: 'a-1101',
    parentId: 'a-1000',
    tier: 2,
    code: '1101',
    name: 'Cash',
    type: 'Asset',
    isSystemControl: true,
    isActive: true,
    isPostingLeaf: true,
    balance: 250,
  },
];

/** Waits until the page has sent a request to the URL, then takes the matching requests. */
async function requestsTo(
  http: HttpTestingController,
  method: string,
  url: string,
): Promise<TestRequest[]> {
  let found: TestRequest[] = [];
  await vi.waitFor(() => {
    found = http.match((r) => r.method === method && r.url === url);
    expect(found.length).toBeGreaterThan(0);
  });
  return found;
}

/** The page reads each response asynchronously, so it is checked again until the rows are drawn. */
async function settle(
  fixture: ComponentFixture<ChartOfAccountsPage>,
  done: () => boolean,
): Promise<void> {
  await vi.waitFor(() => {
    fixture.detectChanges();
    expect(done()).toBe(true);
  });
}

/** Opens the chart with an empty account list loaded. */
async function openEmptyChart(
  http: HttpTestingController,
): Promise<ComponentFixture<ChartOfAccountsPage>> {
  const fixture = TestBed.createComponent(ChartOfAccountsPage);
  fixture.detectChanges();
  (await requestsTo(http, 'GET', '/api/Accounting/accounts')).forEach((r) =>
    r.flush(json([])),
  );
  fixture.detectChanges();
  return fixture;
}

describe('ChartOfAccountsPage', () => {
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: financeProviders(),
    });
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    http.verify();
    document.querySelectorAll('.cdk-overlay-container').forEach((overlay) => overlay.remove());
  });

  it('lists the accounts with their tier, type and posting flag', async () => {
    const fixture = TestBed.createComponent(ChartOfAccountsPage);
    fixture.detectChanges();
    (await requestsTo(http, 'GET', '/api/Accounting/accounts')).forEach((r) =>
      r.flush(json(ACCOUNTS)),
    );
    await settle(fixture, () =>
      ((fixture.nativeElement as HTMLElement).textContent ?? '').includes(
        'Cash',
      ),
    );

    const text = (fixture.nativeElement as HTMLElement).textContent ?? '';
    expect(text).toContain('1101');
    expect(text).toContain('Cash');
    expect(text).toContain('System control');
  });

  it('keeps a system control account on, so its deactivate button is disabled', async () => {
    const fixture = TestBed.createComponent(ChartOfAccountsPage);
    fixture.detectChanges();
    (await requestsTo(http, 'GET', '/api/Accounting/accounts')).forEach((r) =>
      r.flush(json(ACCOUNTS)),
    );
    const element = fixture.nativeElement as HTMLElement;
    await settle(fixture, () => (element.textContent ?? '').includes('Cash'));

    const toggles = Array.from(
      element.querySelectorAll<HTMLButtonElement>('tbody button'),
    ).filter((b) => /Deactivate|Activate/.test(b.textContent ?? ''));
    expect(toggles.length).toBe(2);
    expect(toggles[1].disabled).toBe(true);
    expect(toggles[0].disabled).toBe(false);
  });

  it('adds an account from the button above the chart and reloads the list', async () => {
    const fixture = await openEmptyChart(http);

    buttonWithText(fixture.nativeElement, 'Add account')!.click();
    const dialog = await openedDialog(fixture);
    dialog.form.setValue({ parentId: '', code: '5115', name: 'Electricity expense', type: 'Expense' });
    dialog.submit();

    const [post] = await requestsTo(http, 'POST', '/api/Accounting/accounts');
    post.flush(json('00000000-0000-0000-0000-000000000001'));
    (await requestsTo(http, 'GET', '/api/Accounting/accounts')).forEach((r) => r.flush(json(ACCOUNTS)));
  });

  it('starts a child account under the account it was asked for', async () => {
    const fixture = TestBed.createComponent(ChartOfAccountsPage);
    fixture.detectChanges();
    (await requestsTo(http, 'GET', '/api/Accounting/accounts')).forEach((r) => r.flush(json(ACCOUNTS)));
    const element = fixture.nativeElement as HTMLElement;
    await settle(fixture, () => (element.textContent ?? '').includes('Cash'));

    buttonWithText(element, 'Add child')!.click();
    const dialog = await openedDialog(fixture);

    expect(dialog.form.get('parentId')?.value).toBe('a-1000');
  });

  it('offers no change to a person who may only view', async () => {
    TestBed.resetTestingModule();
    TestBed.configureTestingModule({ providers: financeProviders([AccessRight.View]) });
    http = TestBed.inject(HttpTestingController);
    const fixture = TestBed.createComponent(ChartOfAccountsPage);
    fixture.detectChanges();
    (await requestsTo(http, 'GET', '/api/Accounting/accounts')).forEach((r) => r.flush(json(ACCOUNTS)));
    const element = fixture.nativeElement as HTMLElement;
    await settle(fixture, () => (element.textContent ?? '').includes('Cash'));

    const hidden = ['Add standard chart', 'Add account', 'Add child', 'Deactivate'];
    expect(hidden.filter((label) => buttonWithText(element, label))).toEqual([]);
    expect(element.querySelector('button[aria-label="Edit 1101 Cash"]')).toBeNull();
    expect(buttonWithText(element, 'Details')).toBeDefined();
  });

  it('folds a parent so its child accounts are hidden, and opens them again', async () => {
    const fixture = TestBed.createComponent(ChartOfAccountsPage);
    fixture.detectChanges();
    (await requestsTo(http, 'GET', '/api/Accounting/accounts')).forEach((r) =>
      r.flush(json(ACCOUNTS)),
    );
    const element = fixture.nativeElement as HTMLElement;
    await settle(fixture, () => (element.textContent ?? '').includes('Cash'));

    (element.querySelector('.chart-page__fold') as HTMLButtonElement).click();
    fixture.detectChanges();
    expect(element.textContent).not.toContain('Cash');

    (element.querySelector('.chart-page__fold') as HTMLButtonElement).click();
    fixture.detectChanges();
    expect(element.textContent).toContain('Cash');
  });

  it('filters the accounts by number or name and shows each balance', async () => {
    const fixture = TestBed.createComponent(ChartOfAccountsPage);
    fixture.detectChanges();
    (await requestsTo(http, 'GET', '/api/Accounting/accounts')).forEach((r) =>
      r.flush(json(ACCOUNTS)),
    );
    const element = fixture.nativeElement as HTMLElement;
    await settle(fixture, () => (element.textContent ?? '').includes('Cash'));
    expect(element.textContent).toContain('250.00');

    const search = element.querySelector('.chart-page__filters input') as HTMLInputElement;
    search.value = 'cash';
    search.dispatchEvent(new Event('input'));
    fixture.detectChanges();

    expect(element.textContent).toContain('Cash');
    expect(element.textContent).not.toContain('Assets');
  });

  it('opens the details of an account with its parent and child count', async () => {
    const fixture = TestBed.createComponent(ChartOfAccountsPage);
    fixture.detectChanges();
    (await requestsTo(http, 'GET', '/api/Accounting/accounts')).forEach((r) =>
      r.flush(json(ACCOUNTS)),
    );
    const element = fixture.nativeElement as HTMLElement;
    await settle(fixture, () => (element.textContent ?? '').includes('Cash'));

    // The second row is Cash, whose parent is Assets.
    const details = Array.from(element.querySelectorAll('button')).filter(
      (b) => b.textContent?.trim() === 'Details',
    )[1] as HTMLButtonElement;
    details.click();
    fixture.detectChanges();

    expect(element.textContent).toContain('Account details');
    expect(element.textContent).toContain('1000 Assets');
    expect(element.textContent).toContain('System control account');
  });

  it('renames the account shown in the details and reloads the chart', async () => {
    const fixture = TestBed.createComponent(ChartOfAccountsPage);
    fixture.detectChanges();
    (await requestsTo(http, 'GET', '/api/Accounting/accounts')).forEach((r) => r.flush(json(ACCOUNTS)));
    const host = fixture.nativeElement as HTMLElement;
    await settle(fixture, () => host.querySelectorAll('tbody tr').length === 2);

    buttonWithText(host.querySelectorAll<HTMLElement>('tbody tr')[1], 'Details')!.click();
    fixture.detectChanges();
    host.querySelector<HTMLButtonElement>('button[aria-label="Edit 1101 Cash"]')!.click();
    const dialog = await openedDialog(fixture);
    expect(dialog.form.get('name')?.value).toBe('Cash');
    dialog.form.patchValue({ name: 'Cash on hand' });
    dialog.submit();

    const [update] = await requestsTo(http, 'PUT', '/api/Accounting/accounts/a-1101');
    expect(JSON.parse(update.request.body as string)).toMatchObject({ name: 'Cash on hand', isActive: true });
    update.flush(new Blob([]), { status: 204, statusText: 'No Content' });
    (await requestsTo(http, 'GET', '/api/Accounting/accounts')).forEach((r) => r.flush(json(ACCOUNTS)));
    await settle(fixture, () => (host.querySelector('.chart-page__details')?.textContent ?? '').includes('Cash on hand'));
  });
});
