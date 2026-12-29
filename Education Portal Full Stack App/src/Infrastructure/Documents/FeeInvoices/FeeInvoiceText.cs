using System.Globalization;
using System.Resources;
using EducationPortal.Application.Fees.Common;
using EducationPortal.Application.Fees.Queries.GetFeeInvoicePdf;

namespace EducationPortal.Infrastructure.Documents.FeeInvoices;

/// <summary>
/// The words and numbers of one printed invoice (EDP-41): labels in the school's language and amounts with the currency's
/// decimals. A Saudi tax invoice must be in Arabic, so it is always printed in Arabic.
/// </summary>
internal sealed class FeeInvoiceText
{
    private static readonly ResourceManager Labels =
        new("EducationPortal.Infrastructure.Documents.FeeInvoices.FeeInvoiceLabels", typeof(FeeInvoiceText).Assembly);

    private readonly CultureInfo _culture;
    private readonly string _amountFormat;

    public FeeInvoiceText(FeeInvoicePdfContext context)
    {
        var language = context.Layout == FeeInvoiceLayout.SaudiSimplifiedTaxInvoice ? "ar" : context.Language;
        _culture = CultureInfo.GetCultureInfo(language);
        _amountFormat = "F" + context.CurrencyDecimals.ToString(CultureInfo.InvariantCulture);
    }

    public bool RightToLeft => _culture.TextInfo.IsRightToLeft;

    public string Label(string name) => Labels.GetString(name, _culture) ?? Labels.GetString(name, CultureInfo.InvariantCulture)!;

    public string Field(string name, string value) => $"{Label(name)}: {value}";

    /// <summary>Digits stay Western so the amount reads the same as on screen and at the bank.</summary>
    public string Money(decimal value) => value.ToString(_amountFormat, CultureInfo.InvariantCulture);

    public static string Date(DateOnly value) => value.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
}
