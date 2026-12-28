using EducationPortal.Domain.Common;
using EducationPortal.Domain.Enums;

namespace EducationPortal.Domain.Entities;

/// <summary>
/// One line per campus sync call (table <c>SyncBatchLogs</c>, EDP-69): which campus synced, when, which way and the counts.
/// Append-only. It holds counts and ids only, never amounts, students or other personal data; the operations themselves are in
/// <c>SyncOperations</c>. On a pull, <see cref="OperationCount"/> is the number of changes sent back.
/// </summary>
public class SyncBatchLog : BaseAuditableEntity, ITenantOwned
{
    private SyncBatchLog()
    {
        // For EF Core.
    }

    public int SchoolId { get; private set; }

    public int CampusId { get; private set; }

    public SyncDirection Direction { get; private set; }

    /// <summary>The batch a push carried; null for a pull.</summary>
    public Guid? BatchId { get; private set; }

    /// <summary>The watermark a pull asked from; null for a push or the first pull.</summary>
    public DateTimeOffset? Since { get; private set; }

    public int OperationCount { get; private set; }

    public int AppliedCount { get; private set; }

    public int ConflictCount { get; private set; }

    public int RejectedCount { get; private set; }

    public static SyncBatchLog RecordPush(int schoolId, int campusId, Guid batchId, int operationCount, int appliedCount, int conflictCount, int rejectedCount)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(schoolId);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(campusId);
        ArgumentOutOfRangeException.ThrowIfNegative(operationCount);
        ArgumentOutOfRangeException.ThrowIfNegative(appliedCount);
        ArgumentOutOfRangeException.ThrowIfNegative(conflictCount);
        ArgumentOutOfRangeException.ThrowIfNegative(rejectedCount);

        return new SyncBatchLog
        {
            SchoolId = schoolId,
            CampusId = campusId,
            Direction = SyncDirection.Push,
            BatchId = batchId,
            OperationCount = operationCount,
            AppliedCount = appliedCount,
            ConflictCount = conflictCount,
            RejectedCount = rejectedCount,
        };
    }

    public static SyncBatchLog RecordPull(int schoolId, int campusId, DateTimeOffset? since, int changeCount)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(schoolId);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(campusId);
        ArgumentOutOfRangeException.ThrowIfNegative(changeCount);

        return new SyncBatchLog
        {
            SchoolId = schoolId,
            CampusId = campusId,
            Direction = SyncDirection.Pull,
            Since = since,
            OperationCount = changeCount,
        };
    }
}
