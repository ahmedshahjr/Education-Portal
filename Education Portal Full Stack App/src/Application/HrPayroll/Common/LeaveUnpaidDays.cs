using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;

namespace EducationPortal.Application.HrPayroll.Common;

/// <summary>
/// The part of a leave's billable days that the staff member's paid balance does not cover (EDP-57, EDP-63). A leave type with
/// no allowance set for the year is not limited, so nothing is unpaid. Unpaid leave is unpaid in full. The balance counts the
/// approved leave of the year, so the leave being approved is not in it yet.
/// </summary>
public static class LeaveUnpaidDays
{
    public static async Task<int> CountAsync(IApplicationDbContext context, LeaveApplication leave, CancellationToken cancellationToken)
    {
        if (leave.Type == LeaveType.Unpaid)
        {
            return leave.BillableDays;
        }

        var balances = await LeaveBalanceReader.ReadAsync(context, leave.UserDetailsId, leave.StartDate.Year, cancellationToken);
        var balance = balances.First(b => b.Type == leave.Type);
        if (balance.Allowance is null)
        {
            return 0;
        }

        var paidLeft = Math.Max(0, balance.Remaining ?? 0);
        return Math.Max(0, leave.BillableDays - paidLeft);
    }
}
