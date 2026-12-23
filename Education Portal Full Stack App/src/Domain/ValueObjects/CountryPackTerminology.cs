using EducationPortal.Domain.Enums;

namespace EducationPortal.Domain.ValueObjects;

/// <summary>
/// Which regional document terms each country pack uses (EDP-27). AE uses Tax Invoice and Simplified Tax Invoice; PK uses
/// Fee Challan. SA uses the ZATCA terms Tax Invoice and Simplified Tax Invoice (ZATCA e-invoicing guidelines, zatca.gov.sa).
/// <c>GLOBAL_DEFAULT</c> and any pack not listed here name no regional term, so the school keeps the generic wording.
/// </summary>
public static class CountryPackTerminology
{
    public static IReadOnlyList<CountryTerm> ForCountryPack(string? packCode) => packCode switch
    {
        "AE" or "SA" => [CountryTerm.TaxInvoice, CountryTerm.SimplifiedTaxInvoice],
        "PK" => [CountryTerm.FeeChallan],
        _ => [],
    };
}
