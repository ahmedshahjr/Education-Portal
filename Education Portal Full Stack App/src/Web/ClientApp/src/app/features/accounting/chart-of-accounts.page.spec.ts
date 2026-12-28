import { provideHttpClient } from '@angular/common/http';
import {
  HttpTestingController,
  provideHttpClientTesting,
  TestRequest,
} from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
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

/** Opens the chart with an empty account list loaded, ready for the add form. */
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
      providers: [provideHttpClient(), provideHttpClientTesting(), provideRouter([])],
    });
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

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

  it('refuses a number that is not 4 to 8 digits before sending the form', async () => {
    const fixture = await openEmptyChart(http);

    const component = fixture.componentInstance;
    component['form'].controls.code.setValue('12');
    component['form'].controls.name.setValue('Too short');
    component['add']();
    fixture.detectChanges();

    expect(component['form'].controls.code.hasError('pattern')).toBe(true);
    // The number's own field message shows; the name banner does not, because the name is fine.
    expect(component['errors']()).toEqual([]);
    http.expectNone((r) => r.method === 'POST');
  });

  it('shows the name message when the name is blank', async () => {
    const fixture = await openEmptyChart(http);

    const component = fixture.componentInstance;
    component['form'].controls.code.setValue('1000');
    component['form'].controls.name.setValue('   ');
    component['add']();
    fixture.detectChanges();

    expect(component['errors']().length).toBe(1);
    http.expectNone((r) => r.method === 'POST');
  });

  it('posts a valid account and reloads the list', async () => {
    const fixture = await openEmptyChart(http);

    const component = fixture.componentInstance;
    component['form'].setValue({
      parentId: '',
      code: '5115',
      name: 'Electricity expense',
      type: 'Expense' as never,
    });
    component['add']();

    const [post] = await requestsTo(http, 'POST', '/api/Accounting/accounts');
    const body =
      typeof post.request.body === 'string'
        ? JSON.parse(post.request.body)
        : post.request.body;
    expect(body).toMatchObject({
      code: '5115',
      name: 'Electricity expense',
      type: 'Expense',
    });
    post.flush(json('00000000-0000-0000-0000-000000000001'));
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

    const details = Array.from(host.querySelectorAll<HTMLButtonElement>('tbody button')).filter(
      (b) => b.textContent?.trim() === 'Details',
    );
    details[1].click();
    fixture.detectChanges();
    const input = host.querySelector<HTMLInputElement>('.account-rename input')!;
    expect(input.value).toBe('Cash');
    input.value = 'Cash on hand';
    input.dispatchEvent(new Event('input'));
    fixture.detectChanges();
    host.querySelector<HTMLButtonElement>('.account-rename button')!.click();

    const [update] = await requestsTo(http, 'PUT', '/api/Accounting/accounts/a-1101');
    expect(JSON.parse(update.request.body as string)).toMatchObject({ name: 'Cash on hand', isActive: true });
    update.flush(new Blob([]), { status: 204, statusText: 'No Content' });
    (await requestsTo(http, 'GET', '/api/Accounting/accounts')).forEach((r) => r.flush(json(ACCOUNTS)));
  });
});
