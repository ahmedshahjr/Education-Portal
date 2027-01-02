import { of } from 'rxjs';
import { MatDialog } from '@angular/material/dialog';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting, TestRequest } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { Router } from '@angular/router';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { API_BASE_URL } from '../../web-api-client';
import { answerConfirm, removeOverlays } from '../../shared/testing/open-dialog';
import { SchoolsPage } from './schools.page';
import { columnFilterChoices, filterColumn } from '../../shared/testing/column-filter';

const blob = (body: unknown) => new Blob([JSON.stringify(body)], { type: 'application/json' });

const pageOf = (items: { id: string; name: string; countryId?: string; countryPackCode?: string; countryPackVersion?: number }[]) =>
  blob({
    items: items.map((s) => ({ ...s, domain: `${s.name.toLowerCase().replace(/ /g, '')}.localhost`, isMaster: false })),
    pageNumber: 1,
    totalPages: 1,
    totalCount: items.length,
  });

const countries = blob({
  items: [
    { id: '0190f3a0-0000-7000-8000-000000000001', code: 'PK', name: 'Pakistan', languages: ['en'], defaultLanguage: 'en', timeZoneId: 'Asia/Karachi', currencyCode: 'PKR' },
    { id: '0190f3a0-0000-7000-8000-000000000002', code: 'AE', name: 'United Arab Emirates', languages: ['en'], defaultLanguage: 'en', timeZoneId: 'Asia/Dubai', currencyCode: 'AED' },
  ],
  pageNumber: 1,
  totalPages: 1,
  totalCount: 2,
});

const isSchoolsRequest = (r: { url: string }) => r.url.startsWith('/api/Schools?');

async function render() {
  TestBed.configureTestingModule({
    imports: [SchoolsPage],
    providers: [provideHttpClient(), provideHttpClientTesting(), { provide: API_BASE_URL, useValue: '' }],
  });
  const fixture = TestBed.createComponent(SchoolsPage);
  const http = TestBed.inject(HttpTestingController);
  http.expectOne(isSchoolsRequest).flush(pageOf([{ id: '0190f3a0-0000-7000-8000-000000000007', name: 'Alpha Academy', countryId: '0190f3a0-0000-7000-8000-000000000001', countryPackCode: 'PK', countryPackVersion: 1 }, { id: '0190f3a0-0000-7000-8000-000000000008', name: 'Beta School' }]));
  http.expectOne((r) => r.url.startsWith('/api/Countries?')).flush(countries);
  const element = fixture.nativeElement as HTMLElement;
  await rowsShouldBe(fixture, ['Alpha Academy', 'Beta School']);
  return { fixture, http, element };
}

async function rowsShouldBe(fixture: { whenStable(): Promise<unknown>; detectChanges(): void; nativeElement: HTMLElement }, names: string[]) {
  // The generated client reads every response as a Blob, which is read asynchronously.
  await vi.waitFor(async () => {
    await fixture.whenStable();
    fixture.detectChanges();
    const rows = [...fixture.nativeElement.querySelectorAll('tr.mat-mdc-row td:first-child')];
    expect(rows.map((r) => r.textContent?.trim())).toEqual(names);
  });
}

/** Waits for the (debounced) request for schools and returns it. */
async function nextSchoolsRequest(http: HttpTestingController): Promise<TestRequest> {
  let request: TestRequest | undefined;
  await vi.waitFor(() => {
    request = http.expectOne(isSchoolsRequest);
  });
  return request!;
}

function type(element: HTMLElement, text: string) {
  const input = element.querySelector<HTMLInputElement>('input[type="search"]')!;
  input.value = text;
  input.dispatchEvent(new Event('input'));
}

