using SkiaSharp;

namespace EducationPortal.Infrastructure.Documents.Typesetting;

/// <summary>
/// Writes a PDF with SkiaSharp (MIT licence) and returns its bytes. The text flows from page to page (<see cref="ScriptPdfWriter"/>).
/// Shared by the PDFs that carry Arabic or Urdu text; the other PDFs of the solution keep their own writers until they are moved here.
/// </summary>
public static class ScriptPdfDocument
{
    /// <summary>A4 page width in points.</summary>
    public const float A4Width = 595;

    /// <summary>A4 page height in points.</summary>
    public const float A4Height = 842;

    /// <summary>The default margin on every side, in points.</summary>
    public const float DefaultMargin = 50;

    /// <summary>Writes an A4 PDF with <paramref name="write"/> and returns its bytes.</summary>
    public static byte[] BuildA4(string title, Action<ScriptPdfWriter> write) =>
        Build(A4Width, A4Height, DefaultMargin, title, write);

    /// <summary>Writes an A4 PDF whose every line reads in one direction, whatever script it starts with, and returns its bytes.</summary>
    public static byte[] BuildA4(string title, bool rightToLeft, Action<ScriptPdfWriter> write) =>
        Build(A4Width, A4Height, DefaultMargin, title, write, rightToLeft);

    /// <summary>Writes a PDF of the given page size with <paramref name="write"/> and returns its bytes.</summary>
    public static byte[] Build(float width, float height, float margin, string title, Action<ScriptPdfWriter> write, bool? rightToLeft = null)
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
            var writer = new ScriptPdfWriter(document, width, height, margin, rightToLeft);
            write(writer);
            writer.Finish();
            document.Close();
        }

        using var data = stream.CopyToData();
        return data.ToArray();
    }
}
