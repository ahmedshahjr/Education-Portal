namespace EducationPortal.Domain.Enums;

/// <summary>Where a physical library copy stands (EDP-67). Only an <c>Available</c> copy can be issued. The numbers are fixed; never reuse one.</summary>
public enum LibraryCopyStatus
{
    Available = 1,

    Issued = 2,

    Lost = 3,

    Damaged = 4,
}
