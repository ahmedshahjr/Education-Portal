using EducationPortal.Domain.Common;
using EducationPortal.Domain.Enums;

namespace EducationPortal.Domain.Entities;

/// <summary>
/// A monthly payroll run of one campus (EDP-59, the table <c>PayrollRuns</c>). HR prepares it as a draft from the staff with a
/// salary and the loan instalments due that month; a second person approves it, which makes it immutable and recovers the
/// instalments. One run per campus and billing month. The run is owned by the school (SEC-AUTHZ-03) and the campus is
/// checked by the use cases (ICampusAccess). Never hard-deleted.
/// </summary>
public class PayrollRun : BaseAuditableEntity, ITenantOwned
{
    public const int PreparedByMaxLength = 450;

    private readonly List<PayrollLine> _lines = [];
    private readonly List<PayrollLoanRecovery> _loanRecoveries = [];

    private PayrollRun()
    {
        // For EF Core.
        PreparedBy = string.Empty;
    }

    private PayrollRun(int schoolId, int campusId, DateOnly billingMonth, string preparedBy)
    {
        SchoolId = schoolId;
        CampusId = campusId;
        BillingMonth = billingMonth;
        PreparedBy = preparedBy;
        Status = PayrollRunStatus.Draft;
    }

    /// <summary>
    /// Prepares a draft run. <paramref name="staff"/> is every staff member of the campus with a salary; <paramref name="loanDues"/>
    /// are the instalments due in the billing month. A loan due for someone who is not on the staff list is refused, and so
    /// is a person whose loan deductions would be more than their basic pay.
    /// </summary>
    public static PayrollRun Prepare(
        int schoolId,
        int campusId,
        DateOnly billingMonth,
        string preparedBy,
        IReadOnlyList<StaffPay> staff,
        IReadOnlyList<LoanDue> loanDues)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(schoolId);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(campusId);
        ArgumentException.ThrowIfNullOrWhiteSpace(preparedBy);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(preparedBy.Length, PreparedByMaxLength, nameof(preparedBy));

        var month = new DateOnly(billingMonth.Year, billingMonth.Month, 1);
        if (staff.Count == 0)
        {
            throw new InvalidOperationException("No staff member on this campus has a salary to pay.");
        }

        if (staff.Select(s => s.UserDetailsId).Distinct().Count() != staff.Count)
        {
            throw new ArgumentException("A staff member appears twice on the payroll.", nameof(staff));
        }

        var run = new PayrollRun(schoolId, campusId, month, preparedBy);
        foreach (var person in staff)
        {
            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(person.Basic, nameof(staff));
            var dues = loanDues.Where(d => d.UserDetailsId == person.UserDetailsId).ToList();
            var deducted = dues.Sum(d => d.Amount);
            if (deducted > person.Basic)
            {
                throw new InvalidOperationException("Loan deductions are more than the basic pay of a staff member.");
            }

            run._lines.Add(PayrollLine.Create(schoolId, person.UserDetailsId, person.Basic, deducted));
            foreach (var due in dues)
            {
                run._loanRecoveries.Add(PayrollLoanRecovery.Create(schoolId, due.UserDetailsId, due.InstallmentId, due.Amount));
            }
        }

        if (loanDues.Any(d => staff.All(s => s.UserDetailsId != d.UserDetailsId)))
        {
            throw new ArgumentException("A loan is due for someone who is not on the payroll.", nameof(loanDues));
        }

        return run;
    }

    public int SchoolId { get; private set; }

    public int CampusId { get; private set; }

    /// <summary>The first day of the billing month.</summary>
    public DateOnly BillingMonth { get; private set; }

    public PayrollRunStatus Status { get; private set; }

    /// <summary>The identity of the person who prepared the run. That person can never approve it.</summary>
    public string PreparedBy { get; private set; }

    /// <summary>The second person who approved the run. Never the preparer.</summary>
    public string? ApprovedBy { get; private set; }

    public DateTimeOffset? ApprovedAt { get; private set; }

    /// <summary>The accountant who marked the run as paid out. Set once, when the run is disbursed.</summary>
    public string? DisbursedBy { get; private set; }

    public DateTimeOffset? DisbursedAt { get; private set; }

    /// <summary>True once the run is approved or later: its figures are final and it has payslips and a bank file.</summary>
    public bool IsLocked => Status is PayrollRunStatus.Approved or PayrollRunStatus.Disbursed;

    public IReadOnlyList<PayrollLine> Lines => _lines.AsReadOnly();

    public IReadOnlyList<PayrollLoanRecovery> LoanRecoveries => _loanRecoveries.AsReadOnly();

    public decimal TotalBasic => _lines.Sum(l => l.Basic);

    public decimal TotalDeductions => _lines.Sum(l => l.LoanDeductions);

    public decimal TotalNet => _lines.Sum(l => l.NetPay);

    /// <summary>Approves a draft run. The preparer is refused, and an approved run is never approved again.</summary>
    public void Approve(string deciderUserId, DateTimeOffset approvedAt)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(deciderUserId);
        if (Status != PayrollRunStatus.Draft)
        {
            throw new InvalidOperationException("Only a draft payroll run can be approved.");
        }

        if (string.Equals(deciderUserId, PreparedBy, StringComparison.Ordinal))
        {
            throw new InvalidOperationException("The person who prepared a payroll run cannot approve it.");
        }

        Status = PayrollRunStatus.Approved;
        ApprovedBy = deciderUserId;
        ApprovedAt = approvedAt;
    }

    /// <summary>Marks an approved run as disbursed (paid out). A draft run is refused, and a disbursed run is never disbursed again.</summary>
    public void Disburse(string disburserUserId, DateTimeOffset disbursedAt)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(disburserUserId);
        if (Status != PayrollRunStatus.Approved)
        {
            throw new InvalidOperationException("Only an approved payroll run can be disbursed.");
        }

        Status = PayrollRunStatus.Disbursed;
        DisbursedBy = disburserUserId;
        DisbursedAt = disbursedAt;
    }

    /// <summary>A staff member's basic pay for the month.</summary>
    public readonly record struct StaffPay(int UserDetailsId, decimal Basic);

    /// <summary>A loan instalment due in the month, with the staff member who repays it.</summary>
    public readonly record struct LoanDue(int UserDetailsId, int InstallmentId, decimal Amount);
}
