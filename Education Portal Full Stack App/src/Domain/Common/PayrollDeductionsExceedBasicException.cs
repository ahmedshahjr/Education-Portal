namespace EducationPortal.Domain.Common;

/// <summary>
/// A payroll run cannot be prepared because a staff member's deductions are more than their basic pay (EDP-59). It has its
/// own type so the use case can turn exactly this refusal into a validation error.
/// </summary>
public sealed class PayrollDeductionsExceedBasicException : InvalidOperationException
{
    public PayrollDeductionsExceedBasicException()
        : base("The deductions of a staff member are more than their basic pay.")
    {
    }
}
