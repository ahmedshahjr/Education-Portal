using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Domain.Constants;

namespace EducationPortal.Application.Communication.Common;

/// <summary>The school's administrator accounts, the recipients of the messages the system sends to a school.</summary>
public static class SchoolAdministrators
{
    public static async Task<IReadOnlyList<string>> AccountIdsAsync(IIdentityService identityService, int schoolId)
    {
        var accounts = await identityService.FindAccountIdsAsync(schoolId, null);
        var administrators = new List<string>();
        foreach (var account in accounts)
        {
            if (await identityService.IsInRoleAsync(account, Roles.Administrator))
            {
                administrators.Add(account);
            }
        }

        return administrators;
    }
}
