using EducationPortal.Application.AcademicCalendar.Common;
using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Localization;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Application.StudentPortal.Common;
using EducationPortal.Domain.Enums;

namespace EducationPortal.Application.Exams.Queries.GetExamTermResultPdf;

/// <summary>
/// The report card PDF of one student in a published exam term, for staff (EDP-37). Only approved marks of the published term are
/// drawn, the same report card a parent or student downloads. Needs the Exams module and the Export right on the term's campus.
/// </summary>
[Authorize(Module = ModuleCode.Exams, Right = AccessRight.Export)]
public record GetExamTermResultPdfQuery
{
    public Guid ExamTermId { get; init; }

    public Guid StudentId { get; init; }
}

public class GetExamTermResultPdfQueryHandler
{
    private readonly IApplicationDbContext _context;
    private readonly ICampusAccess _campusAccess;
    private readonly IPublishedResultRenderer _renderer;

    public GetExamTermResultPdfQueryHandler(IApplicationDbContext context, ICampusAccess campusAccess, IPublishedResultRenderer renderer)
    {
        _context = context;
        _campusAccess = campusAccess;
        _renderer = renderer;
    }

    /// <summary>Returns the report card PDF and its file name. The PDF holds a student's marks, so it is not logged.</summary>
    public async Task<(byte[] Content, string FileName)> Handle(GetExamTermResultPdfQuery request, CancellationToken cancellationToken)
    {
        var termId = await _context.ExamTerms.ResolveIdAsync(request.ExamTermId, cancellationToken);
        var term = await _context.ExamTerms.AsNoTracking().SingleAsync(t => t.Id == termId, cancellationToken);
        await _campusAccess.EnsureCampusAsync(term.CampusId, ModuleCode.Exams, AccessRight.Export, cancellationToken);

        if (!term.IsPublished)
        {
            throw CalendarRules.Invalid(nameof(request.ExamTermId), ValidationMessages.ExamTermNotPublished);
        }

        var studentId = await _context.UserDetails.ResolveIdAsync(request.StudentId, cancellationToken);
        var result = (await PublishedResultsReader.ReadAsync(_context, studentId, [term.CampusId], subject: null, examTermId: request.ExamTermId, cancellationToken))
            .SingleOrDefault(t => t.ExamTermId == request.ExamTermId)
            ?? throw new NotFoundException(request.StudentId.ToString(), "ExamResult");

        return await PublishedResultPdf.RenderAsync(_context, _renderer, studentId, result, cancellationToken);
    }
}
