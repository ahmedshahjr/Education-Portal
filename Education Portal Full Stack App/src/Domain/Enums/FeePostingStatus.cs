namespace EducationPortal.Domain.Enums;

/// <summary>Where a fee posting is in the general ledger queue (EDP-46). Stored as its number.</summary>
public enum FeePostingStatus
{
    Pending = 1,
    Posted = 2,
    Failed = 3,
}
