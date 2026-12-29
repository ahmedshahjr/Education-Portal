using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Application.HrPayroll.Common;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using EducationPortal.Domain.Leave;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.HrPayroll.Queries.GetLeaveApplicationDetail;

/// <summary>
/// One leave application with how its calendar days split into weekend, holiday and sandwiched days (EDP-57), and its
/// decision and cancellation reasons. Needs the View right on HR and payroll and the leave's campus.
/// </summary>
[Authorize(Module = ModuleCode.HrPayroll, Right = AccessRight.View)]
public record GetLeaveApplicationDetailQuery
{
    /// <summary>The school's public id. The master tenant must send it; a school user may leave it out.</summary>
    public Guid? SchoolId { get; init; }

    /// <summary>The leave application's public id.</summary>
    public Guid LeaveId { get; init; }
}

public class GetLeaveApplicationDetailQueryHandler
{
    private readonly ICampusAccess _campusAccess;
    private readonly IApplicationDbContext _context;
    private readonly ICurrentTenant _tenant;
    private readonly IIdentityService _identity;

    public GetLeaveApplicationDetailQueryHandler(IApplicationDbContext context, ICurrentTenant tenant, ICampusAccess campusAccess, IIdentityService identity)
    {
        _campusAccess = campusAccess;
        _context = context;
        _identity = identity;
        _tenant = tenant;
    }

    public async Task<LeaveApplicationDetailDto> Handle(GetLeaveApplicationDetailQuery request, CancellationToken cancellationToken)
    {
        var schoolId = await SchoolScope.ResolveAsync(_context, _tenant, request.SchoolId, cancellationToken);
        var leaveId = await _context.LeaveApplications.Where(l => l.SchoolId == schoolId).ResolveIdAsync(request.LeaveId, cancellationToken);
        var leave = await _context.LeaveApplications.AsNoTracking().FirstAsync(l => l.Id == leaveId, cancellationToken);
        await _campusAccess.EnsureCampusAsync(leave.CampusId, ModuleCode.HrPayroll, AccessRight.View, cancellationToken);

        var weekendDays = await LeaveCalendar.WeekendDaysAsync(_context, schoolId, cancellationToken);
        var holidays = await LeaveCalendar.HolidayDaysAsync(_context, leave.CampusId, leave.StartDate, leave.EndDate, cancellationToken);
        var days = LeaveDayBreakdown.Of(leave.StartDate, leave.EndDate, weekendDays, holidays);

        var campusId = await _context.Campuses.Where(c => c.Id == leave.CampusId).Select(c => c.PublicId).SingleAsync(cancellationToken);
        var person = await _context.UserDetails.AsNoTracking()
            .Where(u => u.Id == leave.UserDetailsId)
            .Select(u => new { u.PublicId, u.FirstName, u.LastName })
            .SingleAsync(cancellationToken);
        var track = await _context.StaffProfiles.AsNoTracking()
            .Where(p => p.UserDetailsId == leave.UserDetailsId)
            .Select(p => (StaffTrack?)p.Track)
            .FirstOrDefaultAsync(cancellationToken);

        var dto = new LeaveApplicationDto(
            leave.PublicId,
            person.PublicId,
            $"{person.FirstName} {person.LastName}",
            campusId,
            leave.Type,
            leave.StartDate,
            leave.EndDate,
            leave.BillableDays,
            leave.Reason,
            leave.Status,
            leave.DecisionRemarks,
            track,
            leave.Type == LeaveType.Unpaid ? leave.BillableDays : leave.UnpaidDays);

        var balances = await LeaveBalanceReader.ReadAsync(_context, leave.UserDetailsId, leave.StartDate.Year, cancellationToken);

        return new LeaveApplicationDetailDto(
            dto,
            days.CalendarDays,
            days.WeekendDays,
            days.HolidayDays,
            days.SandwichedDays,
            leave.CancellationReason,
            await NameOfAccountAsync(leave.DecidedBy, cancellationToken),
            leave.DecidedAt,
            await NameOfAccountAsync(leave.CancelledBy, cancellationToken),
            leave.CancelledAt,
            balances.Single(b => b.Type == leave.Type).Remaining);
    }

    /// <summary>The name of the staff member behind a signed-in account, or null when the account has no staff record.</summary>
    private async Task<string?> NameOfAccountAsync(string? accountId, CancellationToken cancellationToken)
    {
        if (string.IsNullOrEmpty(accountId))
        {
            return null;
        }

        var personId = await _identity.FindPersonIdOfAccountAsync(accountId);
        if (personId is null)
        {
            return null;
        }

        return await _context.UserDetails
            .AsNoTracking()
            .Where(u => u.Id == personId)
            .Select(u => u.FirstName + " " + u.LastName)
            .FirstOrDefaultAsync(cancellationToken);
    }
}
