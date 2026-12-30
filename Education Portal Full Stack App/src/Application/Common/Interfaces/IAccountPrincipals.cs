using System.Security.Claims;

namespace EducationPortal.Application.Common.Interfaces;

public interface IAccountPrincipals
{
    /// <summary>
    /// The account's principal with its roles as they are now, or null when the account is gone, locked or must still
    /// replace its one-time password.
    /// </summary>
    Task<ClaimsPrincipal?> CreateAsync(string userId);
}