describe('SchoolsPage', () => {
  afterEach(() => {
    TestBed.inject(HttpTestingController).verify();
    removeOverlays();
  });

  it('shows the country pack each school is bound to, and nothing before it is bound', async () => {
    const { element } = await render();

    const cells = [...element.querySelectorAll('tr.mat-mdc-row td.mat-column-pack')];

    expect(cells.map((c) => c.textContent?.trim())).toEqual(['PK v1', '']);
  });

  it('filters the loaded schools by name on the page, without another request', async () => {
    const { fixture, http, element } = await render();

    type(element, 'alp');
    await rowsShouldBe(fixture, ['Alpha Academy']);
    expect(http.match(isSchoolsRequest)).toEqual([]);
  });

  it('shows each school\'s plan: days left rounded up, a trial ending today or already ended, a paid plan, a lapsed one and no plan', async () => {
    TestBed.configureTestingModule({
      imports: [SchoolsPage],
      providers: [provideHttpClient(), provideHttpClientTesting(), { provide: API_BASE_URL, useValue: '' }],
    });
    const fixture = TestBed.createComponent(SchoolsPage);
    const http = TestBed.inject(HttpTestingController);
    const inDays = (days: number) => new Date(Date.now() + days * 24 * 60 * 60 * 1000).toISOString();
    const school = (id: number, name: string, extra: object) => ({ id: `0190f3a0-0000-7000-8000-0000000001${id}`, name, isMaster: false, ...extra });
    http.expectOne(isSchoolsRequest).flush(
      pageOf([
        school(1, 'Trial School', { subscriptionStatus: 'Trial', trialEndDate: inDays(88) }),
        school(2, 'Ending School', { subscriptionStatus: 'Trial', trialEndDate: inDays(-1) }),
        school(3, 'Paid School', { subscriptionStatus: 'Active' }),
        school(4, 'Late School', { subscriptionStatus: 'PastDue' }),
        school(5, 'New School', {}),
        school(6, 'Hour School', { subscriptionStatus: 'Trial', trialEndDate: inDays(1 / 24) }),
        school(7, 'Past School', { subscriptionStatus: 'Trial', trialEndDate: inDays(-3) }),
      ])
    );
    http.expectOne((r) => r.url.startsWith('/api/Countries?')).flush(countries);
    const element = fixture.nativeElement as HTMLElement;

    await vi.waitFor(() => {
      fixture.detectChanges();
      const plans = [...element.querySelectorAll('tr.mat-mdc-row')].map((row) => row.textContent ?? '');
      expect(plans).toHaveLength(7);
      expect(plans[5]).toContain('Trial (1 day left)');
      expect(plans[6]).toContain('Trial ends today');
      expect(plans[0]).toContain('Trial (');
      expect(plans[0]).toContain('88');
      expect(plans[1]).toContain('Trial ends today');
      expect(plans[2]).toContain('Paid');
      expect(plans[3]).toContain('Payment overdue');
      expect(plans[4]).toContain('No plan');
    });

    // The days left differ from school to school, so the column's filter offers one choice for every trial.
    const choices = await columnFilterChoices(fixture, 'Plan');
    expect(choices.filter((choice) => choice.startsWith('Trial'))).toEqual(['Trial']);
  });

  it('limits the table to one country on the page', async () => {
    const { fixture, element } = await render();

    await filterColumn(fixture, 'Country', 'Pakistan');

    await rowsShouldBe(fixture, ['Alpha Academy']);
    expect(element.querySelector('input[type="search"]')).not.toBeNull();
  });

  it('clears the search and the country from the empty state', async () => {
    const { fixture, element } = await render();

    type(element, 'zzz');
    await vi.waitFor(() => {
      fixture.detectChanges();
      expect(element.textContent).toContain('Clear search');
    });

    [...element.querySelectorAll<HTMLButtonElement>('button')].find((b) => b.textContent?.includes('Clear search'))!.click();

    await rowsShouldBe(fixture, ['Alpha Academy', 'Beta School']);
    expect(element.querySelector<HTMLInputElement>('input[type="search"]')!.value).toBe('');
  });

  it('opens the drawer dialog that adds a school, and shows no inline form in the list', async () => {
    const { element } = await render();
    const openSpy = vi.spyOn(TestBed.inject(MatDialog), 'open').mockReturnValue({ afterClosed: () => of(false) } as never);

    [...element.querySelectorAll<HTMLButtonElement>('button')].find((b) => b.textContent?.trim() === 'Add school')!.click();

    expect(openSpy).toHaveBeenCalled();
    expect(element.querySelector('form')).toBeNull();
  });

  it('deletes a school only after the question names it, then reads the list again', async () => {
    const { http, element } = await render();

    element.querySelector<HTMLButtonElement>('[aria-label="Delete Alpha Academy"]')!.click();
    await answerConfirm('Alpha Academy', true);

    const request = await vi.waitFor(() => http.expectOne((r) => r.method === 'DELETE'));
    expect(request.request.url).toBe('/api/Schools/0190f3a0-0000-7000-8000-000000000007');
    request.flush(null, { status: 204, statusText: 'No Content' });
    (await nextSchoolsRequest(http)).flush(pageOf([]));
  });
});
