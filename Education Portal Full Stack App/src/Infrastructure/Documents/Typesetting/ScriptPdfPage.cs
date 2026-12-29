using SkiaSharp;

namespace EducationPortal.Infrastructure.Documents.Typesetting;

/// <summary>
/// Draws text and images on one page of a PDF, so every PDF that carries Arabic or Urdu text lays it out the same way. Each line
/// is split into bidirectional runs (<see cref="BidiRuns"/>), each run is shaped with HarfBuzz (<see cref="ShapedText"/>), and the
/// line is aligned by its direction (the document's when it has one): a right-to-left line starts at the right margin, a left-to-right line at the left margin.
/// The text is drawn as glyphs, so it looks right in the PDF but is not searchable as text.
/// </summary>
internal sealed class ScriptPdfPage
{
    /// <summary>The distance between two baselines, as a multiple of the font size.</summary>
    internal const float LineSpacing = 1.5f;

    private static readonly SKColor Ink = new(0x1F, 0x1F, 0x1F);

    private readonly SKCanvas _canvas;
    private readonly bool? _rightToLeft;

    internal ScriptPdfPage(SKCanvas canvas, float width, float height, float margin, bool? rightToLeft = null)
    {
        _rightToLeft = rightToLeft;
        _canvas = canvas;
        Width = width;
        Height = height;
        Margin = margin;
    }

    /// <summary>The page width, in points.</summary>
    public float Width { get; }

    /// <summary>The page height, in points.</summary>
    public float Height { get; }

    /// <summary>The margin on every side, in points.</summary>
    public float Margin { get; }

    /// <summary>
    /// Draws one line of text with its top edge at <paramref name="top"/> and returns the top edge of the next line.
    /// Text with no characters only moves the position down.
    /// </summary>
    public float WriteLine(string text, float top, float size, bool bold = false)
    {
        var lineHeight = size * LineSpacing;
        if (text.Length == 0)
        {
            return top + lineHeight;
        }

        var rightToLeft = _rightToLeft ?? BidiRuns.IsRightToLeft(text);
        DrawCell(new ScriptCell(text, Margin, Width - (2 * Margin), rightToLeft), top, size, bold);

        return top + lineHeight;
    }

    /// <summary>Draws several texts side by side on one line, each inside its own cell, and returns the top edge of the next line.</summary>
    public float WriteCells(IReadOnlyList<ScriptCell> cells, float top, float size, bool bold = false)
    {
        foreach (var cell in cells)
        {
            if (cell.Text.Length > 0)
            {
                DrawCell(cell, top, size, bold);
            }
        }

        return top + (size * LineSpacing);
    }

    /// <summary>A text too wide for its cell is drawn smaller, so it never runs into the next one.</summary>
    private void DrawCell(ScriptCell cell, float top, float size, bool bold)
    {
        var runs = Shape(cell.Text, size, bold);
        var width = runs.Sum(run => run.Shaped.Width);
        var drawnSize = size;
        if (width > cell.Width)
        {
            drawnSize = size * cell.Width / width;
            runs = Shape(cell.Text, drawnSize, bold);
            width = runs.Sum(run => run.Shaped.Width);
        }

        var x = cell.AlignRight ? cell.Left + cell.Width - width : cell.Left;

        using var paint = new SKPaint { Color = Ink, IsAntialias = true };
        foreach (var (run, rightToLeft) in runs)
        {
            using var font = new SKFont(ScriptFont.For(rightToLeft, bold).Typeface, drawnSize);
            run.Draw(_canvas, new SKPoint(x, top + size), font, paint);
            x += run.Width;
        }
    }

    private List<(ShapedText Shaped, bool RightToLeft)> Shape(string text, float size, bool bold) =>
        BidiRuns.VisualRuns(text, _rightToLeft ?? BidiRuns.IsRightToLeft(text))
            .Select(run => (Shaped: ShapedText.Shape(run.Text, ScriptFont.For(run.RightToLeft, bold), size, run.RightToLeft), run.RightToLeft))
            .ToList();

    /// <summary>Draws a PNG, JPEG, WebP or ICO image inside <paramref name="box"/>, keeping its proportions. Bytes that do not decode draw nothing.</summary>
    public void DrawImage(byte[] content, SKRect box)
    {
        // SKCodec.Create returns null for bytes that are not a supported image, so a bad logo draws nothing instead of failing the report.
        using var data = SKData.CreateCopy(content);
        using var codec = SKCodec.Create(data);
        if (codec is null)
        {
            return;
        }

        using var bitmap = SKBitmap.Decode(codec);
        if (bitmap is null || bitmap.Width == 0 || bitmap.Height == 0)
        {
            return;
        }

        var scale = Math.Min(box.Width / bitmap.Width, box.Height / bitmap.Height);
        var width = bitmap.Width * scale;
        var height = bitmap.Height * scale;
        var destination = new SKRect(box.Left, box.Top, box.Left + width, box.Top + height);

        using var paint = new SKPaint { IsAntialias = true };
        _canvas.DrawBitmap(bitmap, destination, new SKSamplingOptions(SKFilterMode.Linear, SKMipmapMode.None), paint);
    }
}
