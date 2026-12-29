namespace EducationPortal.Domain.Enums;

/// <summary>
/// A step a mark sheet went through (EDP-36), kept in its history. Stored as its number and sent over the API by name
/// (ENG-ENUM-01..03): never change or reuse a number.
/// </summary>
public enum MarkSheetAction
{
    Submitted = 1,
    Approved = 2,
    Returned = 3,
    Reopened = 4,
}
