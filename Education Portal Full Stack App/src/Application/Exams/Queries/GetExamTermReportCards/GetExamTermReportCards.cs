using System.IO.Compression;
using System.Text.RegularExpressions;
using EducationPortal.Application.AcademicCalendar.Common;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Localization;
using EducationPortal.Application.Common.Security;
using EducationPortal.Application.Exams.Common;
using EducationPortal.Application.Exams.Queries.GetExamResults;
using EducationPortal.Application.StudentPortal.Common;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.Exams.Queries.GetExamTermReportCards;

/// <summary>
/// The report cards of a whole published exam term for staff, as one ZIP file with one PDF per student (EDP-37, the batch
/// download). Each PDF is the report card a single download gives: approved marks only. Needs the Exams module and the Export
/// right on the term's campus.
/// </summary>
[Authorize(Module = ModuleCode.Exams, Right = AccessRight.Export)]
public record GetExamTermReportCardsQuery
{
    public Guid ExamTermId { get; init; }

    /// <summary>Only the students of this class, and of <see cref="SectionName"/>. All students when not given.</summary>
    public ClassLevel? ClassLevel { get; init; }

    public string? SectionName { get; init; }
}

public class GetExamTermReportCardsQueryValidator : AbstractValidator<GetExamTermReportCardsQuery>
{
    public GetExamTermReportCardsQueryValidator()
    {
        RuleFor(q => q.ExamTermId).NotEmpty();
        RuleFor(q => q.ClassLevel).IsInEnum();
        RuleFor(q => q.SectionName).MaximumLength(Section.NameMaxLength);
    }
}

public class GetExamTermReportCardsQueryHandler
{
    private static readonly Regex UnsafeFileNameCharacters = new(@"[^\p{L}\p{N} _-]", RegexOptions.Compiled);

    private readonly IApplicationDbContext _context;
    private readonly ICampusAccess _campusAccess;
    private readonly IPublishedResultRenderer _renderer;
    private readonly GetExamResultsQueryHandler _results;

    public GetExamTermReportCardsQueryHandler(
        IApplicationDbContext context,
        ICampusAccess campusAccess,
        IPublishedResultRenderer renderer,
        GetExamResultsQueryHandler results)
    {
        _context = context;
        _campusAccess = campusAccess;
        _renderer = renderer;
        _results = results;
    }

    /// <summary>Returns the ZIP bytes and their file name. The PDFs hold students' marks, so nothing is logged.</summary>
    public async Task<(byte[] Content, string FileName)> Handle(GetExamTermReportCardsQuery request, CancellationToken cancellationToken)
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

        using var buffer = new MemoryStream();
        using (var archive = new ZipArchive(buffer, ZipArchiveMode.Create, leaveOpen: true))
        {
            foreach (var row in rows)
            {
                var studentId = await _context.UserDetails.ResolveIdAsync(row.StudentId, cancellationToken);
                var result = (await PublishedResultsReader.ReadAsync(_context, studentId, [term.CampusId], subject: null, examTermId: request.ExamTermId, cancellationToken))
                    .SingleOrDefault(t => t.ExamTermId == request.ExamTermId);
                if (result is null)
                {
                    continue;
                }

                var rendered = await PublishedResultPdf.RenderAsync(_context, _renderer, studentId, result, cancellationToken);
                var entry = archive.CreateEntry(EntryName(row), CompressionLevel.Fastest);
                await using var stream = entry.Open();
                await stream.WriteAsync(rendered.Content, cancellationToken);
            }
        }

        return (buffer.ToArray(), $"report-cards-{request.ExamTermId:N}.zip");
    }

    /// <summary>A file name per student: the name with characters a file system refuses removed, and the id's first eight characters so two students with one name stay apart.</summary>
    private static string EntryName(ExamResultRowDto row)
    {
        var name = UnsafeFileNameCharacters.Replace(row.StudentName, string.Empty).Trim();
        return $"{(name.Length == 0 ? "student" : name)}-{row.StudentId:N}.pdf";
    }
}
