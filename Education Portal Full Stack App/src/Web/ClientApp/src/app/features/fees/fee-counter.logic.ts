import { PaymentMethod } from '../../web-api-client';

/** Limit of the reference of a payment, the same as the server's (FeeReceipt). The form checks it before any request. */
export const PAYMENT_REFERENCE_MAX_LENGTH = 60;

/** The payment method as text for the form, in the page's language. */
export function paymentMethodLabel(value: PaymentMethod): string {
  switch (value) {
    case PaymentMethod.Cash:
      return $localize`:@@fees.counter.method.cash:Cash`;
    case PaymentMethod.BankTransfer:
      return $localize`:@@fees.counter.method.bankTransfer:Bank transfer`;
    case PaymentMethod.Cheque:
      return $localize`:@@fees.counter.method.cheque:Cheque`;
    case PaymentMethod.MobileWallet:
      return $localize`:@@fees.counter.method.mobileWallet:Mobile wallet`;
    case PaymentMethod.Other:
      return $localize`:@@fees.counter.method.other:Other`;
    default:
      return String(value);
  }
}

/** True when an amount has at most two decimal places, the same as the server's rule. */
export function hasAtMostTwoDecimals(amount: number): boolean {
  return Math.round(amount * 100) / 100 === amount;
}

/** A new idempotency key for one payment attempt; a retry of the same attempt reuses it. */
export function newIdempotencyKey(): string {
  return crypto.randomUUID();
}
