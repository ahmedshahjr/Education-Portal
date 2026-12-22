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

    private PayrollLine(int schoolId, int userDetailsId, decimal basic, decimal loanDeductions)
    {
        SchoolId = schoolId;
        UserDetailsId = userDetailsId;
        Basic = basic;
        LoanDeductions = loanDeductions;
        NetPay = basic - loanDeductions;
    }

    internal static PayrollLine Create(int schoolId, int userDetailsId, decimal basic, decimal loanDeductions) =>
        new(schoolId, userDetailsId, basic, loanDeductions);

    public int SchoolId { get; private set; }

    public int PayrollRunId { get; private set; }

    /// <summary>The staff member paid.</summary>
    public int UserDetailsId { get; private set; }

    /// <summary>The monthly salary of the staff member when the run was prepared.</summary>
    public decimal Basic { get; private set; }

    /// <summary>The loan instalments due this month, summed.</summary>
    public decimal LoanDeductions { get; private set; }

    /// <summary>Basic pay less the loan deductions. Never negative.</summary>
    public decimal NetPay { get; private set; }
}
