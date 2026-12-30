using System.Security.Cryptography;
using System.Text;
using EducationPortal.Application.Common.Interfaces;
using Microsoft.AspNetCore.Identity;

namespace EducationPortal.Infrastructure.Identity;

internal sealed class AccountSecurityStamps(UserManager<ApplicationUser> userManager) : IAccountSecurityStamps
{
    public async Task<string?> GetHashAsync(string userId)
    {
        var user = await userManager.FindByIdAsync(userId);
        if (user is null)
        {
            return null;
        }

        var stamp = await userManager.GetSecurityStampAsync(user);
        return Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(stamp)));
    }
}
