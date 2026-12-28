using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.StudentLeaves.Queries.GetStudentLeaveRequests;

/// <summary>
/// The student leave requests of the campuses the signed-in staff member can see (EDP-65), newest first, optionally only one
/// status. Read only. Needs the Parent communication module and the View right; an administrator sees every campus.
/// </summary>
[Authorize(Module = ModuleCode.ParentCommunication, Right = AccessRight.View)]
public record GetStudentLeaveRequestsQuery
{
    public LeaveStatus? Status { get; init; }
}

public record StudentLeaveRequestDto(
    Guid Id,
    Guid StudentId,
    DateOnly StartDate,
    DateOnly EndDate,
    string Reason,
    LeaveStatus Status,
    string? DecisionRemarks);

public class GetStudentLeaveRequestsQueryHandler
{
    private readonly ICampusAccess _campusAccess;
    private readonly IApplicationDbContext _context;

    public GetStudentLeaveRequestsQueryHandler(IApplicationDbContext context, ICampusAccess campusAccess)
    {
        _campusAccess = campusAccess;
        _context = context;
    }

    public async Task<IReadOnlyList<StudentLeaveRequestDto>> Handle(GetStudentLeaveRequestsQuery request, CancellationToken cancellationToken)
    {
        var allowed = await _campusAccess.GetAllowedCampusIdsAsync(ModuleCode.ParentCommunication, AccessRight.View, cancellationToken);

        var query = _context.StudentLeaveRequests.AsNoTracking().AsQueryable();
        if (allowed is not null)
        {
            var campusIds = allowed.ToArray();
            query = query.Where(r => campusIds.Contains(r.CampusId));
        }

        if (request.Status is { } status)
        {
            query = query.Where(r => r.Status == status);
        }

        return await query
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
