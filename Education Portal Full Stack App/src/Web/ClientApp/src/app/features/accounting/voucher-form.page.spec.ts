import { FormArray } from '@angular/forms';
import { describe, expect, it, vi } from 'vitest';
import { buttonWithText, json } from '../../shared/testing/http-test-helpers';
import { refusal, renderFormPage } from '../finance-shared/finance-test-helpers';
import { VoucherFormPage } from './voucher-form.page';

const account = (id: string, code: string, extra: object = {}) => ({ id, code, name: `Account ${code}`, type: 'Asset', isActive: true, isPostingLeaf: true, ...extra });
const typed = {
  campusId: 'c-1',
  entryDate: new Date(2026, 11, 3),
  narration: 'Opening balance',
  lines: [
    { accountId: 'a-1', debit: 100, credit: 0 },
    { accountId: 'a-2', debit: 0, credit: 100 },
  ],
};

/** Opens the page with one campus and four accounts, two of which take postings. */
async function render() {
  const view = renderFormPage(VoucherFormPage, {}, {});
  view.http
    .expectOne('/api/Accounting/accounts')
    .flush(json([account('a-1', '1101'), account('a-2', '4101'), account('a-3', '1000', { isPostingLeaf: false }), account('a-4', '1109', { isActive: false })]));
  view.http.expectOne('/api/Campuses').flush(json([{ id: 'c-1', name: 'Main campus' }]));
  await vi.waitFor(() => expect(view.fixture.componentInstance['postingAccounts']().length).toBeGreaterThan(0));
  return { ...view, lines: view.form.get('lines') as FormArray };
}

describe('VoucherFormPage (integration)', () => {
  it('posts a balanced voucher and goes back to the list', async () => {
    const { fixture, http, form, submit, navigate } = await render();
    expect(fixture.componentInstance['postingAccounts']().map((a) => a.code)).toEqual(['1101', '4101']);
    form.patchValue({ ...typed, narration: ' Opening balance ' });
    form.markAsDirty();

    submit();
    submit();

    const post = http.expectOne((r) => r.method === 'POST' && r.url === '/api/JournalVouchers');
    expect(JSON.parse(post.request.body as string)).toEqual(
      expect.objectContaining({ campusId: 'c-1', type: 'Journal', narration: 'Opening balance', lines: typed.lines }),
    );
    post.flush(json('v-1'));
    await vi.waitFor(() => expect(navigate).toHaveBeenCalledWith(['/journal-vouchers']));
    expect(fixture.componentInstance.hasUnsavedChanges()).toBe(false);
  });

  it.each([
    ['an unbalanced voucher', { debit: 0, credit: 90 }, 'must be equal'],
    ['a line with a debit and a credit', { debit: 10, credit: 110 }, 'must be equal'],
    ['a negative amount', { debit: -100, credit: 0 }, 'Enter zero or more.'],
    ['a line without an amount', { debit: null, credit: null }, 'must be equal'],
  ])('refuses %s before any request is sent', async (_, second, message) => {
    const { http, form, lines, submit, shows } = await render();
    form.patchValue(typed);
    lines.at(1).patchValue(second);

    submit();

    await shows(message);
    http.expectNone((r) => r.method === 'POST');
  });

  it('refuses more than two decimals before any request is sent', async () => {
    const { http, form, submit, shows } = await render();
    form.patchValue({ ...typed, lines: [{ accountId: 'a-1', debit: 10.001, credit: 0 }, { accountId: 'a-2', debit: 0, credit: 10.001 }] });

    submit();

    await shows('at most two decimal places');
    http.expectNone((r) => r.method === 'POST');
  });

  it.each([
    ['campusId', '', 'Choose a campus.'],
    ['entryDate', null, 'Choose a date.'],
    ['narration', '   ', 'Enter a narration.'],
    ['narration', 'x'.repeat(251), 'Enter a narration.'],
  ])('refuses %s = "%s" before any request is sent', async (field, value, message) => {
    const { http, form, submit, shows } = await render();
    form.patchValue({ ...typed, [field]: value });

    submit();

    await shows(message);
    http.expectNone((r) => r.method === 'POST');
  });

  it('refuses a line without an account before any request is sent', async () => {
    const { http, form, lines, submit, shows } = await render();
    form.patchValue(typed);
    lines.at(0).patchValue({ accountId: '' });

    submit();

    await shows('Choose an account.');
    http.expectNone((r) => r.method === 'POST');
  });

  it('adds and removes lines but keeps at least two', async () => {
    const { fixture, element, lines } = await render();
    buttonWithText(element, 'Add line')!.click();
    fixture.detectChanges();
    expect(lines.length).toBe(3);
    expect(fixture.componentInstance.hasUnsavedChanges()).toBe(true);

    buttonWithText(element, 'Remove line')!.click();
    fixture.detectChanges();

    expect(lines.length).toBe(2);
    expect(buttonWithText(element, 'Remove line')!.disabled).toBe(true);
  });

  it('shows why the server refused the voucher and keeps what was typed', async () => {
    const { fixture, http, form, submit, shows, navigate } = await render();
    form.patchValue(typed);
    form.markAsDirty();
    submit();

    http.expectOne((r) => r.method === 'POST').flush(...refusal('The period is locked.'));

    await shows('The period is locked.');
    expect(form.value).toEqual(expect.objectContaining(typed));
    expect(fixture.componentInstance.hasUnsavedChanges()).toBe(true);
    expect(navigate).not.toHaveBeenCalled();
  });
});
