import { TestBed } from '@angular/core/testing';
import { describe, expect, it, vi } from 'vitest';
import { MODULE_CODES, ModulesService } from '../../core/modules/modules.service';
import { json } from '../../shared/testing/http-test-helpers';
import { refusal, renderFormDialog } from '../finance-shared/finance-test-helpers';
import { FeeHeadFormDialog } from './fee-head-form.dialog';
import { FEE_HEAD_CODE_MAX_LENGTH, FEE_HEAD_NAME_MAX_LENGTH } from './fee-heads.logic';

const tuition = { id: 'head-1', code: 'TUITION', name: 'Tuition', taxClassification: 'ZeroRated', isActive: false, ledgerAccountId: 'account-1' };
const ACCOUNTS = '/api/Accounting/accounts';
const accounts = [
  { id: 'account-1', code: '4100', name: 'Fee income', isActive: true, isPostingLeaf: true, isSystemControl: false },
  { id: 'account-2', code: '1101', name: 'Cash', isActive: true, isPostingLeaf: true, isSystemControl: true },
];

/** Draws the dialog for a school that has the Accounting module, or not. */
const render = (head: unknown, modules = [MODULE_CODES.fees, MODULE_CODES.accounting]) =>
  renderFormDialog(FeeHeadFormDialog, { head }, () => TestBed.inject(ModulesService).set(modules));

describe('FeeHeadFormDialog (integration)', () => {
  it('links a new fee head to a posting account, and offers no system account', async () => {
    const { fixture, http, form, submit, close } = render(null);
    http.expectOne(ACCOUNTS).flush(json(accounts));
    await vi.waitFor(() => expect(fixture.componentInstance['accounts']().map((a) => a.code)).toEqual(['4100']));

    form.patchValue({ code: 'TUITION', name: 'Tuition', ledgerAccountId: 'account-1' });
    submit();

    const create = http.expectOne('/api/FeeHeads');
    expect(create.request.method).toBe('POST');
    expect(JSON.parse(create.request.body as string)).toEqual({ code: 'TUITION', name: 'Tuition', taxClassification: 'ZeroRated', ledgerAccountId: 'account-1' });
    create.flush(json('head-2'));
    await vi.waitFor(() => expect(close).toHaveBeenCalledWith(true));
  });

  it('edits the name of a fee head and keeps its code and its active state', async () => {
    const { http, form, submit, close } = render(tuition);
    http.expectOne(ACCOUNTS).flush(json(accounts));
    expect(form.controls['code'].disabled).toBe(true);

    form.patchValue({ name: 'Tuition fee' });
    submit();

    const update = http.expectOne('/api/FeeHeads/head-1');
    expect(update.request.method).toBe('PUT');
    expect(JSON.parse(update.request.body as string)).toEqual(
      expect.objectContaining({ feeHeadId: 'head-1', name: 'Tuition fee', isActive: false, ledgerAccountId: 'account-1' }),
    );
    update.flush(null);
    await vi.waitFor(() => expect(close).toHaveBeenCalledWith(true));
  });

  it.each([
    ['no code', { code: '' }],
    ['a code longer than the server limit', { code: 'X'.repeat(FEE_HEAD_CODE_MAX_LENGTH + 1) }],
    ['no name', { name: '' }],
    ['a name longer than the server limit', { name: 'X'.repeat(FEE_HEAD_NAME_MAX_LENGTH + 1) }],
  ])('refuses %s before any request is sent', async (_, wrong) => {
    const { http, form, submit, shows } = render(null);
    form.patchValue({ code: 'LAB', name: 'Laboratory', ...wrong });

    submit();

    await shows('Enter a value up to the length limit.');
    http.expectNone('/api/FeeHeads');
  });

  it('shows why the server refused the fee head and keeps what was typed', async () => {
    const { http, form, submit, shows, close } = render(null);
    form.patchValue({ code: 'TUITION', name: 'Tuition' });
    submit();

    http.expectOne('/api/FeeHeads').flush(...refusal('This code is already used.'));

    await shows('This code is already used.');
    expect(form.value).toEqual(expect.objectContaining({ code: 'TUITION', name: 'Tuition' }));
    expect(close).not.toHaveBeenCalled();
  });

  it('asks for no accounts and shows no error without the Accounting module', () => {
    const { http, element } = render(null, [MODULE_CODES.fees]);

    http.expectNone(ACCOUNTS);
    expect(element.querySelector('[role="alert"]')).toBeNull();
  });
});
