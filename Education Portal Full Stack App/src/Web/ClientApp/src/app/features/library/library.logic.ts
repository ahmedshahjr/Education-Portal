import { LibraryBorrowerType } from '../../web-api-client';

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

/** The barcodes typed in one box, separated by commas or line breaks, trimmed and without blanks. */
export function parseBarcodes(text: string): string[] {
  return text
    .split(/[,\n]/)
    .map((barcode) => barcode.trim())
    .filter((barcode) => barcode.length > 0);
}

/** The borrower type as words for the list, in the page's language. */
export function borrowerTypeLabel(type: LibraryBorrowerType): string {
  return type === LibraryBorrowerType.Staff ? $localize`:@@library.borrower.staff:Staff` : $localize`:@@library.borrower.student:Student`;
}
