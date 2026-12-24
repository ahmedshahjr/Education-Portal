using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Security;
using EducationPortal.Application.Homework.Common;
using EducationPortal.Domain.Enums;

namespace EducationPortal.Application.StudentPortal.Queries.GetMyHomework;

/// <summary>An assignment published to one of the student's classes, with the course name for the student's list (EDP-64).</summary>
public sealed record MyHomeworkDto(
    Guid Id,
    Guid CourseId,
    string CourseName,
    Guid CampusId,
    string Title,
    string? Instructions,
    DateTimeOffset PublishedAt,
    DateTimeOffset DueAt,
    AssignmentSubmissionMode SubmissionMode,
    DateTimeOffset? SubmittedAt);

/// <summary>
/// The homework published to the classes the signed-in student is enrolled in (EDP-64), soonest due first. Only the student's own
/// enrolments are read, and only on campuses the user may view in the LMS module. A student with no enrolment sees an empty list.
/// Read only. Needs the LMS module and the View right.
/// </summary>
[Authorize(Module = ModuleCode.Lms, Right = AccessRight.View)]
public record GetMyHomeworkQuery;

public class GetMyHomeworkQueryHandler
{
    private readonly ICampusAccess _campusAccess;
    private readonly IApplicationDbContext _context;
    private readonly IIdentityService _identityService;
    private readonly IUser _user;

    public GetMyHomeworkQueryHandler(
        IApplicationDbContext context,
        ICampusAccess campusAccess,
        IIdentityService identityService,
        IUser user)
    {
        _campusAccess = campusAccess;
        _context = context;
        _identityService = identityService;
        _user = user;
    }

    public async Task<IReadOnlyList<MyHomeworkDto>> Handle(GetMyHomeworkQuery request, CancellationToken cancellationToken)
    {
        var personId = await _identityService.FindPersonIdOfAccountAsync(_user.Id ?? string.Empty);
        if (personId is null)
        {
            return [];
        }

        var allowedCampuses = (await _campusAccess.GetAllowedCampusIdsAsync(ModuleCode.Lms, AccessRight.View, cancellationToken))?.ToList();
        var enrolledOfferings = _context.Enrolments.AsNoTracking()
            .Where(e => e.StudentUserDetailsId == personId.Value)
            .Select(e => e.ClassOfferingId);

        var submittedAt = _context.AssignmentSubmissions.AsNoTracking()
            .Where(s => s.StudentUserDetailsId == personId.Value);

        var rows = await (
            from assignment in _context.Assignments.AsNoTracking()
            join course in _context.Courses.AsNoTracking() on assignment.CourseId equals course.Id
            where enrolledOfferings.Contains(course.ClassOfferingId)
                && (allowedCampuses == null || allowedCampuses.Contains(assignment.CampusId))
            orderby assignment.DueAt, assignment.Id
            select new
            {
                assignment.PublicId,
                CourseId = course.PublicId,
                course.Name,
                CampusId = _context.Campuses.Where(c => c.Id == assignment.CampusId).Select(c => c.PublicId).First(),
                assignment.Title,
                assignment.Instructions,
                assignment.PublishedAt,
                assignment.DueAt,
                assignment.SubmissionMode,
                SubmittedAt = submittedAt.Where(s => s.AssignmentId == assignment.Id).Select(s => s.SubmittedAt).FirstOrDefault(),
            })
            .ToListAsync(cancellationToken);

        return rows
            .Select(r => new MyHomeworkDto(r.PublicId, r.CourseId, r.Name, r.CampusId, r.Title, r.Instructions, r.PublishedAt, r.DueAt, r.SubmissionMode, r.SubmittedAt))
            .ToList();
    }
}
