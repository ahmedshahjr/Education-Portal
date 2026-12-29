using System.Globalization;
using System.Text;
using EducationPortal.Application.AcademicCalendar.Common;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Localization;
using EducationPortal.Application.Common.Security;
using EducationPortal.Application.Exams.Common;
using EducationPortal.Application.Exams.Queries.GetExamResults;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.Exams.Queries.GetExamTermBroadsheet;

/// <summary>
/// The class broadsheet of a published exam term as CSV (EDP-37): one row per student with the roll and admission
/// numbers, one column per subject, then the total, the percentage, the grade, the attendance and the pass or fail result. Only approved marks are written. Needs the Exams module and the
/// Export right on the term's campus. The file starts with a byte order mark so spreadsheets read Arabic and Urdu names.
/// </summary>
[Authorize(Module = ModuleCode.Exams, Right = AccessRight.Export)]
public record GetExamTermBroadsheetQuery
{
    public Guid ExamTermId { get; init; }

    /// <summary>Only the students of this class, and of <see cref="SectionName"/>. All students when not given.</summary>
    public ClassLevel? ClassLevel { get; init; }

    public string? SectionName { get; init; }
}

public class GetExamTermBroadsheetQueryValidator : AbstractValidator<GetExamTermBroadsheetQuery>
{
    public GetExamTermBroadsheetQueryValidator()
    {
        RuleFor(q => q.ExamTermId).NotEmpty();
        RuleFor(q => q.ClassLevel).IsInEnum();
        RuleFor(q => q.SectionName).MaximumLength(Section.NameMaxLength);
    }
}

public class GetExamTermBroadsheetQueryHandler
{
    private readonly IApplicationDbContext _context;
    private readonly ICampusAccess _campusAccess;
    private readonly GetExamResultsQueryHandler _results;

    public GetExamTermBroadsheetQueryHandler(IApplicationDbContext context, ICampusAccess campusAccess, GetExamResultsQueryHandler results)
    {
        _context = context;
        _campusAccess = campusAccess;
        _results = results;
    }

    /// <summary>Returns the CSV bytes and their file name. The file holds marks of students, so it is not logged.</summary>
    public async Task<(byte[] Content, string FileName)> Handle(GetExamTermBroadsheetQuery request, CancellationToken cancellationToken)
    {
        var termId = await _context.ExamTerms.ResolveIdAsync(request.ExamTermId, cancellationToken);
        var term = await _context.ExamTerms.AsNoTracking().SingleAsync(t => t.Id == termId, cancellationToken);
        await _campusAccess.EnsureCampusAsync(term.CampusId, ModuleCode.Exams, AccessRight.Export, cancellationToken);

        if (!term.IsPublished)
        {
            throw CalendarRules.Invalid(nameof(request.ExamTermId), ValidationMessages.ExamTermNotPublished);
        }

        var all = await _results.Handle(new GetExamResultsQuery { ExamTermId = request.ExamTermId }, cancellationToken);
        var rows = new ClassSectionFilter(request.ClassLevel, request.SectionName).Apply(all);
        var subjects = rows.SelectMany(r => r.Subjects.Select(s => s.Subject)).Distinct().ToList();

        var csv = new StringBuilder();
        csv.Append(string.Join(',', new[] { "Roll number", "Admission number", "Student" }.Concat(subjects).Concat(["Total", "Maximum", "Percentage", "Grade", "Grade points", "Attendance %", "Result"]).Select(ExamCsv.Cell)));
        csv.Append("\r\n");
        foreach (var row in rows)
        {
            var marks = subjects.Select(name => MarkOf(row.Subjects.SingleOrDefault(s => s.Subject == name)));
            var cells = new List<string> { ExamCsv.Cell(row.RollNumber ?? string.Empty), ExamCsv.Cell(row.AdmissionNumber ?? string.Empty), ExamCsv.Cell(row.StudentName) };
            cells.AddRange(marks);
            cells.Add(row.Total.ToString("0.##", CultureInfo.InvariantCulture));
            cells.Add(row.Maximum.ToString("0.##", CultureInfo.InvariantCulture));
            cells.Add(NumberOf(row.Percentage));
            cells.Add(ExamCsv.Cell(row.Grade ?? string.Empty));
            cells.Add(NumberOf(row.GradePoints));
            cells.Add(NumberOf(row.AttendancePercentage));
            cells.Add(ResultOf(row));
            csv.Append(string.Join(',', cells));
            csv.Append("\r\n");
        }

        // The UTF-8 byte order mark lets spreadsheets read Arabic and Urdu names. GetBytes never writes it, so it is put in front.
        return ([.. Encoding.UTF8.GetPreamble(), .. Encoding.UTF8.GetBytes(csv.ToString())], $"broadsheet-{request.ExamTermId:N}.csv");
    }

    private static string MarkOf(ExamResultSubjectDto? subject) =>
        subject switch
        {
            null => string.Empty,
            { IsExempt: true } => "Exempt",
            { IsAbsent: true } => "Absent",
            { IsPending: true } => "Pending",
            _ => subject.Obtained.ToString("0.##", CultureInfo.InvariantCulture),
        };

    private static string NumberOf(decimal? value) => value?.ToString("0.##", CultureInfo.InvariantCulture) ?? string.Empty;

    /// <summary>Pending while a counted paper has no score, exempt when every paper is; otherwise passed when every counted paper is passed.</summary>
    private static string ResultOf(ExamResultRowDto row) =>
        row.Passed switch
        {
            true => "Passed",
            false => "Not passed",
            null => row.Subjects.Any(s => s.IsPending) ? "Pending" : "Exempt",
        };
}
