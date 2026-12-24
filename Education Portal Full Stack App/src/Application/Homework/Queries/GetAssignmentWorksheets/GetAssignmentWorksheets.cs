using EducationPortal.Application.Academics.Common;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Application.Homework.Common;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;

namespace EducationPortal.Application.Homework.Queries.GetAssignmentWorksheets;

/// <summary>The worksheets attached to one homework (EDP-64). Needs the LMS module and the View right.</summary>
[Authorize(Module = ModuleCode.Lms, Right = AccessRight.View)]
public record GetAssignmentWorksheetsQuery
{
    public Guid AssignmentId { get; init; }
}

/// <summary>Lists the worksheets of a homework for its course's teacher or an administrator, on a campus they may view.</summary>
public class GetAssignmentWorksheetsQueryHandler
{
    private readonly ICampusAccess _campusAccess;
    private readonly IApplicationDbContext _context;
    private readonly IIdentityService _identityService;
    private readonly IUser _user;

    public GetAssignmentWorksheetsQueryHandler(IApplicationDbContext context, ICampusAccess campusAccess, IIdentityService identityService, IUser user)
    {
        _campusAccess = campusAccess;
        _context = context;
        _identityService = identityService;
        _user = user;
    }

    public async Task<IReadOnlyList<HomeworkFileInfoDto>> Handle(GetAssignmentWorksheetsQuery request, CancellationToken cancellationToken)
    {
        var assignmentId = await _context.Assignments.ResolveIdAsync(request.AssignmentId, cancellationToken);
        var assignment = await _context.Assignments.AsNoTracking().SingleAsync(a => a.Id == assignmentId, cancellationToken);
        await _campusAccess.EnsureCampusAsync(assignment.CampusId, ModuleCode.Lms, AccessRight.View, cancellationToken);

        var teacherId = await _context.Courses
            .Where(c => c.Id == assignment.CourseId)
            .Select(c => c.TeacherUserDetailsId)
            .SingleAsync(cancellationToken);
        await CourseOwnership.EnsureCanGradeAsync(_identityService, _user, teacherId, cancellationToken);

        return await _context.AssignmentWorksheets.AsNoTracking()
            .Where(w => w.AssignmentId == assignmentId)
            .OrderBy(w => w.Created)
            .Select(w => new HomeworkFileInfoDto(w.PublicId, w.FileName, w.ContentType, w.SizeBytes))
            .ToListAsync(cancellationToken);
    }
}
