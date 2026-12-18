using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Fees.Queries.GetFeeInvoicePdf;
using PdfSharpCore.Drawing;
using PdfSharpCore.Pdf;

namespace EducationPortal.Infrastructure.Documents;

/// <summary>
/// Draws one fee invoice as a one-page A4 PDF with PdfSharpCore (MIT, EDP-41): the school, the number, the period, the lines
/// and the totals. The invoice holds a student's fee data, so nothing it draws is logged here.
/// </summary>
public sealed class PdfSharpFeeInvoiceRenderer : IFeeInvoicePdfRenderer
{
    private const double Left = 40;
    private const double Width = 515;

    public byte[] Render(FeeInvoicePdfModel invoice)
    {
        using var document = new PdfDocument();
        document.Info.Title = invoice.Number;
        var page = document.AddPage();
        page.Size = PdfSharpCore.PageSize.A4;
        using var gfx = XGraphics.FromPdfPage(page);

        var title = new XFont("Helvetica", 18, XFontStyle.Bold);
        var body = new XFont("Helvetica", 11, XFontStyle.Regular);
        var bold = new XFont("Helvetica", 11, XFontStyle.Bold);

        double y = 50;
        gfx.DrawString(invoice.SchoolName, bold, XBrushes.Black, new XRect(Left, y, Width, 20), XStringFormats.TopLeft);
        y += 28;
        gfx.DrawString($"Fee invoice {invoice.Number}", title, XBrushes.Black, new XRect(Left, y, Width, 26), XStringFormats.TopLeft);
        y += 36;

        foreach (var (label, value) in new[]
                 {
                     ("Academic year", invoice.AcademicYear),
                     ("Billing period", invoice.BillingPeriod),
                     ("Due date", invoice.DueDate.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture)),
                     ("Status", invoice.Status.ToString()),
                 })
        {
            gfx.DrawString($"{label}: {value}", body, XBrushes.Black, new XRect(Left, y, Width, 16), XStringFormats.TopLeft);
            y += 18;
        }

        y += 14;
        gfx.DrawString("Fee head", bold, XBrushes.Black, new XRect(Left, y, 280, 16), XStringFormats.TopLeft);
        gfx.DrawString("Amount", bold, XBrushes.Black, new XRect(Left + 290, y, 70, 16), XStringFormats.TopRight);
        gfx.DrawString("Discount", bold, XBrushes.Black, new XRect(Left + 365, y, 70, 16), XStringFormats.TopRight);
        gfx.DrawString("Net", bold, XBrushes.Black, new XRect(Left + 440, y, 75, 16), XStringFormats.TopRight);
        y += 20;

        foreach (var line in invoice.Lines)
        {
            gfx.DrawString(line.FeeHeadName, body, XBrushes.Black, new XRect(Left, y, 280, 16), XStringFormats.TopLeft);
            gfx.DrawString(Money(line.Amount), body, XBrushes.Black, new XRect(Left + 290, y, 70, 16), XStringFormats.TopRight);
            gfx.DrawString(Money(line.Discount), body, XBrushes.Black, new XRect(Left + 365, y, 70, 16), XStringFormats.TopRight);
            gfx.DrawString(Money(line.Net), body, XBrushes.Black, new XRect(Left + 440, y, 75, 16), XStringFormats.TopRight);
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
            gfx.DrawString(label, bold, XBrushes.Black, new XRect(Left + 300, y, 140, 16), XStringFormats.TopLeft);
            gfx.DrawString(Money(value), body, XBrushes.Black, new XRect(Left + 440, y, 75, 16), XStringFormats.TopRight);
            y += 18;
        }

        using var stream = new MemoryStream();
        document.Save(stream, false);
        return stream.ToArray();
    }

    private static string Money(decimal value) => value.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture);
}
