import { JournalSource, JournalStatus, JournalVoucherDto, VoucherType } from '../../web-api-client';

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

/** The filters above the voucher list (EDP-45). Every field is optional: an empty value filters nothing. */
export interface VoucherFilter {
  readonly search: string;
  readonly type: VoucherType | null;
  readonly status: JournalStatus | null;
  readonly source: JournalSource | null;
  readonly campusId: string | null;
  /** Inclusive dates as yyyy-mm-dd, or empty. */
  readonly from: string;
  readonly to: string;
}

/** The yyyy-mm-dd of a voucher date, whether the client read it as a date or kept the text. */
export function voucherDateKey(value: Date | string): string {
  return typeof value === 'string' ? value.slice(0, 10) : value.toISOString().slice(0, 10);
}

/** True when a voucher passes every filter that is set: number or narration, type, status, source, campus and date range. */
export function voucherMatches(voucher: JournalVoucherDto, filter: VoucherFilter): boolean {
  const search = filter.search.trim().toLowerCase();
  const date = voucherDateKey(voucher.entryDate);
  return (
    (search === '' || voucher.number.toLowerCase().includes(search) || voucher.narration.toLowerCase().includes(search)) &&
    (filter.type === null || voucher.type === filter.type) &&
    (filter.status === null || voucher.status === filter.status) &&
    (filter.source === null || voucher.source === filter.source) &&
    (filter.campusId === null || voucher.campusId === filter.campusId) &&
    (filter.from === '' || date >= filter.from) &&
    (filter.to === '' || date <= filter.to)
  );
}

