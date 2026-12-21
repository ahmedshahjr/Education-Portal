namespace EducationPortal.Domain.Enums;

/// <summary>
/// Where a mark sheet stands in the approval workflow (EDP-36). Teachers enter marks while it is Draft or ReturnedForCorrection;
/// Submitted and Approved are locked. Stored as its number and sent over the API by name (ENG-ENUM-01..03): never change or reuse a number.
/// </summary>
public enum MarkSheetStatus
{
    Draft = 1,
    Submitted = 2,
    ReturnedForCorrection = 3,
    Approved = 4,
}
