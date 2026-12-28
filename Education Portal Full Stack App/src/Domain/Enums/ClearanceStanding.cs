namespace EducationPortal.Domain.Enums;

/// <summary>
/// What a clearance means on a given day (EDP-53): the stored status, with a verified clearance split into current,
/// expiring soon (within 30 days) and expired. Computed, never stored, so it is not in the lookup tables.
/// </summary>
public enum ClearanceStanding
{
    Pending = 1,

    Verified = 2,

    ExpiringSoon = 3,

    Expired = 4,

    Failed = 5,
}
