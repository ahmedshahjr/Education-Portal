using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Application.Homework.Common;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;

namespace EducationPortal.Application.StudentPortal.Queries.GetMyHomeworkFile;

/// <summary>One of the student's own uploaded files for one homework (EDP-61). Needs the LMS module and the View right.</summary>
[Authorize(Module = ModuleCode.Lms, Right = AccessRight.View)]
public record GetMyHomeworkFileQuery
{
    public Guid AssignmentId { get; init; }

    public Guid FileId { get; init; }
}

/// <summary>Returns one of the student's own files, only while they are enrolled in the class and may view the campus.</summary>
public class GetMyHomeworkFileQueryHandler
{
    private readonly ICampusAccess _campusAccess;
    private readonly IApplicationDbContext _context;
    private readonly IIdentityService _identityService;
    private readonly IUser _user;

    public GetMyHomeworkFileQueryHandler(IApplicationDbContext context, ICampusAccess campusAccess, IIdentityService identityService, IUser user)
    {
        _campusAccess = campusAccess;
        _context = context;
        _identityService = identityService;
        _user = user;
    }

    public async Task<HomeworkFileDto> Handle(GetMyHomeworkFileQuery request, CancellationToken cancellationToken)
    {
        var personId = await _identityService.FindPersonIdOfAccountAsync(_user.Id ?? string.Empty)
            ?? throw new ForbiddenAccessException();

        var assignmentId = await _context.Assignments.ResolveIdAsync(request.AssignmentId, cancellationToken);
        var assignment = await _context.Assignments.SingleAsync(a => a.Id == assignmentId, cancellationToken);
        await _campusAccess.EnsureCampusAsync(assignment.CampusId, ModuleCode.Lms, AccessRight.View, cancellationToken);

        var classOfferingId = await _context.Courses
            .Where(c => c.Id == assignment.CourseId)
            .Select(c => c.ClassOfferingId)
            .SingleAsync(cancellationToken);
        var enrolled = await _context.Enrolments.AnyAsync(
            e => e.StudentUserDetailsId == personId && e.ClassOfferingId == classOfferingId, cancellationToken);
        if (!enrolled)
        {
            throw new ForbiddenAccessException();
        }

        var file = await _context.AssignmentSubmissionFiles.AsNoTracking()
            .Where(f => f.PublicId == request.FileId && _context.AssignmentSubmissions.Any(
                s => s.Id == f.SubmissionId && s.AssignmentId == assignmentId && s.StudentUserDetailsId == personId))
            .SingleOrDefaultAsync(cancellationToken)
            ?? throw new NotFoundException(request.FileId.ToString(), nameof(AssignmentSubmissionFile));

        return new HomeworkFileDto(file.FileName, file.ContentType, file.Content);
    }
}
