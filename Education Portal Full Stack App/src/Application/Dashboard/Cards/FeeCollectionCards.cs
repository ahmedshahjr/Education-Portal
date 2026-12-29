using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.DataLocks.Common;
using EducationPortal.Application.Dashboard.Queries.GetDashboardKpis;
using EducationPortal.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.Dashboard.Cards;

/// <summary>
/// Today's counter and online collection (the accountant), and this month's collection against what was billed for the month
/// (the principal's target) (EDP-50). Collections are receipts less their reversals. Days are UTC, as on the other day views.
/// </summary>
public class FeeCollectionCards
{
    public const string TodayCounterKey = "todays-counter-collection";
    public const string TodayOnlineKey = "todays-online-collection";
    public const string MonthCollectedKey = "month-fees-collected";
    public const string MonthTargetKey = "month-fees-billed";

    private static readonly PaymentMethod[] OnlineMethods = [PaymentMethod.BankTransfer, PaymentMethod.MobileWallet];

    private readonly IApplicationDbContext _context;
    private readonly DashboardCardScope _scope;
    private readonly ITenantLocaleSettings _locale;
    private readonly TimeProvider _time;

    public FeeCollectionCards(IApplicationDbContext context, DashboardCardScope scope, ITenantLocaleSettings locale, TimeProvider time)
    {
        _context = context;
        _scope = scope;
        _locale = locale;
        _time = time;
    }

    public async Task<IReadOnlyList<KpiMoneyCardDto>> BuildAsync(int schoolId, int? campusId, CancellationToken cancellationToken)
    {
        if (await _scope.ForAsync(ModuleCode.Fees, schoolId, campusId, cancellationToken) is not { } campuses
            || (await _locale.GetAsync(cancellationToken)).CurrencyCode is not { } currency)
        {
            return [];
        }

        var allowed = campuses.AllowedCampusIds;
        var today = DataLockRules.Today(_time);
        var monthStart = new DateOnly(today.Year, today.Month, 1);
        var receipts = _context.FeeReceipts.AsNoTracking()
            .Where(r => allowed == null || allowed.Contains(r.CampusId))
            .Where(r => campusId == null || r.CampusId == campusId)
            .Where(r => r.ReceivedOn >= monthStart && r.ReceivedOn <= today);

        // One row per day and method of this month, so the three collection totals come from two queries.
        var received = await receipts
            .GroupBy(r => new { r.ReceivedOn, r.Method })
            .Select(g => new { g.Key.ReceivedOn, g.Key.Method, Amount = g.Sum(r => r.Amount) })
            .ToListAsync(cancellationToken);
        var reversed = await (from v in _context.FeeReceiptReversals.AsNoTracking()
                              join r in receipts on v.FeeReceiptId equals r.Id
                              group v by new { r.ReceivedOn, r.Method } into g
                              select new { g.Key.ReceivedOn, g.Key.Method, Amount = g.Sum(v => v.Amount) })
            .ToListAsync(cancellationToken);
        var net = received.Concat(reversed.Select(v => new { v.ReceivedOn, v.Method, Amount = -v.Amount })).ToList();

        var period = today.ToString("yyyy-MM", System.Globalization.CultureInfo.InvariantCulture);
        var billed = await _context.FeeInvoices.AsNoTracking()
            .Where(i => i.Status != FeeInvoiceStatus.Voided && i.BillingPeriod == period)
            .Where(i => allowed == null || allowed.Contains(i.CampusId))
            .Where(i => campusId == null || i.CampusId == campusId)
            .SumAsync(i => (decimal?)(i.Net + i.LateFine), cancellationToken) ?? 0m;

        KpiMoneyCardDto Card(string key, decimal amount) => new(key, ModuleCode.Fees, [new KpiCurrencyTotalDto(currency, amount)]);

        return
        [
            Card(TodayCounterKey, net.Where(x => x.ReceivedOn == today && !OnlineMethods.Contains(x.Method)).Sum(x => x.Amount)),
            Card(TodayOnlineKey, net.Where(x => x.ReceivedOn == today && OnlineMethods.Contains(x.Method)).Sum(x => x.Amount)),
            Card(MonthCollectedKey, net.Sum(x => x.Amount)),
            Card(MonthTargetKey, billed),
        ];
    }
}
