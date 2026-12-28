using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.Hostel.Common;

/// <summary>
/// The monthly meal (Mess) charge of each boarder whose building has a monthly mess rate (Hostel module, EDP-72). It is billed through Fees
/// as its own line, under the MESS fee head created on first use, separate from the room's boarding line. It follows the bed.
/// </summary>
public static class HostelMealCharges
{
    public const string FeeHeadCode = "MESS";
    public const string FeeHeadName = "Mess";

    /// <summary>
    /// The monthly meal rate of each boarder who holds a bed in the period on the campus, from the building of the bed. A boarder with more than
    /// one bed in the period is charged for the bed that started last.
    /// </summary>
    public static async Task<Dictionary<int, decimal>> ForPeriodAsync(IApplicationDbContext context, int campusId, DateOnly periodStart, DateOnly periodEnd, CancellationToken cancellationToken)
    {
        var beds = await (
            from a in context.HostelBedAllocations.AsNoTracking()
            join r in context.HostelRooms.AsNoTracking() on a.RoomId equals r.Id
            join b in context.HostelBuildings.AsNoTracking() on r.BuildingId equals b.Id
            where r.CampusId == campusId && a.StartedOn <= periodEnd && (a.EndedOn == null || a.EndedOn >= periodStart) && b.MonthlyMessRate > 0m
            select new { a.StudentUserDetailsId, a.StartedOn, Rate = b.MonthlyMessRate!.Value })
            .ToListAsync(cancellationToken);

        return beds
            .GroupBy(b => b.StudentUserDetailsId)
            .ToDictionary(g => g.Key, g => g.OrderByDescending(b => b.StartedOn).First().Rate);
    }

    /// <summary>Returns the id of the school's MESS fee head, creating it on first use. The caller saves the context.</summary>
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
