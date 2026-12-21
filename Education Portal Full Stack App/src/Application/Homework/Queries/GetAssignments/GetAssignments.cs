using EducationPortal.Application.Common.Models;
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

    public GetAssignmentsQueryHandler(IApplicationDbContext context, ICampusAccess campusAccess)
    {
        _campusAccess = campusAccess;
        _context = context;
    }

    public async Task<IReadOnlyList<AssignmentDto>> Handle(GetAssignmentsQuery request, CancellationToken cancellationToken)
    {
        var courseId = await _context.Courses.ResolveIdAsync(request.CourseId, cancellationToken);
        var allowedCampuses = await _campusAccess.GetAllowedCampusIdsAsync(ModuleCode.Lms, AccessRight.View, cancellationToken);
        var allowedIds = allowedCampuses?.ToList();

        var assignments = await _context.Assignments.AsNoTracking()
            .Where(a => a.CourseId == courseId && (allowedIds == null || allowedIds.Contains(a.CampusId)))
            .OrderByDescending(a => a.PublishedAt)
            .ToListAsync(cancellationToken);

        // Every row is one course, so its public id is the request's. Campus public ids are read in one more query.
        var campusIds = assignments.Select(a => a.CampusId).Distinct().ToList();
        var campusPublicIds = await _context.Campuses.AsNoTracking()
            .Where(p => campusIds.Contains(p.Id))
            .ToDictionaryAsync(p => p.Id, p => p.PublicId, cancellationToken);

        return assignments
            .Select(a => new AssignmentDto(
                a.PublicId,
                request.CourseId,
                campusPublicIds[a.CampusId],
                a.Title,
                a.Instructions,
                a.PublishedAt,
                a.DueAt,
                a.SubmissionMode))
            .ToList();
    }
}
