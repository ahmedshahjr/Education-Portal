namespace EducationPortal.Application.Fees.Common;

/// <summary>How a fee invoice is printed (EDP-41). It follows the country pack the invoice was issued under.</summary>
public enum FeeInvoiceLayout
{
    TermInvoice = 0,
    UaeTaxInvoice = 1,
    SaudiSimplifiedTaxInvoice = 2,
    PakistanBankChallan = 3,
}

public static class FeeInvoiceLayouts
{
    /// <summary>The layout for a country pack code; an invoice without a pack, or with an unknown one, is a term invoice.</summary>
    public static FeeInvoiceLayout For(string? countryPackCode) => countryPackCode switch
    {
        "AE" => FeeInvoiceLayout.UaeTaxInvoice,
        "SA" => FeeInvoiceLayout.SaudiSimplifiedTaxInvoice,
        "PK" => FeeInvoiceLayout.PakistanBankChallan,
        _ => FeeInvoiceLayout.TermInvoice,
    };
}
