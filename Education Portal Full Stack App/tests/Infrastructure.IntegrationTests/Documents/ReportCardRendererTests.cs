using System.Globalization;
using System.Text;
using EducationPortal.Application.Branding.Queries.GetBrandingImage;
using EducationPortal.Application.Common.Localization;
using EducationPortal.Application.Exams.Common;
using EducationPortal.Application.Parents.Queries.GetMyChildResultPdf;
using EducationPortal.Application.StudentPortal.Queries.GetMyPublishedResults;
using EducationPortal.Domain.Enums;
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

    [Test]
    public void ShouldKeepAShortReportOnOnePage()
    {
        var bytes = new ReportCardPdfRenderer().Render(Model(name: "Ali", logo: null));

        Encoding.ASCII.GetString(bytes).ShouldContain("/Count 1");
    }

    [Test]
    public void ShouldContinueAReportOnTheNextPageInsteadOfCuttingIt()
    {
        // 60 subject lines do not fit on one A4 page under the heading, so the report must run onto a second page.
        var bytes = new ReportCardPdfRenderer().Render(Model(name: "محمد اقبال", logo: null, subjectCount: 60));

        Encoding.ASCII.GetString(bytes).ShouldContain("/Count 2");
    }

    [Test]
    public void ShouldContinueAVeryLongReportOnAsManyPagesAsItNeeds()
    {
        var bytes = new ReportCardPdfRenderer().Render(Model(name: "Ali", logo: null, subjectCount: 120));

        Encoding.ASCII.GetString(bytes).ShouldContain("/Count 4");
    }

    [TestCase("en-US", "Report card", "Class 5", false)]
    [TestCase("ar-SA", "بطاقة التقرير", "الصف 5", true)]
    [TestCase("ur-PK", "رپورٹ کارڈ", "کلاس 5", true)]
    public void ShouldPrintTheLabelsInTheRequestsLanguage(string culture, string title, string level, bool rightToLeft)
    {
        using var scope = new UiCulture(culture);

        ReportCardMessages.Title.ShouldBe(title);
        ReportCardMessages.Level(ClassLevel.Class5).ShouldBe(level);
        CultureInfo.CurrentUICulture.TextInfo.IsRightToLeft.ShouldBe(rightToLeft);
        Encoding.ASCII.GetString(new ReportCardPdfRenderer().Render(Model(name: "Ali", logo: null)), 0, 5).ShouldBe("%PDF-");
    }

    [TestCase("en-US")]
    [TestCase("ar-SA")]
    [TestCase("ur-PK")]
    public void ShouldHaveANameForEveryClassLevelInEveryLanguage(string culture)
    {
        using var scope = new UiCulture(culture);

        foreach (var level in Enum.GetValues<ClassLevel>())
        {
            ReportCardMessages.Level(level).ShouldNotBeNullOrWhiteSpace();
        }
    }

    [Test]
    public void ShouldPlaceAnEnglishSubjectFromTheRightOnAnArabicCard()
    {
        // The line starts with a Latin name, but the card is Arabic, so the marks are read after it, towards the left.
        var runs = BidiRuns.VisualRuns("Science: 40 من 50", lineIsRightToLeft: true);

        runs[^1].Text.ShouldStartWith("Science");
    }

    private sealed class UiCulture : IDisposable
    {
        private readonly CultureInfo _previous = CultureInfo.CurrentUICulture;

        public UiCulture(string name) => CultureInfo.CurrentUICulture = new CultureInfo(name);

        public void Dispose() => CultureInfo.CurrentUICulture = _previous;
    }

    private static PublishedResultPdfModel Model(string name, BrandingImageDto? logo, int subjectCount = 3)
    {
        string[] names = ["ریاضی", "Science", "اردو"];
        var subjects = Enumerable.Range(0, subjectCount)
            .Select(index => new ExamResultSubjectDto(subjectCount == 3 ? names[index] : $"Subject {index + 1}", 40, 50, true, false, false, false, null, "A"))
            .ToList();

        return new(
            "Test School",
            name,
            "ADM-0001",
            new MyTermResultDto(
                Guid.NewGuid(),
                "Annual 2026",
                "2026-2027",
                "Main campus",
                ClassLevel.Class5,
                "Blue",
                "7",
                subjects,
                40m * subjectCount,
                50m * subjectCount,
                80m,
                true,
                "A",
                4m,
                95.5m,
                null),
            logo);
    }

    private static byte[] Logo()
    {
        using var surface = SKSurface.Create(new SKImageInfo(64, 32));
        surface.Canvas.Clear(SKColors.Navy);
        using var image = surface.Snapshot();
        using var data = image.Encode(SKEncodedImageFormat.Png, 100);
        return data.ToArray();
    }
}
