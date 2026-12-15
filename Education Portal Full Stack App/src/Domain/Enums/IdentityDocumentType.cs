namespace EducationPortal.Domain.Enums;

/// <summary>
/// The national identity documents the country packs ask for (EDP-27). Sent over the API by name; the numbers are fixed
/// because a stored value must never change meaning.
/// </summary>
public enum IdentityDocumentType
{
    /// <summary>Pakistan's national identity card (CNIC).</summary>
    Cnic = 1,

    /// <summary>Saudi Arabia's national ID, for citizens.</summary>
    SaudiNationalId = 2,

    /// <summary>Saudi Arabia's Iqama, the residence ID for foreign residents.</summary>
    SaudiIqama = 3,

    /// <summary>The UAE's Emirates ID: 15 digits, 784-YYYY-NNNNNNN-C.</summary>
    EmiratesId = 4,

    /// <summary>The UAE's Iqama. Its number format is not confirmed yet (TODO), so it is refused.</summary>
    UaeIqama = 5,
}
