using EducationPortal.Domain.Common;
using EducationPortal.Domain.Enums;

namespace EducationPortal.Domain.Entities;

/// <summary>
/// The cutoff of one operational section on one campus (EDP-6). Writes dated on or before <see cref="CutoffDate"/> are
/// refused unless a temporary unlock is active. Campus data: it has the school and the campus (SEC-AUTHZ-03). One row per
/// campus and section; the row is kept, never deleted, so the history stays complete.
/// </summary>
public class PeriodLock : BaseAuditableEntity, ITenantOwned
{
    public const int ReasonMaxLength = 500;

    /// <summary>The longest default unlock is 24 hours; no unlock may run longer than 72 hours.</summary>
    public static readonly TimeSpan DefaultUnlockDuration = TimeSpan.FromHours(24);

    public static readonly TimeSpan MaxUnlockDuration = TimeSpan.FromHours(72);

    private PeriodLock()
    {
        // For EF Core.
    }

    public static PeriodLock Create(int schoolId, int campusId, DataLockSection section)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(schoolId);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(campusId);
        if (!Enum.IsDefined(section))
        {
            throw new ArgumentOutOfRangeException(nameof(section), section, "Unknown data lock section.");
        }

        return new PeriodLock { SchoolId = schoolId, CampusId = campusId, Section = section };
    }

    public int SchoolId { get; private set; }

    public int CampusId { get; private set; }

    public DataLockSection Section { get; private set; }

    /// <summary>The last day that is closed, or <c>null</c> when the section is not locked yet.</summary>
    public DateOnly? CutoffDate { get; private set; }

    /// <summary>When the active temporary unlock ends, or <c>null</c> when there is none.</summary>
    public DateTimeOffset? UnlockedUntil { get; private set; }

    /// <summary>Why the active temporary unlock was granted.</summary>
    public string? UnlockReason { get; private set; }

    /// <summary>Sets or moves the cutoff. A cutoff can never be in the future.</summary>
    public void SetCutoff(DateOnly cutoffDate, DateOnly today)
    {
        if (cutoffDate > today)
        {
            throw new ArgumentOutOfRangeException(nameof(cutoffDate), cutoffDate, "A lock cutoff date cannot be in the future.");
        }

        CutoffDate = cutoffDate;
    }

    /// <summary>True when a write dated <paramref name="effectiveDate"/> is refused at <paramref name="now"/>.</summary>
    public bool Blocks(DateOnly effectiveDate, DateTimeOffset now)
    {
        return CutoffDate is { } cutoff && effectiveDate <= cutoff && !IsUnlocked(now);
    }

    public bool IsUnlocked(DateTimeOffset now) => UnlockedUntil is { } until && until > now;

    /// <summary>Opens the section for writes until <paramref name="now"/> plus <paramref name="duration"/>.</summary>
    public void GrantTemporaryUnlock(string reason, TimeSpan duration, DateTimeOffset now)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(reason);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(reason.Trim().Length, ReasonMaxLength, nameof(reason));
        if (duration <= TimeSpan.Zero || duration > MaxUnlockDuration)
        {
            throw new ArgumentOutOfRangeException(nameof(duration), duration, "A temporary unlock lasts up to 72 hours.");
        }

        UnlockReason = reason.Trim();
        UnlockedUntil = now + duration;
    }

    /// <summary>Ends an active temporary unlock now. Returns <c>false</c> when none is active.</summary>
    public bool Relock(DateTimeOffset now)
    {
        if (!IsUnlocked(now))
        {
            return false;
        }

        UnlockedUntil = now;
        UnlockReason = null;
        return true;
    }
}
