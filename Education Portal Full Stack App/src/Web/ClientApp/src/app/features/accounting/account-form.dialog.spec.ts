import { describe, expect, it, vi } from 'vitest';
import { json } from '../../shared/testing/http-test-helpers';
import { refusal, renderFormDialog } from '../finance-shared/finance-test-helpers';
import { AccountFormDialog } from './account-form.dialog';

const URL = '/api/Accounting/accounts';
const assets = { id: 'a-1000', code: '1000', name: 'Assets', type: 'Asset', isActive: true };
const cash = { id: 'a-1101', parentId: 'a-1000', code: '1101', name: 'Cash', type: 'Asset', isActive: true };
const typed = { parentId: '', code: '5115', name: 'Electricity expense', type: 'Expense' };
const add = (parentId?: string) => renderFormDialog(AccountFormDialog, { account: null, accounts: [assets, cash], parentId });
const rename = () => renderFormDialog(AccountFormDialog, { account: cash, accounts: [assets, cash] });

describe('AccountFormDialog: add (integration)', () => {
  it('posts a top-level account with its trimmed name and closes', async () => {
    const { http, form, submit, close } = add();
    form.setValue({ ...typed, name: ' Electricity expense ' });
    submit();

    const post = http.expectOne(URL);
    expect(post.request.method).toBe('POST');
    expect(JSON.parse(post.request.body as string)).toEqual({ code: '5115', name: 'Electricity expense', type: 'Expense' });
    post.flush(json('00000000-0000-0000-0000-000000000001'));
    await vi.waitFor(() => expect(close).toHaveBeenCalledWith('Electricity expense'));
  });

  it('posts a child account under its parent', () => {
    const { http, form, submit } = add('a-1000');
    form.patchValue({ code: '1102', name: 'Bank' });
    submit();

    expect(JSON.parse(http.expectOne(URL).request.body as string)).toEqual(expect.objectContaining({ parentId: 'a-1000' }));
  });

  it.each([
    ['no number', { code: '' }, 'Enter the account number.'],
    ['a number that is not 4 to 8 digits', { code: '12' }, 'An account number has 4 to 8 digits.'],
    ['no name', { name: '' }, 'Enter a name of up to 100 characters.'],
    ['a blank name', { name: '   ' }, 'Enter a name of up to 100 characters.'],
    ['a name longer than the server limit', { name: 'x'.repeat(101) }, 'Enter a name of up to 100 characters.'],
  ])('refuses %s before any request is sent', async (_, wrong, message) => {
    const { http, form, submit, shows } = add();
    form.setValue({ ...typed, ...wrong });

    submit();

    await shows(message);
    http.expectNone(URL);
  });

  it('shows why the server refused the account and keeps what was typed', async () => {
    const { http, form, submit, shows, close } = add();
    form.setValue(typed);
    submit();

    http.expectOne(URL).flush(...refusal('This number is already used.'));

    await shows('This number is already used.');
    expect(form.value).toEqual(typed);
    expect(close).not.toHaveBeenCalled();
  });
});

describe('AccountFormDialog: rename (integration)', () => {
  it('changes the name only and keeps the account on', async () => {
    const { http, form, submit, close } = rename();
    expect(['parentId', 'code', 'type'].filter((name) => form.get(name)?.enabled)).toEqual([]);

    form.patchValue({ name: ' Cash on hand ' });
    submit();

    const update = http.expectOne(`${URL}/a-1101`);
    expect(update.request.method).toBe('PUT');
    expect(JSON.parse(update.request.body as string)).toEqual({ name: 'Cash on hand', isActive: true });
    update.flush(null);
    await vi.waitFor(() => expect(close).toHaveBeenCalledWith('Cash on hand'));
  });

  it('refuses a blank name before any request is sent', async () => {
    const { http, form, submit, shows } = rename();
    form.patchValue({ name: '  ' });

    submit();

    await shows('Enter a name of up to 100 characters.');
    http.expectNone((r) => r.method === 'PUT');
  });
});
