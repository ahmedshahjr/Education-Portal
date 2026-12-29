using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.Fees.Common;

/// <summary>What students still owe on invoices of earlier billing periods (EDP-41). Voided invoices owe nothing.</summary>
public static class FeeArrears
{
    public static async Task<Dictionary<int, decimal>> BeforeAsync(IApplicationDbContext context, string billingPeriod, IEnumerable<int> studentIds, CancellationToken cancellationToken)
    {
        var ids = studentIds.ToList();
        var owed = await context.FeeInvoices.AsNoTracking()
            .Where(i => ids.Contains(i.StudentUserDetailsId) && i.Status != FeeInvoiceStatus.Voided && i.Balance > 0m && string.Compare(i.BillingPeriod, billingPeriod) < 0)
            .Select(i => new { i.StudentUserDetailsId, i.Balance })
            .ToListAsync(cancellationToken);

        return owed.GroupBy(i => i.StudentUserDetailsId).ToDictionary(g => g.Key, g => g.Sum(i => i.Balance));
    }
}
