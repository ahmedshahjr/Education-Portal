import { describe, expect, it } from 'vitest';
import { expectFormRoute, renderFormPage } from '../../shared/testing/form-test-helpers';
import { json, until } from '../../shared/testing/http-test-helpers';
import { AccessRight, ModuleCode } from '../../web-api-client';
import { AssetFormPage } from './asset-form.page';
import { PURCHASE_COST_MAX, SERIAL_NUMBER_MAX_LENGTH } from './inventory.logic';

const URL = '/api/Inventory/units';
const TOO_LONG = 'Enter a value up to the length limit.';
const COST = 'Enter an amount of zero or more.';
const filled = {
  campusId: 'c-1',
  serialNumber: 'LAP-009',
  name: 'Laptop',
  category: 'IT',
  purchaseCost: 900 as number | null,
  purchasedOn: new Date(2026, 2, 1) as Date | null,
  warrantyExpiresOn: new Date(2029, 2, 1) as Date | null,
};
const open = () => {
  const page = renderFormPage(AssetFormPage, { query: { campusId: 'c-1' } });
  page.http.expectOne('/api/Campuses').flush(json([{ id: 'c-1', name: 'North' }, { id: 'c-2', name: 'South' }]));
  return page;
};

describe('AssetFormPage', () => {
  it('starts on the campus the register was on', async () => {
    const { fixture, form } = open();

    await until(fixture, () => expect(form.value.campusId).toBe('c-1'));
  });

  it('registers the asset with its cost and dates, then goes back to its campus', async () => {
    const { fixture, http, form, submit, navigate } = open();
    form.setValue({ ...filled, serialNumber: ' LAP-009 ' });
    form.markAsDirty();

    submit();

    const post = http.expectOne({ method: 'POST', url: URL });
    expect(JSON.parse(post.request.body as string)).toEqual({ ...filled, purchasedOn: '2026-03-01', warrantyExpiresOn: '2029-03-01' });
    post.flush(json('u-1'));
    await until(fixture, () => expect(navigate).toHaveBeenCalledWith(['/inventory'], { queryParams: { campusId: 'c-1' } }));
    expect(fixture.componentInstance.hasUnsavedChanges()).toBe(false);
  });

  it.each([0, PURCHASE_COST_MAX, null])('accepts the purchase cost %s', (purchaseCost) => {
    const { http, form, submit } = open();
    form.setValue({ ...filled, purchaseCost });

    submit();

    http.expectOne({ method: 'POST', url: URL });
  });

  it.each([
    ['no campus', { campusId: '' }, 'Choose a campus'],
    ['a serial number of only spaces', { serialNumber: '  ' }, TOO_LONG],
    ['a serial number over the limit', { serialNumber: 'X'.repeat(SERIAL_NUMBER_MAX_LENGTH + 1) }, TOO_LONG],
    ['no item name', { name: '' }, TOO_LONG],
    ['no category', { category: '' }, TOO_LONG],
    ['a negative cost', { purchaseCost: -5 }, COST],
    ['a cost one cent over the limit', { purchaseCost: PURCHASE_COST_MAX + 0.01 }, COST],
    ['a warranty that ends before the purchase', { warrantyExpiresOn: new Date(2026, 1, 28) }, 'The warranty cannot end before the purchase.'],
  ])('sends nothing for %s and says why', (_, wrong, message) => {
    const { http, form, submit, messages } = open();
    form.setValue({ ...filled, ...wrong });

    submit();

    expect(messages()).toEqual([message]);
    http.expectNone(URL);
  });

  it('checks the warranty again when the purchase date changes', () => {
    const { form } = open();
    form.setValue(filled);

    form.patchValue({ purchasedOn: new Date(2030, 0, 1) });

    expect(form.get('warrantyExpiresOn')!.hasError('warrantyBeforePurchase')).toBe(true);
  });

  it('keeps the form and shows why when the server refuses', async () => {
    const { fixture, http, form, submit, messages, navigate } = open();
    form.setValue(filled);
    const message = 'Another asset on this campus already has this serial number.';

    submit();
    http.expectOne(URL).flush(json({ title: 'Validation', status: 400, errors: { SerialNumber: [message] } }), { status: 400, statusText: 'Bad Request' });

    await until(fixture, () => expect(messages()).toEqual([message]));
    expect(navigate).not.toHaveBeenCalled();
  });

  it('needs the Create right and the Inventory module, and asks before typed changes are lost', () =>
    expectFormRoute('inventory/new', ModuleCode.Inventory, AccessRight.Create));
});
