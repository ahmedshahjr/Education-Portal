namespace EducationPortal.Domain.Enums;

/// <summary>What a row of the period lock history records (EDP-6). Stored as its number.</summary>
public enum PeriodLockChangeKind
{
    /// <summary>The cutoff date was set or moved. A backward move also carries a reason.</summary>
    CutoffChanged = 1,

    /// <summary>A temporary unlock was granted, with a reason and an expiry.</summary>
    TemporaryUnlockGranted = 2,

    /// <summary>A temporary unlock was ended before it expired.</summary>
    ManuallyRelocked = 3,
}
