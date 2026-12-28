using HarfBuzzSharp;
using SkiaSharp;
using Buffer = HarfBuzzSharp.Buffer;

namespace EducationPortal.Infrastructure.Documents.Typesetting;

/// <summary>
/// Shapes one run of text with HarfBuzz, so Arabic and Urdu letters join and take their contextual forms and ligatures, then
/// returns the glyphs in the order they are drawn from left to right, as a Skia text blob.
/// Positions are in points at the requested size.
/// </summary>
public sealed class ShapedText
{
    private readonly string _text;
    private readonly ushort[] _glyphs;
    private readonly SKPoint[] _positions;
    private readonly int[] _clusters;

    private ShapedText(string text, ushort[] glyphs, SKPoint[] positions, int[] clusters, float width)
    {
        _text = text;
        _glyphs = glyphs;
        _positions = positions;
        _clusters = clusters;
        Width = width;
    }

    /// <summary>The total advance of the run, in points.</summary>
    public float Width { get; }

    /// <summary>The glyph ids of the font, in drawing order. A zero id is the font's "missing glyph" box.</summary>
    public IReadOnlyList<ushort> GlyphIds => _glyphs;

    /// <summary>Draws the run with its baseline at <paramref name="origin"/>.</summary>
    public void Draw(SKCanvas canvas, SKPoint origin, SKFont font, SKPaint paint)
    {
        if (_glyphs.Length == 0)
        {
            return;
        }

        // The run keeps its text and the glyph-to-character clusters, so the PDF can map each glyph back to a character
        // (copy, search, accessibility tools). Skia's clusters are byte offsets into the UTF-8 text.
        var utf8 = System.Text.Encoding.UTF8.GetBytes(_text);
        var builder = new SKTextBlobBuilder();
        var run = builder.AllocateRawPositionedTextRun(font, _glyphs.Length, utf8.Length, null);
        for (var index = 0; index < _glyphs.Length; index++)
        {
            run.Glyphs[index] = _glyphs[index];
            run.Positions[index] = _positions[index];
            run.Clusters[index] = (uint)System.Text.Encoding.UTF8.GetByteCount(_text.AsSpan(0, Math.Min(_clusters[index], _text.Length)));
        }
        utf8.CopyTo(run.Text);

        using var blob = builder.Build();
        canvas.DrawText(blob, origin.X, origin.Y, paint);
    }

    /// <summary>Shapes <paramref name="text"/> in <paramref name="font"/> at <paramref name="size"/> points.</summary>
    /// <param name="rightToLeft">True for Arabic and Urdu runs, which are shaped and placed from right to left.</param>
    public static ShapedText Shape(string text, ScriptFont font, float size, bool rightToLeft)
    {
        if (text.Length == 0)
        {
            return new ShapedText(string.Empty, [], [], [], 0);
        }

        using var hbFont = font.CreateShapingFont();
        using var buffer = new Buffer();
        buffer.AddUtf16(text);
        buffer.Direction = rightToLeft ? Direction.RightToLeft : Direction.LeftToRight;
        buffer.Script = rightToLeft ? Script.Arabic : Script.Latin;
        buffer.Language = new Language(rightToLeft ? "ur" : "en");
        hbFont.Shape(buffer);

        var infos = buffer.GetGlyphInfoSpan();
        var glyphPositions = buffer.GetGlyphPositionSpan();
        var scale = size / font.UnitsPerEm;

        var glyphs = new ushort[infos.Length];
        var positions = new SKPoint[infos.Length];
        var clusters = new int[infos.Length];
        var x = 0f;
        for (var index = 0; index < infos.Length; index++)
        {
            glyphs[index] = (ushort)infos[index].Codepoint;
            clusters[index] = (int)infos[index].Cluster;
            positions[index] = new SKPoint(x + glyphPositions[index].XOffset * scale, -glyphPositions[index].YOffset * scale);
            x += glyphPositions[index].XAdvance * scale;
        }

        return new ShapedText(text, glyphs, positions, clusters, x);
    }
}
