using EducationPortal.Application.Accounting.Common;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.DataLocks.Common;
using EducationPortal.Application.Dashboard.Queries.GetDashboardKpis;
using EducationPortal.Domain.Enums;

namespace EducationPortal.Application.Dashboard.Cards;

/// <summary>
/// Gateway and bank payouts not yet reconciled (EDP-47, EDP-50): the same drift the reconciliation screen shows, as at the end
/// of the period or today.
/// </summary>
public class PayoutDriftCard
{
    public const string Key = "unreconciled-payouts";

    private readonly IApplicationDbContext _context;
    private readonly DashboardCardScope _scope;
    private readonly ITenantLocaleSettings _locale;
    private readonly TimeProvider _time;

    public PayoutDriftCard(IApplicationDbContext context, DashboardCardScope scope, ITenantLocaleSettings locale, TimeProvider time)
    {
        _context = context;
        _scope = scope;
        _locale = locale;
        _time = time;
    }

    public async Task<KpiMoneyCardDto?> BuildAsync(int schoolId, int? campusId, DateOnly? asAt, CancellationToken cancellationToken)
    {
        if (await _scope.ForAsync(ModuleCode.Accounting, schoolId, campusId, cancellationToken) is not { } campuses
            || (await _locale.GetAsync(cancellationToken)).CurrencyCode is not { } currency)
        {
            return null;
        }

        var totals = await PayoutTotals.ReadAsync(
            _context, schoolId, campuses.AllowedCampusIds, campusId, asAt ?? DataLockRules.Today(_time), cancellationToken);

        return new KpiMoneyCardDto(Key, ModuleCode.Accounting, [new KpiCurrencyTotalDto(currency, totals.Booked - totals.Recorded)]);
    }
}
