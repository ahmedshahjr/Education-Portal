using System.Globalization;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Parents.Queries.GetMyChildResultPdf;
using EducationPortal.Infrastructure.Documents.Typesetting;
using SkiaSharp;

namespace EducationPortal.Infrastructure.Documents;

/// <summary>
/// Draws one published exam term as a one-page report card PDF (see <see cref="ScriptPdfDocument"/>): the school's logo when it has
/// one, the child's name, the term, each subject's marks and the total. Names and subjects in Arabic or Urdu script are shaped and
/// laid out right to left. The report holds a child's marks, so nothing it draws is logged here.
/// </summary>
public sealed class ReportCardPdfRenderer : IPublishedResultRenderer
{
    private const float LogoTop = 40;
    private const float LogoHeight = 60;
    private const float LogoWidth = 160;

    public byte[] Render(PublishedResultPdfModel model)
    {
        var term = model.Term;

        return ScriptPdfDocument.BuildA4("Report card", page =>
        {
            var top = ScriptPdfDocument.DefaultMargin;
            if (model.Logo is { } logo)
            {
                var box = new SKRect(page.Margin, LogoTop, page.Margin + LogoWidth, LogoTop + LogoHeight);
                page.DrawImage(logo.Content, box);
                top = LogoTop + LogoHeight + 20;
            }

            top = page.WriteLine("Report card", top, 18, bold: true);
            top = page.WriteLine(model.StudentName, top, 12, bold: true);
            top = page.WriteLine($"{term.ExamTermName} ({term.AcademicYear})", top, 11);
            top = page.WriteLine(string.Empty, top, 11);
            top = page.WriteLine("Subject marks", top, 11, bold: true);
            foreach (var subject in term.Subjects)
            {
                top = page.WriteLine(
                    $"{subject.Subject}: {subject.Obtained.ToString("0.##", CultureInfo.InvariantCulture)} of {subject.Maximum.ToString("0.##", CultureInfo.InvariantCulture)}",
                    top,
                    11);
            }

            top = page.WriteLine(string.Empty, top, 11);
            page.WriteLine(
                $"Total: {term.Total.ToString("0.##", CultureInfo.InvariantCulture)} of {term.Maximum.ToString("0.##", CultureInfo.InvariantCulture)} ({term.Percentage.ToString("0.0", CultureInfo.InvariantCulture)}%)",
                top,
                11,
                bold: true);
        });
    }
}
