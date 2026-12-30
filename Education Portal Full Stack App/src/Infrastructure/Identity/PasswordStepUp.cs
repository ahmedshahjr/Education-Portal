using EducationPortal.Application.Common.Interfaces;
using Microsoft.AspNetCore.Identity;

namespace EducationPortal.Infrastructure.Identity;

internal sealed class PasswordStepUp(UserManager<ApplicationUser> userManager) : IPasswordStepUp
{
    public async Task<bool> ConfirmAsync(string userId, string password)
    {
        var user = await userManager.FindByIdAsync(userId);
        if (user is null || await userManager.IsLockedOutAsync(user))
        {
            return false;
        }

        if (!await userManager.CheckPasswordAsync(user, password))
        {
            await userManager.AccessFailedAsync(user);
            return false;
        }

        await userManager.ResetAccessFailedCountAsync(user);
        return true;
    }
}
