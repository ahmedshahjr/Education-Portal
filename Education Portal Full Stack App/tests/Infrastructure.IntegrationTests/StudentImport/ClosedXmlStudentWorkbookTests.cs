using ClosedXML.Excel;
using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.StudentImport.Common;
using EducationPortal.Infrastructure.StudentImport;
using Shouldly;

namespace EducationPortal.Infrastructure.IntegrationTests.StudentImport;

/// <summary>The Excel file reader and template writer of the student import (EDP-32), against real .xlsx bytes.</summary>
public class ClosedXmlStudentWorkbookTests
{
    [Test]
    public void TheTemplateReadsBackWithItsColumnsAndExampleRow()
    {
        var workbook = new ClosedXmlStudentWorkbook();

        var rows = workbook.ReadRows(workbook.CreateTemplate());

        rows.Count.ShouldBe(1);
        rows[0].RowNumber.ShouldBe(2);
        rows[0].Cell(StudentImportColumns.FirstName).ShouldBe("Ayesha");
        rows[0].Cell(StudentImportColumns.DateOfBirth).ShouldBe("2015-09-01");
        rows[0].Cell(StudentImportColumns.MiddleName).ShouldBeNull();
    }

    [Test]
    public void ADateCellIsReadAsIsoText()
    {
        using var book = new XLWorkbook();
        var sheet = book.Worksheets.Add("Students");
        for (var i = 0; i < StudentImportColumns.All.Count; i++)
        {
            sheet.Cell(1, i + 1).Value = StudentImportColumns.All[i];
        }

        sheet.Cell(2, StudentImportColumns.All.ToList().IndexOf(StudentImportColumns.DateOfBirth) + 1).Value = new DateTime(2015, 9, 1);
        using var output = new MemoryStream();
        book.SaveAs(output);

        var rows = new ClosedXmlStudentWorkbook().ReadRows(output.ToArray());

        rows.Single().Cell(StudentImportColumns.DateOfBirth).ShouldBe("2015-09-01");
    }

    [Test]
    public void BlankRowsAreSkipped()
    {
        var workbook = new ClosedXmlStudentWorkbook();
        var bytes = workbook.CreateTemplate();
        using var book = new XLWorkbook(new MemoryStream(bytes));
        book.Worksheet(1).Cell(4, 1).Value = "Tariq";
        using var output = new MemoryStream();
        book.SaveAs(output);

        var rows = workbook.ReadRows(output.ToArray());

        rows.Select(r => r.RowNumber).ShouldBe([2, 4]);
    }

    [Test]
    public void AFileWithoutARequiredColumnIsRefusedWithItsName()
    {
        using var book = new XLWorkbook();
        var sheet = book.Worksheets.Add("Students");
        sheet.Cell(1, 1).Value = StudentImportColumns.FirstName;
        using var output = new MemoryStream();
        book.SaveAs(output);

        var exception = Should.Throw<ValidationException>(() => new ClosedXmlStudentWorkbook().ReadRows(output.ToArray()));

        exception.Errors.Keys.ShouldContain(StudentImportColumns.LastName);
    }

    [Test]
    public void BytesThatAreNotAWorkbookAreRefused()
    {
        var notExcel = "this is not a spreadsheet"u8.ToArray();

        Should.Throw<ValidationException>(() => new ClosedXmlStudentWorkbook().ReadRows(notExcel));
    }
}
