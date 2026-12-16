using EducationPortal.Domain.Common;
using EducationPortal.Domain.Enums;

namespace EducationPortal.Domain.Entities;

/// <summary>
/// One entry of the history of a period lock (EDP-6): a cutoff set or moved, a temporary unlock granted, or an unlock ended.
/// Append-only; it is never changed or deleted. Campus data: it has the school and the campus (SEC-AUTHZ-03).
/// </summary>
public class PeriodLockChange : BaseEntity, ITenantOwned
{
    private PeriodLockChange()
    {
        // For EF Core.
    }

    public static PeriodLockChange Record(
        int schoolId,
        int campusId,
        DataLockSection section,
        PeriodLockChangeKind kind,
        DateOnly? previousCutoff,
        DateOnly? newCutoff,
        string? reason,
        DateTimeOffset? expiresAt,
        string? actorId,
        DateTimeOffset at)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(schoolId);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(campusId);

        return new PeriodLockChange
        {
            SchoolId = schoolId,
            CampusId = campusId,
            Section = section,
            Kind = kind,
            PreviousCutoff = previousCutoff,
            NewCutoff = newCutoff,
            Reason = reason,
            ExpiresAt = expiresAt,
            ActorId = actorId,
            At = at,
        };
    }

    public int SchoolId { get; private set; }

    public int CampusId { get; private set; }

    public DataLockSection Section { get; private set; }

    public PeriodLockChangeKind Kind { get; private set; }

    public DateOnly? PreviousCutoff { get; private set; }

    public DateOnly? NewCutoff { get; private set; }

    public string? Reason { get; private set; }

    /// <summary>For a temporary unlock: when it ends.</summary>
    public DateTimeOffset? ExpiresAt { get; private set; }

    /// <summary>The account that made the change, or <c>null</c> for the system.</summary>
    public string? ActorId { get; private set; }

    public DateTimeOffset At { get; private set; }
}
