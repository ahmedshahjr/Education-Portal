using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Security;
using EducationPortal.Application.Homework.Common;
using EducationPortal.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.Homework.Queries.GetAssignments;

/// <summary>
/// The published assignments, newest first (EDP-61): those of one course, or without a course those of every course the user
/// teaches or covers today (every course for an administrator). A user sees only the campuses they are assigned to. Needs the
/// LMS module and the View right.
/// </summary>
[Authorize(Module = ModuleCode.Lms, Right = AccessRight.View)]
public record GetAssignmentsQuery
{
    /// <summary>The most rows the list without a course returns.</summary>
    public const int AllCoursesLimit = 200;

    public Guid? CourseId { get; init; }
}

public class GetAssignmentsQueryHandler
{
    private readonly ICampusAccess _campusAccess;
    private readonly IApplicationDbContext _context;
    private readonly IIdentityService _identityService;
    private readonly IUser _user;
    private readonly ICurrentTenant _tenant;
    private readonly TimeProvider _clock;

    public GetAssignmentsQueryHandler(
        IApplicationDbContext context, ICampusAccess campusAccess, IIdentityService identityService, IUser user, ICurrentTenant tenant, TimeProvider clock)
    {
        _campusAccess = campusAccess;
        _context = context;
        _identityService = identityService;
        _user = user;
        _tenant = tenant;
        _clock = clock;
    }

    public async Task<IReadOnlyList<AssignmentDto>> Handle(GetAssignmentsQuery request, CancellationToken cancellationToken)
    {
        // A teacher lists the assignments of their own courses only (AGENTS.md section 2). Students read them through their own
        // portal (EDP-64), not through this query.
        var courseIds = request.CourseId is { } courseId
            ? await OneCourseAsync(courseId, cancellationToken)
            : await HomeworkTeachingRules.GradableCourseIdsAsync(_context, _identityService, _user, _tenant.SchoolId, _clock, cancellationToken);
        var allowedCampuses = await _campusAccess.GetAllowedCampusIdsAsync(ModuleCode.Lms, AccessRight.View, cancellationToken);
        var allowedIds = allowedCampuses?.ToList();

        var query = _context.Assignments.AsNoTracking()
            .Where(a => a.ArchivedAt == null
                && (courseIds == null || courseIds.Contains(a.CourseId))
                && (allowedIds == null || allowedIds.Contains(a.CampusId)))
            .OrderByDescending(a => a.PublishedAt)
            .AsQueryable();
        if (request.CourseId is null)
        {
            query = query.Take(GetAssignmentsQuery.AllCoursesLimit);
        }

        return await AssignmentRows.ReadAsync(_context, await query.ToListAsync(cancellationToken), cancellationToken);
    }

    private async Task<IReadOnlyList<int>> OneCourseAsync(Guid publicId, CancellationToken cancellationToken)
    {
        var courseId = await _context.Courses.ResolveIdAsync(publicId, cancellationToken);
        await HomeworkTeachingRules.EnsureCanGradeCourseAsync(_context, _identityService, _user, courseId, _clock, cancellationToken);
        return [courseId];
    }
}
