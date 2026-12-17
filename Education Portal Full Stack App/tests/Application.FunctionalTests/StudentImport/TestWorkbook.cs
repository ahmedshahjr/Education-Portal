using ClosedXML.Excel;
using EducationPortal.Application.StudentImport.Common;

namespace EducationPortal.Application.FunctionalTests.StudentImport;

/// <summary>Builds an .xlsx file in memory for the import tests: the template's columns, one row per given dictionary.</summary>
internal static class TestWorkbook
{
    public static byte[] Create(params IReadOnlyDictionary<string, string>[] rows)
    {
        using var workbook = new XLWorkbook();
        var sheet = workbook.Worksheets.Add("Students");
        for (var i = 0; i < StudentImportColumns.All.Count; i++)
        {
            sheet.Cell(1, i + 1).Value = StudentImportColumns.All[i];
        }

        for (var row = 0; row < rows.Length; row++)
        {
            for (var i = 0; i < StudentImportColumns.All.Count; i++)
            {
                sheet.Cell(row + 2, i + 1).Value = rows[row].GetValueOrDefault(StudentImportColumns.All[i]) ?? string.Empty;
            }
        }

        using var output = new MemoryStream();
        workbook.SaveAs(output);
        return output.ToArray();
    }

    /// <summary>A row that passes every check, for a student in Class 1 on the campus.</summary>
    public static Dictionary<string, string> ValidRow(string firstName, string lastName, string className = "Class1") => new()
    {
        [StudentImportColumns.FirstName] = firstName,
        [StudentImportColumns.LastName] = lastName,
        [StudentImportColumns.DateOfBirth] = "2015-04-01",
        [StudentImportColumns.Gender] = "Female",
        [StudentImportColumns.FatherName] = "Test Father",
        [StudentImportColumns.Nationality] = "Pakistani",
        [StudentImportColumns.Address] = "1 Test Road",
        [StudentImportColumns.City] = "Lahore",
        [StudentImportColumns.Class] = className,
        [StudentImportColumns.GuardianPhone] = "+15555550100",
        [StudentImportColumns.AdmissionDate] = DateOnly.FromDateTime(DateTime.UtcNow).ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture),
    };
}
