namespace EducationPortal.Domain.Enums;

/// <summary>
/// Where a campus stands under its offline licence lease (EDP-21). Computed, never stored, so it is sent by name.
/// The statuses that restrict writes are <see cref="Missing"/>, <see cref="Expired"/> and <see cref="ClockRollback"/>.
/// </summary>
public enum LicenseStatus
{
    /// <summary>The school is a cloud tenant (no offline deployment): leases do not apply.</summary>
    NotRequired = 0,

    /// <summary>A valid lease is in force.</summary>
    Active = 1,

    /// <summary>A valid lease is in force and ends within the warning window.</summary>
    ExpiringSoon = 2,

    /// <summary>Offline deployment is on but no lease was ever uploaded.</summary>
    Missing = 3,

    /// <summary>The lease has passed its expiry date.</summary>
    Expired = 4,

    /// <summary>The device clock is behind the last time the server observed, beyond the allowed skew.</summary>
    ClockRollback = 5,
}
