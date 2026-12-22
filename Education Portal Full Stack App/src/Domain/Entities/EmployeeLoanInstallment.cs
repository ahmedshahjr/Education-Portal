using EducationPortal.Domain.Common;

namespace EducationPortal.Domain.Entities;

/// <summary>
/// One monthly instalment of an approved employee loan (EDP-58). Created only by <see cref="EmployeeLoan"/> when the loan
/// is approved. Owned by the school (SEC-AUTHZ-03).
/// </summary>
public class EmployeeLoanInstallment : BaseEntity, ITenantOwned
{
    private EmployeeLoanInstallment()
    {
        // For EF Core.
    }

    private EmployeeLoanInstallment(int schoolId, int number, DateOnly dueMonth, decimal amount)
    {
        SchoolId = schoolId;
        Number = number;
        DueMonth = dueMonth;
        Amount = amount;
    }

    internal static EmployeeLoanInstallment Create(int schoolId, int number, DateOnly dueMonth, decimal amount)
        => new(schoolId, number, dueMonth, amount);

    public int SchoolId { get; private set; }

    public int LoanId { get; private set; }

    /// <summary>1 for the first instalment, which carries any rounding remainder.</summary>
    public int Number { get; private set; }

    /// <summary>The first day of the month the instalment is recovered in.</summary>
    public DateOnly DueMonth { get; private set; }

    public decimal Amount { get; private set; }

    /// <summary>True once an approved payroll run has deducted the instalment (EDP-59).</summary>
    public bool IsRecovered { get; private set; }

    /// <summary>Marks the instalment recovered by an approved payroll run. Once only.</summary>
    public void MarkRecovered()
    {
        if (IsRecovered)
        {
            throw new InvalidOperationException("The instalment is already recovered.");
        }

        IsRecovered = true;
    }
}
