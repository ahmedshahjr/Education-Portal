using System.Globalization;

namespace EducationPortal.Application.Accounting.Common;

/// <summary>
/// Writes a financial statement as CSV (EDP-47). Every text cell is quoted, and a cell that a spreadsheet would read as a formula
/// (starting with <c>=</c>, <c>+</c>, <c>-</c>, <c>@</c>, a tab or a carriage return) gets a leading apostrophe, so an account name
/// cannot run a formula when the file is opened (CSV injection). Amounts are written with two decimals and no thousands separator.
/// </summary>
public static class StatementCsv
{
    private const string FormulaStarts = "=+-@\t\r";

    public static string Build(FinancialStatementDto statement)
    {
        ArgumentNullException.ThrowIfNull(statement);

        var lines = new List<string> { string.Join(',', Text("Code"), Text("Name"), Text("Type"), Text("Tier"), Text("Debit"), Text("Credit"), Text("Balance"), Text("Same period last year")) };
        lines.AddRange(statement.Rows.Select(r => string.Join(',', Text(r.Code), Text(r.Name), Text(r.Type.ToString()), Number(r.Tier), Amount(r.Debit), Amount(r.Credit), Amount(r.Balance), Amount(r.ComparativeBalance))));
        lines.Add(string.Join(',', Text("Total"), Text(string.Empty), Text(string.Empty), Text(string.Empty), Amount(statement.TotalDebit), Amount(statement.TotalCredit), Text(string.Empty), Text(string.Empty)));
        return string.Join("\r\n", lines) + "\r\n";
    }

    private static string Text(string value)
    {
        var safe = value.Length > 0 && FormulaStarts.Contains(value[0]) ? "'" + value : value;
        return "\"" + safe.Replace("\"", "\"\"", StringComparison.Ordinal) + "\"";
    }

    private static string Number(int value) => value.ToString(CultureInfo.InvariantCulture);

    private static string Amount(decimal value) => value.ToString("0.00", CultureInfo.InvariantCulture);
}
