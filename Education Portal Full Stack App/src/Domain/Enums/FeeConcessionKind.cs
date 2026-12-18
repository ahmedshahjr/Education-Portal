namespace EducationPortal.Domain.Enums;

/// <summary>Why a student pays less (EDP-40). Stored as numbers (ENG-ENUM-02): never change or reuse one.</summary>
public enum FeeConcessionKind
{
    Sibling = 1,
    Merit = 2,
    Need = 3,
    StaffChild = 4,
    Waiver = 5,
}
