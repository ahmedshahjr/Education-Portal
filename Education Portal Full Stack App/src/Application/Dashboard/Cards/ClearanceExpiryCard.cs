using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.DataLocks.Common;
using EducationPortal.Application.Dashboard.Queries.GetDashboardKpis;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.Dashboard.Cards;

/// <summary>
/// Verified staff clearances and licences that have expired or expire within the warning period (EDP-50, the HR manager's card).
/// </summary>
public class ClearanceExpiryCard
{
    public const string Key = "expiring-clearances";

    private readonly IApplicationDbContext _context;
    private readonly DashboardCardScope _scope;
    private readonly TimeProvider _time;

    public ClearanceExpiryCard(IApplicationDbContext context, DashboardCardScope scope, TimeProvider time)
    {
        _context = context;
        _scope = scope;
        _time = time;
    }

    public async Task<KpiCardDto?> BuildAsync(int schoolId, int? campusId, CancellationToken cancellationToken)
    {
        if (await _scope.ForAsync(ModuleCode.HrPayroll, schoolId, campusId, cancellationToken) is not { } campuses)
        {
            return null;
        }

        var allowed = campuses.AllowedCampusIds;
        var lastDay = DataLockRules.Today(_time).AddDays(StaffClearance.ExpiryWarningDays);
        var byCampus = await (from s in _context.StaffClearances.AsNoTracking()
                              join c in _context.Campuses.AsNoTracking() on s.CampusId equals c.Id
                              where s.Status == ClearanceStatus.Verified && s.ExpiryDate <= lastDay
                                  && (allowed == null || allowed.Contains(s.CampusId))
                                  && (campusId == null || s.CampusId == campusId)
                              group c by new { c.PublicId, c.Name } into g
                              orderby g.Key.Name
                              select new KpiCampusValueDto(g.Key.PublicId, g.Key.Name, g.Count()))
            .ToListAsync(cancellationToken);

        return new KpiCardDto(Key, ModuleCode.HrPayroll, byCampus.Sum(v => v.Value), byCampus);
    }
}
