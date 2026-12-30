import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting, TestRequest } from '@angular/common/http/testing';
import { TestbedHarnessEnvironment } from '@angular/cdk/testing/testbed';
import { ApplicationRef } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { MatSelectHarness } from '@angular/material/select/testing';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { answerConfirm, dialogErrors, openedDialog, removeOverlays, saveDialog, typeInto } from '../../shared/testing/open-dialog';
import { PricingPage } from './pricing.page';

const json = (body: unknown) => new Blob([JSON.stringify(body)], { type: 'application/json' });

const plan = { id: 'p1', code: 'STANDARD', name: 'Standard', description: '', isActive: true, modules: ['Exams'] };
const book = {
  id: 'b1', countryCode: 'AE', currencyCode: 'AED', taxRate: 5, isActive: true,
  prices: [{ planCode: 'STANDARD', billingCycle: 'Monthly', price: 10 }],
};
const modules = [
  { code: 'Students', name: 'Students', description: '', isCore: true, isActive: true, isDefaultEnabled: true, sortOrder: 1 },
  { code: 'Exams', name: 'Exams', description: '', isCore: false, isActive: true, isDefaultEnabled: false, sortOrder: 2 },
];

/** Answers the page's start-up requests. */
function answerStartUp(http: HttpTestingController) {
  http.match(() => true).forEach((request: TestRequest) => {
    const url = request.request.url;
    if (url.startsWith('/api/Plans')) {
      request.flush(json([plan]));
    } else if (url.startsWith('/api/PriceBooks')) {
      request.flush(json([book]));
    } else if (url.startsWith('/api/Modules')) {
      request.flush(json(modules));
    } else {
      request.flush(json({ items: [{ id: 'c1', code: 'PK', name: 'Pakistan' }], totalCount: 1 }));
    }
  });
}

async function render() {
  TestBed.configureTestingModule({
    imports: [PricingPage],
    providers: [provideHttpClient(), provideHttpClientTesting()],
  });
  const http = TestBed.inject(HttpTestingController);
  const fixture = TestBed.createComponent(PricingPage);
  fixture.detectChanges();
  answerStartUp(http);
  const element = fixture.nativeElement as HTMLElement;
  await vi.waitFor(() => {
    fixture.detectChanges();
    expect(element.textContent).toContain('Standard');
  });
  return { fixture, http, element };
}

/** Presses the button with this text or accessible name. */
function press(element: HTMLElement, name: string) {
  [...element.querySelectorAll('button')].find((b) => (b.getAttribute('aria-label') ?? b.textContent ?? '').includes(name))!.click();
}

/** Picks an option of a select in the open dialog. */
async function choose(fixture: ComponentFixture<unknown>, controlName: string, text: string) {
  const select = await TestbedHarnessEnvironment.documentRootLoader(fixture).getHarness(
    MatSelectHarness.with({ selector: `mat-dialog-container [formcontrolname="${controlName}"]` })
  );
  await select.open();
  await select.clickOptions({ text });
  await select.close();
}

const body = (request: TestRequest) => JSON.parse(request.request.body as string) as unknown;

/** Answers a save and the reload that follows it. */
async function answerSave(http: HttpTestingController, request: TestRequest, id?: string) {
  if (id) {
    request.flush(json(id));
  } else {
    request.flush(null, { status: 204, statusText: 'No Content' });
  }
  const plans = await vi.waitFor(() => {
    TestBed.inject(ApplicationRef).tick();
    return http.expectOne('/api/Plans');
  });
  plans.flush(json([plan]));
  answerStartUp(http);
}

