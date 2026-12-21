using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.ExitClearances.Common;

/// <summary>
/// The automatic checks of an exit (EDP-54, EDP-67, EDP-68). The Library department clears when the person has no open loan, and
/// the Inventory department when they hold no asset. Neither is ever un-cleared here. Loans stays a manual sign-off until the
/// employee loans of EDP-16 exist.
/// </summary>
public static class ExitClearanceChecks
{
    public static async Task ClearAutomaticallyAsync(IApplicationDbContext context, ExitClearance exit, DateTimeOffset now, CancellationToken cancellationToken)
    {
        if (exit.LibraryClearedAt is null
            && !await context.LibraryLoans.AnyAsync(l => l.BorrowerUserDetailsId == exit.StaffUserDetailsId && l.ReturnDate == null, cancellationToken))
        {
            exit.Clear(ExitDepartment.Library, null, now);
        }

        if (exit.InventoryClearedAt is null
            && !await context.AssetCustodyLogs.AnyAsync(l => l.UserDetailsId == exit.StaffUserDetailsId && l.ReturnedOn == null, cancellationToken))
        {
            exit.Clear(ExitDepartment.Inventory, null, now);
        }
    }
}
