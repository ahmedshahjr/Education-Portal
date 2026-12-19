import { FeeTaxClassification } from '../../web-api-client';

/** Limits of a fee head, the same as the server's (FeeHead). The form checks them before any request is sent. */
export const FEE_HEAD_CODE_MAX_LENGTH = 16;
export const FEE_HEAD_NAME_MAX_LENGTH = 100;

/** The tax classification as text for the table, in the page's language. */
export function taxClassificationLabel(value: FeeTaxClassification): string {
  switch (value) {
    case FeeTaxClassification.ZeroRated:
      return $localize`:@@fees.tax.zeroRated:Zero-rated`;
    case FeeTaxClassification.StandardRated:
      return $localize`:@@fees.tax.standardRated:Standard-rated`;
    case FeeTaxClassification.Exempt:
      return $localize`:@@fees.tax.exempt:Exempt`;
    default:
      return String(value);
  }
}
