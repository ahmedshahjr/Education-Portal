using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Application.Homework.Common;
using EducationPortal.Application.Parents.Common;
using EducationPortal.Domain.Enums;

namespace EducationPortal.Application.Parents.Queries.GetMyChildHomework;

/// <summary>
/// The homework of one linked child's classes, soonest due first (EDP-65). The parent must be linked to the child with academic
/// notices switched on; any other child is refused with 403. Read only. Needs the LMS module and the View right.
/// </summary>
[Authorize(Module = ModuleCode.Lms, Right = AccessRight.View)]
public record GetMyChildHomeworkQuery
{
    public Guid StudentId { get; init; }
}

public class GetMyChildHomeworkQueryHandler
{
    private readonly IApplicationDbContext _context;
    private readonly IIdentityService _identityService;
    private readonly IUser _user;

    public GetMyChildHomeworkQueryHandler(IApplicationDbContext context, IIdentityService identityService, IUser user)
    {
        _context = context;
        _identityService = identityService;
        _user = user;
    }

    public async Task<IReadOnlyList<ChildHomeworkDto>> Handle(GetMyChildHomeworkQuery request, CancellationToken cancellationToken)
    {
        var parentId = await _identityService.FindPersonIdOfAccountAsync(_user.Id ?? string.Empty)
            ?? throw new ForbiddenAccessException();
        var studentId = await _context.UserDetails.ResolveIdAsync(request.StudentId, cancellationToken);
        await ParentChildren.RequireAcademicLinkAsync(_context, parentId, studentId, cancellationToken);

        var enrolledOfferings = _context.Enrolments.AsNoTracking()
            .Where(e => e.StudentUserDetailsId == studentId)
            .Select(e => e.ClassOfferingId);

        var rows = await (
            from assignment in _context.Assignments.AsNoTracking()
            join course in _context.Courses.AsNoTracking() on assignment.CourseId equals course.Id
            where enrolledOfferings.Contains(course.ClassOfferingId) && assignment.ArchivedAt == null
            orderby assignment.DueAt, assignment.Id
            select new
            {
                assignment.Id,
                assignment.PublicId,
                CourseId = course.PublicId,
                course.Name,
                CampusId = _context.Campuses.Where(c => c.Id == assignment.CampusId).Select(c => c.PublicId).First(),
                assignment.Title,
                assignment.Instructions,
                assignment.PublishedAt,
                assignment.DueAt,
                assignment.SubmissionMode,
            })
            .ToListAsync(cancellationToken);

        // The child's own verdict and submission time only: never the mark, the feedback or their files (EDP-65).
        var assignmentIds = rows.Select(r => r.Id).ToList();
        var submissions = await _context.AssignmentSubmissions.AsNoTracking()
            .Where(s => s.StudentUserDetailsId == studentId && assignmentIds.Contains(s.AssignmentId))
            .Select(s => new { s.AssignmentId, s.Completion, s.SubmittedAt })
            .ToListAsync(cancellationToken);
        var submissionByAssignment = submissions.ToDictionary(s => s.AssignmentId);

        var worksheets = (await _context.AssignmentWorksheets.AsNoTracking()
            .Where(w => assignmentIds.Contains(w.AssignmentId))
            .OrderBy(w => w.Created)
            .Select(w => new { w.AssignmentId, File = new HomeworkFileInfoDto(w.PublicId, w.FileName, w.ContentType, w.SizeBytes) })
            .ToListAsync(cancellationToken))
            .ToLookup(w => w.AssignmentId, w => w.File);

        return rows
            .Select(r =>
            {
                submissionByAssignment.TryGetValue(r.Id, out var submission);
                var isLate = submission?.SubmittedAt is { } submittedAt && submittedAt > r.DueAt;
                return new ChildHomeworkDto(r.PublicId, r.CourseId, r.Name, r.CampusId, r.Title, r.Instructions, r.PublishedAt, r.DueAt, r.SubmissionMode, submission?.Completion, isLate, [.. worksheets[r.Id]]);
            })
            .ToList();
    }
}
