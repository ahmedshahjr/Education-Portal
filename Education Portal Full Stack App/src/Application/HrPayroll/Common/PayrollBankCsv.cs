using System.Globalization;
using System.Text;

namespace EducationPortal.Application.HrPayroll.Common;

/// <summary>
/// The CSV text of the generic bank transfer file (EDP-59, format GLOBAL_DEFAULT). A cell that starts with a character a
/// spreadsheet reads as a formula (=, +, -, @, tab, carriage return) is prefixed with an apostrophe (SEC-INPUT CSV injection),
/// and a cell with a comma, quote or line break is quoted. The file holds bank accounts and pay, so it is never logged.
/// </summary>
public static class PayrollBankCsv
{
    public const string Header = "Staff id,Staff name,IBAN,Amount,Billing month,Reference";

    public static string Build(IReadOnlyList<PayrollBankTransfer> transfers, DateOnly billingMonth)
    {
        var reference = $"Payroll {billingMonth.ToString("yyyy-MM", CultureInfo.InvariantCulture)}";
        var text = new StringBuilder(Header).Append("\r\n");
        foreach (var transfer in transfers)
        {
            text.Append(Cell(transfer.StaffId.ToString())).Append(',')
                .Append(Cell(transfer.StaffName)).Append(',')
                .Append(Cell(transfer.Iban)).Append(',')
                .Append(transfer.Amount.ToString("F2", CultureInfo.InvariantCulture)).Append(',')
                .Append(billingMonth.ToString("yyyy-MM", CultureInfo.InvariantCulture)).Append(',')
                .Append(Cell(reference)).Append("\r\n");
        }
        return text.ToString();
    }

    public static string Cell(string value)
    {
        var safe = value.Length > 0 && value[0] is '=' or '+' or '-' or '@' or '\t' or '\r' ? "'" + value : value;
        return safe.IndexOfAny([',', '"', '\r', '\n']) >= 0 ? "\"" + safe.Replace("\"", "\"\"", StringComparison.Ordinal) + "\"" : safe;
    }
}

/// <summary>One line of the bank transfer file: a staff member and the net pay sent to their account.</summary>
public sealed record PayrollBankTransfer(Guid StaffId, string StaffName, string Iban, decimal Amount);
