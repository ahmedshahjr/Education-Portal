namespace EducationPortal.Domain.Enums;

/// <summary>Where a requested change of a staff member's bank account stands (EDP-52).</summary>
public enum IbanChangeStatus
{
    Pending = 1,

    Approved = 2,

    Rejected = 3,
}
