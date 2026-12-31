import { AbstractControl, ValidationErrors, Validators } from '@angular/forms';
import { dateKey, fromApiDate } from '../academic-calendar/academic-calendar.logic';
import { LibraryBorrowerType, LibraryCopyStatus, LibraryLoanStatus } from '../../web-api-client';

/** Field limits of the library, the same as the server's (LibraryBook, LibraryBookCopy, LibraryLoan). The forms check them first. */
export const TITLE_MAX_LENGTH = 200;
export const AUTHOR_MAX_LENGTH = 200;
export const CATEGORY_MAX_LENGTH = 50;
export const BARCODE_MAX_LENGTH = 50;

/** The limits of the circulation rules, the same as the server's (LibrarySettings). */
export const RULE_MAX_LOANS = 50;
export const RULE_MAX_LOAN_DAYS = 90;
export const RULE_MAX_DAILY_FINE = 1000;
export const RULE_MAX_FINE_CAP = 10000;
export const SHELF_MAX_LENGTH = 50;
export const REASON_MAX_LENGTH = 500;
/** The catalogue search text limit, the same as the server's (GetLibraryCatalogQuery). */
export const SEARCH_MAX_LENGTH = 100;

/** The barcodes typed in one box, separated by commas or line breaks, trimmed and without blanks. */
export function parseBarcodes(text: string): string[] {
  return text
    .split(/[,\n]/)
    .map((barcode) => barcode.trim())
    .filter((barcode) => barcode.length > 0);
}

/** At least one barcode is typed, and each fits the server's limit. */
export function barcodesValidator(control: AbstractControl<string>): ValidationErrors | null {
  const barcodes = parseBarcodes(control.value);
  return barcodes.length > 0 && barcodes.every((barcode) => barcode.length <= BARCODE_MAX_LENGTH) ? null : { barcodes: true };
}

/** The checks of a required text: the server also refuses one that holds only spaces. */
export const requiredText = (maxLength: number) => [Validators.required, Validators.pattern(/\S/), Validators.maxLength(maxLength)];

/** The borrower type as words for the list, in the page's language. */
export function borrowerTypeLabel(type: LibraryBorrowerType): string {
  return type === LibraryBorrowerType.Staff ? $localize`:@@library.borrower.staff:Staff` : $localize`:@@library.borrower.student:Student`;
}

/** A copy status as words for the list, in the page's language. */
export function copyStatusLabel(status: LibraryCopyStatus): string {
  switch (status) {
    case LibraryCopyStatus.Available:
      return $localize`:@@library.status.available:Available`;
    case LibraryCopyStatus.Issued:
      return $localize`:@@library.status.issued:Issued`;
    case LibraryCopyStatus.Lost:
      return $localize`:@@library.status.lost:Lost`;
    case LibraryCopyStatus.Damaged:
      return $localize`:@@library.status.damaged:Damaged`;
  }
}

/** A loan status as a word for the badge in the loans list, in the page's language. */
export function loanStatusLabel(status: LibraryLoanStatus): string {
  return status === LibraryLoanStatus.Overdue ? $localize`:@@library.loanStatus.overdue:Overdue` : $localize`:@@library.status.issued:Issued`;
}

/** A calendar date (`DateOnly`, sent as midnight UTC) as `yyyy-MM-dd` for the list, or null when there is none. */
export function calendarDateText(value: Date | null | undefined): string | null {
  return value ? dateKey(fromApiDate(value)) : null;
}

/** The server's limit for an ISBN (LibraryBook.IsbnMaxLength). */
export const ISBN_MAX_LENGTH = 20;

/** A library amount in the school's currency (EDP-20). Without a country, the amount has no currency code, only its decimals. */
export function moneyText(amount: number, currency: { currencyCode?: string | null; currencyDecimals: number } | null): string {
  const text = amount.toFixed(currency?.currencyDecimals ?? 2);
  return currency?.currencyCode ? `${currency.currencyCode} ${text}` : text;
}
