using System.Globalization;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.ExitClearances.Queries.GetNoDuesCertificate;
using EducationPortal.Domain.Enums;

namespace EducationPortal.Infrastructure.Documents;

/// <summary>
/// Draws the No-Dues certificate of a staff exit as a one-page PDF (see <see cref="SimplePdfDocument"/>). The text is WinAnsi:
/// names in Arabic or Urdu script are not shown correctly yet. The certificate holds personal data of a staff member,
/// so nothing it draws is logged here.
/// </summary>
public sealed class PdfSharpNoDuesCertificateRenderer : INoDuesCertificateRenderer
{
    public byte[] Render(NoDuesCertificateDto certificate)
    {
        var lines = new List<(string Text, bool Bold, int Size)>
        {
            (certificate.SchoolName, true, 10),
            ("No-Dues certificate", true, 18),
            ("", false, 11),
            ($"Staff member: {certificate.StaffName}", false, 11),
            ($"Campus: {certificate.CampusName}", false, 11),
            ($"Type of exit: {(certificate.Type == ExitType.Termination ? "Termination" : "Resignation")}", false, 11),
            ($"Exit date: {certificate.ExitDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)}", false, 11),
            ("", false, 11),
            ("Departments", true, 11),
        };
        foreach (var line in certificate.Departments)
        {
            var status = line.Cleared && line.ClearedAt is { } at
                ? $"cleared on {at.UtcDateTime.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)}"
                : "not cleared";
            var remarks = string.IsNullOrWhiteSpace(line.Remarks) ? string.Empty : $" - {line.Remarks}";
            lines.Add(($"{DepartmentName(line.Department)}: {status}{remarks}", false, 11));
        }
        lines.Add(("", false, 11));
        lines.Add((
            certificate.CompletedAt is { } done
                ? $"The exit was completed on {done.UtcDateTime.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)}."
                : "The exit is not yet completed by the principal.",
            false,
            11));

        return SimplePdfDocument.Build(lines, "No-Dues certificate");
    }

    private static string DepartmentName(ExitDepartment department) => department switch
    {
        ExitDepartment.Library => "Library",
        ExitDepartment.Inventory => "Inventory",
        _ => "Loans",
    };
}
