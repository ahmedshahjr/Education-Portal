namespace EducationPortal.Application.Accounting.Common;

/// <summary>The journal lines of a fee receivable, and of its reversal (EDP-46, EDP-41).</summary>
public static class FeeReceivableLines
{
    /// <summary>Debits the receivable with the whole amount; credits income, and the tax payable account with the tax.</summary>
    public static (int AccountId, decimal Debit, decimal Credit)[] Issue(int receivableId, int incomeId, int? taxPayableId, decimal amount, decimal tax) =>
        tax != 0m && taxPayableId is { } taxId
            ? [(receivableId, amount, 0m), (incomeId, 0m, amount - tax), (taxId, 0m, tax)]
            : [(receivableId, amount, 0m), (incomeId, 0m, amount)];

    /// <summary>The same lines with debit and credit swapped.</summary>
    public static (int AccountId, decimal Debit, decimal Credit)[] Reverse((int AccountId, decimal Debit, decimal Credit)[] lines) =>
        lines.Select(l => (l.AccountId, l.Credit, l.Debit)).ToArray();
}
