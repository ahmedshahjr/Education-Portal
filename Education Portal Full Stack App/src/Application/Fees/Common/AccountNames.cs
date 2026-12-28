using EducationPortal.Application.Common.Interfaces;

namespace EducationPortal.Application.Fees.Common;

/// <summary>
/// Turns the account ids stored on fee records (who collected, proposed or decided) into the user names a screen shows
/// (EDP-40, EDP-42). An id with no account left stays as it is.
/// </summary>
public static class AccountNames
{
    public static async Task<IReadOnlyDictionary<string, string>> ResolveAsync(IIdentityService identity, IEnumerable<string> userIds)
    {
        var names = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var userId in userIds.Distinct(StringComparer.Ordinal))
        {
            names[userId] = await identity.GetUserNameAsync(userId) ?? userId;
        }

        return names;
    }
}
