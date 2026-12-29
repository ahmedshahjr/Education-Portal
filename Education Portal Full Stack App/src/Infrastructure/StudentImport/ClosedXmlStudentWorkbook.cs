using System.Globalization;
using ClosedXML.Excel;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.StudentImport.Common;
using EducationPortal.Domain.Enums;

namespace EducationPortal.Infrastructure.StudentImport;

/// <summary>
/// Reads the first sheet of an .xlsx file as student rows and writes the blank template, with ClosedXML. Dates are read
/// as yyyy-MM-dd text and numbers as digits, so the Application layer sees one kind of value per cell. Nothing about a
/// cell is logged here: the file holds personal data (student-data-privacy).
/// </summary>
public sealed class ClosedXmlStudentWorkbook : IStudentWorkbook
{
    private const string SheetName = "Students";
    private const string DateFormat = "yyyy-MM-dd";

    public IReadOnlyList<StudentImportRow> ReadRows(byte[] content)
    {
        using var stream = new MemoryStream(content, writable: false);
        XLWorkbook workbook;
        try
        {
            workbook = new XLWorkbook(stream);
        }
        catch (Exception exception) when (exception is not OutOfMemoryException)
        {
            // ClosedXML throws several types for a damaged or non-xlsx file. The reason is not returned to the caller: it
            // could name a cell.
            throw StudentImportFailures.FileInvalid();
        }

        using (workbook)
        {
            var sheet = workbook.Worksheets.FirstOrDefault() ?? throw StudentImportFailures.FileInvalid();

            var header = sheet.FirstRowUsed();
            if (header is null)
            {
                throw StudentImportFailures.NoRows();
            }

            var columnIndexes = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            foreach (var cell in header.CellsUsed())
            {
                var name = cell.GetString().Trim();
                if (name.Length > 0 && StudentImportColumns.All.Contains(name, StringComparer.OrdinalIgnoreCase))
                {
                    columnIndexes.TryAdd(StudentImportColumns.All.First(c => c.Equals(name, StringComparison.OrdinalIgnoreCase)), cell.Address.ColumnNumber);
                }
            }

            foreach (var required in StudentImportColumns.Required.Where(r => !columnIndexes.ContainsKey(r)))
            {
                throw StudentImportFailures.ColumnMissing(required);
            }

            var rows = new List<StudentImportRow>();
            var lastRow = sheet.LastRowUsed()?.RowNumber() ?? header.RowNumber();
            for (var rowNumber = header.RowNumber() + 1; rowNumber <= lastRow; rowNumber++)
            {
                var cells = new Dictionary<string, string?>(StringComparer.Ordinal);
                foreach (var (column, index) in columnIndexes)
                {
                    cells[column] = ReadCell(sheet.Cell(rowNumber, index));
                }

                // A row with no value at all is a gap in the sheet, not a student.
                if (cells.Values.All(string.IsNullOrWhiteSpace))
                {
                    continue;
                }

                rows.Add(new StudentImportRow(rowNumber, cells));
            }

            return rows;
        }
    }

    public byte[] CreateTemplate(IReadOnlyList<IdentityDocumentType> identityDocuments)
    {
        var columns = StudentImportColumns.All
            .Where(c => identityDocuments.Count > 0 || c is not (StudentImportColumns.IdentityDocument or StudentImportColumns.IdentityNumber))
            .ToList();
        var example = new Dictionary<string, string>
        {
            [StudentImportColumns.FirstName] = "Ayesha",
            [StudentImportColumns.LastName] = "Khan",
            [StudentImportColumns.Phone] = "+923001234567",
            [StudentImportColumns.DateOfBirth] = "2015-09-01",
            [StudentImportColumns.Gender] = "Female",
            [StudentImportColumns.FatherName] = "Imran Khan",
            [StudentImportColumns.Nationality] = "Pakistani",
            [StudentImportColumns.Address] = "House 1, Street 2",
            [StudentImportColumns.City] = "Lahore",
            [StudentImportColumns.Class] = "Class1",
            [StudentImportColumns.GuardianPhone] = "+923007654321",
            [StudentImportColumns.AdmissionDate] = "2026-01-15",
        };

        using var workbook = new XLWorkbook();
        var sheet = workbook.Worksheets.Add(SheetName);
        for (var i = 0; i < columns.Count; i++)
        {
            sheet.Cell(1, i + 1).Value = columns[i];
            sheet.Cell(2, i + 1).Value = example.GetValueOrDefault(columns[i], string.Empty);
        }

        if (identityDocuments.Count > 0)
        {
            var column = columns.IndexOf(StudentImportColumns.IdentityDocument) + 1;
            sheet.Range(2, column, StudentImportColumns.MaximumRows + 1, column)
                .CreateDataValidation()
                .List($"\"{string.Join(',', identityDocuments)}\"", true);
        }

        sheet.Row(1).Style.Font.Bold = true;
        sheet.Columns().AdjustToContents();
        using var output = new MemoryStream();
        workbook.SaveAs(output);
        return output.ToArray();
    }

    public byte[] CreateErrorReport(IReadOnlyList<StudentImportRowError> errors)
    {
        using var workbook = new XLWorkbook();
        var sheet = workbook.Worksheets.Add("Errors");
        sheet.Cell(1, 1).Value = "Row";
        sheet.Cell(1, 2).Value = "Column";
        sheet.Cell(1, 3).Value = "Message";
        for (var i = 0; i < errors.Count; i++)
        {
            sheet.Cell(i + 2, 1).Value = errors[i].RowNumber;
            sheet.Cell(i + 2, 2).Value = errors[i].Column;
            sheet.Cell(i + 2, 3).Value = errors[i].Message;
        }

        sheet.Row(1).Style.Font.Bold = true;
        sheet.Columns().AdjustToContents();
        using var output = new MemoryStream();
        workbook.SaveAs(output);
        return output.ToArray();
    }

    private static string? ReadCell(IXLCell cell)
    {
        // A formula cell shows its result, not its text. Its formula is kept, so the planner refuses it as a formula (EDP-32).
        if (cell.HasFormula)
        {
            return "=" + cell.FormulaA1;
        }

        var value = cell.Value;
        if (value.IsBlank)
        {
            return null;
        }

        if (value.IsDateTime)
        {
            return value.GetDateTime().ToString(DateFormat, CultureInfo.InvariantCulture);
        }

        if (value.IsNumber)
        {
            return value.GetNumber().ToString("0.###########", CultureInfo.InvariantCulture);
        }

        return cell.GetString();
    }
}
