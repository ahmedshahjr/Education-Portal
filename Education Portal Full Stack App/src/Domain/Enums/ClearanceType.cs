namespace EducationPortal.Domain.Enums;

/// <summary>
/// A licence or clearance a staff member can hold for a gated duty (EDP-53). Which of them a duty needs is decided by the
/// school's country pack, not by this enum. The numbers are fixed; never reuse one.
/// </summary>
public enum ClearanceType
{
    /// <summary>A driving licence, for transport duties.</summary>
    DrivingLicence = 1,

    /// <summary>A police clearance certificate.</summary>
    PoliceClearance = 2,

    /// <summary>A good-conduct certificate.</summary>
    GoodConductCertificate = 3,

    /// <summary>A teaching permit, where the country requires one.</summary>
    TeachingPermit = 4,

    /// <summary>A medical fitness certificate.</summary>
    MedicalFitness = 5,

    /// <summary>A work permit, for staff who need one to work in the country.</summary>
    WorkPermit = 6,
}
