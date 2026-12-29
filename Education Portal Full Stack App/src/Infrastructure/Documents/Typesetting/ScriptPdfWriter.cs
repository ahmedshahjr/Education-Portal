using SkiaSharp;

namespace EducationPortal.Infrastructure.Documents.Typesetting;

/// <summary>
/// Writes lines of text one after another down the pages of one PDF. When the next line would not fit above the bottom margin, a new
/// page starts, and the header callback set with <see cref="OnEveryPage"/> is run first, so a report that runs over one page
/// repeats its heading (the student's name and the column headings) on each page. Nothing is cut at the bottom of a page.
/// </summary>
public sealed class ScriptPdfWriter
{
    private readonly SKDocument _document;
    private readonly bool? _rightToLeft;
    private Action<ScriptPdfWriter, int>? _header;
    private SKCanvas? _canvas;
    private ScriptPdfPage? _page;
    private float _top;
    private int _pageNumber;

    internal ScriptPdfWriter(SKDocument document, float width, float height, float margin, bool? rightToLeft = null)
    {
        _rightToLeft = rightToLeft;
        _document = document;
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
    /// Sets the header written at the top of every page, with the page number (1 for the first page). It runs as each page starts,
    /// so it is also the place for anything that belongs only on the first page, such as a logo, when the number is 1.
    /// </summary>
    public void OnEveryPage(Action<ScriptPdfWriter, int> header) => _header = header;

    /// <summary>Writes one line of text below the lines already written, starting a new page when it does not fit.</summary>
    public void WriteLine(string text, float size, bool bold = false)
    {
        if (_page is null || _top + LineHeight(size) > Height - Margin)
        {
            BeginPage();
        }

        _top = _page!.WriteLine(text, _top, size, bold);
    }

    /// <summary>Writes one row of cells below the lines already written, starting a new page when it does not fit.</summary>
    internal void WriteCells(IReadOnlyList<ScriptCell> cells, float size, bool bold = false)
    {
        if (_page is null || _top + LineHeight(size) > Height - Margin)
        {
            BeginPage();
        }

        _top = _page!.WriteCells(cells, _top, size, bold);
    }

    /// <summary>Ends the page being written, so the next line starts a new one.</summary>
    public void NewPage() => BeginPage();

    /// <summary>Moves the next line down to <paramref name="top"/> on the current page, for example below a logo.</summary>
    public void MoveTo(float top)
    {
        EnsurePage();
        _top = top;
    }

    /// <summary>Draws an image on the current page, inside <paramref name="box"/>.</summary>
    public void DrawImage(byte[] content, SKRect box)
    {
        EnsurePage();
        _page!.DrawImage(content, box);
    }

    /// <summary>Ends the last page. A document with no lines still gets one (empty) page.</summary>
    internal void Finish()
    {
        EnsurePage();
        _document.EndPage();
    }

    private void EnsurePage()
    {
        if (_page is null)
        {
            BeginPage();
        }
    }

    private void BeginPage()
    {
        if (_canvas is not null)
        {
            _document.EndPage();
        }

        _pageNumber++;
        _canvas = _document.BeginPage(Width, Height);
        _page = new ScriptPdfPage(_canvas, Width, Height, Margin, _rightToLeft);
        _top = Margin;
        _header?.Invoke(this, _pageNumber);
    }

    private static float LineHeight(float size) => size * ScriptPdfPage.LineSpacing;
}
