import { FeeInvoiceDto, FeeInvoiceStatus } from '../../web-api-client';

/** Billing period as YYYY-MM, the same rule as the server (BillFeesCommand). The form checks it before any request. */
export const BILLING_PERIOD_PATTERN = /^\d{4}-(0[1-9]|1[0-2])$/;

/** Longest section name, the same limit as the server (Section.NameMaxLength). */
export const SECTION_MAX_LENGTH = 50;

/** Academic year such as 2026-2027, the same limit as the server. */
export const ACADEMIC_YEAR_MAX_LENGTH = 9;

/** Every invoice status, in the order the status filter lists them. */
export const INVOICE_STATUSES: readonly FeeInvoiceStatus[] = [
  FeeInvoiceStatus.Issued,
  FeeInvoiceStatus.PartiallyPaid,
  FeeInvoiceStatus.Paid,
  FeeInvoiceStatus.Overdue,
  FeeInvoiceStatus.Voided,
];

/** The status of an invoice as text for the table, in the page's language. */
export function invoiceStatusLabel(status: FeeInvoiceStatus): string {
  switch (status) {
    case FeeInvoiceStatus.Issued:
      return $localize`:@@fees.status.issued:Issued`;
    case FeeInvoiceStatus.PartiallyPaid:
      return $localize`:@@fees.status.partiallyPaid:Partly paid`;
    case FeeInvoiceStatus.Paid:
      return $localize`:@@fees.status.paid:Paid`;
    case FeeInvoiceStatus.Overdue:
      return $localize`:@@fees.status.overdue:Overdue`;
    case FeeInvoiceStatus.Voided:
      return $localize`:@@fees.status.voided:Voided`;
    default:
      return String(status);
  }
}

/** Longest reason for voiding an invoice, the same limit as the server (FeeInvoice.VoidReasonMaxLength). */
export const VOID_REASON_MAX_LENGTH = 200;

/** An invoice can be voided when it is not voided yet and holds no payment; the server refuses the rest. */
export function canVoidInvoice(invoice: FeeInvoiceDto): boolean {
  return invoice.status !== FeeInvoiceStatus.Voided && invoice.paid === 0;
}

/** Installments an invoice can be split into, the same limits as the server (FeeInstallment.MinCount and MaxCount). */
export const SPLIT_MIN_COUNT = 2;
export const SPLIT_MAX_COUNT = 6;

/** Only an issued invoice can be split; the server also refuses one already split. */
export function canSplitInvoice(invoice: FeeInvoiceDto): boolean {
  return invoice.status === FeeInvoiceStatus.Issued;
}

/** An invoice that is not voided and still owes money can be collected at the counter. */
export function canCollectInvoice(invoice: FeeInvoiceDto): boolean {
  return invoice.balance > 0 && invoice.status !== FeeInvoiceStatus.Voided;
}

/** A late fine can be waived while the invoice is not voided and still owes; the server refuses a fine that is already paid. */
export function canWaiveLateFine(invoice: FeeInvoiceDto): boolean {
  return invoice.status !== FeeInvoiceStatus.Voided && invoice.lateFine > 0 && invoice.balance > 0;
}
