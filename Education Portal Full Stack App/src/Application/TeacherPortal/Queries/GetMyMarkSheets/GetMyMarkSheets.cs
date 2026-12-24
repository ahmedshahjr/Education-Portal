using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Application.Exams.Common;
using EducationPortal.Domain.Enums;

namespace EducationPortal.Application.TeacherPortal.Queries.GetMyMarkSheets;

/// <summary>
/// The mark sheets of the courses the signed-in teacher teaches (My Teaching Day, mark sheets tab, EDP-63): each with its status
/// and the principal's return remarks. Optionally for one exam term. An account with no linked person sees none, and only the
/// campuses the user can act on are shown. Needs the Exams module and the View right.
/// </summary>
[Authorize(Module = ModuleCode.Exams, Right = AccessRight.View)]
public record GetMyMarkSheetsQuery
{
    public Guid? ExamTermId { get; init; }
}

public class GetMyMarkSheetsQueryHandler
{
    private readonly IApplicationDbContext _context;
    private readonly ICampusAccess _campusAccess;
    private readonly IIdentityService _identity;
    private readonly IUser _user;

    public GetMyMarkSheetsQueryHandler(IApplicationDbContext context, ICampusAccess campusAccess, IIdentityService identity, IUser user)
    {
        _context = context;
        _campusAccess = campusAccess;
        _identity = identity;
        _user = user;
    }

    public async Task<IReadOnlyList<MarkSheetSummaryDto>> Handle(GetMyMarkSheetsQuery request, CancellationToken cancellationToken)
    {
        // No linked person (for example the school administrator's own account) means no courses taught.
        if (_user.Id is null || await _identity.FindPersonIdOfAccountAsync(_user.Id) is not { } personId)
        {
            return [];
        }

        int? termId = request.ExamTermId is { } publicId
            ? await _context.ExamTerms.ResolveIdAsync(publicId, cancellationToken)
            : null;
        var allowed = (await _campusAccess.GetAllowedCampusIdsAsync(ModuleCode.Exams, AccessRight.View, cancellationToken))?.ToList();

        return await (
            from paper in _context.ExamPapers.AsNoTracking()
            join course in _context.Courses.AsNoTracking() on paper.CourseId equals course.Id
            join assessment in _context.Assessments.AsNoTracking() on paper.AssessmentId equals assessment.Id
            join sheet in _context.MarkSheets.AsNoTracking() on paper.Id equals sheet.ExamPaperId
            where course.TeacherUserDetailsId == personId
                && (!termId.HasValue || paper.ExamTermId == termId.Value)
                && (allowed == null || allowed.Contains(sheet.CampusId))
            orderby paper.PaperDate, course.Name
            select new MarkSheetSummaryDto(
                paper.PublicId,
                assessment.PublicId,
                _context.ExamTerms.Where(t => t.Id == paper.ExamTermId).Select(t => t.PublicId).First(),
                course.Name,
                paper.PaperDate,
                assessment.MaximumScore,
                paper.PassingMarks,
                sheet.Status,
                sheet.ReturnRemarks))
            .ToListAsync(cancellationToken);
    }
}
