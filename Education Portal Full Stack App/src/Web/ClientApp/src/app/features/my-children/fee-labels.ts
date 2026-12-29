import { FeeInvoiceDto, FeeInvoiceStatus, FeeReceiptDto, PaymentMethod } from '../../web-api-client';

/** The status as the parent reads it: an invoice with nothing paid yet is "Unpaid" (EDP-66). */
export function invoiceStatusLabel(invoice: FeeInvoiceDto): string {
  switch (invoice.status) {
    case FeeInvoiceStatus.Issued:
      return $localize`:@@myChildren.statusUnpaid:Unpaid`;
    case FeeInvoiceStatus.PartiallyPaid:
      return $localize`:@@myChildren.statusPartiallyPaid:Partly paid`;
    case FeeInvoiceStatus.Paid:
      return $localize`:@@myChildren.statusPaid:Paid`;
    case FeeInvoiceStatus.Overdue:
      return $localize`:@@myChildren.statusOverdue:Overdue`;
    default:
      return String(invoice.status);
  }
}

export function invoiceStatusClass(invoice: FeeInvoiceDto): string {
  return `mm-my-children__badge mm-my-children__badge--${String(invoice.status).toLowerCase()}`;
}

/** The payment method as the parent reads it on a receipt (EDP-66). */
export function paymentMethodLabel(method: PaymentMethod): string {
  switch (method) {
    case PaymentMethod.Cash:
      return $localize`:@@myChildren.methodCash:Cash`;
    case PaymentMethod.BankTransfer:
      return $localize`:@@myChildren.methodBank:Bank transfer`;
    case PaymentMethod.Cheque:
      return $localize`:@@myChildren.methodCheque:Cheque`;
    case PaymentMethod.MobileWallet:
      return $localize`:@@myChildren.methodWallet:Mobile wallet`;
    default:
      return String(method);
  }
}

/** The receipt status as the parent reads it: a reversed receipt says so (EDP-66). */
export function receiptStatusLabel(receipt: FeeReceiptDto): string {
  return receipt.reversed
    ? $localize`:@@myChildren.receiptReversed:Reversed`
    : $localize`:@@myChildren.receiptValid:Valid`;
}
