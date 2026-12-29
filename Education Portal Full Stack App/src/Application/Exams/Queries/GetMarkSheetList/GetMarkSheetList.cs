using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Security;
using EducationPortal.Application.Exams.Common;
using EducationPortal.Domain.Enums;

namespace EducationPortal.Application.Exams.Queries.GetMarkSheetList;

/// <summary>
/// Every mark sheet of the campuses the user may see, across the exam terms, newest academic year first (EDP-36). The screen narrows
/// it by campus, year, term, class and status. Needs the Exams module and the View right.
/// </summary>
[Authorize(Module = ModuleCode.Exams, Right = AccessRight.View)]
public record GetMarkSheetListQuery;

public class GetMarkSheetListQueryHandler
{
    private readonly IApplicationDbContext _context;
    private readonly ICampusAccess _campusAccess;
    private readonly AccountNameReader _accountNames;

    public GetMarkSheetListQueryHandler(IApplicationDbContext context, ICampusAccess campusAccess, AccountNameReader accountNames)
    {
        _context = context;
        _campusAccess = campusAccess;
        _accountNames = accountNames;
    }

    public async Task<IReadOnlyList<MarkSheetListItemDto>> Handle(GetMarkSheetListQuery request, CancellationToken cancellationToken)
    {
        var allowed = (await _campusAccess.GetAllowedCampusIdsAsync(ModuleCode.Exams, AccessRight.View, cancellationToken))?.ToList();

        var rows = await (
            from sheet in _context.MarkSheets.AsNoTracking()
            join paper in _context.ExamPapers.AsNoTracking() on sheet.ExamPaperId equals paper.Id
            join term in _context.ExamTerms.AsNoTracking() on paper.ExamTermId equals term.Id
            join campus in _context.Campuses.AsNoTracking() on term.CampusId equals campus.Id
            join course in _context.Courses.AsNoTracking() on paper.CourseId equals course.Id
            join offering in _context.ClassOfferings.AsNoTracking() on course.ClassOfferingId equals offering.Id
            join teacher in _context.UserDetails.AsNoTracking() on course.TeacherUserDetailsId equals teacher.Id
            where allowed == null || allowed.Contains(sheet.CampusId)
            orderby term.AcademicYear descending, term.Name, offering.Level, course.Name
            select new
            {
                PaperId = paper.PublicId,
                TermId = term.PublicId,
                TermName = term.Name,
                term.AcademicYear,
                CampusId = campus.PublicId,
                CampusName = campus.Name,
                course.ClassOfferingId,
                offering.Level,
                CourseName = course.Name,
                TeacherName = teacher.FirstName + " " + teacher.LastName,
                sheet.SubmittedByAccountId,
                sheet.SubmittedAt,
                sheet.Status,
            })
            .ToListAsync(cancellationToken);

        var sections = await SectionNamesAsync(rows.Select(r => r.ClassOfferingId).Distinct().ToList(), cancellationToken);
        var submitters = await _accountNames.ReadAsync(rows.Select(r => r.SubmittedByAccountId).OfType<string>().Distinct().ToList(), cancellationToken);

        return rows
            .Select(r => new MarkSheetListItemDto(
                r.PaperId,
                r.TermId,
                r.TermName,
                r.AcademicYear,
                r.CampusId,
                r.CampusName,
                r.Level,
                sections.GetValueOrDefault(r.ClassOfferingId, []),
                r.CourseName,
                r.TeacherName,
                r.SubmittedByAccountId is null ? null : submitters.GetValueOrDefault(r.SubmittedByAccountId),
                r.SubmittedAt,
                r.Status))
            .ToList();
    }

    /// <summary>The section names of each class. A course is taught to its whole class, so its mark sheet covers all of them.</summary>
    private async Task<Dictionary<int, IReadOnlyList<string>>> SectionNamesAsync(IReadOnlyCollection<int> classOfferingIds, CancellationToken cancellationToken)
    {
        var sections = await _context.Sections.AsNoTracking()
            .Where(s => classOfferingIds.Contains(s.ClassOfferingId))
            .OrderBy(s => s.Name)
            .Select(s => new { s.ClassOfferingId, s.Name })
            .ToListAsync(cancellationToken);
        return sections.GroupBy(s => s.ClassOfferingId).ToDictionary(g => g.Key, g => (IReadOnlyList<string>)g.Select(s => s.Name).ToList());
    }
}
