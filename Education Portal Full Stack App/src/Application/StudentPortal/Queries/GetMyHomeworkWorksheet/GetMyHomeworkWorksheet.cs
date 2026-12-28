using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Security;
using EducationPortal.Application.Homework.Common;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;

namespace EducationPortal.Application.StudentPortal.Queries.GetMyHomeworkWorksheet;

/// <summary>One worksheet of the student's own class's homework (EDP-64). Needs the LMS module and the View right.</summary>
[Authorize(Module = ModuleCode.Lms, Right = AccessRight.View)]
public record GetMyHomeworkWorksheetQuery
{
    public Guid AssignmentId { get; init; }

    public Guid WorksheetId { get; init; }
}

/// <summary>Returns one worksheet with its bytes, only while the student is enrolled in the class and may view the campus.</summary>
public class GetMyHomeworkWorksheetQueryHandler
{
    private readonly ICampusAccess _campusAccess;
    private readonly IApplicationDbContext _context;
    private readonly IIdentityService _identityService;
    private readonly IUser _user;

    public GetMyHomeworkWorksheetQueryHandler(IApplicationDbContext context, ICampusAccess campusAccess, IIdentityService identityService, IUser user)
    {
        _campusAccess = campusAccess;
        _context = context;
        _identityService = identityService;
        _user = user;
    }

    public async Task<HomeworkFileDto> Handle(GetMyHomeworkWorksheetQuery request, CancellationToken cancellationToken)
    {
        var personId = await _identityService.FindPersonIdOfAccountAsync(_user.Id ?? string.Empty)
            ?? throw new ForbiddenAccessException();

        var assignmentId = await StudentHomeworkAccess.RequireOwnAssignmentAsync(_context, _campusAccess, personId, request.AssignmentId, cancellationToken);

        return await WorksheetFiles.DownloadAsync(_context, assignmentId, request.WorksheetId, cancellationToken);
    }
}
