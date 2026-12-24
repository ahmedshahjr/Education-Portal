using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.Transport.Common;

/// <summary>
/// The monthly fee of a student's transport seat (EDP-71). A seat holds the monthly fee of its stop, billed through Fees as one line of the
/// student's invoice under the TRANSPORT fee head. The charge follows the seat: it starts with the seat and stops when the seat ends.
/// </summary>
public static class TransportSeatCharges
{
    public const string FeeHeadCode = "TRANSPORT";
    public const string FeeHeadName = "Transport";
    public const int DefaultDueDay = 1;

    /// <summary>
    /// The seat charge of each student who holds a seat in the period on the campus, with a stop fee above zero. A student with more than one
    /// seat in the period is charged for the seat that started last.
    /// </summary>
    public static async Task<Dictionary<int, decimal>> ForPeriodAsync(IApplicationDbContext context, int campusId, DateOnly periodStart, DateOnly periodEnd, CancellationToken cancellationToken)
    {
        var seats = await (
            from a in context.StudentTransportAllocations.AsNoTracking()
            join s in context.RouteStops.AsNoTracking() on a.RouteStopId equals s.Id
            where a.CampusId == campusId && a.StartedOn <= periodEnd && (a.EndedOn == null || a.EndedOn >= periodStart) && s.MonthlyFee > 0m
            select new { a.StudentUserDetailsId, a.StartedOn, s.MonthlyFee })
            .ToListAsync(cancellationToken);

        return seats
            .GroupBy(s => s.StudentUserDetailsId)
            .ToDictionary(g => g.Key, g => g.OrderByDescending(s => s.StartedOn).First().MonthlyFee);
    }

    /// <summary>Returns the id of the school's TRANSPORT fee head, creating it on first use. The caller saves the context.</summary>
    public static async Task<int> EnsureFeeHeadAsync(IApplicationDbContext context, int schoolId, CancellationToken cancellationToken)
    {
        var feeHead = await context.FeeHeads.FirstOrDefaultAsync(h => h.Code == FeeHeadCode, cancellationToken);
        if (feeHead is null)
        {
            feeHead = FeeHead.Create(schoolId, FeeHeadCode, FeeHeadName, FeeTaxClassification.Exempt);
            context.FeeHeads.Add(feeHead);

            // The fee head needs its id before the invoice line can refer to it.
            await context.SaveChangesAsync(cancellationToken);
        }

        return feeHead.Id;
    }
}
