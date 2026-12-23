using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Fees.Queries.GetFeeInvoicePdf;
using System.Globalization;
using PdfSharpCore.Drawing;
using PdfSharpCore.Pdf;
using static EducationPortal.Infrastructure.Documents.FeePdfLayout;

namespace EducationPortal.Infrastructure.Documents;

/// <summary>
/// Draws one fee invoice as a one-page A4 PDF with PdfSharpCore (MIT, EDP-41): the school, the number, the period, the lines
/// and the totals. The invoice holds a student's fee data, so nothing it draws is logged here.
/// </summary>
public sealed class PdfSharpFeeInvoiceRenderer : IFeeInvoicePdfRenderer
{
    public byte[] Render(FeeInvoicePdfModel invoice)
    {
        using var document = new PdfDocument();
        document.Info.Title = invoice.Number;
        var page = NewPage(document);
        using var gfx = XGraphics.FromPdfPage(page);

        double y = DrawHeader(gfx, invoice.SchoolName, $"Fee invoice {invoice.Number}");
        y = DrawRows(gfx, y, new[]
        {
            ("Academic year", invoice.AcademicYear),
            ("Billing period", invoice.BillingPeriod),
            ("Due date", invoice.DueDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)),
            ("Status", invoice.Status.ToString()),
        });

        y += 14;
        gfx.DrawString("Fee head", Bold, XBrushes.Black, new XRect(Left, y, 280, 16), XStringFormats.TopLeft);
        gfx.DrawString("Amount", Bold, XBrushes.Black, new XRect(Left + 290, y, 70, 16), XStringFormats.TopRight);
        gfx.DrawString("Discount", Bold, XBrushes.Black, new XRect(Left + 365, y, 70, 16), XStringFormats.TopRight);
        gfx.DrawString("Net", Bold, XBrushes.Black, new XRect(Left + 440, y, 75, 16), XStringFormats.TopRight);
        y += 20;

        foreach (var line in invoice.Lines)
        {
            gfx.DrawString(line.FeeHeadName, Body, XBrushes.Black, new XRect(Left, y, 280, 16), XStringFormats.TopLeft);
            gfx.DrawString(Money(line.Amount), Body, XBrushes.Black, new XRect(Left + 290, y, 70, 16), XStringFormats.TopRight);
            gfx.DrawString(Money(line.Discount), Body, XBrushes.Black, new XRect(Left + 365, y, 70, 16), XStringFormats.TopRight);
            gfx.DrawString(Money(line.Net), Body, XBrushes.Black, new XRect(Left + 440, y, 75, 16), XStringFormats.TopRight);
            y += 18;
        }

        y += 14;
        foreach (var (label, value) in new[]
                 {
                     ("Gross", invoice.Gross),
                     ("Discount", invoice.Discount),
                     ("Net", invoice.Net),
                     ("Late fine", invoice.LateFine),
                     ("Paid", invoice.Paid),
                     ("Balance", invoice.Balance),
                 })
        {
            gfx.DrawString(label, Bold, XBrushes.Black, new XRect(Left + 300, y, 140, 16), XStringFormats.TopLeft);
            gfx.DrawString(Money(value), Body, XBrushes.Black, new XRect(Left + 440, y, 75, 16), XStringFormats.TopRight);
            y += 18;
        }

        return Save(document);
    }
}
