using EducationPortal.Application.Fees.Queries.GetFeeInvoicePdf;
using EducationPortal.Infrastructure.Documents.Typesetting;

namespace EducationPortal.Infrastructure.Documents.FeeInvoices;

/// <summary>
/// The Pakistani three-part challan (EDP-41): one landscape A4 page with the bank, school and student copies side by side.
/// Fee heads beyond what a column holds are added into one "other fees" line, so no copy runs off the page.
/// </summary>
internal static class BankChallanLayout
{
    private const float Size = 9;
    private const float Gutter = 24;
    private const int MaxFeeLines = 14;

    public static void Draw(ScriptPdfWriter writer, FeeInvoicePdfModel invoice, FeeInvoiceText text)
    {
        var width = (writer.Width - (2 * writer.Margin) - (2 * Gutter)) / 3;
        string[] copies = ["BankCopy", "SchoolCopy", "StudentCopy"];
        for (var index = 0; index < copies.Length; index++)
        {
            var column = text.RightToLeft ? copies.Length - 1 - index : index;
            var left = writer.Margin + (column * (width + Gutter));
            writer.MoveTo(writer.Margin);
            DrawCopy(writer, invoice, text, copies[index], left, width);
        }
    }

    private static void DrawCopy(ScriptPdfWriter writer, FeeInvoicePdfModel invoice, FeeInvoiceText text, string copy, float left, float width)
    {
        void Line(string value, bool bold = false) =>
            writer.WriteCells([new ScriptCell(value, left, width, text.RightToLeft)], Size, bold);

        void Amount(string label, decimal value, bool bold = false)
        {
            var labelWidth = width * 0.65f;
            var valueWidth = width - labelWidth;
            writer.WriteCells(
                [
                    new ScriptCell(label, text.RightToLeft ? left + valueWidth : left, labelWidth, text.RightToLeft),
                    new ScriptCell(text.Money(value), text.RightToLeft ? left : left + labelWidth, valueWidth, !text.RightToLeft),
                ],
                Size,
                bold);
        }

        var context = invoice.Context;
        Line(invoice.SchoolName, bold: true);
        Line(text.Label("FeeChallan"), bold: true);
        Line(text.Label(copy));
        Line(text.Field("InvoiceNumber", invoice.Number));
        Line(text.Field("Student", context.StudentName));
        Line(text.Field("BillingPeriod", invoice.BillingPeriod));
        Line(text.Field("AcademicYear", invoice.AcademicYear));
        Line(text.Field("IssueDate", FeeInvoiceText.Date(DateOnly.FromDateTime(context.IssuedAt.UtcDateTime))));
        Line(text.Field("DueDate", FeeInvoiceText.Date(invoice.DueDate)));
        Line(text.Field("Status", text.Label($"Status_{invoice.Status}")));
        if (context.CurrencyCode is { } currency)
        {
            Line(text.Field("Currency", currency));
        }

        Line(string.Empty);
        var shown = invoice.Lines.Count > MaxFeeLines ? MaxFeeLines - 1 : invoice.Lines.Count;
        foreach (var line in invoice.Lines.Take(shown))
        {
            Amount(line.FeeHeadName, line.Amount);
        }

        if (shown < invoice.Lines.Count)
        {
            Amount(text.Label("OtherFees"), invoice.Lines.Skip(shown).Sum(l => l.Amount));
        }

        Line(string.Empty);
        Amount(text.Label("Discount"), invoice.Discount);
        Amount(text.Label("Tax"), invoice.Tax);
        Amount(text.Label("LateFine"), invoice.LateFine);
        Amount(text.Label("Paid"), invoice.Paid);
        Amount(text.Label("Balance"), invoice.Balance, bold: true);
        Amount(text.Label("Arrears"), invoice.PreviousArrears);
        Line(string.Empty);
        Line(string.Empty);
        Line(new string('_', 28));
        Line(text.Label("Signature"));
    }
}
