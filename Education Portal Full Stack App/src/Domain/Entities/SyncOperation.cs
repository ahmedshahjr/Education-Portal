using EducationPortal.Domain.Common;
using EducationPortal.Domain.Enums;

namespace EducationPortal.Domain.Entities;

/// <summary>
/// The idempotency ledger of the campus-to-cloud sync (the table <c>SyncOperations</c>, EDP-69). One row per client operation
/// that the server has decided, written in the same save as its effect. A repeated push of the same
/// <c>(SchoolId, CampusId, ClientOperationId)</c> returns the stored outcome and changes nothing, so a retry after a lost
/// response never posts twice. A refused operation is recorded too, so a replay gets the same refusal; the client sends a new
/// operation id to try again. Append-only.
/// </summary>
public class SyncOperation : BaseAuditableEntity, ITenantOwned
{
    public const int RejectionCodeMaxLength = 60;

    private SyncOperation()
    {
        // For EF Core.
    }

    public static SyncOperation Record(
        int schoolId,
        int campusId,
        Guid clientOperationId,
        Guid batchId,
        int feeInvoiceId,
        SyncOutcome outcome,
        DateTimeOffset appliedAt,
        int? feeReceiptId = null,
        int? dualPaymentConflictId = null,
        string? rejectionCode = null)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(schoolId);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(campusId);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(feeInvoiceId);
        if (clientOperationId == Guid.Empty || batchId == Guid.Empty)
        {
            throw new ArgumentException("A sync operation needs its client operation id and its batch id.");
        }

        if (!Enum.IsDefined(outcome))
        {
            throw new ArgumentOutOfRangeException(nameof(outcome), outcome, "Not an outcome.");
        }

        if ((outcome == SyncOutcome.Rejected) != (rejectionCode is not null))
        {
            throw new ArgumentException("Only a rejected operation has a rejection code.", nameof(rejectionCode));
        }

        return new SyncOperation
        {
            SchoolId = schoolId,
            CampusId = campusId,
            ClientOperationId = clientOperationId,
            BatchId = batchId,
            FeeInvoiceId = feeInvoiceId,
            Outcome = outcome,
            AppliedAt = appliedAt.ToUniversalTime(),
            FeeReceiptId = feeReceiptId,
            DualPaymentConflictId = dualPaymentConflictId,
            RejectionCode = rejectionCode,
        };
    }

    public int SchoolId { get; private set; }

    public int CampusId { get; private set; }

    /// <summary>The id the client generated for this operation (a UUIDv7). Unique with the school and the campus.</summary>
    public Guid ClientOperationId { get; private set; }

    /// <summary>The batch the operation arrived in. Several operations can share one.</summary>
    public Guid BatchId { get; private set; }

    public int FeeInvoiceId { get; private set; }

    public SyncOutcome Outcome { get; private set; }

    public DateTimeOffset AppliedAt { get; private set; }

    /// <summary>The counter receipt written for the operation, when one was.</summary>
    public int? FeeReceiptId { get; private set; }

    /// <summary>The open dual-payment conflict the operation raised, when it raised one.</summary>
    public int? DualPaymentConflictId { get; private set; }

    /// <summary>A short code with no personal data, such as <c>INVOICE_VOIDED</c>. Set only when the outcome is Rejected.</summary>
    public string? RejectionCode { get; private set; }
}
