using System.Globalization;
using EducationPortal.Application.Common.Interfaces;
using PdfSharpCore.Drawing;
using PdfSharpCore.Pdf;

namespace EducationPortal.Infrastructure.Documents;

/// <summary>
/// Draws one counter receipt as a one-page A4 PDF with PdfSharpCore (MIT, EDP-41), next to the fee invoice renderer (EDP-66): the
/// school, the receipt and invoice numbers, the amount, the date, the method, the reference and whether it was reversed. The receipt
/// holds a student's payment data, so nothing it draws is logged here.
/// </summary>
public sealed class PdfSharpFeeReceiptRenderer : IFeeReceiptPdfRenderer
{
    private const double Left = 40;
    private const double Width = 515;

    public byte[] Render(FeeReceiptPdfModel receipt)
    {
        using var document = new PdfDocument();
        document.Info.Title = receipt.ReceiptNumber;
        var page = document.AddPage();
        page.Size = PdfSharpCore.PageSize.A4;
        using var gfx = XGraphics.FromPdfPage(page);

        var title = new XFont("Helvetica", 18, XFontStyle.Bold);
        var body = new XFont("Helvetica", 11, XFontStyle.Regular);
        var bold = new XFont("Helvetica", 11, XFontStyle.Bold);

        double y = 50;
        gfx.DrawString(receipt.SchoolName, bold, XBrushes.Black, new XRect(Left, y, Width, 20), XStringFormats.TopLeft);
        y += 28;
        gfx.DrawString($"Fee receipt {receipt.ReceiptNumber}", title, XBrushes.Black, new XRect(Left, y, Width, 26), XStringFormats.TopLeft);
        y += 36;

        var rows = new List<(string Label, string Value)>
        {
            ("Invoice", receipt.InvoiceNumber),
            ("Received on", receipt.ReceivedOn.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)),
            ("Method", receipt.Method.ToString()),
        };
        if (!string.IsNullOrWhiteSpace(receipt.Reference))
        {
            rows.Add(("Reference", receipt.Reference));
        }

        rows.Add(("Status", receipt.Reversed ? "Reversed" : "Valid"));

        foreach (var (label, value) in rows)
        {
            gfx.DrawString($"{label}: {value}", body, XBrushes.Black, new XRect(Left, y, Width, 16), XStringFormats.TopLeft);
            y += 18;
        }

        y += 14;
        gfx.DrawString("Amount received", bold, XBrushes.Black, new XRect(Left + 300, y, 140, 16), XStringFormats.TopLeft);
        gfx.DrawString($"{Money(receipt.Amount)} {receipt.CurrencyCode}", body, XBrushes.Black, new XRect(Left + 300, y, Width - 300, 16), XStringFormats.TopRight);

        using var stream = new MemoryStream();
        document.Save(stream, false);
        return stream.ToArray();
    }

    private static string Money(decimal value) => value.ToString("0.00", CultureInfo.InvariantCulture);
}
