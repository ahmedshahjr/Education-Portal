using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.Hostel.Common;

/// <summary>
/// The boarding charge of each student with a bed in a room that has a monthly rate (Hostel module). The rate is billed through Fees as one
/// line of the student's invoice under the HOSTEL fee head, created on first use. It follows the bed: it starts with the bed and stops when
/// the bed ends.
/// </summary>
public static class HostelBoardingCharges
{
    public const string FeeHeadCode = "HOSTEL";
    public const string FeeHeadName = "Hostel";

    /// <summary>
    /// The monthly rate of each boarder who holds a bed in the period on the campus. A boarder with more than one bed in the period is charged
    /// for the bed that started last.
    /// </summary>
    public static async Task<Dictionary<int, decimal>> ForPeriodAsync(IApplicationDbContext context, int campusId, DateOnly periodStart, DateOnly periodEnd, CancellationToken cancellationToken)
    {
        var beds = await (
            from a in context.HostelBedAllocations.AsNoTracking()
            join r in context.HostelRooms.AsNoTracking() on a.RoomId equals r.Id
            where r.CampusId == campusId && a.StartedOn <= periodEnd && (a.EndedOn == null || a.EndedOn >= periodStart) && r.MonthlyRate > 0m
            select new { a.StudentUserDetailsId, a.StartedOn, Rate = r.MonthlyRate!.Value })
            .ToListAsync(cancellationToken);

        return beds
            .GroupBy(b => b.StudentUserDetailsId)
            .ToDictionary(g => g.Key, g => g.OrderByDescending(b => b.StartedOn).First().Rate);
    }

    /// <summary>Returns the id of the school's HOSTEL fee head, creating it on first use. The caller saves the context.</summary>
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
