using System.Globalization;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Localization;
using EducationPortal.Application.Exams.Common;
using EducationPortal.Application.Parents.Queries.GetMyChildResultPdf;
using EducationPortal.Application.StudentPortal.Queries.GetMyPublishedResults;
using EducationPortal.Infrastructure.Documents.Typesetting;
using SkiaSharp;

namespace EducationPortal.Infrastructure.Documents;

/// <summary>
/// Draws one published exam term as a report card PDF (see <see cref="ScriptPdfDocument"/>): the school's logo when it has one, the
/// school and campus, the child with their class and numbers, the term, each subject's marks, the total, grade, result and attendance,
/// and blank lines for the teacher's and principal's remarks. A report that runs over one page continues on the next, and each page
/// repeats the child's name, the term and the column headings. Names and subjects in Arabic or Urdu script are shaped and laid out
/// right to left.
/// The labels are in the request's language; in Arabic and Urdu the whole card is laid out right to left. The report holds a child's marks, so nothing it draws is logged here.
/// </summary>
public sealed class ReportCardPdfRenderer : IPublishedResultRenderer
{
    private const float LogoTop = 40;
    private const float LogoHeight = 60;
    private const float LogoWidth = 160;
    private const float LogoGap = 20;

    private static readonly string BlankLine = new('_', 45);

    public byte[] Render(PublishedResultPdfModel model)
    {
        var term = model.Term;
        var rightToLeft = CultureInfo.CurrentUICulture.TextInfo.IsRightToLeft;

        return ScriptPdfDocument.BuildA4(ReportCardMessages.Title, rightToLeft, writer =>
        {
            writer.OnEveryPage((page, number) => WriteHeader(page, model, number, rightToLeft));

            foreach (var subject in term.Subjects)
            {
                writer.WriteLine($"{subject.Subject}: {MarksOf(subject)}", 11);
                if (subject.Remarks is { } remarks)
                {
                    writer.WriteLine(remarks, 9);
                }
            }

            writer.WriteLine(string.Empty, 11);
            foreach (var line in SummaryOf(term))
            {
                writer.WriteLine(line, 11, bold: true);
            }

            // Written by hand on the printed card.
            writer.WriteLine(string.Empty, 22);
            writer.WriteLine(Text(ReportCardMessages.TeacherRemarks, BlankLine), 11);
            writer.WriteLine(string.Empty, 11);
            writer.WriteLine(Text(ReportCardMessages.PrincipalRemarks, BlankLine), 11);
        });
    }

    /// <summary>The marks of one subject: absent, exempt and pending in words, otherwise the marks, the grade and the result.</summary>
    private static string MarksOf(ExamResultSubjectDto subject)
    {
        if (subject.IsExempt)
        {
            return ReportCardMessages.Exempt;
        }

        if (subject.IsPending)
        {
            return ReportCardMessages.Pending;
        }

        var marks = Text(ReportCardMessages.MarksOf, Number(subject.Obtained), Number(subject.Maximum));
        var grade = subject.Grade is { } letter ? $", {Text(ReportCardMessages.GradeSuffix, letter)}" : string.Empty;
        var result = subject.IsAbsent ? ReportCardMessages.Absent : ResultOf(subject.Passed);
        return $"{marks}{grade}, {result}";
    }

    /// <summary>The lines under the subjects: the total, then the grade, the result and the attendance when they are known.</summary>
    private static IEnumerable<string> SummaryOf(MyTermResultDto term)
    {
        var percentage = term.Percentage is { } percent ? $" ({percent.ToString("0.0", CultureInfo.InvariantCulture)}%)" : string.Empty;
        yield return Text(ReportCardMessages.Total, Number(term.Total), Number(term.Maximum)) + percentage;

        if (term.Grade is { } grade)
        {
            yield return term.GradePoints is { } points
                ? Text(ReportCardMessages.GradeWithPoints, grade, Number(points))
                : Text(ReportCardMessages.Grade, grade);
        }

        if (term.Passed is { } passed)
        {
            yield return Text(ReportCardMessages.ResultLine, ResultOf(passed));
        }

        if (term.AttendancePercentage is { } attendance)
        {
            yield return Text(ReportCardMessages.Attendance, Number(attendance));
        }
    }

    private static string ResultOf(bool passed) => passed ? ReportCardMessages.Passed : ReportCardMessages.NotPassed;

    private static string Number(decimal value) => value.ToString("0.##", CultureInfo.InvariantCulture);

    /// <summary>Puts the values into a translated text. Numbers are already written, so the culture does not change them.</summary>
    private static string Text(string format, params object[] values) => string.Format(CultureInfo.InvariantCulture, format, values);

    /// <summary>The class, section, roll and admission numbers in one line, without the parts the student does not have.</summary>
    private static string PlaceOf(PublishedResultPdfModel model)
    {
        var level = ReportCardMessages.Level(model.Term.ClassLevel);
        string?[] parts =
        [
            model.Term.SectionName is { } section ? Text(ReportCardMessages.Section, level, section) : level,
            model.Term.RollNumber is { } roll ? Text(ReportCardMessages.RollNumber, roll) : null,
            model.AdmissionNumber is { } admission ? Text(ReportCardMessages.AdmissionNumber, admission) : null,
        ];
        return string.Join("   ", parts.Where(p => p is not null));
    }

    /// <summary>
    /// The heading of every page. The first page has the title and the logo; the pages after it say "continued". Every page repeats
    /// the child's name, the term and the column headings, so a page read on its own still says whose marks they are.
    /// </summary>
    private static void WriteHeader(ScriptPdfWriter writer, PublishedResultPdfModel model, int pageNumber, bool rightToLeft)
    {
        if (pageNumber == 1)
        {
            if (model.Logo is { } logo)
            {
                var left = rightToLeft ? writer.Width - writer.Margin - LogoWidth : writer.Margin;
                writer.DrawImage(logo.Content, new SKRect(left, LogoTop, left + LogoWidth, LogoTop + LogoHeight));
                writer.MoveTo(LogoTop + LogoHeight + LogoGap);
            }

            writer.WriteLine(ReportCardMessages.Title, 18, bold: true);
        }
        else
        {
            writer.WriteLine(ReportCardMessages.TitleContinued, 18, bold: true);
        }

        writer.WriteLine($"{model.SchoolName}, {model.Term.CampusName}", 11);
        writer.WriteLine(model.StudentName, 12, bold: true);
        writer.WriteLine(PlaceOf(model), 11);
        writer.WriteLine($"{model.Term.ExamTermName} ({model.Term.AcademicYear})", 11);
        writer.WriteLine(string.Empty, 11);
        writer.WriteLine(ReportCardMessages.SubjectMarks, 11, bold: true);
    }
}
