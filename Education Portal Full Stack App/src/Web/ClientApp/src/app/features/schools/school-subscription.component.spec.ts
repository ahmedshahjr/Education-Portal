import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { MatSelectHarness } from '@angular/material/select/testing';
import { TestbedHarnessEnvironment } from '@angular/cdk/testing/testbed';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { answerConfirm, dialogClosed, dialogErrors, openedDialog, removeOverlays, saveDialog, typeInto } from '../../shared/testing/open-dialog';
import { SchoolSummaryDto } from '../../web-api-client';
import { SchoolSubscriptionComponent } from './school-subscription.component';

const json = (body: unknown) => new Blob([JSON.stringify(body)], { type: 'application/json' });
const SCHOOL = '0190f3a0-0000-7000-8000-000000000005';
const url = (path: string) => `/api/Schools/${SCHOOL}/${path}`;

const subscription = {
  id: '0190f3a0-0000-7000-8000-000000000009',
  planCode: 'BASIC',
  countryCode: 'PK',
  currencyCode: 'PKR',
  billingCycle: 'Monthly',
  amount: 25500,
  status: 'Active',
  startDate: '2026-11-01T00:00:00Z',
  endDate: '2026-12-01T00:00:00Z',
  modules: [],
};
const plans = [{ id: 'p1', code: 'BASIC', name: 'Basic', description: '', isActive: true, modules: ['Exams'] }];

async function render(subscriptionResponse: { body?: unknown; status?: number }) {
  TestBed.configureTestingModule({
    imports: [SchoolSubscriptionComponent],
    providers: [provideHttpClient(), provideHttpClientTesting()],
  });
  const http = TestBed.inject(HttpTestingController);
  const fixture = TestBed.createComponent(SchoolSubscriptionComponent);
  fixture.componentRef.setInput('school', new SchoolSummaryDto({ id: SCHOOL, name: 'School One', domain: 'school1.com', isMaster: false, countryId: undefined, countryPackCode: undefined, countryPackVersion: undefined, subscriptionStatus: undefined, trialEndDate: undefined }));
  fixture.detectChanges();
  http.expectOne('/api/Plans').flush(json(plans));
  const response = http.expectOne(url('subscription'));
  if (subscriptionResponse.status === 404) {
    response.flush(json({}), { status: 404, statusText: 'Not Found' });
  } else {
    response.flush(json(subscriptionResponse.body));
  }
  const element = fixture.nativeElement as HTMLElement;
  await vi.waitFor(() => {
    fixture.detectChanges();
    expect(element.querySelector('app-loading-state')).toBeNull();
  });
  return { fixture, http, element };
}

const button = (element: HTMLElement, text: string) =>
  [...element.querySelectorAll<HTMLButtonElement>('button')].find((b) => b.textContent?.trim().startsWith(text))!;

/** After a change the component reloads the subscription from the server. */
async function reloadAfterChange(http: HttpTestingController, body: unknown) {
  await vi.waitFor(() => http.expectOne(url('subscription')).flush(json(body)));
}

describe('SchoolSubscriptionComponent', () => {
  afterEach(() => {
    TestBed.inject(HttpTestingController).verify();
    removeOverlays();
  });

  it('starts a subscription with the plan chosen in the dialog, and asks for a plan first', async () => {
    const { fixture, http, element } = await render({ status: 404 });
    button(element, 'Start subscription').click();
    const dialog = await openedDialog();
    saveDialog();
    expect(dialogErrors()).toBe('Choose a plan.');

    const [plan] = await TestbedHarnessEnvironment.documentRootLoader(fixture).getAllHarnesses(MatSelectHarness);
    await plan.open();
    await plan.clickOptions({ text: 'Basic' });
    typeInto(dialog, 'trialDays', '91');
    saveDialog();
    expect(dialogErrors()).toBe('Enter 0 to 90 days.');
    typeInto(dialog, 'trialDays', '90');
    saveDialog();

    const request = http.expectOne({ method: 'POST', url: url('subscription') });
    expect(JSON.parse(request.request.body as string)).toEqual({ planCode: 'BASIC', modules: [], billingCycle: 'Monthly', trialDays: 90 });
    request.flush(json('0190f3a0-0000-7000-8000-000000000009'));
    await reloadAfterChange(http, subscription);
  });

  it('shows the plan switch on while the plan runs', async () => {
    const { element } = await render({ body: subscription });

    expect(element.querySelector('[role="switch"]')!.getAttribute('aria-checked')).toBe('true');
  });

  it('suspends the plan only after the master confirms', async () => {
    const { http, element } = await render({ body: subscription });

    element.querySelector<HTMLButtonElement>('[role="switch"]')!.click();

    await answerConfirm('School One', true);
    const request = await vi.waitFor(() => http.expectOne(url('subscription/suspend')));
    expect(request.request.method).toBe('POST');
    request.flush(null, { status: 204, statusText: 'No Content' });
    await reloadAfterChange(http, { ...subscription, status: 'Suspended' });
  });

  it('keeps the plan on when the master declines the confirm step', async () => {
    const { http, element } = await render({ body: subscription });

    const toggle = element.querySelector<HTMLButtonElement>('[role="switch"]')!;
    toggle.click();
    await answerConfirm('School One', false);
    await dialogClosed();

    http.expectNone(url('subscription/suspend'));
    expect(toggle.getAttribute('aria-checked')).toBe('true');
  });

  it('reactivates a suspended plan when the switch is turned on', async () => {
    const { http, element } = await render({ body: { ...subscription, status: 'Suspended' } });

    element.querySelector<HTMLButtonElement>('[role="switch"]')!.click();

    const request = http.expectOne(url('subscription/reactivate'));
    expect(request.request.method).toBe('POST');
    request.flush(null, { status: 204, statusText: 'No Content' });
    await reloadAfterChange(http, subscription);
  });

  it('extends the period and reloads it', async () => {
    const { http, element } = await render({ body: subscription });
    button(element, 'Extend').click();
    typeInto(await openedDialog(), 'days', '10');

    saveDialog();

    const request = http.expectOne(url('subscription/extend'));
    expect(JSON.parse(request.request.body as string)).toMatchObject({ days: 10 });
    request.flush(null, { status: 204, statusText: 'No Content' });
    await reloadAfterChange(http, subscription);
  });

  it.each(['0', '367', ''])('sends nothing to extend by "%s" days', async (days) => {
    const { element } = await render({ body: subscription });
    button(element, 'Extend').click();
    typeInto(await openedDialog(), 'days', days);

    saveDialog();

    expect(dialogErrors()).toBe('Enter 1 to 366 days.');
  });

  it('changes the plan, and keeps the choice when the server refuses it', async () => {
    const { fixture, http, element } = await render({ body: subscription });
    button(element, 'Change plan').click();
    await openedDialog();
    const plan = await TestbedHarnessEnvironment.documentRootLoader(fixture).getHarness(MatSelectHarness);
    await plan.open();
    await plan.clickOptions({ text: 'Basic' });

    saveDialog();

    const request = http.expectOne({ method: 'PUT', url: url('subscription/plan') });
    expect(JSON.parse(request.request.body as string)).toEqual({ planCode: 'BASIC' });
    request.flush(json({ errors: { PlanCode: ['The price book has no price for this plan.'] } }), { status: 400, statusText: 'Bad Request' });
    await vi.waitFor(() => expect(dialogErrors()).toBe('The price book has no price for this plan.'));
    expect(await plan.getValueText()).toBe('Basic');
  });
});
