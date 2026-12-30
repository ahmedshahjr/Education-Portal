import { afterEach, describe, expect, it } from 'vitest';
import { expectCancelToAsk, renderFormDialog } from '../../shared/testing/form-test-helpers';
import { json, until } from '../../shared/testing/http-test-helpers';
import { pickOption } from '../../shared/testing/render-dialog';
import { HandOverAssetDialog } from './hand-over-asset.dialog';
import { CONDITION_MAX_LENGTH, RETIRE_REASON_MAX_LENGTH, WRITE_OFF_REASON_MAX_LENGTH } from './inventory.logic';
import { RetireAssetDialog } from './retire-asset.dialog';
import { TakeBackAssetDialog } from './take-back-asset.dialog';

const unit = { id: 'unit-1', serialNumber: 'LAP-001', name: 'Laptop', status: 'Available' };
const url = (action: string) => ({ method: 'POST', url: `/api/Inventory/units/unit-1/${action}` });

afterEach(() => document.querySelectorAll('.cdk-overlay-container').forEach((overlay) => overlay.replaceChildren()));

describe('HandOverAssetDialog', () => {
  const open = () => renderFormDialog(HandOverAssetDialog, unit);

  it('hands the asset to the chosen person with its condition', async () => {
    const { fixture, http, element, form, submit, close } = open();
    http.expectOne('/api/UserDetails').flush(json([{ id: 'person-1', firstName: 'Sara', lastName: 'Khan', userType: 'Teacher' }]));
    await pickOption(element, 'holderId', 'Sara Khan');
    form.patchValue({ issueCondition: ' Good ' });

    submit();

    const post = http.expectOne(url('custody'));
    expect(JSON.parse(post.request.body as string)).toEqual({ holderId: 'person-1', issueCondition: 'Good' });
    post.flush(json('l-1'));
    await until(fixture, () => expect(close).toHaveBeenCalledWith(true));
  });

  it.each([
    ['no person', { holderId: '' }, 'Choose who takes the asset.'],
    ['a condition of only spaces', { issueCondition: '  ' }, 'Enter a value up to the length limit.'],
    ['a condition over the limit', { issueCondition: 'x'.repeat(CONDITION_MAX_LENGTH + 1) }, 'Enter a value up to the length limit.'],
  ])('sends nothing for %s and says why', (_, wrong, message) => {
    const { http, form, submit, messages } = open();
    form.setValue({ holderId: 'person-1', issueCondition: 'Good', ...wrong });

    submit();

    expect(messages()).toEqual([message]);
    http.expectNone(url('custody'));
  });

  it('asks before typed changes are lost', () => expectCancelToAsk(open()));
});

describe('TakeBackAssetDialog', () => {
  it.each([
    ['without a condition', { returnCondition: '', needsRepair: false }, { needsRepair: false }],
    ['with a condition and a repair', { returnCondition: ' Broken lid ', needsRepair: true }, { returnCondition: 'Broken lid', needsRepair: true }],
  ])('takes the asset back %s', async (_, value, body) => {
    const { fixture, http, form, submit, close } = renderFormDialog(TakeBackAssetDialog, unit);
    form.setValue(value);

    submit();

    const post = http.expectOne(url('return'));
    expect(JSON.parse(post.request.body as string)).toEqual(body);
    post.flush(null);
    await until(fixture, () => expect(close).toHaveBeenCalledWith(true));
  });
});

describe('RetireAssetDialog', () => {
  const open = (status: string) => renderFormDialog(RetireAssetDialog, { ...unit, status });

  it.each([
    ['Available', 'Retire an asset', 'retire'],
    ['Maintenance', 'Retire an asset', 'retire'],
    ['Issued', 'Write off an asset still held', 'write-off'],
  ])('takes an asset that is %s out of use with its reason', async (status, heading, action) => {
    const { fixture, http, element, form, submit, close } = open(status);
    expect(element.querySelector('h2')!.textContent).toBe(heading);
    form.setValue({ reason: ' Beyond repair ' });

    submit();

    const post = http.expectOne(url(action));
    expect(JSON.parse(post.request.body as string)).toEqual({ unitId: 'unit-1', reason: 'Beyond repair' });
    post.flush(null);
    await until(fixture, () => expect(close).toHaveBeenCalledWith(true));
  });

  it.each([
    ['no reason', 'Available', ''],
    ['a reason of only spaces', 'Issued', '   '],
    ['a disposal reason over the limit', 'Available', 'x'.repeat(RETIRE_REASON_MAX_LENGTH + 1)],
    ['a write-off reason over its shorter limit', 'Issued', 'x'.repeat(WRITE_OFF_REASON_MAX_LENGTH + 1)],
  ])('sends nothing for %s', (_, status, reason) => {
    const { http, form, submit, messages } = open(status);
    form.setValue({ reason });

    submit();

    expect(messages()).toEqual(['Enter the reason.']);
    http.expectNone(() => true);
  });

  it('stays open and shows why when the server refuses', async () => {
    const { fixture, http, form, submit, messages, close } = open('Available');
    form.setValue({ reason: 'Old' });

    submit();
    http.expectOne(url('retire')).flush(json({ title: 'Validation', status: 400, errors: { UnitId: ['The asset is in use.'] } }), { status: 400, statusText: 'Bad Request' });

    await until(fixture, () => expect(messages()).toEqual(['The asset is in use.']));
    expect(close).not.toHaveBeenCalled();
  });
});
