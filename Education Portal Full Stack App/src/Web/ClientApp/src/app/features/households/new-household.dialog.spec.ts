import { describe, expect, it } from 'vitest';
import { expectCancelToAsk, renderFormDialog } from '../../shared/testing/form-test-helpers';
import { json, until } from '../../shared/testing/http-test-helpers';
import { NewHouseholdDialog } from './new-household.dialog';

describe('NewHouseholdDialog', () => {
  it('creates the household and closes with its id', async () => {
    const { fixture, http, form, submit, close } = renderFormDialog(NewHouseholdDialog, null);
    form.setValue({ code: ' hh-0042 ' });
    submit();

    const post = http.expectOne({ method: 'POST', url: '/api/Households' });
    expect(JSON.parse(post.request.body as string)).toEqual({ code: 'hh-0042' });
    post.flush(json('h-1'));
    await until(fixture, () => expect(close).toHaveBeenCalledWith('h-1'));
  });

  it.each(['', 'ab', '-abc', 'abc-', 'a b c', 'x'.repeat(21)])('refuses the code "%s" without a request', (code) => {
    const { http, form, submit, messages } = renderFormDialog(NewHouseholdDialog, null);
    form.setValue({ code });
    submit();

    expect(messages()).toEqual(['Use 3 to 20 letters, digits or hyphens.']);
    http.expectNone('/api/Households');
  });

  it('shows that the code is taken and keeps what was typed', async () => {
    const { fixture, http, form, submit, messages, close } = renderFormDialog(NewHouseholdDialog, null);
    form.setValue({ code: 'HH-1' });
    submit();

    http.expectOne('/api/Households').flush(json({ errors: { Code: ['This code is in use.'] } }), { status: 400, statusText: 'Bad Request' });

    await until(fixture, () => expect(messages()).toEqual(['This code is in use.']));
    expect(form.getRawValue()).toEqual({ code: 'HH-1' });
    expect(close).not.toHaveBeenCalled();
  });

  it('asks before a typed code is lost', async () => {
    await expectCancelToAsk(renderFormDialog(NewHouseholdDialog, null));
  });
});
