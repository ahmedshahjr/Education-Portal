using System.Globalization;
using System.Text;
using EducationPortal.Application.StudentDirectory.Dtos;

namespace EducationPortal.Application.StudentDirectory.Common;

/// <summary>Writes the student directory as CSV. Cells that a spreadsheet would read as a formula are prefixed so they stay text (CSV injection).</summary>
public static class StudentDirectoryCsv
{
    private const string Header = "Student id,Admission number,First name,Middle name,Last name,Campus,Academic year,Roll number,Class applied,Admission date,Gender,Status,Guardian phone";

    public static string Build(IReadOnlyList<StudentDirectoryItemDto> rows)
    {
        var builder = new StringBuilder();
        builder.Append(Header).Append("\r\n");
        foreach (var row in rows)
        {
            var cells = new[]
            {
                row.Id.ToString("D", CultureInfo.InvariantCulture),
                row.AdmissionNumber,
                row.FirstName,
                row.MiddleName,
                row.LastName,
                row.CampusName,
                row.AcademicYear,
                row.RollNumber,
                row.ClassApplied,
                row.AdmissionDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                row.Gender.ToString(),
                row.Status.ToString(),
                row.GuardianPhone,
            };
            builder.Append(string.Join(',', cells.Select(Cell))).Append("\r\n");
        }

        return builder.ToString();
    }

    private static string Cell(string? value)
    {
        if (string.IsNullOrEmpty(value))
        {
            return string.Empty;
        }

        var text = value[0] is '=' or '+' or '-' or '@' or '\t' or '\r' ? "'" + value : value;
        return text.IndexOfAny([',', '"', '\r', '\n']) >= 0 ? "\"" + text.Replace("\"", "\"\"", StringComparison.Ordinal) + "\"" : text;
    }
}
