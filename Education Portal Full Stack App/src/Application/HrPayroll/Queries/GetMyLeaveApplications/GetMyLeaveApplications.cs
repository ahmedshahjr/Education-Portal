using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Security;
using EducationPortal.Application.HrPayroll.Common;
using EducationPortal.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.HrPayroll.Queries.GetMyLeaveApplications;

/// <summary>
/// The signed-in person's own leave applications, newest first (EDP-18, Self-Service). The staff member is the person on the
/// signed-in account, never a parameter. Needs the HR and payroll module only.
/// </summary>
[Authorize(Module = ModuleCode.HrPayroll)]
public record GetMyLeaveApplicationsQuery;

public class GetMyLeaveApplicationsQueryHandler
{
    private readonly IApplicationDbContext _context;
    private readonly IIdentityService _identityService;
    private readonly IUser _user;

    public GetMyLeaveApplicationsQueryHandler(IApplicationDbContext context, IIdentityService identityService, IUser user)
    {
        _context = context;
        _identityService = identityService;
        _user = user;
    }

    public async Task<IReadOnlyList<LeaveApplicationDto>> Handle(GetMyLeaveApplicationsQuery request, CancellationToken cancellationToken)
    {
        var personId = await _identityService.FindPersonIdOfAccountAsync(_user.Id ?? string.Empty);
        if (personId is null)
        {
            return [];
        }

        var rows = await _context.LeaveApplications
            .AsNoTracking()
            .Where(l => l.UserDetailsId == personId.Value)
            .OrderByDescending(l => l.StartDate)
            .Select(l => new
            {
                l.PublicId,
                l.CampusId,
                l.Type,
                l.StartDate,
                l.EndDate,
                l.BillableDays,
                l.Reason,
                l.Status,
                l.DecisionRemarks,
                l.UnpaidDays,
            })
            .ToListAsync(cancellationToken);

        var me = await _context.UserDetails
            .AsNoTracking()
            .Where(u => u.Id == personId.Value)
            .Select(u => new { u.PublicId, Name = u.FirstName + " " + u.LastName })
            .SingleAsync(cancellationToken);

        var campusIds = rows.Select(r => r.CampusId).Distinct().ToList();
        var campuses = await _context.Campuses
            .AsNoTracking()
            .Where(c => campusIds.Contains(c.Id))
            .Select(c => new { c.Id, c.PublicId })
            .ToDictionaryAsync(c => c.Id, c => c.PublicId, cancellationToken);

        return rows
            .Select(r => new LeaveApplicationDto(
                r.PublicId,
                me.PublicId,
                me.Name,
                campuses.GetValueOrDefault(r.CampusId),
                r.Type,
                r.StartDate,
                r.EndDate,
                r.BillableDays,
                r.Reason,
                r.Status,
                r.DecisionRemarks,
                // The self-service list does not show the track, which is HR data.
                null,
                r.Type == LeaveType.Unpaid ? r.BillableDays : r.UnpaidDays))
            .ToList();
    }
}
