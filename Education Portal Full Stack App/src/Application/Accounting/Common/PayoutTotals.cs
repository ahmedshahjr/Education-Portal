using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.Accounting.Common;

/// <summary>
/// The two sides of the payout reconciliation (EDP-47) as at a date: the payouts booked out of the bank and gateway clearing
/// account by manual vouchers, and the payouts recorded from the statements. Shared by the screen and the dashboard card.
/// </summary>
public sealed record PayoutTotals(decimal Booked, decimal Recorded)
{
    /// <summary>The bank and gateway clearing account the payouts leave.</summary>
    public const string ClearingCode = "1102";

    public static async Task<PayoutTotals> ReadAsync(
        IApplicationDbContext context,
        int schoolId,
        IReadOnlyCollection<int>? allowedCampusIds,
        int? campusId,
        DateOnly asAt,
        CancellationToken cancellationToken)
    {
        var clearingId = await context.LedgerAccounts
            .AsNoTracking()
            .Where(a => a.SchoolId == schoolId && a.Code == ClearingCode)
            .Select(a => (int?)a.Id)
            .SingleOrDefaultAsync(cancellationToken);

        var booked = 0m;
        if (clearingId is { } account)
        {
            var entries = LedgerScope.PostedEntries(context, schoolId, allowedCampusIds, campusId)
                .Where(e => e.Source == JournalSource.Manual && e.EntryDate <= asAt);

            booked = await (from l in context.JournalLines.AsNoTracking()
                            join e in entries on l.JournalEntryId equals e.Id
                            where l.SchoolId == schoolId && l.LedgerAccountId == account
                            select l.Credit)
                .SumAsync(cancellationToken);
        }

        var payouts = context.BankPayouts.AsNoTracking().Where(p => p.SchoolId == schoolId && p.PaidOn <= asAt);
        if (allowedCampusIds != null)
        {
            payouts = payouts.Where(p => allowedCampusIds.Contains(p.CampusId));
        }
        if (campusId is { } campus)
        {
            payouts = payouts.Where(p => p.CampusId == campus);
        }
        var recorded = await payouts.SumAsync(p => (decimal?)p.Amount, cancellationToken) ?? 0m;

        return new PayoutTotals(booked, recorded);
    }
}
