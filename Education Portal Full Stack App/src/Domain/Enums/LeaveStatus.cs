namespace EducationPortal.Domain.Enums;

/// <summary>Where a leave application stands (EDP-57). The numbers are fixed; never reuse one.</summary>
public enum LeaveStatus
{
    /// <summary>Waiting for the Principal's decision.</summary>
    Pending = 1,

    /// <summary>Approved by the Principal.</summary>
    Approved = 2,

    /// <summary>Refused by the Principal.</summary>
    Rejected = 3,
}
