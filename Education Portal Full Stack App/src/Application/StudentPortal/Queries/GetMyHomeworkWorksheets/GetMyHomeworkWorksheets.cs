using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Security;
using EducationPortal.Application.Homework.Common;
using EducationPortal.Domain.Enums;

namespace EducationPortal.Application.StudentPortal.Queries.GetMyHomeworkWorksheets;

/// <summary>The worksheets of one homework of the student's own class (EDP-64). Needs the LMS module and the View right.</summary>
[Authorize(Module = ModuleCode.Lms, Right = AccessRight.View)]
public record GetMyHomeworkWorksheetsQuery
{
    public Guid AssignmentId { get; init; }
}

/// <summary>Lists the teacher's worksheets for a homework only when the student is enrolled in its class and may view the campus.</summary>
public class GetMyHomeworkWorksheetsQueryHandler
{
    private readonly ICampusAccess _campusAccess;
    private readonly IApplicationDbContext _context;
    private readonly IIdentityService _identityService;
    private readonly IUser _user;

    public GetMyHomeworkWorksheetsQueryHandler(IApplicationDbContext context, ICampusAccess campusAccess, IIdentityService identityService, IUser user)
    {
        _campusAccess = campusAccess;
        _context = context;
        _identityService = identityService;
        _user = user;
    }

    public async Task<IReadOnlyList<HomeworkFileInfoDto>> Handle(GetMyHomeworkWorksheetsQuery request, CancellationToken cancellationToken)
    {
        var personId = await _identityService.FindPersonIdOfAccountAsync(_user.Id ?? string.Empty)
            ?? throw new ForbiddenAccessException();

        var assignmentId = await StudentHomeworkAccess.RequireOwnAssignmentAsync(_context, _campusAccess, personId, request.AssignmentId, cancellationToken);

        return await WorksheetFiles.ListAsync(_context, assignmentId, cancellationToken);
    }
}
