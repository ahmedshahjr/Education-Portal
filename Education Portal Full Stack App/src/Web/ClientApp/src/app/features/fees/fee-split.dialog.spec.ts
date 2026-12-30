import { describe, expect, it, vi } from 'vitest';
import { refusal, renderFormDialog } from '../finance-shared/finance-test-helpers';
import { FeeSplitDialog } from './fee-split.dialog';

const URL = '/api/FeeInvoices/invoice-1/installments';
const render = () => renderFormDialog(FeeSplitDialog, { id: 'invoice-1', number: 'INV-0001' });

describe('FeeSplitDialog (integration)', () => {
  it('names the invoice, splits it and closes as saved', async () => {
    const { http, element, form, submit, close } = render();
    expect(element.textContent).toContain('INV-0001');

    form.setValue({ count: 6 });
    submit();

    const request = http.expectOne(URL);
    expect(JSON.parse(request.request.body as string)).toEqual({ invoiceId: 'invoice-1', count: 6 });
    request.flush(null);
    await vi.waitFor(() => expect(close).toHaveBeenCalledWith(true));
  });

  it.each([1, 7])('refuses %i installments before any request is sent', (count) => {
    const { http, form, submit } = render();

    form.setValue({ count });
    submit();

    expect(form.invalid).toBe(true);
    http.expectNone(URL);
  });

  it('shows why the server refused the split and stays open', async () => {
    const { http, submit, shows, close } = render();
    submit();

    http.expectOne(URL).flush(...refusal('This invoice is already split.'));

    await shows('This invoice is already split.');
    expect(close).not.toHaveBeenCalled();
  });
});
