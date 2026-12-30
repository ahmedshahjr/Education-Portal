namespace EducationPortal.Application.Common.Interfaces;

/// <summary>
/// The hash of an account's security stamp. The stamp changes when a password or sign-in method changes, so a value kept
/// with an access token tells whether the account has changed since (ADR-029).
/// </summary>
public interface IAccountSecurityStamps
{
    /// <summary>Null when there is no such account.</summary>
    Task<string?> GetHashAsync(string userId);
}
