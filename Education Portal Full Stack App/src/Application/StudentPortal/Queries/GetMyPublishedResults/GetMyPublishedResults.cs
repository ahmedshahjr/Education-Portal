using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Security;
using EducationPortal.Domain.Enums;

namespace EducationPortal.Application.StudentPortal.Queries.GetMyPublishedResults;

/// <summary>One subject of a student's published result: the marks obtained of the maximum, and whether it passed.</summary>
public sealed record MyResultSubjectDto(string Subject, decimal Obtained, decimal Maximum, bool Passed);

/// <summary>A student's result in one published exam term: the subjects, the total and the percentage.</summary>
public sealed record MyTermResultDto(
    Guid ExamTermId,
    string ExamTermName,
    string AcademicYear,
    IReadOnlyList<MyResultSubjectDto> Subjects,
    decimal Total,
    decimal Maximum,
    decimal Percentage);

/// <summary>
/// The signed-in student's own published results (EDP-64). Only the student's own enrolments are read, only approved mark sheets of
/// published terms, and only terms on campuses the user may view in the Exams module. A draft, submitted or returned mark is never
/// shown. An account that is not a student's sees no results. Needs the Exams module and the View right.
/// </summary>
[Authorize(Module = ModuleCode.Exams, Right = AccessRight.View)]
public record GetMyPublishedResultsQuery;

public class GetMyPublishedResultsQueryHandler
{
    private readonly IApplicationDbContext _context;
    private readonly ICampusAccess _campusAccess;
    private readonly IIdentityService _identityService;
    private readonly IUser _user;

    public GetMyPublishedResultsQueryHandler(
        IApplicationDbContext context,
        ICampusAccess campusAccess,
        IIdentityService identityService,
        IUser user)
    {
        _context = context;
        _campusAccess = campusAccess;
        _identityService = identityService;
        _user = user;
    }

    public async Task<IReadOnlyList<MyTermResultDto>> Handle(GetMyPublishedResultsQuery request, CancellationToken cancellationToken)
    {
        var personId = await _identityService.FindPersonIdOfAccountAsync(_user.Id ?? string.Empty);
        if (personId is null)
        {
            return [];
        }

        var isStudent = await _context.StudentProfiles.AsNoTracking().AnyAsync(p => p.UserDetailsId == personId.Value, cancellationToken);
        if (!isStudent)
        {
            return [];
        }

        var allowedCampusIds = await _campusAccess.GetAllowedCampusIdsAsync(ModuleCode.Exams, AccessRight.View, cancellationToken);

        var rows = await (
            from enrolment in _context.Enrolments.AsNoTracking()
            join course in _context.Courses.AsNoTracking() on enrolment.ClassOfferingId equals course.ClassOfferingId
            join paper in _context.ExamPapers.AsNoTracking() on course.Id equals paper.CourseId
            join term in _context.ExamTerms.AsNoTracking() on paper.ExamTermId equals term.Id
            join assessment in _context.Assessments.AsNoTracking() on paper.AssessmentId equals assessment.Id
            join sheet in _context.MarkSheets.AsNoTracking() on paper.Id equals sheet.ExamPaperId
            where enrolment.StudentUserDetailsId == personId.Value
                && term.IsPublished
                && sheet.Status == MarkSheetStatus.Approved
            select new
            {
                TermId = term.PublicId,
                term.CampusId,
                term.Name,
                term.AcademicYear,
                Subject = course.Name,
                EnrolmentId = enrolment.Id,
                AssessmentId = assessment.Id,
                assessment.MaximumScore,
                paper.PassingMarks,
            })
            .ToListAsync(cancellationToken);

        rows = allowedCampusIds is null
            ? rows
            : rows.Where(r => allowedCampusIds.Contains(r.CampusId)).ToList();

        if (rows.Count == 0)
        {
            return [];
        }

        var enrolmentIds = rows.Select(r => r.EnrolmentId).Distinct().ToList();
        var assessmentIds = rows.Select(r => r.AssessmentId).Distinct().ToList();
        var scores = await _context.Scores.AsNoTracking()
            .Where(s => enrolmentIds.Contains(s.EnrolmentId) && assessmentIds.Contains(s.AssessmentId))
            .Select(s => new { s.EnrolmentId, s.AssessmentId, s.Value })
            .ToListAsync(cancellationToken);

        return rows
            .GroupBy(r => new { r.TermId, r.Name, r.AcademicYear })
            .OrderBy(g => g.Key.Name)
            .Select(g =>
            {
                var subjects = g.Select(r =>
                    {
                        var obtained = scores.FirstOrDefault(s => s.EnrolmentId == r.EnrolmentId && s.AssessmentId == r.AssessmentId)?.Value ?? 0m;
                        return new MyResultSubjectDto(r.Subject, obtained, r.MaximumScore, obtained >= r.PassingMarks);
                    })
                    .OrderBy(s => s.Subject)
                    .ToList();
                var total = subjects.Sum(s => s.Obtained);
                var maximum = subjects.Sum(s => s.Maximum);
                var percentage = maximum == 0 ? 0m : Math.Round(total * 100m / maximum, 1);
                return new MyTermResultDto(g.Key.TermId, g.Key.Name, g.Key.AcademicYear, subjects, total, maximum, percentage);
            })
            .ToList();
    }
}
