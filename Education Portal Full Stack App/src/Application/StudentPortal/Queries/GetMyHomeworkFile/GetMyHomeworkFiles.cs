using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Application.Homework.Common;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;

namespace EducationPortal.Application.StudentPortal.Queries.GetMyHomeworkFile;

/// <summary>The files the student uploaded for one homework (EDP-61). Needs the LMS module and the View right.</summary>
[Authorize(Module = ModuleCode.Lms, Right = AccessRight.View)]
public record GetMyHomeworkFilesQuery
{
    public Guid AssignmentId { get; init; }
}

/// <summary>Lists the student's own files for one homework, oldest first, only while they are enrolled in the class.</summary>
public class GetMyHomeworkFilesQueryHandler
{
    private readonly ICampusAccess _campusAccess;
    private readonly IApplicationDbContext _context;
    private readonly IIdentityService _identityService;
    private readonly IUser _user;

    public GetMyHomeworkFilesQueryHandler(IApplicationDbContext context, ICampusAccess campusAccess, IIdentityService identityService, IUser user)
    {
        _campusAccess = campusAccess;
        _context = context;
        _identityService = identityService;
        _user = user;
    }

    public async Task<IReadOnlyList<HomeworkFileInfoDto>> Handle(GetMyHomeworkFilesQuery request, CancellationToken cancellationToken)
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

        return await _context.AssignmentSubmissionFiles.AsNoTracking()
            .Where(f => _context.AssignmentSubmissions.Any(
                s => s.Id == f.SubmissionId && s.AssignmentId == assignmentId && s.StudentUserDetailsId == personId))
            .OrderBy(f => f.Created)
            .Select(f => new HomeworkFileInfoDto(f.PublicId, f.FileName, f.ContentType, f.SizeBytes))
            .ToListAsync(cancellationToken);
    }
}
