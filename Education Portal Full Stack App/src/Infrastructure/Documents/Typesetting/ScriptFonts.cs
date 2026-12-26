using System.Reflection;
using System.Runtime.InteropServices;
using HarfBuzzSharp;
using SkiaSharp;

namespace EducationPortal.Infrastructure.Documents.Typesetting;

/// <summary>
/// One embedded font file, held as a HarfBuzz face (which shapes the text) and a Skia typeface (which draws the glyphs). The fonts are
/// static Regular and Bold instances of Noto Naskh Arabic (Arabic and Urdu letters) and Noto Sans (Latin letters and digits), under
/// the SIL Open Font License 1.1 (see the OFL.txt files beside them). They are static, not variable, because Skia embeds variable
/// fonts in PDFs as Type 3 glyph procedures, which some PDF viewers draw incompletely.
/// </summary>
public sealed class ScriptFont
{
    private readonly Blob _blob;
    private readonly Face _face;

    private ScriptFont(string fileName)
    {
        var resourceName = $"EducationPortal.Infrastructure.Documents.Fonts.{fileName}";
        using var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(resourceName)
            ?? throw new InvalidOperationException($"The embedded font {resourceName} is missing.");
        using var memory = new MemoryStream();
        stream.CopyTo(memory);
        var data = memory.ToArray();

        // HarfBuzz reads the font bytes for as long as the face lives, so they are copied to unmanaged memory that is freed with the blob.
        var pointer = Marshal.AllocHGlobal(data.Length);
        Marshal.Copy(data, 0, pointer, data.Length);
        _blob = new Blob(pointer, data.Length, MemoryMode.ReadOnly, () => Marshal.FreeHGlobal(pointer));
        _face = new Face(_blob, 0);
        Typeface = SKTypeface.FromData(SKData.CreateCopy(data))
            ?? throw new InvalidOperationException($"The embedded font {resourceName} could not be loaded.");
        UnitsPerEm = _face.UnitsPerEm;
    }

    /// <summary>The Skia typeface that draws the glyphs.</summary>
    public SKTypeface Typeface { get; }

    /// <summary>Font units per em, used to turn shaping advances into points.</summary>
    public int UnitsPerEm { get; }

    private static readonly ScriptFont ArabicRegular = new("NotoNaskhArabic-Regular.ttf");
    private static readonly ScriptFont ArabicBold = new("NotoNaskhArabic-Bold.ttf");
    private static readonly ScriptFont LatinRegular = new("NotoSans-Regular.ttf");
    private static readonly ScriptFont LatinBold = new("NotoSans-Bold.ttf");

    /// <summary>The font for a run: Arabic script when <paramref name="rightToLeft"/>, Latin otherwise.</summary>
    public static ScriptFont For(bool rightToLeft, bool bold) => (rightToLeft, bold) switch
    {
        (true, false) => ArabicRegular,
        (true, true) => ArabicBold,
        (false, false) => LatinRegular,
        _ => LatinBold,
    };

    /// <summary>Creates a HarfBuzz font for shaping. Dispose it after use.</summary>
    internal HarfBuzzSharp.Font CreateShapingFont()
    {
        var font = new HarfBuzzSharp.Font(_face);
        font.SetScale(UnitsPerEm, UnitsPerEm);
        return font;
    }
}
