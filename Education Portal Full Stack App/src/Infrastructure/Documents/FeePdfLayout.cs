using System.Globalization;
using PdfSharpCore.Drawing;
using PdfSharpCore.Pdf;

namespace EducationPortal.Infrastructure.Documents;

/// <summary>
/// The page layout shared by the fee PDFs (EDP-41 invoices, EDP-66 receipts): one A4 page, the school and the title, label rows
/// and money formatting. Kept in one place so the invoice and the receipt look the same.
/// </summary>
internal static class FeePdfLayout
{
    public const double Left = 40;
    public const double Width = 515;

    /// <summary>The font the container installs (Dockerfile). Where it is missing, PdfSharpCore uses another installed font.</summary>
    private const string FontFamily = "DejaVu Sans";

    public static readonly XFont Title = new(FontFamily, 18, XFontStyle.Bold);
    public static readonly XFont Body = new(FontFamily, 11, XFontStyle.Regular);
    public static readonly XFont Bold = new(FontFamily, 11, XFontStyle.Bold);

    public static PdfPage NewPage(PdfDocument document)
    {
        var page = document.AddPage();
        page.Size = PdfSharpCore.PageSize.A4;
        return page;
    }

    /// <summary>Draws the school and the title; returns the y position for the first row below them.</summary>
    public static double DrawHeader(XGraphics gfx, string school, string heading)
    {
        double y = 50;
        gfx.DrawString(school, Bold, XBrushes.Black, new XRect(Left, y, Width, 20), XStringFormats.TopLeft);
        y += 28;
        gfx.DrawString(heading, Title, XBrushes.Black, new XRect(Left, y, Width, 26), XStringFormats.TopLeft);
        return y + 36;
    }

    /// <summary>Draws one "label: value" line per row; returns the y position below the last row.</summary>
    public static double DrawRows(XGraphics gfx, double y, IEnumerable<(string Label, string Value)> rows)
    {
        foreach (var (label, value) in rows)
        {
            gfx.DrawString($"{label}: {value}", Body, XBrushes.Black, new XRect(Left, y, Width, 16), XStringFormats.TopLeft);
            y += 18;
        }

        return y;
    }

    public static string Money(decimal value) => value.ToString("0.00", CultureInfo.InvariantCulture);

    public static byte[] Save(PdfDocument document)
    {
        using var stream = new MemoryStream();
        document.Save(stream, false);
        return stream.ToArray();
    }
}
