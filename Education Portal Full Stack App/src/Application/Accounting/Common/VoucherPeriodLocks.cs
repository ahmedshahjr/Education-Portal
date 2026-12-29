using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.Accounting.Common;

/// <summary>Which campuses refuse a voucher on a date, for the ledger job that posts many campuses at once (EDP-6, EDP-46).</summary>
internal static class VoucherPeriodLocks
{
    /// <summary>The campuses whose vouchers section is closed on <paramref name="entryDate"/> at <paramref name="now"/>.</summary>
    public static async Task<IReadOnlyList<int>> ClosedCampusIdsAsync(
        IApplicationDbContext context,
        DateOnly entryDate,
        DateTimeOffset now,
        CancellationToken cancellationToken)
    {
        var locks = await context.PeriodLocks
            .AsNoTracking()
            .Where(l => l.Section == DataLockSection.AccountingVouchers && l.CutoffDate >= entryDate)
            .ToListAsync(cancellationToken);

        return locks.Where(l => l.Blocks(entryDate, now)).Select(l => l.CampusId).ToList();
    }
}
