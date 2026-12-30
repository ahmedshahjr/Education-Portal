using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.HrPayroll.Common;

/// <summary>What the pay of one campus and month is calculated from (EDP-59).</summary>
public sealed record PayrollInputs(
    IReadOnlyList<PayrollRun.StaffPay> Staff,
    IReadOnlyList<PayrollRun.LoanDue> LoanDues,
    IReadOnlyList<PayrollRun.UnpaidLeaveSpell> UnpaidLeave,
    IReadOnlySet<DateOnly> NonWorkingDays,
    IReadOnlyList<decimal> StatutoryRates);

/// <summary>
/// Reads the salaries, loan instalments, unpaid leave, non-working days and statutory rates a draft run is calculated from,
/// for both the first preparation and a recalculation.
/// </summary>
public static class PayrollInputsReader
{
    public static async Task<PayrollInputs> ReadAsync(IApplicationDbContext context, int schoolId, int campusId, DateOnly month, CancellationToken cancellationToken)
    {
        var staff = await context.StaffProfiles
            .AsNoTracking()
            .Where(s => s.CampusId == campusId && s.MonthlySalary != null)
            .Select(s => new PayrollRun.StaffPay(s.UserDetailsId, s.MonthlySalary!.Value, s.MonthlyAllowance))
            .ToListAsync(cancellationToken);

        var staffIds = staff.Select(s => s.UserDetailsId).ToHashSet();
        var dues = await context.EmployeeLoans
            .AsNoTracking()
            .Include("_installments")
            .Where(l => l.CampusId == campusId && l.Status == EmployeeLoanStatus.Active)
            .ToListAsync(cancellationToken);

        var loanDues = dues
            .Where(l => staffIds.Contains(l.UserDetailsId))
            .SelectMany(l => l.Installments
                .Where(i => i.DueMonth == month && !i.IsRecovered)
                .Select(i => new PayrollRun.LoanDue(l.UserDetailsId, i.Id, i.Amount)))
            .ToList();

        var monthEnd = month.AddMonths(1).AddDays(-1);
        var nonWorkingDays = await NonWorkingDaysAsync(context, schoolId, campusId, month, monthEnd, cancellationToken);
        var statutoryRates = await StatutoryRatesAsync(context, schoolId, cancellationToken);
        var unpaidLeave = await context.LeaveApplications
            .AsNoTracking()
            .Where(l => l.CampusId == campusId
                && l.Type == LeaveType.Unpaid
                && l.Status == LeaveStatus.Approved
                && l.StartDate <= monthEnd
                && l.EndDate >= month)
            .Select(l => new PayrollRun.UnpaidLeaveSpell(l.UserDetailsId, l.StartDate, l.EndDate))
            .ToListAsync(cancellationToken);

        // Days of an approved paid-type leave beyond the staff member's balance are unpaid too (EDP-59): the tail of the leave.
        var partlyUnpaid = await context.LeaveApplications
            .AsNoTracking()
            .Where(l => l.CampusId == campusId
                && l.Type != LeaveType.Unpaid
                && l.UnpaidDays > 0
                && l.Status == LeaveStatus.Approved
                && l.StartDate <= monthEnd
                && l.EndDate >= month)
            .ToListAsync(cancellationToken);
        foreach (var leave in partlyUnpaid)
        {
            var tailStart = await LeaveUnpaidDays.UnpaidTailStartAsync(context, leave, cancellationToken);
            unpaidLeave.Add(new PayrollRun.UnpaidLeaveSpell(leave.UserDetailsId, tailStart, leave.EndDate));
        }

        return new PayrollInputs(staff, loanDues, unpaidLeave, nonWorkingDays, statutoryRates);
    }

    /// <summary>
    /// The days of the month that are not working days: the weekend days of the school's country (Saturday and Sunday when the
    /// school has no country) and the school holidays of the campus that apply to staff.
    /// </summary>
    private static async Task<IReadOnlySet<DateOnly>> NonWorkingDaysAsync(IApplicationDbContext context, int schoolId, int campusId, DateOnly month, DateOnly monthEnd, CancellationToken cancellationToken)
    {
        var countryId = await context.Schools.Where(s => s.Id == schoolId).Select(s => s.CountryId).SingleAsync(cancellationToken);
        var country = countryId is null
            ? null
            : await context.Countries.AsNoTracking().FirstOrDefaultAsync(c => c.Id == countryId, cancellationToken);
        var weekend = country is { WeekendDays.Count: > 0 } ? country.WeekendDays.ToHashSet() : new HashSet<DayOfWeek> { DayOfWeek.Saturday, DayOfWeek.Sunday };

        var days = new HashSet<DateOnly>();
        for (var day = month; day <= monthEnd; day = day.AddDays(1))
        {
            if (weekend.Contains(day.DayOfWeek))
            {
                days.Add(day);
            }
        }

        var holidays = await context.Holidays
            .AsNoTracking()
            .Where(h => h.CampusId == campusId && h.StartDate <= monthEnd && h.EndDate >= month && h.AppliesTo != HolidayAudience.Students)
            .Select(h => new { h.StartDate, h.EndDate })
            .ToListAsync(cancellationToken);
        foreach (var holiday in holidays)
        {
            var first = holiday.StartDate > month ? holiday.StartDate : month;
            var last = holiday.EndDate < monthEnd ? holiday.EndDate : monthEnd;
            for (var day = first; day <= last; day = day.AddDays(1))
            {
                days.Add(day);
            }
        }

        return days;
    }

    /// <summary>The active statutory rates of the school's country pack, in percent. A school with no pack, or a pack with no rate, deducts nothing.</summary>
    private static async Task<IReadOnlyList<decimal>> StatutoryRatesAsync(IApplicationDbContext context, int schoolId, CancellationToken cancellationToken)
    {
        var packCode = await context.Schools.Where(s => s.Id == schoolId).Select(s => s.CountryPackCode).SingleAsync(cancellationToken);
        if (string.IsNullOrEmpty(packCode))
        {
            return [];
        }

        return await context.CountryPackStatutoryRates
            .AsNoTracking()
            .Where(r => r.PackCode == packCode && r.IsActive)
            .Select(r => r.RatePercent)
            .ToListAsync(cancellationToken);
    }
}
