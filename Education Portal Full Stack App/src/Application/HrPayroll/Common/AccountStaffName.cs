using EducationPortal.Application.Common.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.HrPayroll.Common;

/// <summary>
/// The name of the staff member behind a signed-in account, for screens that show who did something (EDP-57, EDP-59).
/// The HR records keep account ids, which mean nothing to a reader.
/// </summary>
public static class AccountStaffName
{
    /// <summary>The staff member's full name, or null when there is no account id or the account has no staff record.</summary>
    public static async Task<string?> ReadAsync(IApplicationDbContext context, IIdentityService identity, string? accountId, CancellationToken cancellationToken)
    {
        if (string.IsNullOrEmpty(accountId))
        {
            return null;
        }

        var personId = await identity.FindPersonIdOfAccountAsync(accountId);
        if (personId is null)
        {
            return null;
        }

        return await context.UserDetails
            .AsNoTracking()
            .Where(u => u.Id == personId)
            .Select(u => u.FirstName + " " + u.LastName)
            .FirstOrDefaultAsync(cancellationToken);
    }
}
