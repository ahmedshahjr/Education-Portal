using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Academics.Common;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Security;
using EducationPortal.Application.Homework.Common;
using EducationPortal.Domain.Enums;

namespace EducationPortal.Application.Homework.Queries.GetAssignments;

/// <summary>
/// The assignments published to a course, newest first (EDP-61). A user sees only the assignments of the campuses they are assigned
/// to. Needs the LMS module and the View right.
/// </summary>
[Authorize(Module = ModuleCode.Lms, Right = AccessRight.View)]
public record GetAssignmentsQuery
{
    public Guid CourseId { get; init; }
}

public class GetAssignmentsQueryHandler
{
    private readonly ICampusAccess _campusAccess;
    private readonly IApplicationDbContext _context;
    private readonly IIdentityService _identityService;
    private readonly IUser _user;

    public GetAssignmentsQueryHandler(IApplicationDbContext context, ICampusAccess campusAccess, IIdentityService identityService, IUser user)
    {
        _campusAccess = campusAccess;
        _context = context;
        _identityService = identityService;
        _user = user;
    }

    public async Task<IReadOnlyList<AssignmentDto>> Handle(GetAssignmentsQuery request, CancellationToken cancellationToken)
    {
        var courseId = await _context.Courses.ResolveIdAsync(request.CourseId, cancellationToken);
        var teacherId = await _context.Courses.Where(c => c.Id == courseId).Select(c => c.TeacherUserDetailsId).SingleAsync(cancellationToken);
        // A teacher lists the assignments of their own courses only (AGENTS.md section 2). Students read them through their own
        // portal (EDP-64), not through this query.
        await CourseOwnership.EnsureCanGradeAsync(_identityService, _user, teacherId, cancellationToken);
        var allowedCampuses = await _campusAccess.GetAllowedCampusIdsAsync(ModuleCode.Lms, AccessRight.View, cancellationToken);
        var allowedIds = allowedCampuses?.ToList();

        var assignments = await _context.Assignments.AsNoTracking()
            .Where(a => a.CourseId == courseId && a.ArchivedAt == null && (allowedIds == null || allowedIds.Contains(a.CampusId)))
            .OrderByDescending(a => a.PublishedAt)
            .ToListAsync(cancellationToken);

        // Every row is one course, so its public id is the request's. Campus public ids are read in one more query.
        var campusIds = assignments.Select(a => a.CampusId).Distinct().ToList();
        var campusPublicIds = await _context.Campuses.AsNoTracking()
            .Where(p => campusIds.Contains(p.Id))
            .ToDictionaryAsync(p => p.Id, p => p.PublicId, cancellationToken);

        // Submitted / total for the list: students of the class who handed in, out of everyone enrolled in the class.
        var classOfferingId = await _context.Courses.Where(c => c.Id == courseId).Select(c => c.ClassOfferingId).SingleAsync(cancellationToken);
        var rosterCount = await _context.Enrolments.AsNoTracking().CountAsync(e => e.ClassOfferingId == classOfferingId, cancellationToken);
        var assignmentIds = assignments.Select(a => a.Id).ToList();
        var submittedCounts = await _context.AssignmentSubmissions.AsNoTracking()
            .Where(s => assignmentIds.Contains(s.AssignmentId) && s.SubmittedAt != null)
            .GroupBy(s => s.AssignmentId)
            .Select(g => new { AssignmentId = g.Key, Count = g.Count() })
            .ToDictionaryAsync(g => g.AssignmentId, g => g.Count, cancellationToken);

        return assignments
            .Select(a => new AssignmentDto(
                a.PublicId,
                request.CourseId,
                campusPublicIds[a.CampusId],
                a.Title,
                a.Instructions,
                a.PublishedAt,
                a.DueAt,
                a.SubmissionMode,
                a.MaxMarks,
                submittedCounts.GetValueOrDefault(a.Id),
                rosterCount,
                a.IsClosed))
            .ToList();
    }
}
