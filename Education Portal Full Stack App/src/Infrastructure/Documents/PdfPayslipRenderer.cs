using System.Globalization;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Localization;
using EducationPortal.Application.HrPayroll.Queries.GetPayslip;
using EducationPortal.Infrastructure.Documents.Typesetting;

namespace EducationPortal.Infrastructure.Documents;

/// <summary>
/// Draws one staff member's payslip for an approved payroll run as a PDF (see <see cref="ScriptPdfDocument"/>). The labels are
/// in the request's language; in Arabic and Urdu the whole payslip is laid out right to left, and names in those scripts are shaped.
/// The payslip holds pay of a staff member, so nothing it draws is logged here.
/// </summary>
public sealed class PdfPayslipRenderer : IPayslipRenderer
{
    public byte[] Render(PayslipDto payslip)
    {
        var rightToLeft = CultureInfo.CurrentUICulture.TextInfo.IsRightToLeft;

        return ScriptPdfDocument.BuildA4(PayslipMessages.Title, rightToLeft, writer =>
        {
            foreach (var line in PayslipLines.Of(payslip))
            {
                writer.WriteLine(line.Text, line.Size, line.Bold);
            }
        });
    }
}
