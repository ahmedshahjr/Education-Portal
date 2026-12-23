using EducationPortal.Domain.Common;

namespace EducationPortal.Domain.Entities;

/// <summary>
/// One staff member's pay in a monthly payroll run (EDP-59, the table <c>PayrollLines</c>). Created only by
/// <see cref="PayrollRun"/>. Owned by the school (SEC-AUTHZ-03).
/// </summary>
public class PayrollLine : BaseEntity, ITenantOwned
{
    private PayrollLine()
    {
        // For EF Core.
    }

    private PayrollLine(int schoolId, int userDetailsId, decimal basic, decimal unpaidLeave, decimal loanDeductions)
    {
        SchoolId = schoolId;
        UserDetailsId = userDetailsId;
        Basic = basic;
        Allowances = 0m;
        UnpaidLeave = unpaidLeave;
        LoanDeductions = loanDeductions;
        NetPay = Basic + Allowances - UnpaidLeave - LoanDeductions;
    }

    internal static PayrollLine Create(int schoolId, int userDetailsId, decimal basic, decimal unpaidLeave, decimal loanDeductions) =>
        new(schoolId, userDetailsId, basic, unpaidLeave, loanDeductions);

    /// <summary>
    /// The unpaid leave deduction of one month: the basic pay divided by the calendar days of the month, times the unpaid
    /// leave days in that month, rounded to 2 decimals (away from zero).
    /// </summary>
    public static decimal UnpaidLeaveAmount(decimal basic, int unpaidDays, int daysInMonth)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(unpaidDays);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(unpaidDays, daysInMonth);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(daysInMonth);

        return Math.Round(basic * unpaidDays / daysInMonth, 2, MidpointRounding.AwayFromZero);
    }

    public int SchoolId { get; private set; }

    public int PayrollRunId { get; private set; }

    /// <summary>The staff member paid.</summary>
    public int UserDetailsId { get; private set; }

    /// <summary>The monthly salary of the staff member when the run was prepared.</summary>
    public decimal Basic { get; private set; }

    /// <summary>Allowances added to the basic pay. No allowance model exists yet, so this is always 0.</summary>
    public decimal Allowances { get; private set; }

    /// <summary>The deduction for approved unpaid leave days in the month (see <see cref="UnpaidLeaveAmount"/>).</summary>
    public decimal UnpaidLeave { get; private set; }

    /// <summary>The loan instalments due this month, summed.</summary>
    public decimal LoanDeductions { get; private set; }

    /// <summary>Basic pay plus allowances, less the unpaid leave and the loan deductions. Never negative.</summary>
    public decimal NetPay { get; private set; }
}
