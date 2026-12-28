namespace EducationPortal.Domain.Enums;

/// <summary>
/// The regional document terms a country pack can name (EDP-27): the invoice and challan labels the school uses. Not stored
/// as a column, so it needs no lookup table; it travels over the API by name.
/// </summary>
public enum CountryTerm
{
    TaxInvoice = 1,
    SimplifiedTaxInvoice = 2,
    FeeChallan = 3,
}
