namespace EducationPortal.Domain.Enums;

/// <summary>
/// What a conductor logs for a student on a route (EDP-71): the child got on the vehicle, or got off at the drop-off. The numbers are
/// fixed; never reuse one.
/// </summary>
public enum BoardingKind
{
    /// <summary>The student got on the vehicle.</summary>
    Boarded = 1,

    /// <summary>The student got off the vehicle.</summary>
    Dropped = 2,
}
