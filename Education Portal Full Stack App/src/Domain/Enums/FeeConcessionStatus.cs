namespace EducationPortal.Domain.Enums;

/// <summary>The approval state of a concession (EDP-40). Expiry is read from the dates, not stored. Never change or reuse a number.</summary>
public enum FeeConcessionStatus
{
    Pending = 1,
    Approved = 2,
    Rejected = 3,
    Revoked = 4,
}
