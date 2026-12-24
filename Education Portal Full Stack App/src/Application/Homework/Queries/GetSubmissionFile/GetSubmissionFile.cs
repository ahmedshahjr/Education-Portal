using EducationPortal.Application.Academics.Common;
using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Application.Homework.Common;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;

namespace EducationPortal.Application.Homework.Queries.GetSubmissionFile;

/// <summary>
/// The homework file one student handed in for an assignment (EDP-61, grading screen). Only the course's teacher (or an
/// administrator) reads it, for a campus the user is assigned to. Needs the LMS module and the View right.
/// </summary>
[Authorize(Module = ModuleCode.Lms, Right = AccessRight.View)]
public record GetSubmissionFileQuery
{
    public Guid AssignmentId { get; init; }

    public Guid StudentId { get; init; }

    public Guid FileId { get; init; }
}

public class GetSubmissionFileQueryHandler
{
    private readonly ICampusAccess _campusAccess;
    private readonly IApplicationDbContext _context;
    private readonly IIdentityService _identityService;
    private readonly IUser _user;

    public GetSubmissionFileQueryHandler(IApplicationDbContext context, ICampusAccess campusAccess, IIdentityService identityService, IUser user)
    {
        _campusAccess = campusAccess;
        _context = context;
        _identityService = identityService;
        _user = user;
    }

    public async Task<HomeworkFileDto> Handle(GetSubmissionFileQuery request, CancellationToken cancellationToken)
    {
        var assignmentId = await _context.Assignments.ResolveIdAsync(request.AssignmentId, cancellationToken);
        var assignment = await _context.Assignments.AsNoTracking()
            .Where(a => a.Id == assignmentId)
            .Select(a => new { a.CampusId, a.CourseId })
            .SingleAsync(cancellationToken);

        await _campusAccess.EnsureCampusAsync(assignment.CampusId, ModuleCode.Lms, AccessRight.View, cancellationToken);

        var course = await _context.Courses.AsNoTracking()
            .Where(c => c.Id == assignment.CourseId)
            .Select(c => new { c.TeacherUserDetailsId })
            .SingleAsync(cancellationToken);
        await CourseOwnership.EnsureCanGradeAsync(_identityService, _user, course.TeacherUserDetailsId, cancellationToken);

        var studentId = await _context.UserDetails.ResolveIdAsync(request.StudentId, cancellationToken);

        var file = await _context.AssignmentSubmissionFiles.AsNoTracking()
            .Where(f => f.PublicId == request.FileId && _context.AssignmentSubmissions.Any(
                s => s.Id == f.SubmissionId && s.AssignmentId == assignmentId && s.StudentUserDetailsId == studentId))
            .SingleOrDefaultAsync(cancellationToken)
            ?? throw new NotFoundException(request.FileId.ToString(), nameof(AssignmentSubmissionFile));

        return new HomeworkFileDto(file.FileName, file.ContentType, file.Content);
    }
}
