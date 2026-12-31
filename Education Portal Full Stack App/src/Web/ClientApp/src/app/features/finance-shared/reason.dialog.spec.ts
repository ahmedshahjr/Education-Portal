import { TestBed } from '@angular/core/testing';
import { describe, expect, it, vi } from 'vitest';
import { FeeInvoicesClient, VoidFeeInvoiceCommand } from '../../web-api-client';
import { refusal, renderFormDialog } from './finance-test-helpers';
import { ReasonDialog, ReasonDialogData } from './reason.dialog';

const URL = '/api/FeeInvoices/invoice-1/void';

const data: ReasonDialogData = {
  title: 'Void an invoice',
  item: 'INV-0001',
  maxLength: 20,
  send: (reason) => TestBed.inject(FeeInvoicesClient).voidFeeInvoice('invoice-1', new VoidFeeInvoiceCommand({ invoiceId: 'invoice-1', reason })),
  done: 'The invoice is voided.',
};

describe('ReasonDialog (integration)', () => {
  it('names the record, sends the trimmed reason once and closes as saved', async () => {
    const { http, element, form, submit, close } = renderFormDialog(ReasonDialog, data);
    expect(element.textContent).toContain('Void an invoice');
    expect(element.textContent).toContain('INV-0001');

    form.setValue({ reason: '  Wrong class ' });
    submit();
    submit();

    const request = http.expectOne(URL);
    expect(JSON.parse(request.request.body as string)).toEqual({ invoiceId: 'invoice-1', reason: 'Wrong class' });
    request.flush(null);
    await vi.waitFor(() => expect(close).toHaveBeenCalledWith(true));
  });

  it.each([
    ['empty', ''],
    ['blank', '   '],
    ['longer than the limit of the step', 'x'.repeat(21)],
  ])('refuses a reason that is %s before any request is sent', async (_, reason) => {
    const { http, form, submit, shows } = renderFormDialog(ReasonDialog, data);

    form.setValue({ reason });
    submit();

    await shows('Enter a reason of up to 20 characters.');
    http.expectNone(URL);
  });

  it('shows why the server refused the step and keeps the reason', async () => {
    const { http, form, submit, shows, close } = renderFormDialog(ReasonDialog, data);
    form.setValue({ reason: 'Wrong class' });
    submit();

    http.expectOne(URL).flush(...refusal('The invoice has a payment.'));

    await shows('The invoice has a payment.');
    expect(form.value).toEqual({ reason: 'Wrong class' });
    expect(close).not.toHaveBeenCalled();
  });
});
