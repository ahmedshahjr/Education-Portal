namespace EducationPortal.Domain.Enums;

/// <summary>The state of a request to change a staff member's monthly salary (EDP-52). Stored as a number.</summary>
public enum SalaryChangeStatus
{
    /// <summary>Requested and waiting for a second person to approve or reject it.</summary>
    Pending = 1,

    /// <summary>Approved by someone other than the requester; the salary on the profile is now this amount.</summary>
    Approved = 2,

    /// <summary>Rejected by a second person; the salary on the profile is unchanged.</summary>
    Rejected = 3,
}
