using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using EducationPortal.Domain.Leave;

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

    /// <summary>
    /// The first day of the unpaid tail of an approved leave: from this day to its last day, the billable days left are the
    /// unpaid days (EDP-59). The paid balance covers the days before it. Payroll deducts the working days of the tail in each
    /// billing month, so a leave that crosses a month is split by month and each day is deducted once.
    /// </summary>
    public static async Task<DateOnly> UnpaidTailStartAsync(IApplicationDbContext context, LeaveApplication leave, CancellationToken cancellationToken)
    {
        if (leave.UnpaidDays == 0)
        {
            return leave.EndDate.AddDays(1);
        }

        var weekendDays = await LeaveCalendar.WeekendDaysAsync(context, leave.SchoolId, cancellationToken);
        var holidays = await LeaveCalendar.HolidayDaysAsync(context, leave.CampusId, leave.StartDate, leave.EndDate, cancellationToken);

        // The billable days from a start day to the end fall as the start moves later, so search for the earliest start whose
        // days are no more than the unpaid days.
        var low = leave.StartDate;
        var high = leave.EndDate;
        while (low < high)
        {
            var middle = low.AddDays((high.DayNumber - low.DayNumber) / 2);
            if (LeaveDayCounter.Count(middle, leave.EndDate, weekendDays, holidays) <= leave.UnpaidDays)
            {
                high = middle;
            }
            else
            {
                low = middle.AddDays(1);
            }
        }

        return low;
    }
}
