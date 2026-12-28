namespace EducationPortal.Domain.Enums;

/// <summary>
/// How a fee head is taxed, taken from the school's active country pack (EDP-39). The numbers are stored (ENG-ENUM-02):
/// never change or reuse one.
/// </summary>
public enum FeeTaxClassification
{
    /// <summary>Taxed at zero per cent (for example UAE zero-rated education).</summary>
    ZeroRated = 1,

    /// <summary>Taxed at the country's standard rate.</summary>
    StandardRated = 2,

    /// <summary>Not taxed.</summary>
    Exempt = 3,
}
