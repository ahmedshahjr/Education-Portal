using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Application.Homework.Common;
using EducationPortal.Domain.Enums;

namespace EducationPortal.Application.Homework.Queries.GetAssignmentSubmissions;

/// <summary>
/// The students of an assignment's class with the score and feedback recorded for the assignment (EDP-61, grading screen). Only the
/// course's teacher (or an administrator) reads it, for a campus the user is assigned to. Needs the LMS module and the View right.
/// </summary>
[Authorize(Module = ModuleCode.Lms, Right = AccessRight.View)]
public record GetAssignmentSubmissionsQuery
{
    public Guid AssignmentId { get; init; }
}

public class GetAssignmentSubmissionsQueryHandler
{
    private readonly ICampusAccess _campusAccess;
    private readonly IApplicationDbContext _context;
    private readonly IIdentityService _identityService;
    private readonly IUser _user;
    private readonly TimeProvider _clock;

    public GetAssignmentSubmissionsQueryHandler(IApplicationDbContext context, ICampusAccess campusAccess, IIdentityService identityService, IUser user, TimeProvider clock)
    {
        _campusAccess = campusAccess;
        _context = context;
        _identityService = identityService;
        _user = user;
        _clock = clock;
    }

    public async Task<IReadOnlyList<AssignmentSubmissionDto>> Handle(GetAssignmentSubmissionsQuery request, CancellationToken cancellationToken)
    {
        var assignmentId = await _context.Assignments.ResolveIdAsync(request.AssignmentId, cancellationToken);
        var assignment = await _context.Assignments.AsNoTracking()
            .Where(a => a.Id == assignmentId)
            .Select(a => new { a.CampusId, a.CourseId, a.DueAt })
            .SingleAsync(cancellationToken);

        await _campusAccess.EnsureCampusAsync(assignment.CampusId, ModuleCode.Lms, AccessRight.View, cancellationToken);

        var course = await _context.Courses.AsNoTracking()
            .Where(c => c.Id == assignment.CourseId)
            .Select(c => new { c.TeacherUserDetailsId, c.ClassOfferingId })
            .SingleAsync(cancellationToken);
        await HomeworkTeachingRules.EnsureCanGradeCourseAsync(_context, _identityService, _user, assignment.CourseId, _clock, cancellationToken);

        var roster = await (
            from e in _context.Enrolments
            join u in _context.UserDetails on e.StudentUserDetailsId equals u.Id
            where e.ClassOfferingId == course.ClassOfferingId
            orderby u.FirstName, u.LastName
            select new { u.Id, u.PublicId, u.FirstName, u.LastName, e.RollNumber }).ToListAsync(cancellationToken);

        var submissions = await _context.AssignmentSubmissions.AsNoTracking()
            .Where(s => s.AssignmentId == assignmentId)
            .ToDictionaryAsync(s => s.StudentUserDetailsId, s => s, cancellationToken);

        // The files of every submission of the assignment, read in one query (no file content is loaded here).
        var filesBySubmission = (await (
            from f in _context.AssignmentSubmissionFiles.AsNoTracking()
            join s in _context.AssignmentSubmissions.AsNoTracking() on f.SubmissionId equals s.Id
            where s.AssignmentId == assignmentId
            orderby f.Created
            select new { f.SubmissionId, f.PublicId, f.FileName, f.ContentType, f.SizeBytes }).ToListAsync(cancellationToken))
            .GroupBy(f => f.SubmissionId)
            .ToDictionary(g => g.Key, g => (IReadOnlyList<HomeworkFileInfoDto>)g.Select(f => new HomeworkFileInfoDto(f.PublicId, f.FileName, f.ContentType, f.SizeBytes)).ToList());

        return roster
            .Select(student =>
            {
                submissions.TryGetValue(student.Id, out var submission);
                return new AssignmentSubmissionDto(
                    student.PublicId,
                    student.FirstName,
                    student.LastName,
                    student.RollNumber,
                    submission?.Score,
                    submission?.Feedback,
                    submission?.SubmittedAt,
                    submission is not null && filesBySubmission.TryGetValue(submission.Id, out var files)
                        ? files
                        : [],
                    submission?.Completion,
                    submission?.SubmittedAt is { } submittedAt && submittedAt > assignment.DueAt);
            })
            .ToList();
    }
}
