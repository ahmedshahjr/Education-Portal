namespace EducationPortal.Domain.Enums;

/// <summary>
/// Where a serialized asset stands (EDP-68). <c>Issued</c> means one staff member holds it; only <c>Available</c> units can be issued.
/// The numbers are fixed; never reuse one.
/// </summary>
public enum InventoryStatus
{
    Available = 1,

    Issued = 2,

    Maintenance = 3,

    Retired = 4,
}
