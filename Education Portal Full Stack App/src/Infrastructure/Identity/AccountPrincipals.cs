using System.Security.Claims;
using EducationPortal.Application.Common.Interfaces;
using Microsoft.AspNetCore.Identity;

namespace EducationPortal.Infrastructure.Identity;

internal sealed class AccountPrincipals(
    UserManager<ApplicationUser> userManager, IUserClaimsPrincipalFactory<ApplicationUser> factory) : IAccountPrincipals
{
    public async Task<ClaimsPrincipal?> CreateAsync(string userId)
    {
        var user = await userManager.FindByIdAsync(userId);
        if (user is null || user.MustChangePassword || await userManager.IsLockedOutAsync(user))
        {
            return null;
        }

        return await factory.CreateAsync(user);
    }
}
