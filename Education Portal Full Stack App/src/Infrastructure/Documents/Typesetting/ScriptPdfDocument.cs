using SkiaSharp;

namespace EducationPortal.Infrastructure.Documents.Typesetting;

/// <summary>
/// Writes a one-page PDF with SkiaSharp (MIT licence) and returns its bytes. Shared by the PDFs that carry Arabic or Urdu text;
/// the other PDFs of the solution keep their own writers until they are moved here.
/// </summary>
public static class ScriptPdfDocument
{
    /// <summary>A4 page size in points.</summary>
    public const float A4Width = 595;

    /// <summary>A4 page height in points.</summary>
    public const float A4Height = 842;

    /// <summary>The default margin on every side, in points.</summary>
    public const float DefaultMargin = 50;

    /// <summary>Lays out one A4 page with <paramref name="draw"/> and returns the PDF bytes.</summary>
    public static byte[] BuildA4(string title, Action<ScriptPdfPage> draw) =>
        Build(A4Width, A4Height, DefaultMargin, title, draw);

    /// <summary>Lays out one page of the given size with <paramref name="draw"/> and returns the PDF bytes.</summary>
    public static byte[] Build(float width, float height, float margin, string title, Action<ScriptPdfPage> draw)
    {
        using var stream = new SKDynamicMemoryWStream();
        var metadata = new SKDocumentPdfMetadata
        {
            Title = title,
            Creator = "EducationPortal",
            Producer = "EducationPortal",
        };

        using (var document = SKDocument.CreatePdf(stream, metadata))
        {
            // The canvas belongs to the document, so it is not disposed here.
            draw(new ScriptPdfPage(document.BeginPage(width, height), width, height, margin));

            document.EndPage();
            document.Close();
        }

        using var data = stream.CopyToData();
        return data.ToArray();
    }
}
