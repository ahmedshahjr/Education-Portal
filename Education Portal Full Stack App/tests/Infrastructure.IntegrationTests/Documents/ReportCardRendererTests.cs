using System.Text;
using EducationPortal.Application.Branding.Queries.GetBrandingImage;
using EducationPortal.Application.Parents.Queries.GetMyChildResultPdf;
using EducationPortal.Application.StudentPortal.Queries.GetMyPublishedResults;
using EducationPortal.Infrastructure.Documents;
using EducationPortal.Infrastructure.Documents.Typesetting;
using SkiaSharp;
using Shouldly;

namespace EducationPortal.Infrastructure.IntegrationTests.Documents;

/// <summary>
/// The report card PDF with Arabic and Urdu text (EDP-10): the text is shaped and laid out right to left, the school's logo is drawn,
/// and the PDF embeds its fonts. These tests check the shaper, the bidirectional split and the written PDF.
/// </summary>
public class ReportCardRendererTests
{
    [Test]
    public void ShouldUseTheJoinedFormOfAnArabicLetter()
    {
        // Lam drawn before alef takes its joined form, not the isolated glyph it has on its own.
        var font = ScriptFont.For(rightToLeft: true, bold: false);
        var isolated = ShapedText.Shape("ل", font, 12, rightToLeft: true);
        var joined = ShapedText.Shape("لا", font, 12, rightToLeft: true);

        joined.GlyphIds.Count.ShouldBe(2);
        joined.GlyphIds.ShouldNotContain((ushort)0);
        joined.GlyphIds.ShouldNotContain(isolated.GlyphIds[0]);
    }

    [Test]
    public void ShouldFindAGlyphForEveryUrduLetter()
    {
        // The Urdu-only letters ٹ ڈ ڑ ں ے ھ ۓ must be in the font, or the glyph is the "missing" box (id 0).
        var shaped = ShapedText.Shape("ٹ ڈ ڑ ں ے ھ ۓ", ScriptFont.For(rightToLeft: true, bold: false), 12, rightToLeft: true);

        shaped.GlyphIds.ShouldNotContain((ushort)0);
    }

    [Test]
    public void ShouldKeepDigitsInOrderInsideAnArabicLine()
    {
        var runs = BidiRuns.VisualRuns("ریاضی: 45 of 50");

        BidiRuns.IsRightToLeft("ریاضی: 45 of 50").ShouldBeTrue();
        runs.Count.ShouldBe(2);
        runs[0].Text.ShouldBe("45 of 50");
        runs[0].RightToLeft.ShouldBeFalse();
        runs[1].Text.ShouldBe("ریاضی: ");
        runs[1].RightToLeft.ShouldBeTrue();
    }

    [Test]
    public void ShouldKeepALatinLineLeftToRight()
    {
        BidiRuns.IsRightToLeft("Science 2026").ShouldBeFalse();
        BidiRuns.VisualRuns("Science 2026").ShouldHaveSingleItem().RightToLeft.ShouldBeFalse();
    }

    [Test]
    public void ShouldWriteAPdfWithArabicAndUrduNamesAndEmbeddedFonts()
    {
        var bytes = new ReportCardPdfRenderer().Render(Model(name: "أحمد علي Ahmed", logo: null));

        var text = Encoding.ASCII.GetString(bytes);
        text.ShouldStartWith("%PDF-");
        text.ShouldContain("/CIDFontType2");
        text.ShouldContain("/Count 1");
        text.ShouldNotContain("/Subtype /Image");
    }

    [Test]
    public void ShouldDrawTheSchoolLogoWhenItHasOne()
    {
        var bytes = new ReportCardPdfRenderer().Render(Model(name: "محمد اقبال", logo: new BrandingImageDto("image/png", Logo())));

        Encoding.ASCII.GetString(bytes).ShouldContain("/Image");
    }

    [Test]
    public void ShouldStillWriteTheReportWhenTheLogoDoesNotDecode()
    {
        var bytes = new ReportCardPdfRenderer().Render(Model(name: "Ali", logo: new BrandingImageDto("image/png", [1, 2, 3])));

        Encoding.ASCII.GetString(bytes, 0, 5).ShouldBe("%PDF-");
    }

    private static PublishedResultPdfModel Model(string name, BrandingImageDto? logo) => new(
        name,
        new MyTermResultDto(
            Guid.NewGuid(),
            "Annual 2026",
            "2026-2027",
            [
                new MyResultSubjectDto("ریاضی", 45, 50, Passed: true),
                new MyResultSubjectDto("Science", 40, 50, Passed: true),
                new MyResultSubjectDto("اردو", 42, 50, Passed: true),
            ],
            127,
            150,
            84.7m,
            null),
        logo);

    private static byte[] Logo()
    {
        using var surface = SKSurface.Create(new SKImageInfo(64, 32));
        surface.Canvas.Clear(SKColors.Navy);
        using var image = surface.Snapshot();
        using var data = image.Encode(SKEncodedImageFormat.Png, 100);
        return data.ToArray();
    }
}
