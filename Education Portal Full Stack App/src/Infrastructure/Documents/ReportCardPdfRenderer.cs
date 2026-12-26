using System.Globalization;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Parents.Queries.GetMyChildResultPdf;
using EducationPortal.Infrastructure.Documents.Typesetting;
using SkiaSharp;

namespace EducationPortal.Infrastructure.Documents;

/// <summary>
/// Draws one published exam term as a report card PDF (see <see cref="ScriptPdfDocument"/>): the school's logo when it has one, the
/// child's name, the term, each subject's marks and the total. A report that runs over one page continues on the next, and each page
/// repeats the child's name, the term and the column headings. Names and subjects in Arabic or Urdu script are shaped and laid out
/// right to left. The report holds a child's marks, so nothing it draws is logged here.
/// </summary>
public sealed class ReportCardPdfRenderer : IPublishedResultRenderer
{
    private const float LogoTop = 40;
    private const float LogoHeight = 60;
    private const float LogoWidth = 160;
    private const float LogoGap = 20;

    public byte[] Render(PublishedResultPdfModel model)
    {
        var term = model.Term;

        return ScriptPdfDocument.BuildA4("Report card", writer =>
        {
            writer.OnEveryPage((page, number) => WriteHeader(page, model, number));

            foreach (var subject in term.Subjects)
            {
                writer.WriteLine(
                    $"{subject.Subject}: {subject.Obtained.ToString("0.##", CultureInfo.InvariantCulture)} of {subject.Maximum.ToString("0.##", CultureInfo.InvariantCulture)}",
                    11);
            }

            writer.WriteLine(string.Empty, 11);
            writer.WriteLine(
                $"Total: {term.Total.ToString("0.##", CultureInfo.InvariantCulture)} of {term.Maximum.ToString("0.##", CultureInfo.InvariantCulture)} ({term.Percentage.ToString("0.0", CultureInfo.InvariantCulture)}%)",
                11,
                bold: true);
        });
    }

    /// <summary>
    /// The heading of every page. The first page has the title and the logo; the pages after it say "continued". Every page repeats
    /// the child's name, the term and the column headings, so a page read on its own still says whose marks they are.
    /// </summary>
    private static void WriteHeader(ScriptPdfWriter writer, PublishedResultPdfModel model, int pageNumber)
    {
        if (pageNumber == 1)
        {
            if (model.Logo is { } logo)
            {
                writer.DrawImage(logo.Content, new SKRect(writer.Margin, LogoTop, writer.Margin + LogoWidth, LogoTop + LogoHeight));
                writer.MoveTo(LogoTop + LogoHeight + LogoGap);
            }

            writer.WriteLine("Report card", 18, bold: true);
        }
        else
        {
            writer.WriteLine("Report card (continued)", 18, bold: true);
        }

        writer.WriteLine(model.StudentName, 12, bold: true);
        writer.WriteLine($"{model.Term.ExamTermName} ({model.Term.AcademicYear})", 11);
        writer.WriteLine(string.Empty, 11);
        writer.WriteLine("Subject marks", 11, bold: true);
    }
}
