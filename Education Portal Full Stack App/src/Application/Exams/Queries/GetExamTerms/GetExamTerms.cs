using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Domain.Enums;
using EducationPortal.Application.Exams.Common;

namespace EducationPortal.Application.Exams.Queries.GetExamTerms;

/// <summary>The exam terms the user can see, newest academic year first, with how many mark sheets are approved (EDP-36). Needs the Exams module and the View right.</summary>
[Authorize(Module = ModuleCode.Exams, Right = AccessRight.View)]
public record GetExamTermsQuery;

public class GetExamTermsQueryHandler
{
    private readonly IApplicationDbContext _context;
    private readonly ICampusAccess _campusAccess;

    public GetExamTermsQueryHandler(IApplicationDbContext context, ICampusAccess campusAccess)
    {
        _context = context;
        _campusAccess = campusAccess;
    }

    public async Task<IReadOnlyList<ExamTermDto>> Handle(GetExamTermsQuery request, CancellationToken cancellationToken)
    {
        var allowed = (await _campusAccess.GetAllowedCampusIdsAsync(ModuleCode.Exams, AccessRight.View, cancellationToken))?.ToList();

        var rows = await (
            from term in _context.ExamTerms.AsNoTracking()
            join campus in _context.Campuses.AsNoTracking() on term.CampusId equals campus.Id
            where allowed == null || allowed.Contains(term.CampusId)
            orderby term.AcademicYear descending, term.Name
            select new { term.Id, term.PublicId, term.Name, term.AcademicYear, CampusPublicId = campus.PublicId })
            .ToListAsync(cancellationToken);

        var termIds = rows.Select(r => r.Id).ToList();
        var papers = await _context.ExamPapers.AsNoTracking()
            .Where(p => termIds.Contains(p.ExamTermId))
            .Select(p => new { p.ExamTermId, p.Id })
            .ToListAsync(cancellationToken);
        var approvedPaperIds = (await _context.MarkSheets.AsNoTracking()
            .Where(s => s.Status == MarkSheetStatus.Approved)
            .Select(s => s.ExamPaperId)
            .ToListAsync(cancellationToken))
            .ToHashSet();

        return rows
            .Select(r =>
            {
                var termPapers = papers.Where(p => p.ExamTermId == r.Id).Select(p => p.Id).ToList();
                return new ExamTermDto(r.PublicId, r.Name, r.AcademicYear, r.CampusPublicId, termPapers.Count, termPapers.Count(approvedPaperIds.Contains));
            })
            .ToList();
    }
}
