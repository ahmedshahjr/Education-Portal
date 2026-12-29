using System.Globalization;
using EducationPortal.Application.Common.Localization;

namespace EducationPortal.Application.StudentImport.Common;

/// <summary>Reads the opening arrears cell of an import row (EDP-42).</summary>
public sealed record ImportOpeningArrears(bool Allowed, int Decimals)
{
    /// <summary>The amount (zero when blank), or why the cell is refused.</summary>
    public (decimal Amount, string? Refusal) Read(string? cell)
    {
        if (cell is null)
        {
            return (0m, null);
        }

        // A counter payment takes two decimals at most, so a debt with more could never be cleared.
        if (!decimal.TryParse(cell, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var amount)
            || amount > StudentImportColumns.MaximumOpeningArrears
            || decimal.Round(amount, Math.Min(Decimals, 2)) != amount)
        {
            return (0m, ValidationMessages.StudentImportArrearsInvalid);
        }

        return amount > 0m && !Allowed ? (0m, ValidationMessages.StudentImportArrearsNotAllowed) : (amount, null);
    }
}
