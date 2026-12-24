using EducationPortal.Domain.Common;
using EducationPortal.Domain.Enums;

namespace EducationPortal.Domain.Entities;

/// <summary>
/// The payroll outbox for the general ledger (EDP-59, the table <c>PayrollPostings</c>). Approving a run writes one row in the
/// same save. The ledger job then posts one balanced journal entry (salaries expense against the staff loans recovered, the
/// salaries payable for the net pay) and links it here, so a run is posted exactly once. A failed row keeps its reason and
/// is retried. Owned by the school (SEC-AUTHZ-03).
/// </summary>
public class PayrollPosting : BaseAuditableEntity, ITenantOwned
{
    public const int ErrorMaxLength = 200;

    private PayrollPosting()
    {
        // For EF Core.
    }

    /// <summary>Queues the ledger entry of an approved run. Basic pay is the expense, the loan deductions and net pay the credits.</summary>
    public static PayrollPosting Queue(PayrollRun run)
    {
        ArgumentNullException.ThrowIfNull(run);
        if (run.Status != Enums.PayrollRunStatus.Approved)
        {
            throw new InvalidOperationException("Only an approved payroll run is posted to the ledger.");
        }

        return new PayrollPosting
        {
            SchoolId = run.SchoolId,
            CampusId = run.CampusId,
            Run = run,
            Gross = run.TotalGross,
            Deductions = run.TotalDeductions,
            StatutoryDeductions = run.TotalStatutoryDeductions,
            Net = run.TotalNet,
            Status = PayrollPostingStatus.Pending,
        };
    }

    public int SchoolId { get; private set; }

    public int CampusId { get; private set; }

    public int PayrollRunId { get; private set; }

    public PayrollRun Run { get; private set; } = null!;

    /// <summary>The run's total basic pay: the salaries expense.</summary>
    public decimal Gross { get; private set; }

    /// <summary>The run's total loan deductions: the staff loans recovered.</summary>
    public decimal Deductions { get; private set; }

    /// <summary>The part of Deductions owed to the tax or social authority (credited to its own liability account).</summary>
    public decimal StatutoryDeductions { get; private set; }

    /// <summary>The run's total net pay: the salaries payable.</summary>
    public decimal Net { get; private set; }

    public PayrollPostingStatus Status { get; private set; }

    public int Attempts { get; private set; }

    public string? LastError { get; private set; }

    public int? JournalEntryId { get; private set; }

    public JournalEntry? JournalEntry { get; private set; }

    /// <summary>Marks the posting done and links its journal entry, in the same save.</summary>
    public void MarkPosted(JournalEntry entry)
    {
        ArgumentNullException.ThrowIfNull(entry);
        Status = PayrollPostingStatus.Posted;
        JournalEntry = entry;
        LastError = null;
    }

    /// <summary>Records a failed attempt with its reason. The reason never holds personal data.</summary>
    public void MarkFailed(string reason)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(reason);
        Status = PayrollPostingStatus.Failed;
        Attempts++;
        LastError = reason.Length <= ErrorMaxLength ? reason : reason[..ErrorMaxLength];
    }
}
