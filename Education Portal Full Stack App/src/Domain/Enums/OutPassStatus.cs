namespace EducationPortal.Domain.Enums;

/// <summary>
/// The state of a boarder's hostel out-pass (EDP-72). Stored as a number, with a lookup table seeded from this enum.
/// </summary>
public enum OutPassStatus
{
    /// <summary>Asked for by staff. Not yet consented to, so the student may not leave.</summary>
    Requested = 1,

    /// <summary>Consent recorded and the guardian verified at that moment. The student may leave until the return.</summary>
    Authorized = 2,

    /// <summary>The student is back. The pass is closed and kept as history.</summary>
    Returned = 3,
}
