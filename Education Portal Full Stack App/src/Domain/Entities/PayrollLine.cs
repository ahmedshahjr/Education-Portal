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

    private PayrollLine(int schoolId, int userDetailsId, decimal basic, decimal allowances, decimal unpaidLeave, decimal loanDeductions, decimal statutoryDeductions)
    {
        SchoolId = schoolId;
        UserDetailsId = userDetailsId;
        Basic = basic;
        Allowances = allowances;
        UnpaidLeave = unpaidLeave;
        LoanDeductions = loanDeductions;
        StatutoryDeductions = statutoryDeductions;
        NetPay = Basic + Allowances - UnpaidLeave - LoanDeductions - StatutoryDeductions;
    }

    internal static PayrollLine Create(int schoolId, int userDetailsId, decimal basic, decimal allowances, decimal unpaidLeave, decimal loanDeductions, decimal statutoryDeductions) =>
        new(schoolId, userDetailsId, basic, allowances, unpaidLeave, loanDeductions, statutoryDeductions);

    /// <summary>
    /// The unpaid leave deduction of one month: the basic pay divided by the working days of the month, times the unpaid
    /// working days, rounded to 2 decimals (away from zero). A month with no working day deducts nothing.
    /// </summary>
    public static decimal UnpaidLeaveAmount(decimal basic, int unpaidWorkingDays, int workingDaysInMonth)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(unpaidWorkingDays);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(unpaidWorkingDays, workingDaysInMonth);
        if (workingDaysInMonth == 0)
        {
            return 0m;
        }

        return Math.Round(basic * unpaidWorkingDays / workingDaysInMonth, 2, MidpointRounding.AwayFromZero);
    }

    /// <summary>
    /// The statutory deductions of one month: each active rate of the pack as a percentage of basic pay, summed and rounded to
    /// 2 decimals (away from zero). No rate configured means 0.
    /// </summary>
    public static decimal StatutoryAmount(decimal basic, IEnumerable<decimal> ratePercents)
    {
        var total = ratePercents.Sum(rate => basic * rate / 100m);
        return Math.Round(total, 2, MidpointRounding.AwayFromZero);
    }

    public int SchoolId { get; private set; }

    public int PayrollRunId { get; private set; }

    /// <summary>The staff member paid.</summary>
    public int UserDetailsId { get; private set; }

    /// <summary>The monthly salary of the staff member when the run was prepared.</summary>
    public decimal Basic { get; private set; }

    /// <summary>The monthly allowance of the staff member, copied from the staff profile when the run is prepared.</summary>
    public decimal Allowances { get; private set; }

    /// <summary>The deduction for approved unpaid leave days in the month (see <see cref="UnpaidLeaveAmount"/>).</summary>
    public decimal UnpaidLeave { get; private set; }

    /// <summary>The loan instalments due this month, summed.</summary>
    public decimal LoanDeductions { get; private set; }

    /// <summary>The statutory deductions of the country pack (see <see cref="StatutoryAmount"/>). 0 when the pack has no rate.</summary>
    public decimal StatutoryDeductions { get; private set; }

    /// <summary>Basic pay plus allowances, less the unpaid leave, the loan and the statutory deductions. Never negative.</summary>
    public decimal NetPay { get; private set; }
}
