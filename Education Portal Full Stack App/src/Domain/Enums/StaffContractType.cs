namespace EducationPortal.Domain.Enums;

/// <summary>The kind of employment contract of a staff member (EDP-52). Stored as its number (ENG-ENUM-01..03).</summary>
public enum StaffContractType
{
    Permanent = 1,
    Contractual = 2,
    Visiting = 3,
    Probationary = 4,
}
