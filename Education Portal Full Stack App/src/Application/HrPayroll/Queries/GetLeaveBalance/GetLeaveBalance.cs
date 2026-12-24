using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Security;
using EducationPortal.Application.Common.Models;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.HrPayroll.Queries.GetLeaveBalance;

/// <summary>One leave type's balance for a staff member in a year (EDP-63). Allowance and balance are null when HR has set no allowance.</summary>
public record LeaveBalanceDto(LeaveType Type, int? Allowance, int Used, int? Remaining);

/// <summary>
/// The leave balance of a staff member for each leave type in a year (EDP-63): the allowance minus the approved leave days
/// that start in that year. Needs the View right on HR and payroll and the campus the staff member is recorded on.
/// </summary>
[Authorize(Module = ModuleCode.HrPayroll, Right = AccessRight.View)]
public record GetLeaveBalanceQuery
{
    /// <summary>The school's public id. The master tenant must send it; a school user may leave it out.</summary>
    public Guid? SchoolId { get; init; }

    /// <summary>The staff member's public id.</summary>
    public Guid StaffId { get; init; }

    /// <summary>The campus the staff member is recorded on. Campus access is checked on it.</summary>
    public Guid CampusId { get; init; }

    public int Year { get; init; }
}

public class GetLeaveBalanceQueryValidator : AbstractValidator<GetLeaveBalanceQuery>
{
    public GetLeaveBalanceQueryValidator()
    {
        RuleFor(q => q.StaffId).NotEmpty();
        RuleFor(q => q.CampusId).NotEmpty();
        RuleFor(q => q.Year).InclusiveBetween(LeaveAllowance.MinYear, LeaveAllowance.MaxYear);
    }
}

public class GetLeaveBalanceQueryHandler
{
    private readonly ICampusAccess _campusAccess;
    private readonly IApplicationDbContext _context;
    private readonly ICurrentTenant _tenant;

    public GetLeaveBalanceQueryHandler(IApplicationDbContext context, ICurrentTenant tenant, ICampusAccess campusAccess)
    {
        _campusAccess = campusAccess;
        _context = context;
        _tenant = tenant;
    }

    public async Task<IReadOnlyList<LeaveBalanceDto>> Handle(GetLeaveBalanceQuery request, CancellationToken cancellationToken)
    {
        var schoolId = await SchoolScope.ResolveAsync(_context, _tenant, request.SchoolId, cancellationToken);
        var campusId = await _context.Campuses.Where(c => c.SchoolId == schoolId).ResolveIdAsync(request.CampusId, cancellationToken);
        await _campusAccess.EnsureCampusAsync(campusId, ModuleCode.HrPayroll, AccessRight.View, cancellationToken);
        var staffId = await _context.UserDetails.Where(u => u.SchoolId == schoolId).ResolveIdAsync(request.StaffId, cancellationToken);

        var yearStart = new DateOnly(request.Year, 1, 1);
        var yearEnd = new DateOnly(request.Year, 12, 31);

        var allowances = await _context.LeaveAllowances
            .AsNoTracking()
            .Where(a => a.UserDetailsId == staffId && a.Year == request.Year)
            .Select(a => new { a.Type, a.Days })
            .ToDictionaryAsync(a => a.Type, a => a.Days, cancellationToken);

        var used = await _context.LeaveApplications
            .AsNoTracking()
            .Where(l => l.UserDetailsId == staffId
                && l.Status == LeaveStatus.Approved
                && l.StartDate >= yearStart
                && l.StartDate <= yearEnd)
            .GroupBy(l => l.Type)
            .Select(g => new { Type = g.Key, Days = g.Sum(l => l.BillableDays) })
            .ToDictionaryAsync(g => g.Type, g => g.Days, cancellationToken);

        return Enum.GetValues<LeaveType>()
            .Select(type =>
            {
                var usedDays = used.GetValueOrDefault(type);
                var allowance = allowances.TryGetValue(type, out var days) ? (int?)days : null;
                return new LeaveBalanceDto(type, allowance, usedDays, allowance - usedDays);
            })
            .ToList();
    }
}
