using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Security;
using EducationPortal.Application.Homework.Common;
using EducationPortal.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.Homework.Queries.GetMyHomeworkQueue;

/// <summary>
/// The homework queue of the signed-in teacher (EDP-18): the assignments of their own courses on the campuses they may see, with
/// submitted, ungraded and total counts, the ungraded ones first. The teacher comes from the signed-in account, never a parameter.
/// Needs the LMS module.
/// </summary>
[Authorize(Module = ModuleCode.Lms)]
public record GetMyHomeworkQueueQuery;

public class GetMyHomeworkQueueQueryHandler
{
    private readonly ICampusAccess _campusAccess;
    private readonly IApplicationDbContext _context;
    private readonly IIdentityService _identityService;
    private readonly IUser _user;

    public GetMyHomeworkQueueQueryHandler(IApplicationDbContext context, ICampusAccess campusAccess, IIdentityService identityService, IUser user)
    {
        _campusAccess = campusAccess;
        _context = context;
        _identityService = identityService;
        _user = user;
    }

    public async Task<IReadOnlyList<HomeworkQueueItemDto>> Handle(GetMyHomeworkQueueQuery request, CancellationToken cancellationToken)
    {
        var personId = await _identityService.FindPersonIdOfAccountAsync(_user.Id ?? string.Empty);
        if (personId is null)
        {
            return [];
        }

        var allowedCampuses = await _campusAccess.GetAllowedCampusIdsAsync(ModuleCode.Lms, AccessRight.View, cancellationToken);
        var allowedIds = allowedCampuses?.ToList();

        var assignments = await (
                from a in _context.Assignments.AsNoTracking()
                join c in _context.Courses.AsNoTracking() on a.CourseId equals c.Id
                where c.TeacherUserDetailsId == personId.Value
                    && a.ArchivedAt == null
                    && (allowedIds == null || allowedIds.Contains(a.CampusId))
                select new
                {
                    a.Id,
                    a.PublicId,
                    CoursePublicId = c.PublicId,
                    CourseName = c.Name,
                    c.ClassOfferingId,
                    a.Title,
                    a.DueAt,
                    a.ClosedAt,
                })
            .ToListAsync(cancellationToken);

        var assignmentIds = assignments.Select(a => a.Id).ToList();
        var submissions = await _context.AssignmentSubmissions.AsNoTracking()
            .Where(s => assignmentIds.Contains(s.AssignmentId) && s.SubmittedAt != null)
            .Select(s => new { s.AssignmentId, Graded = s.Score != null })
            .ToListAsync(cancellationToken);
        var submissionsByAssignment = submissions.GroupBy(s => s.AssignmentId).ToDictionary(g => g.Key, g => g.ToList());

        var classIds = assignments.Select(a => a.ClassOfferingId).Distinct().ToList();
        var rosters = await _context.Enrolments.AsNoTracking()
            .Where(e => classIds.Contains(e.ClassOfferingId))
            .GroupBy(e => e.ClassOfferingId)
            .Select(g => new { ClassOfferingId = g.Key, Count = g.Count() })
            .ToDictionaryAsync(g => g.ClassOfferingId, g => g.Count, cancellationToken);

        return assignments
            .Select(a =>
            {
                var handedIn = submissionsByAssignment.GetValueOrDefault(a.Id) ?? [];
                return new HomeworkQueueItemDto(
                    a.PublicId,
                    a.CoursePublicId,
                    a.CourseName,
                    a.Title,
                    a.DueAt,
                    a.ClosedAt != null,
                    handedIn.Count,
                    handedIn.Count(s => !s.Graded),
                    rosters.GetValueOrDefault(a.ClassOfferingId));
            })
            .OrderByDescending(i => i.Ungraded)
            .ThenBy(i => i.DueAt)
            .ToList();
    }
}
