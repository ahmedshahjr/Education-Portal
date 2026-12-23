import { CountryTerm } from '../../web-api-client';

/** The words a country pack uses for a regional document (EDP-27). Each label is translated where it is shown. */
export function countryTermLabel(term: CountryTerm): string {
  switch (term) {
    case CountryTerm.TaxInvoice:
      return $localize`:@@countryTerm.taxInvoice:Tax Invoice`;
    case CountryTerm.SimplifiedTaxInvoice:
      return $localize`:@@countryTerm.simplifiedTaxInvoice:Simplified Tax Invoice`;
    case CountryTerm.FeeChallan:
      return $localize`:@@countryTerm.feeChallan:Fee Challan`;
  }
}