describe('PricingPage', () => {
  beforeEach(() => TestBed.resetTestingModule());
  afterEach(() => {
    TestBed.inject(HttpTestingController).verify();
    removeOverlays();
  });

  it('keeps the forms out of the page', async () => {
    const { element } = await render();

    expect(element.querySelector('form')).toBeNull();
  });

  it('shows a failed plan save in the plan form and keeps the input', async () => {
    const { http, element } = await render();
    press(element, 'Add plan');
    const dialog = await openedDialog();
    typeInto(dialog, 'code', 'PREMIUM');
    typeInto(dialog, 'name', 'Premium');
    saveDialog();

    const request = http.expectOne({ method: 'POST', url: '/api/Plans' });
    request.flush(new Blob(['']), { status: 403, statusText: 'Forbidden' });

    await vi.waitFor(() => expect(dialogErrors()).toContain('do not have permission'));
    expect(dialog.querySelector<HTMLInputElement>('input[formcontrolname="name"]')!.value).toBe('Premium');
  });

  it('adds a plan with its paid modules only, and reads the list again', async () => {
    const { fixture, http, element } = await render();
    press(element, 'Add plan');
    const dialog = await openedDialog();
    typeInto(dialog, 'code', 'PREMIUM');
    typeInto(dialog, 'name', ' Premium ');
    await choose(fixture, 'modules', 'Exams');
    expect(document.querySelector('.cdk-overlay-container')?.textContent).not.toContain('Students');
    saveDialog();

    const request = http.expectOne({ method: 'POST', url: '/api/Plans' });
    expect(body(request)).toEqual({ code: 'PREMIUM', name: 'Premium', description: '', modules: ['Exams'] });
    await answerSave(http, request, 'p2');
  });

  it('refuses a plan without a code or name, and a code in lower case', async () => {
    const { element } = await render();
    press(element, 'Add plan');
    const dialog = await openedDialog();
    saveDialog();
    expect(dialogErrors()).toBe('Enter upper case letters, digits and underscores, starting with a letter. | Enter a name of at most 100 characters.');

    typeInto(dialog, 'name', 'Premium');
    typeInto(dialog, 'code', 'premium');
    saveDialog();
    expect(dialogErrors()).toBe('Enter upper case letters, digits and underscores, starting with a letter.');
  });

  it('changes a plan and keeps its code', async () => {
    const { http, element } = await render();
    press(element, 'Edit Standard');
    const dialog = await openedDialog();
    expect(dialog.querySelector<HTMLInputElement>('input[formcontrolname="code"]')!.disabled).toBe(true);
    typeInto(dialog, 'name', 'Standard plus');
    saveDialog();

    const request = http.expectOne({ method: 'PUT', url: '/api/Plans/p1' });
    expect(body(request)).toEqual({ id: 'p1', name: 'Standard plus', description: '', isActive: true, modules: ['Exams'] });
    await answerSave(http, request);
  });

  it('asks before it leaves a changed form', async () => {
    const { element } = await render();
    press(element, 'Edit Standard');
    typeInto(await openedDialog(), 'name', 'Other');
    press(document.querySelector('mat-dialog-container')!, 'Cancel');

    await vi.waitFor(() => expect(document.querySelectorAll('mat-dialog-container')).toHaveLength(2));
  });

  it('deletes a plan only after a confirmation that names it', async () => {
    const { http, element } = await render();
    press(element, 'Delete Standard');
    await answerConfirm('Standard', true);

    const request = await vi.waitFor(() => http.expectOne({ method: 'DELETE', url: '/api/Plans/p1' }));
    await answerSave(http, request);
  });

  it('adds a price book, after refusing one without a country or with a currency in lower case', async () => {
    const { fixture, http, element } = await render();
    press(element, 'Add price book');
    const dialog = await openedDialog();
    typeInto(dialog, 'currencyCode', 'pkr');
    saveDialog();
    expect(dialogErrors()).toBe('Choose a country. | Enter three upper case letters, for example PKR.');

    await choose(fixture, 'countryCode', 'Pakistan');
    typeInto(dialog, 'currencyCode', 'PKR');
    saveDialog();
    const request = http.expectOne({ method: 'POST', url: '/api/PriceBooks' });
    expect(body(request)).toEqual({ countryCode: 'PK', currencyCode: 'PKR' });
    await answerSave(http, request, 'b2');
  });

  it('changes a price book, with a tax rate from 0 to 100', async () => {
    const { http, element } = await render();
    press(element, 'Edit price book AE');
    const dialog = await openedDialog();
    for (const refused of ['-1', '100.5', '5.001', '']) {
      typeInto(dialog, 'taxRate', refused);
      saveDialog();
      expect(dialogErrors()).toBe('Enter a rate from 0 to 100, with at most two decimal places.');
    }
    typeInto(dialog, 'taxRate', '100');
    saveDialog();

    const request = http.expectOne({ method: 'PUT', url: '/api/PriceBooks/b1' });
    expect(body(request)).toEqual({ id: 'b1', currencyCode: 'AED', taxRate: 100, isActive: true });
    await answerSave(http, request);
  });

  it('refuses a negative price and a price with three decimals, and accepts 20 or a price of two decimals', async () => {
    const { http, element } = await render();
    press(element, 'Edit Standard, AE, Monthly');
    const dialog = await openedDialog();
    for (const refused of ['-5', '1.001']) {
      typeInto(dialog, 'price', refused);
      saveDialog();
      expect(dialogErrors()).toContain('A price is zero or more');
    }
    typeInto(dialog, 'price', '20');
    expect(dialogErrors()).toBe('');
    typeInto(dialog, 'price', '12.5');
    saveDialog();

    const request = http.expectOne({ method: 'PUT', url: '/api/PriceBooks/b1/prices' });
    expect(body(request)).toEqual({ priceBookId: 'b1', planCode: 'STANDARD', billingCycle: 'Monthly', price: 12.5 });
    await answerSave(http, request);
  });

  it('sets the price of a module, and refuses a price of nothing', async () => {
    const { fixture, http, element } = await render();
    press(element, 'Set a price in AE');
    const dialog = await openedDialog();
    saveDialog();
    expect(dialogErrors()).toBe('Choose a plan or a module.');

    await choose(fixture, 'target', 'A paid module');
    await choose(fixture, 'moduleCode', 'Exams');
    await choose(fixture, 'billingCycle', 'Yearly');
    typeInto(dialog, 'price', '90');
    saveDialog();
    const request = http.expectOne({ method: 'PUT', url: '/api/PriceBooks/b1/prices' });
    expect(body(request)).toEqual({ priceBookId: 'b1', moduleCode: 'Exams', billingCycle: 'Yearly', price: 90 });
    await answerSave(http, request);
  });

  it('removes a price only after a confirmation that names it', async () => {
    const { http, element } = await render();
    press(element, 'Delete Standard, AE, Monthly');
    await answerConfirm('Standard (AE, Monthly)', true);

    const request = await vi.waitFor(() => http.expectOne((r) => r.method === 'DELETE' && r.url.startsWith('/api/PriceBooks/b1/prices?')));
    expect(request.request.url).toContain('planCode=STANDARD');
    expect(request.request.url).toContain('billingCycle=Monthly');
    await answerSave(http, request);
  });
});
