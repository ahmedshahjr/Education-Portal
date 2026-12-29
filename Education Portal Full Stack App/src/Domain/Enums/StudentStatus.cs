namespace EducationPortal.Domain.Enums;

/// <summary>
/// Where a student stands in the school (EDP-30). Stored as its number and sent over the API by name (ENG-ENUM-01..03): never change
/// or reuse a number, and never rename a member. Withdrawn, TransferredOut and Graduated are final: a student who leaves cannot come back.
/// </summary>
public enum StudentStatus
{
    Active = 1,
    Suspended = 2,
    Withdrawn = 3,
    TransferredOut = 4,

    /// <summary>Finished the final grade at a year-end promotion. Final.</summary>
    Graduated = 5,
}
