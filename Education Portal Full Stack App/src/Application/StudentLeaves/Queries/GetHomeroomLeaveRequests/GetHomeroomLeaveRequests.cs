using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Application.StudentLeaves.Common;
using EducationPortal.Application.StudentLeaves.Queries.GetStudentLeaveRequests;
using EducationPortal.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.StudentLeaves.Queries.GetHomeroomLeaveRequests;

/// <summary>
/// The leave requests of the students on the rosters of the signed-in teacher's homeroom sections (EDP-63), newest first. Read only.
/// Needs the Attendance module and the View right. An account with no linked person sees none.
/// </summary>
[Authorize(Module = ModuleCode.Attendance, Right = AccessRight.View)]
public record GetHomeroomLeaveRequestsQuery;

public class GetHomeroomLeaveRequestsQueryHandler
{
    private readonly IApplicationDbContext _context;
    private readonly IIdentityService _identityService;
    private readonly IUser _user;

    public GetHomeroomLeaveRequestsQueryHandler(IApplicationDbContext context, IIdentityService identityService, IUser user)
    {
        _context = context;
        _identityService = identityService;
        _user = user;
    }

    public async Task<IReadOnlyList<StudentLeaveRequestDto>> Handle(GetHomeroomLeaveRequestsQuery request, CancellationToken cancellationToken)
    {
        if (_user.Id is null || await _identityService.FindPersonIdOfAccountAsync(_user.Id) is not { } teacherId)
        {
            return [];
        }

        var rosterStudentIds = HomeroomLeaveAccess.HomeroomStudentIds(_context, teacherId);

        return await _context.StudentLeaveRequests.AsNoTracking()
            .Where(r => rosterStudentIds.Contains(r.StudentUserDetailsId))
            .Join(_context.UserDetails.AsNoTracking(), r => r.StudentUserDetailsId, u => u.Id, (r, u) => new { r, u })
            .OrderByDescending(x => x.r.StartDate)
            .ThenByDescending(x => x.r.Id)
            .Select(x => new StudentLeaveRequestDto(
                x.r.PublicId,
                x.u.PublicId,
                x.r.StartDate,
                x.r.EndDate,
                x.r.Reason,
                x.r.Status,
                x.r.DecisionRemarks))
            .ToListAsync(cancellationToken);
    }
}
