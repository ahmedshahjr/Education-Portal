using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Domain.Enums;
using EducationPortal.Application.Exams.Common;

namespace EducationPortal.Application.Exams.Queries.GetExamTerms;

/// <summary>
/// The exam terms the user can see, newest academic year first, with how many mark sheets are approved (EDP-36). An optional campus
/// limits the list to that campus; a campus the user may not access is refused with 403. Needs the Exams module and the View right.
/// </summary>
[Authorize(Module = ModuleCode.Exams, Right = AccessRight.View)]
public record GetExamTermsQuery
{
    public Guid? CampusId { get; init; }
}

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
        int? onlyCampus = null;
        if (request.CampusId is { } campusPublicId)
        {
            var campusId = await _context.Campuses.ResolveIdAsync(campusPublicId, cancellationToken);
            await _campusAccess.EnsureCampusAsync(campusId, ModuleCode.Exams, AccessRight.View, cancellationToken);
            onlyCampus = campusId;
        }

        var rows = await (
            from term in _context.ExamTerms.AsNoTracking()
            join campus in _context.Campuses.AsNoTracking() on term.CampusId equals campus.Id
            join scale in _context.GradingScales.AsNoTracking() on term.GradingScaleId equals scale.Id
            where (allowed == null || allowed.Contains(term.CampusId)) && (onlyCampus == null || term.CampusId == onlyCampus)
            orderby term.AcademicYear descending, term.Name
            select new { term.Id, term.PublicId, term.Name, term.AcademicYear, CampusPublicId = campus.PublicId, CampusName = campus.Name, ScaleName = scale.Name, term.IsPublished })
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
                return new ExamTermDto(r.PublicId, r.Name, r.AcademicYear, r.CampusPublicId, r.CampusName, r.ScaleName, termPapers.Count, termPapers.Count(approvedPaperIds.Contains), r.IsPublished);
            })
            .ToList();
    }
}
