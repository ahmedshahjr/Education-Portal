using System.Globalization;
using EducationPortal.Application.Common.Localization;
using EducationPortal.Application.HrPayroll.Queries.GetPayslip;

namespace EducationPortal.Infrastructure.Documents;

/// <summary>One line of a payslip, with how it is printed.</summary>
public sealed record PayslipLine(string Text, bool Bold = false, float Size = 11);

/// <summary>The lines of a payslip in the request's language. Amounts and dates are written the same way in every language.</summary>
public static class PayslipLines
{
    public static IReadOnlyList<PayslipLine> Of(PayslipDto payslip) =>
    [
        new(payslip.SchoolName, Bold: true, Size: 10),
        new(PayslipMessages.Title, Bold: true, Size: 18),
        new(string.Empty),
        new(Text(PayslipMessages.StaffMember, payslip.StaffName)),
        new(Text(PayslipMessages.Campus, payslip.CampusName)),
        new(Text(PayslipMessages.BillingMonth, payslip.BillingMonth.ToString("yyyy-MM", CultureInfo.InvariantCulture))),
        new(string.Empty),
        new(Text(PayslipMessages.Basic, Amount(payslip.Basic))),
        new(Text(PayslipMessages.Allowances, Amount(payslip.Allowances))),
        new(Text(PayslipMessages.UnpaidLeave, Amount(payslip.UnpaidLeave))),
        new(Text(PayslipMessages.LoanDeductions, Amount(payslip.LoanDeductions))),
        new(Text(PayslipMessages.StatutoryDeductions, Amount(payslip.StatutoryDeductions))),
        new(Text(PayslipMessages.NetPay, Amount(payslip.NetPay)), Bold: true),
        new(string.Empty),
        new(payslip.ApprovedAt is { } approved
            ? Text(PayslipMessages.ApprovedOn, approved.UtcDateTime.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture))
            : PayslipMessages.NotApproved),
    ];

    private static string Amount(decimal value) => value.ToString("N2", CultureInfo.InvariantCulture);

    private static string Text(string format, string value) => string.Format(CultureInfo.InvariantCulture, format, value);
}
