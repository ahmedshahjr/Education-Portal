using System.Globalization;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Parents.Queries.GetMyChildResultPdf;

namespace EducationPortal.Infrastructure.Documents;

/// <summary>
/// Draws one published exam term as a one-page report card PDF (see <see cref="SimplePdfDocument"/>): the child's name, the term,
/// each subject's marks and the total. The text is WinAnsi: names in Arabic or Urdu script are not shown correctly yet. The report
/// holds a child's marks, so nothing it draws is logged here.
/// </summary>
public sealed class PdfSharpPublishedResultRenderer : IPublishedResultRenderer
{
    public byte[] Render(PublishedResultPdfModel model)
    {
        var term = model.Term;
        var lines = new List<(string Text, bool Bold, int Size)>
        {
            ("Report card", true, 18),
            (model.StudentName, true, 12),
            ($"{term.ExamTermName} ({term.AcademicYear})", false, 11),
            ("", false, 11),
            ("Subject marks", true, 11),
        };
        foreach (var subject in term.Subjects)
        {
            lines.Add(($"{subject.Subject}: {subject.Obtained.ToString("0.##", CultureInfo.InvariantCulture)} of {subject.Maximum.ToString("0.##", CultureInfo.InvariantCulture)}", false, 11));
        }

        lines.Add(("", false, 11));
        lines.Add((
            $"Total: {term.Total.ToString("0.##", CultureInfo.InvariantCulture)} of {term.Maximum.ToString("0.##", CultureInfo.InvariantCulture)} ({term.Percentage.ToString("0.0", CultureInfo.InvariantCulture)}%)",
            true,
            11));

        return SimplePdfDocument.Build(lines, "Report card");
    }
}
