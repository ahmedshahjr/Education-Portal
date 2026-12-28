/** Limit of the reason of a reversal, the same as the server's (FeeReceiptReversal). The form checks it before any request. */
export const REVERSAL_REASON_MAX_LENGTH = 500;

/** Longest section name the filter accepts, the same limit as the server (Section.NameMaxLength). */
export const RECEIPT_SECTION_MAX_LENGTH = 50;

/**
 * The start of a local day as UTC midnight, the form the generated client sends for a date. The server reads the date
 * part, so the day picked on screen is the day it filters on in every time zone.
 */
export function utcDayStart(day: Date): Date {
  return new Date(Date.UTC(day.getFullYear(), day.getMonth(), day.getDate()));
}
