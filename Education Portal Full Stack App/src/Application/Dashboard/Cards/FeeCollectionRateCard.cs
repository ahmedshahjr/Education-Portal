using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Dashboard.Queries.GetDashboardKpis;
using EducationPortal.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.Dashboard.Cards;

/// <summary>
/// Fees collected as a percentage of fees billed, per campus and overall (EDP-50, the owner's card). Left out when nothing is
/// billed, so the card never shows a made-up number.
/// </summary>
public class FeeCollectionRateCard
{
    public const string Key = "fee-collection-rate";

    private readonly IApplicationDbContext _context;
    private readonly DashboardCardScope _scope;

    public FeeCollectionRateCard(IApplicationDbContext context, DashboardCardScope scope)
    {
        _context = context;
        _scope = scope;
    }

    public async Task<KpiCardDto?> BuildAsync(int schoolId, int? campusId, CancellationToken cancellationToken)
    {
        if (await _scope.ForAsync(ModuleCode.Fees, schoolId, campusId, cancellationToken) is not { } campuses)
        {
            return null;
        }

        var allowed = campuses.AllowedCampusIds;
        var billed = await (from i in _context.FeeInvoices.AsNoTracking()
                            join c in _context.Campuses.AsNoTracking() on i.CampusId equals c.Id
                            where i.Status != FeeInvoiceStatus.Voided
                                && (allowed == null || allowed.Contains(i.CampusId))
                                && (campusId == null || i.CampusId == campusId)
                            group i by new { c.Id, c.PublicId, c.Name } into g
                            orderby g.Key.Name
                            select new { g.Key.Id, g.Key.PublicId, g.Key.Name, Amount = g.Sum(i => i.Net + i.LateFine) })
            .ToListAsync(cancellationToken);
        var total = billed.Sum(b => b.Amount);
        if (total <= 0m)
        {
            return null;
        }

        var received = await _context.FeeReceipts.AsNoTracking()
            .GroupBy(r => r.CampusId)
            .Select(g => new { CampusId = g.Key, Amount = g.Sum(r => r.Amount) })
            .ToDictionaryAsync(x => x.CampusId, x => x.Amount, cancellationToken);
        var reversed = await (from v in _context.FeeReceiptReversals.AsNoTracking()
                              join r in _context.FeeReceipts.AsNoTracking() on v.FeeReceiptId equals r.Id
                              group v by r.CampusId into g
                              select new { CampusId = g.Key, Amount = g.Sum(v => v.Amount) })
            .ToDictionaryAsync(x => x.CampusId, x => x.Amount, cancellationToken);

        decimal Collected(int id) => received.GetValueOrDefault(id) - reversed.GetValueOrDefault(id);
        static int Percent(decimal part, decimal whole) => (int)Math.Round(100m * part / whole, MidpointRounding.AwayFromZero);

        var withBills = billed.Where(b => b.Amount > 0m).ToList();
        return new KpiCardDto(
            Key,
            ModuleCode.Fees,
            Percent(withBills.Sum(b => Collected(b.Id)), total),
            withBills.Select(b => new KpiCampusValueDto(b.PublicId, b.Name, Percent(Collected(b.Id), b.Amount))).ToList());
    }
}
