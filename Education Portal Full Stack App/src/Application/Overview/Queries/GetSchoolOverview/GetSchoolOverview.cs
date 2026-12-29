using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Security;
using EducationPortal.Application.Overview.Common;
using EducationPortal.Domain.Enums;

namespace EducationPortal.Application.Overview.Queries.GetSchoolOverview;

/// <summary>
/// One campus's counts for the school dashboard. A count is null when the user may not view it there (module off or no View
/// right), which is not the same as zero.
/// </summary>
public sealed record CampusSummaryDto(Guid CampusId, string CampusName, int? Students, int? Staff, int? Enrolments);

/// <summary>The campuses of the school the user may view, each with its counts.</summary>
public sealed record SchoolOverviewDto(IReadOnlyList<CampusSummaryDto> Campuses);

/// <summary>
/// The campus, enrolment and staff summary of the school dashboard (EDP-85). Aggregated on the server, for the school the
/// request's host resolves to. The master tenant has no school dashboard and gets no campuses.
/// </summary>
[Authorize(Module = ModuleCode.Campus, Right = AccessRight.View)]
public sealed record GetSchoolOverviewQuery
{
    /// <summary>Only this campus. Optional.</summary>
    public Guid? CampusId { get; init; }
}

public class GetSchoolOverviewQueryHandler
{
    private readonly IApplicationDbContext _context;
    private readonly ICurrentTenant _tenant;
    private readonly OverviewCampusScope _scope;

    public GetSchoolOverviewQueryHandler(IApplicationDbContext context, ICurrentTenant tenant, OverviewCampusScope scope)
    {
        _context = context;
        _tenant = tenant;
        _scope = scope;
    }

    public async Task<SchoolOverviewDto> Handle(GetSchoolOverviewQuery request, CancellationToken cancellationToken)
    {
        if (_tenant.IsMaster)
        {
            return new SchoolOverviewDto([]);
        }

        var campusId = await _scope.ResolveFilterAsync(request.CampusId, cancellationToken);
        var visible = await _scope.ViewableAsync(ModuleCode.Campus, campusId, cancellationToken);
        var students = await StudentsAsync(await _scope.ViewableAsync(ModuleCode.Students, campusId, cancellationToken), cancellationToken);
        var staff = await StaffAsync(await _scope.ViewableAsync(ModuleCode.Staff, campusId, cancellationToken), cancellationToken);
        var enrolments = await EnrolmentsAsync(await _scope.ViewableAsync(ModuleCode.AcademicSetup, campusId, cancellationToken), cancellationToken);

        var campuses = await _context.Campuses
            .AsNoTracking()
            .Where(c => visible.Contains(c.Id))
            .OrderBy(c => c.Kind)
            .ThenBy(c => c.Name)
            .ThenBy(c => c.Id)
            .Select(c => new { c.Id, c.PublicId, c.Name })
            .ToListAsync(cancellationToken);

        return new SchoolOverviewDto(campuses
            .Select(c => new CampusSummaryDto(
                c.PublicId,
                c.Name,
                students.TryGetValue(c.Id, out var studentCount) ? studentCount : null,
                staff.TryGetValue(c.Id, out var staffCount) ? staffCount : null,
                enrolments.TryGetValue(c.Id, out var enrolmentCount) ? enrolmentCount : null))
            .ToList());
    }

    private async Task<Dictionary<int, int>> StudentsAsync(IReadOnlyList<int> campuses, CancellationToken cancellationToken) =>
        WithZeros(campuses, await (from uc in _context.UserCampuses.AsNoTracking()
                                   join p in _context.StudentProfiles.AsNoTracking() on uc.UserDetailsId equals p.UserDetailsId
                                   where p.Status == StudentStatus.Active && campuses.Contains(uc.CampusId)
                                   group uc by uc.CampusId into g
                                   select new { g.Key, Count = g.Count() })
            .ToDictionaryAsync(g => g.Key, g => g.Count, cancellationToken));

    private async Task<Dictionary<int, int>> StaffAsync(IReadOnlyList<int> campuses, CancellationToken cancellationToken) =>
        WithZeros(campuses, await _context.StaffProfiles
            .AsNoTracking()
            .Where(p => campuses.Contains(p.CampusId))
            .GroupBy(p => p.CampusId)
            .Select(g => new { g.Key, Count = g.Count() })
            .ToDictionaryAsync(g => g.Key, g => g.Count, cancellationToken));

    private async Task<Dictionary<int, int>> EnrolmentsAsync(IReadOnlyList<int> campuses, CancellationToken cancellationToken) =>
        WithZeros(campuses, await (from e in _context.Enrolments.AsNoTracking()
                                   join o in _context.ClassOfferings.AsNoTracking() on e.ClassOfferingId equals o.Id
                                   where e.Status == EnrolmentStatus.Active && campuses.Contains(o.CampusId)
                                   group e by o.CampusId into g
                                   select new { g.Key, Count = g.Count() })
            .ToDictionaryAsync(g => g.Key, g => g.Count, cancellationToken));

    /// <summary>A viewable campus with no rows counts zero; a campus that is not viewable stays absent.</summary>
    private static Dictionary<int, int> WithZeros(IReadOnlyList<int> campuses, Dictionary<int, int> counts) =>
        campuses.ToDictionary(id => id, id => counts.GetValueOrDefault(id));
}
