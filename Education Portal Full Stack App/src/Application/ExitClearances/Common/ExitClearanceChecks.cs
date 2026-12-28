using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.ExitClearances.Common;

/// <summary>
/// The automatic checks of an exit (EDP-54, EDP-67, EDP-68). The Library department clears when the person has no open loan, the
/// Inventory department when they hold no asset, and the Loans department when they have no employee loan still waiting for a
/// decision and no instalment still to recover (EDP-16). None is ever un-cleared here.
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

        if (exit.LoansClearedAt is null && !await HasOpenEmployeeLoanAsync(context, exit.StaffUserDetailsId, cancellationToken))
        {
            exit.Clear(ExitDepartment.Loans, null, now);
        }
    }

    private static async Task<bool> HasOpenEmployeeLoanAsync(IApplicationDbContext context, int staffUserDetailsId, CancellationToken cancellationToken)
    {
        // The instalments are not mapped as a queryable set, so the open loans are read and their schedules checked in memory.
        var loans = await context.EmployeeLoans
            .Include("_installments")
            .Where(l => l.UserDetailsId == staffUserDetailsId
                        && (l.Status == EmployeeLoanStatus.Pending || l.Status == EmployeeLoanStatus.Active))
            .ToListAsync(cancellationToken);

        return loans.Any(l => l.Status == EmployeeLoanStatus.Pending || l.Installments.Any(i => !i.IsRecovered));
    }
}
