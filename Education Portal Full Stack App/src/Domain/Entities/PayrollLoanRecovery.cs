using EducationPortal.Domain.Common;

namespace EducationPortal.Domain.Entities;

/// <summary>
/// One loan instalment that a payroll run recovers (EDP-59, the table <c>PayrollLoanRecoveries</c>). The instalment is
/// marked recovered only when the run is approved, so a draft never double-counts it. Created only by <see cref="PayrollRun"/>.
/// Owned by the school (SEC-AUTHZ-03).
/// </summary>
public class PayrollLoanRecovery : BaseEntity, ITenantOwned
{
    private PayrollLoanRecovery()
    {
        // For EF Core.
    }

    private PayrollLoanRecovery(int schoolId, int userDetailsId, int employeeLoanInstallmentId, decimal amount)
    {
        SchoolId = schoolId;
        UserDetailsId = userDetailsId;
        EmployeeLoanInstallmentId = employeeLoanInstallmentId;
        Amount = amount;
    }

    internal static PayrollLoanRecovery Create(int schoolId, int userDetailsId, int employeeLoanInstallmentId, decimal amount) =>
        new(schoolId, userDetailsId, employeeLoanInstallmentId, amount);

    public int SchoolId { get; private set; }

    public int PayrollRunId { get; private set; }

    public int UserDetailsId { get; private set; }

    public int EmployeeLoanInstallmentId { get; private set; }

    public decimal Amount { get; private set; }
}
