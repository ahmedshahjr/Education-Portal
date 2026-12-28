namespace EducationPortal.Application.Transport.Common;

/// <summary>
/// The state of a vehicle's driver clearances (EDP-71): the licence and the police clearance from HR must both be verified and not
/// expired. Sent by name on the API.
/// </summary>
public enum DriverCompliance
{
    /// <summary>No driver is set on the vehicle.</summary>
    NoDriver = 0,

    /// <summary>Both clearances are verified and valid for more than the warning window.</summary>
    Cleared = 1,

    /// <summary>Both clearances are valid, but one of them ends within the warning window.</summary>
    ExpiringSoon = 2,

    /// <summary>A clearance is missing or has expired. The HR update is needed before the driver can be assigned or keep a seat.</summary>
    Expired = 3,
}
