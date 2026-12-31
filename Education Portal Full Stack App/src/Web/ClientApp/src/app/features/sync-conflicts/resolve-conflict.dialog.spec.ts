import { describe, expect, it } from 'vitest';
import { expectCancelToAsk, renderFormDialog } from '../../shared/testing/form-test-helpers';
import { json, until } from '../../shared/testing/http-test-helpers';
import { ResolveConflictDialog } from './resolve-conflict.dialog';
import { RESOLUTION_NOTE_MAX_LENGTH } from './sync-conflicts.logic';

const URL = '/api/Sync/conflicts/c-1/resolution';
const filled = { resolution: 'MarkResolved', note: 'Checked both receipts' };
const open = () => renderFormDialog(ResolveConflictDialog, { conflictId: 'c-1', invoiceNumber: 'INV-2026-0001' });

describe('ResolveConflictDialog', () => {
  it('names the invoice and sends the resolution with the trimmed note', async () => {
    const { fixture, http, element, form, submit, close } = open();
    expect(element.textContent).toContain('INV-2026-0001');
    form.setValue({ ...filled, note: '  Checked both receipts  ' });

    submit();

    const post = http.expectOne({ method: 'POST', url: URL });
    expect(JSON.parse(post.request.body as string)).toEqual({ conflictId: 'c-1', resolution: 'MarkResolved', reason: 'Checked both receipts' });
    post.flush(null);
    await until(fixture, () => expect(close).toHaveBeenCalledWith(true));
  });

  it.each([
    ['no resolution', { resolution: '' }, 'Choose a resolution.'],
    ['no note', { note: '' }, 'Write a note for this resolution.'],
    ['a note of only spaces', { note: '    ' }, 'Write a note for this resolution.'],
    ['a note over the limit', { note: 'x'.repeat(RESOLUTION_NOTE_MAX_LENGTH + 1) }, 'The note is longer than 500 characters.'],
  ])('sends nothing for %s and says why', (_, wrong, message) => {
    const { http, form, submit, messages } = open();
    form.setValue({ ...filled, ...wrong });

    submit();

    expect(messages()).toEqual([message]);
    http.expectNone(URL);
  });

  it('keeps the form when the server refuses', async () => {
    const { fixture, http, form, submit, messages, close } = open();
    form.setValue(filled);

    submit();
    http.expectOne(URL).flush(json({ title: 'Forbidden', status: 403, detail: 'Not allowed' }), { status: 403, statusText: 'Forbidden' });

    await until(fixture, () => expect(messages()).toHaveLength(1));
    expect(close).not.toHaveBeenCalled();
  });

  it('asks before typed changes are lost', () => expectCancelToAsk(open()));
});
