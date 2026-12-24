using System.Globalization;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.HrPayroll.Queries.GetPayslip;

namespace EducationPortal.Infrastructure.Documents;

/// <summary>
/// Draws one staff member's payslip for an approved payroll run as a one-page PDF (see <see cref="SimplePdfDocument"/>).
/// The labels are English for now; the text is WinAnsi, so names in Arabic or Urdu script are not shown correctly yet.
/// The payslip holds pay of a staff member, so nothing it draws is logged here.
/// </summary>
public sealed class PdfPayslipRenderer : IPayslipRenderer
{
    public byte[] Render(PayslipDto payslip)
    {
        var lines = new List<(string Text, bool Bold, int Size)>
        {
            (payslip.SchoolName, true, 10),
            ("Payslip", true, 18),
            ("", false, 11),
            ($"Staff member: {payslip.StaffName}", false, 11),
            ($"Campus: {payslip.CampusName}", false, 11),
            ($"Billing month: {payslip.BillingMonth.ToString("yyyy-MM", CultureInfo.InvariantCulture)}", false, 11),
            ("", false, 11),
            ($"Basic pay: {Amount(payslip.Basic)}", false, 11),
            ($"Allowances: {Amount(payslip.Allowances)}", false, 11),
            ($"Unpaid leave deduction: {Amount(payslip.UnpaidLeave)}", false, 11),
            ($"Loan deductions: {Amount(payslip.LoanDeductions)}", false, 11),
            ($"Statutory deductions: {Amount(payslip.StatutoryDeductions)}", false, 11),
            ($"Net pay: {Amount(payslip.NetPay)}", true, 11),
            ("", false, 11),
            (
                payslip.ApprovedAt is { } approved
                    ? $"Approved on {approved.UtcDateTime.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)}."
                    : "Not yet approved.",
                false,
                11),
        };

        return SimplePdfDocument.Build(lines, "Payslip");
    }

    private static string Amount(decimal value) => value.ToString("N2", CultureInfo.InvariantCulture);
}
