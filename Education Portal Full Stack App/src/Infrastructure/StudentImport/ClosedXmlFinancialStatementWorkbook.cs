using ClosedXML.Excel;
using EducationPortal.Application.Accounting.Common;
using EducationPortal.Application.Common.Interfaces;

namespace EducationPortal.Infrastructure.StudentImport;

/// <summary>
/// Writes a financial statement as one Excel sheet with ClosedXML (EDP-47): the account rows with amounts as numbers, then the totals.
/// Text is stored as text, so an account name that starts with a formula sign is never evaluated (CSV and spreadsheet injection).
/// </summary>
public sealed class ClosedXmlFinancialStatementWorkbook : IFinancialStatementExcelWriter
{
    private const string Money = "#,##0.00";

    public byte[] Write(FinancialStatementDto statement)
    {
        using var workbook = new XLWorkbook();
        var sheet = workbook.Worksheets.Add(statement.Kind.ToString());
        string[] headers = ["Code", "Name", "Type", "Tier", "Debit", "Credit", "Balance", "Same period last year"];
        for (var column = 0; column < headers.Length; column++)
        {
            sheet.Cell(1, column + 1).Value = headers[column];
        }

        sheet.Row(1).Style.Font.Bold = true;
        var row = 2;
        foreach (var line in statement.Rows)
        {
            Text(sheet.Cell(row, 1), line.Code);
            Text(sheet.Cell(row, 2), line.Name);
            Text(sheet.Cell(row, 3), line.Type.ToString());
            sheet.Cell(row, 4).Value = line.Tier;
            Amount(sheet.Cell(row, 5), line.Debit);
            Amount(sheet.Cell(row, 6), line.Credit);
            Amount(sheet.Cell(row, 7), line.Balance);
            Amount(sheet.Cell(row, 8), line.ComparativeBalance);
            sheet.Row(row).Style.Font.Bold = line.IsGroup;
            row++;
        }

        Text(sheet.Cell(row, 2), "Total");
        sheet.Cell(row, 2).Style.Font.Bold = true;
        Amount(sheet.Cell(row, 5), statement.TotalDebit);
        Amount(sheet.Cell(row, 6), statement.TotalCredit);
        sheet.Columns().AdjustToContents();

        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        return stream.ToArray();
    }

    /// <summary>A string is stored as text; ClosedXML does not turn it into a formula, so a leading "=" stays visible as text.</summary>
    private static void Text(IXLCell cell, string value) => cell.Value = value;

    private static void Amount(IXLCell cell, decimal value)
    {
        cell.Value = value;
        cell.Style.NumberFormat.Format = Money;
    }
}
