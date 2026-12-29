using EducationPortal.Application.AcademicCalendar.Common;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.HrPayroll.Queries.GetStaffRoster;

/// <summary>
/// The staff of one campus who have no attendance mark for a day yet, with their shift, so HR marks only the exceptions and
/// saves the register (EDP-56). Staff who joined later or have left by that day are not listed. Someone on approved leave is
/// suggested as on leave. Needs the View right on HR and payroll for the campus.
/// </summary>
[Authorize(Module = ModuleCode.HrPayroll, Right = AccessRight.View)]
public record GetStaffRosterQuery
{
    /// <summary>The school's public id. The master tenant must send it; a school user may leave it out.</summary>
    public Guid? SchoolId { get; init; }

    public Guid CampusId { get; init; }

    public DateOnly Date { get; init; }
}

public class GetStaffRosterQueryValidator : AbstractValidator<GetStaffRosterQuery>
{
    public GetStaffRosterQueryValidator()
    {
        RuleFor(q => q.CampusId).NotEmpty();
    }
}

public class GetStaffRosterQueryHandler
{
    private readonly ICampusAccess _campusAccess;
    private readonly IApplicationDbContext _context;
    private readonly ICurrentTenant _tenant;

    public GetStaffRosterQueryHandler(IApplicationDbContext context, ICurrentTenant tenant, ICampusAccess campusAccess)
    {
        _campusAccess = campusAccess;
        _context = context;
        _tenant = tenant;
    }

    public async Task<IReadOnlyList<StaffRosterEntryDto>> Handle(GetStaffRosterQuery request, CancellationToken cancellationToken)
    {
        var schoolId = await SchoolScope.ResolveAsync(_context, _tenant, request.SchoolId, cancellationToken);
        var campusId = await _context.Campuses.Where(c => c.SchoolId == schoolId).ResolveIdAsync(request.CampusId, cancellationToken);
        await _campusAccess.EnsureCampusAsync(campusId, ModuleCode.HrPayroll, AccessRight.View, cancellationToken);
        var date = request.Date;

        var rows = await _context.StaffProfiles
            .AsNoTracking()
            .Where(p => p.CampusId == campusId && p.JoiningDate <= date)
            .Where(p => !_context.StaffAttendances.Any(a => a.UserDetailsId == p.UserDetailsId && a.Date == date))
            .Where(p => !_context.ExitClearances.Any(e => e.StaffUserDetailsId == p.UserDetailsId && e.ExitDate < date))
            .Join(
                _context.UserDetails,
                p => p.UserDetailsId,
                u => u.Id,
                (p, u) => new
                {
                    u.PublicId,
                    u.FirstName,
                    u.LastName,
                    p.EmployeeCode,
                    p.ShiftRoster,
                    OnLeave = _context.LeaveApplications.Any(l => l.UserDetailsId == p.UserDetailsId
                        && l.Status == LeaveStatus.Approved && l.StartDate <= date && l.EndDate >= date),
                })
            .OrderBy(r => r.FirstName)
            .ThenBy(r => r.LastName)
            .ToListAsync(cancellationToken);

        return rows
            .Select(r => new StaffRosterEntryDto(r.PublicId, $"{r.FirstName} {r.LastName}", r.EmployeeCode, r.ShiftRoster, r.OnLeave))
            .ToList();
    }
}

/// <summary>One staff member still to be marked for the day.</summary>
public record StaffRosterEntryDto(Guid StaffId, string StaffName, string EmployeeCode, ShiftRoster? Shift, bool OnLeave);
