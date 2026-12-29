using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.DataLocks.Common;
using EducationPortal.Application.Dashboard.Queries.GetDashboardKpis;
using EducationPortal.Application.Fees.Common;
using EducationPortal.Domain.Enums;

namespace EducationPortal.Application.Dashboard.Cards;

/// <summary>The four defaulter aging buckets (EDP-42, EDP-50), from the same report the aging screen shows.</summary>
public class FeeAgingCards
{
    public const string CurrentKey = "fees-not-due";
    public const string Days1To30Key = "fees-overdue-1-30";
    public const string Days31To60Key = "fees-overdue-31-60";
    public const string Days61PlusKey = "fees-overdue";

    private static readonly (string Key, string Bucket)[] Cards =
    [
        (CurrentKey, FeeAgingReportBuilder.BucketCurrent),
        (Days1To30Key, FeeAgingReportBuilder.Bucket1To30),
        (Days31To60Key, FeeAgingReportBuilder.Bucket31To60),
        (Days61PlusKey, FeeAgingReportBuilder.Bucket61Plus),
    ];

    private readonly IApplicationDbContext _context;
    private readonly DashboardCardScope _scope;
    private readonly ITenantLocaleSettings _locale;
    private readonly TimeProvider _time;

    public FeeAgingCards(IApplicationDbContext context, DashboardCardScope scope, ITenantLocaleSettings locale, TimeProvider time)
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

        var report = await FeeAgingReportBuilder.BuildAsync(
            _context,
            campuses.AllowedCampusIds,
            campusId,
            new FeeAgingFilter(null, null, null, null, null),
            DataLockRules.Today(_time),
            cancellationToken);

        return Cards
            .Select(card => new KpiMoneyCardDto(
                card.Key,
                ModuleCode.Fees,
                [new KpiCurrencyTotalDto(currency, report.Buckets.Single(b => b.Bucket == card.Bucket).Amount)]))
            .ToList();
    }
}
