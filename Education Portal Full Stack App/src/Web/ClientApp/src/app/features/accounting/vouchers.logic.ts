import { JournalVoucherDto } from '../../web-api-client';

/** Maximum length of a reversal reason. Mirrors the server rule in JournalEntry.ReasonMaxLength (EDP-45). */
export const REVERSAL_REASON_MAX_LENGTH = 500;

/** One line of a voucher as the form holds it, before it is sent. */
export interface VoucherLineDraft {
  accountId: string;
  debit: number;
  credit: number;
}

/** True when the line has an account and exactly one side: a debit or a credit, never both and never neither. */
export function isLineOneSided(line: VoucherLineDraft): boolean {
  const debitSet = line.debit > 0;
  const creditSet = line.credit > 0;
  return (
    line.accountId !== '' &&
    line.debit >= 0 &&
    line.credit >= 0 &&
    debitSet !== creditSet
  );
}

/**
 * True when the voucher has at least two lines, each one-sided, and the debits equal the credits. Amounts are compared in
 * cents so that rounding in floating point never hides or invents a difference, the same rule the server applies.
 */
export function isVoucherBalanced(lines: VoucherLineDraft[]): boolean {
  if (lines.length < 2 || !lines.every(isLineOneSided)) {
    return false;
  }
  const debits = lines.reduce(
    (sum, line) => sum + Math.round(line.debit * 100),
    0,
  );
  const credits = lines.reduce(
    (sum, line) => sum + Math.round(line.credit * 100),
    0,
  );
  return debits === credits;
}

/** True when an amount has at most two decimal places, as the server accepts. */
export function hasAtMostTwoDecimals(amount: number): boolean {
  return Math.abs(Math.round(amount * 100) - amount * 100) < 1e-6;
}

/** The yyyy-mm-dd of a voucher date, whether the client read it as a date or kept the text. */
export function voucherDateKey(value: Date | string): string {
  return typeof value === 'string' ? value.slice(0, 10) : value.toISOString().slice(0, 10);
}

/** True when a voucher's date is in the range. Both ends are inclusive yyyy-mm-dd dates, and an empty one is no limit. */
export function isVoucherBetween(voucher: JournalVoucherDto, from: string, to: string): boolean {
  const day = voucherDateKey(voucher.entryDate);
  return (from === '' || day >= from) && (to === '' || day <= to);
}
