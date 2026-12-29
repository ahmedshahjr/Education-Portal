using EducationPortal.Domain.Entities;

namespace EducationPortal.Application.Accounting.Common;

/// <summary>
/// Which account a fee invoice is credited to. A billed invoice is income. Opening arrears (EDP-42) were earned before the
/// school kept its books here, so they go to equity and never show as income of this year.
/// </summary>
public static class FeeCreditAccount
{
    public const string TuitionIncomeCode = "4101";
    public const string OpeningBalanceEquityCode = "3101";

    public static string CodeFor(FeeInvoice invoice) => invoice.IsOpeningBalance ? OpeningBalanceEquityCode : TuitionIncomeCode;
}
