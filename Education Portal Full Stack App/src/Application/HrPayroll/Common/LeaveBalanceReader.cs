using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.HrPayroll.Queries.GetLeaveBalance;
using EducationPortal.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.HrPayroll.Common;

/// <summary>
/// The leave balance of one staff member for each leave type in a year (EDP-63): the allowance minus the approved leave days
/// that start in that year. Shared by the HR read (the staff member chosen) and the self-service read (the signed-in person),
/// so the two always agree. The caller has already checked the rights.
/// </summary>
public static class LeaveBalanceReader
{
    public static async Task<IReadOnlyList<LeaveBalanceDto>> ReadAsync(IApplicationDbContext context, int staffId, int year, CancellationToken cancellationToken)
    {
    var yearStart = new DateOnly(year, 1, 1);
    var yearEnd = new DateOnly(year, 12, 31);

    var allowances = await context.LeaveAllowances
        .AsNoTracking()
        .Where(a => a.UserDetailsId == staffId && a.Year == year)
        .Select(a => new { a.Type, a.Days })
        .ToDictionaryAsync(a => a.Type, a => a.Days, cancellationToken);

    var used = await context.LeaveApplications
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
