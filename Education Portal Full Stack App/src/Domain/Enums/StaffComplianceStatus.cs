namespace EducationPortal.Domain.Enums;

/// <summary>The worst standing of a staff member's recorded clearances today (EDP-52, EDP-53). Computed, never stored.</summary>
public enum StaffComplianceStatus
{
    /// <summary>No clearance is recorded.</summary>
    NotRecorded = 1,

    /// <summary>Every recorded clearance is verified and valid for more than the warning period.</summary>
    Compliant = 2,

    ExpiringSoon = 3,

    Pending = 4,

    /// <summary>A clearance has failed or expired.</summary>
    NonCompliant = 5,
}
