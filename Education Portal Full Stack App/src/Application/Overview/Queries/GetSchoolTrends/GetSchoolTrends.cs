using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Security;
using EducationPortal.Application.Overview.Common;
using EducationPortal.Domain.Enums;

namespace EducationPortal.Application.Overview.Queries.GetSchoolTrends;

/// <summary>One month of a trend. <paramref name="Month"/> is the month's first day (UTC).</summary>
public sealed record TrendPointDto(DateOnly Month, int? Value);

/// <summary>
/// The school's monthly trends. A series is null when the user may not view it (module off or no View right). An attendance
/// month with no marks has a null value, so no rate is made up.
/// </summary>
public sealed record SchoolTrendsDto(IReadOnlyList<TrendPointDto>? Enrolments, IReadOnlyList<TrendPointDto>? Attendance);

/// <summary>
/// New enrolments and the attendance rate per month, for the last six months including this one (EDP-85). Aggregated on the
/// server for the school the request's host resolves to.
/// </summary>
[Authorize(Module = ModuleCode.Campus, Right = AccessRight.View)]
public sealed record GetSchoolTrendsQuery
{
    /// <summary>Only this campus. Optional.</summary>
    public Guid? CampusId { get; init; }
}

public class GetSchoolTrendsQueryHandler
{
    public const int Months = 6;

    private readonly IApplicationDbContext _context;
    private readonly ICurrentTenant _tenant;
    private readonly OverviewCampusScope _scope;
    private readonly TimeProvider _time;

    public GetSchoolTrendsQueryHandler(IApplicationDbContext context, ICurrentTenant tenant, OverviewCampusScope scope, TimeProvider time)
    {
        _context = context;
        _tenant = tenant;
        _scope = scope;
        _time = time;
    }

    public async Task<SchoolTrendsDto> Handle(GetSchoolTrendsQuery request, CancellationToken cancellationToken)
    {
        if (_tenant.IsMaster)
        {
            return new SchoolTrendsDto(null, null);
        }

        var campusId = await _scope.ResolveFilterAsync(request.CampusId, cancellationToken);
        var today = DateOnly.FromDateTime(_time.GetUtcNow().UtcDateTime);
        var first = new DateOnly(today.Year, today.Month, 1).AddMonths(1 - Months);
        var months = Enumerable.Range(0, Months).Select(i => first.AddMonths(i)).ToList();

        return new SchoolTrendsDto(
            await EnrolmentsAsync(months, await _scope.ViewableAsync(ModuleCode.AcademicSetup, campusId, cancellationToken), cancellationToken),
            await AttendanceAsync(months, await _scope.ViewableAsync(ModuleCode.Attendance, campusId, cancellationToken), cancellationToken));
    }

    /// <summary>First enrolments only: a promotion or transfer continues an enrolment and is not a new one.</summary>
    private async Task<IReadOnlyList<TrendPointDto>?> EnrolmentsAsync(
        IReadOnlyList<DateOnly> months, IReadOnlyList<int> campuses, CancellationToken cancellationToken)
    {
        if (campuses.Count == 0)
        {
            return null;
        }

        var from = new DateTimeOffset(months[0].ToDateTime(TimeOnly.MinValue), TimeSpan.Zero);
        var counts = await (from e in _context.Enrolments.AsNoTracking()
                            join o in _context.ClassOfferings.AsNoTracking() on e.ClassOfferingId equals o.Id
                            where e.PreviousEnrolmentId == null && e.Created >= @from && campuses.Contains(o.CampusId)
                            group e by new { e.Created.Year, e.Created.Month } into g
                            select new { g.Key.Year, g.Key.Month, Count = g.Count() })
            .ToListAsync(cancellationToken);

        return months
            .Select(m => new TrendPointDto(m, counts.SingleOrDefault(c => c.Year == m.Year && c.Month == m.Month)?.Count ?? 0))
            .ToList();
    }

    private async Task<IReadOnlyList<TrendPointDto>?> AttendanceAsync(
        IReadOnlyList<DateOnly> months, IReadOnlyList<int> campuses, CancellationToken cancellationToken)
    {
        if (campuses.Count == 0)
        {
            return null;
        }

        var from = months[0];
        var marks = await (from m in _context.AttendanceMarks.AsNoTracking()
                           join r in _context.AttendanceRegisters.AsNoTracking() on m.RegisterId equals r.Id
                           where r.Date >= @from && campuses.Contains(r.CampusId)
                           group m by new { r.Date.Year, r.Date.Month } into g
                           select new
                           {
                               g.Key.Year,
                               g.Key.Month,
                               Total = g.Count(),
                               Present = g.Count(m => m.Status == AttendanceStatus.Present || m.Status == AttendanceStatus.Late),
                           })
            .ToListAsync(cancellationToken);

        return months
            .Select(m =>
            {
                var month = marks.SingleOrDefault(x => x.Year == m.Year && x.Month == m.Month);
                return new TrendPointDto(m, month is null ? null : (int)Math.Round(100.0 * month.Present / month.Total, MidpointRounding.AwayFromZero));
            })
            .ToList();
    }
}
