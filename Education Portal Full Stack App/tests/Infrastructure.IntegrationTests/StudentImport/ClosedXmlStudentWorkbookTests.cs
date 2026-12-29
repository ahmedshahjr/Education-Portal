using ClosedXML.Excel;
using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.StudentImport.Common;
using EducationPortal.Domain.Enums;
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

        var rows = workbook.ReadRows(workbook.CreateTemplate([]));

        rows.Count.ShouldBe(1);
        rows[0].RowNumber.ShouldBe(2);
        rows[0].Cell(StudentImportColumns.FirstName).ShouldBe("Ayesha");
        rows[0].Cell(StudentImportColumns.DateOfBirth).ShouldBe("2015-09-01");
        rows[0].Cell(StudentImportColumns.MiddleName).ShouldBeNull();
    }

    [Test]
    public void TheTemplateHasNoIdentityColumnsForACountryThatAsksForNoDocument()
    {
        using var book = new XLWorkbook(new MemoryStream(new ClosedXmlStudentWorkbook().CreateTemplate([])));

        var header = book.Worksheet(1).Row(1).CellsUsed().Select(c => c.GetString()).ToList();

        header.ShouldContain(StudentImportColumns.AdmissionNumber);
        header.ShouldNotContain(StudentImportColumns.IdentityDocument);
        header.ShouldNotContain(StudentImportColumns.IdentityNumber);
    }

    [Test]
    public void TheTemplateOffersTheDocumentsOfTheCountry()
    {
        var bytes = new ClosedXmlStudentWorkbook().CreateTemplate([IdentityDocumentType.Cnic, IdentityDocumentType.SaudiIqama]);
        using var book = new XLWorkbook(new MemoryStream(bytes));
        var sheet = book.Worksheet(1);
        var column = sheet.Row(1).CellsUsed().Single(c => c.GetString() == StudentImportColumns.IdentityDocument).Address.ColumnNumber;

        sheet.Cell(2, column).GetDataValidation().Value.ShouldBe("\"Cnic,SaudiIqama\"");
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
        var bytes = workbook.CreateTemplate([]);
        using var book = new XLWorkbook(new MemoryStream(bytes));
        book.Worksheet(1).Cell(4, 2).Value = "Tariq";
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

    [Test]
    public void AnErrorReportListsEachErrorWithItsRowColumnAndMessage()
    {
        var errors = new[]
        {
            new StudentImportRowError(3, StudentImportColumns.DateOfBirth, "Use the date format yyyy-MM-dd."),
            new StudentImportRowError(7, StudentImportColumns.Phone, "Enter a valid phone number."),
        };

        var bytes = new ClosedXmlStudentWorkbook().CreateErrorReport(errors);

        using var workbook = new XLWorkbook(new MemoryStream(bytes));
        var sheet = workbook.Worksheet(1);
        sheet.Cell(1, 1).GetString().ShouldBe("Row");
        sheet.Cell(1, 3).GetString().ShouldBe("Message");
        sheet.Cell(2, 1).GetValue<int>().ShouldBe(3);
        sheet.Cell(2, 2).GetString().ShouldBe(StudentImportColumns.DateOfBirth);
        sheet.Cell(3, 1).GetValue<int>().ShouldBe(7);
        sheet.Cell(3, 3).GetString().ShouldBe("Enter a valid phone number.");
    }

    [Test]
    public void AnErrorReportWithNoErrorsHasOnlyItsHeader()
    {
        var bytes = new ClosedXmlStudentWorkbook().CreateErrorReport([]);

        using var workbook = new XLWorkbook(new MemoryStream(bytes));
        workbook.Worksheet(1).Cell(2, 1).IsEmpty().ShouldBeTrue();
    }
}
