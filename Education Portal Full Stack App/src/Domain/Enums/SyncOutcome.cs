namespace EducationPortal.Domain.Enums;

/// <summary>
/// What the sync engine did with one client operation (EDP-69). Stored as its number with a lookup table, sent by name.
/// Never change or reuse a number.
/// </summary>
public enum SyncOutcome
{
    /// <summary>The operation was applied in full.</summary>
    Applied = 1,

    /// <summary>
    /// The operation was applied and its money was also paid online: the invoice took what it could, the rest is credited to
    /// <c>2150 Advance fee credit</c> and a <see cref="Entities.DualPaymentConflict"/> is open for the accountant.
    /// </summary>
    Conflict = 2,

    /// <summary>The operation was refused and changed nothing. Its reason code says why.</summary>
    Rejected = 3,
}
