using System.Globalization;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Transport.Queries.GetRouteRosterPdf;
using PdfSharpCore.Drawing;
using PdfSharpCore.Pdf;
using static EducationPortal.Infrastructure.Documents.FeePdfLayout;

namespace EducationPortal.Infrastructure.Documents;

/// <summary>
/// Draws a route's passenger roster as an A4 PDF with PdfSharpCore (EDP-71). The rows go on as many pages as they need, and the
/// column headings repeat at the top of each page. The roster holds student names, so nothing it draws is logged here.
/// </summary>
public sealed class PdfSharpRouteRosterRenderer : IRouteRosterPdfRenderer
{
    private const double PageBottom = 790;
    private const double RowHeight = 18;

    public byte[] Render(RouteRosterPdfModel roster)
    {
        using var document = new PdfDocument();
        document.Info.Title = $"Route roster {roster.RouteName}";

        var page = NewPage(document);
        var gfx = XGraphics.FromPdfPage(page);
        var y = DrawHeader(gfx, roster.SchoolName, $"Route roster: {roster.RouteName}");
        y = DrawRows(gfx, y, [("Vehicle", roster.PlateNumber ?? "None"), ("Passengers", roster.Rows.Count.ToString(CultureInfo.InvariantCulture))]);
        y += 14;
        DrawColumnHeadings(gfx, y);
        y += 20;

        if (roster.Rows.Count == 0)
        {
            gfx.DrawString("No passengers have a seat on this route.", Body, XBrushes.Black, new XRect(Left, y, Width, 16), XStringFormats.TopLeft);
        }

        foreach (var row in roster.Rows)
        {
            if (y > PageBottom)
            {
                gfx.Dispose();
                page = NewPage(document);
                gfx = XGraphics.FromPdfPage(page);
                y = 50;
                DrawColumnHeadings(gfx, y);
                y += 20;
            }

            gfx.DrawString(row.StopName, Body, XBrushes.Black, new XRect(Left, y, 180, 16), XStringFormats.TopLeft);
            gfx.DrawString(row.PickupTime.ToString("HH:mm", CultureInfo.InvariantCulture), Body, XBrushes.Black, new XRect(Left + 190, y, 60, 16), XStringFormats.TopLeft);
            gfx.DrawString(row.StudentName, Body, XBrushes.Black, new XRect(Left + 260, y, 180, 16), XStringFormats.TopLeft);
            gfx.DrawString(row.StartedOn.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture), Body, XBrushes.Black, new XRect(Left + 450, y, 65, 16), XStringFormats.TopRight);
            y += RowHeight;
        }

        gfx.Dispose();
        return Save(document);
    }

    private static void DrawColumnHeadings(XGraphics gfx, double y)
    {
        gfx.DrawString("Stop", Bold, XBrushes.Black, new XRect(Left, y, 180, 16), XStringFormats.TopLeft);
        gfx.DrawString("Pickup", Bold, XBrushes.Black, new XRect(Left + 190, y, 60, 16), XStringFormats.TopLeft);
        gfx.DrawString("Student", Bold, XBrushes.Black, new XRect(Left + 260, y, 180, 16), XStringFormats.TopLeft);
        gfx.DrawString("Seat since", Bold, XBrushes.Black, new XRect(Left + 450, y, 65, 16), XStringFormats.TopRight);
    }
}
