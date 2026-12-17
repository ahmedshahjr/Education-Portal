namespace EducationPortal.Domain.Enums;

/// <summary>
/// The status HR records for a clearance (EDP-53). Expiry is not a status here: it follows from the expiry date and the
/// day, see <c>StaffClearance.StandingOn</c>. The numbers are fixed; never reuse one.
/// </summary>
public enum ClearanceStatus
{
    /// <summary>Recorded, not checked yet. Does not clear a gated duty.</summary>
    Pending = 1,

    /// <summary>Checked and verified by an authorised person, with an expiry date after today.</summary>
    Verified = 2,

    /// <summary>Checked and refused. Does not clear a gated duty.</summary>
    Failed = 3,
}
