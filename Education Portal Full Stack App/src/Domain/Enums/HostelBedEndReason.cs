namespace EducationPortal.Domain.Enums;

/// <summary>
/// Why a boarder's bed ended (EDP-72). Stored as a number, with a lookup table seeded from this enum. A bed that ended before the reason
/// was recorded has no reason.
/// </summary>
public enum HostelBedEndReason
{
    /// <summary>The boarder moved to another bed (a transfer).</summary>
    Transferred = 1,

    /// <summary>The boarder left the hostel, or was withdrawn from the school.</summary>
    CheckedOut = 2,
}
