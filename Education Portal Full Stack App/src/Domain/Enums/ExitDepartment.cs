namespace EducationPortal.Domain.Enums;

/// <summary>
/// A department that must clear a leaving staff member before the exit is completed (EDP-54). Each one has its own sign-off.
/// Not stored as a column of its own: each department has a cleared time and remarks on the exit record.
/// </summary>
public enum ExitDepartment
{
    Library = 1,

    Inventory = 2,

    Loans = 3,
}
