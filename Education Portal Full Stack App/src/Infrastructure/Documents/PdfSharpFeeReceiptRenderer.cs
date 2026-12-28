using System.Globalization;
using EducationPortal.Application.Common.Interfaces;
using PdfSharpCore.Drawing;
using PdfSharpCore.Pdf;
using static EducationPortal.Infrastructure.Documents.FeePdfLayout;

namespace EducationPortal.Infrastructure.Documents;

/// <summary>
/// Draws one counter receipt as a one-page A4 PDF with PdfSharpCore (MIT, EDP-41), next to the fee invoice renderer (EDP-66): the
/// school, the receipt and invoice numbers, the amount, the date, the method, the reference and whether it was reversed. The receipt
/// holds a student's payment data, so nothing it draws is logged here.
/// </summary>
public sealed class PdfSharpFeeReceiptRenderer : IFeeReceiptPdfRenderer
{
    public byte[] Render(FeeReceiptPdfModel receipt)
    {
        using var document = new PdfDocument();
        document.Info.Title = receipt.ReceiptNumber;
        var page = NewPage(document);
        using var gfx = XGraphics.FromPdfPage(page);

        double y = DrawHeader(gfx, receipt.SchoolName, $"Fee receipt {receipt.ReceiptNumber}");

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
        y = DrawRows(gfx, y, rows);

        y += 14;
        gfx.DrawString("Amount received", Bold, XBrushes.Black, new XRect(Left + 300, y, 140, 16), XStringFormats.TopLeft);
        gfx.DrawString($"{Money(receipt.Amount)} {receipt.CurrencyCode}", Body, XBrushes.Black, new XRect(Left + 300, y, Width - 300, 16), XStringFormats.TopRight);

        return Save(document);
    }
}
