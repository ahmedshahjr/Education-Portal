using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Domain.Enums;
using EducationPortal.Application.Exams.Common;

namespace EducationPortal.Application.Exams.Queries.GetMarkSheets;

/// <summary>The subject papers of one exam term with the state of each mark sheet (EDP-36). Needs the Exams module and the View right on its campus.</summary>
[Authorize(Module = ModuleCode.Exams, Right = AccessRight.View)]
public record GetMarkSheetsQuery
{
    public Guid ExamTermId { get; init; }
}

public class GetMarkSheetsQueryHandler
{
    private readonly IApplicationDbContext _context;
    private readonly ICampusAccess _campusAccess;

    public GetMarkSheetsQueryHandler(IApplicationDbContext context, ICampusAccess campusAccess)
    {
        _context = context;
        _campusAccess = campusAccess;
    }

    public async Task<IReadOnlyList<MarkSheetSummaryDto>> Handle(GetMarkSheetsQuery request, CancellationToken cancellationToken)
    {
        var termId = await _context.ExamTerms.ResolveIdAsync(request.ExamTermId, cancellationToken);
        var term = await _context.ExamTerms.AsNoTracking().SingleAsync(t => t.Id == termId, cancellationToken);
        await _campusAccess.EnsureCampusAsync(term.CampusId, ModuleCode.Exams, AccessRight.View, cancellationToken);

        return await (
            from paper in _context.ExamPapers.AsNoTracking()
            join course in _context.Courses.AsNoTracking() on paper.CourseId equals course.Id
            join assessment in _context.Assessments.AsNoTracking() on paper.AssessmentId equals assessment.Id
            join sheet in _context.MarkSheets.AsNoTracking() on paper.Id equals sheet.ExamPaperId
            where paper.ExamTermId == termId
            orderby course.Name
            select new MarkSheetSummaryDto(
                paper.PublicId,
                assessment.PublicId,
                term.PublicId,
                course.Name,
                paper.PaperDate,
                assessment.MaximumScore,
                paper.PassingMarks,
                sheet.Status,
                sheet.ReturnRemarks))
            .ToListAsync(cancellationToken);
    }
}
