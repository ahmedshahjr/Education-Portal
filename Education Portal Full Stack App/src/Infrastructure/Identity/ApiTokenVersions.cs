using EducationPortal.Application.Common.Interfaces;
using Microsoft.AspNetCore.Identity;

namespace EducationPortal.Infrastructure.Identity;

internal sealed class ApiTokenVersions(UserManager<ApplicationUser> userManager) : IApiTokenVersions
{
    public async Task<int?> GetAsync(string userId) => (await userManager.FindByIdAsync(userId))?.ApiTokenVersion;
}
