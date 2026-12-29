namespace EducationPortal.Domain.Enums;

/// <summary>Where a staff member stands today (EDP-52). Computed from exits and approved leave, never stored.</summary>
public enum StaffEmploymentStatus
{
    Active = 1,

    /// <summary>On an approved leave that covers today.</summary>
    OnLeave = 2,

    /// <summary>Their exit clearance is complete.</summary>
    Exited = 3,
}
