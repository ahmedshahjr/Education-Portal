using EducationPortal.Application.AcademicCalendar.Common;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Application.HrPayroll.Common;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.HrPayroll.Queries.GetStaffClearances;

/// <summary>
/// The clearances recorded on one campus, with their standing today (EDP-53): pending, verified, expiring soon, expired or
/// failed. Filters by type and by standing. Needs the View right on HR and payroll and the campus.
/// </summary>
[Authorize(Module = ModuleCode.HrPayroll, Right = AccessRight.View)]
public record GetStaffClearancesQuery
{
    /// <summary>The school's public id. The master tenant must send it; a school user may leave it out.</summary>
    public Guid? SchoolId { get; init; }

    /// <summary>The campus's public id. Required: clearances are recorded per campus.</summary>
    public Guid CampusId { get; init; }

    public ClearanceType? Type { get; init; }

    public ClearanceStanding? Standing { get; init; }
}

public class GetStaffClearancesQueryHandler
{
    private readonly ICampusAccess _campusAccess;
    private readonly IApplicationDbContext _context;
    private readonly ICurrentTenant _tenant;
    private readonly TimeProvider _clock;

    public GetStaffClearancesQueryHandler(IApplicationDbContext context, ICurrentTenant tenant, ICampusAccess campusAccess, TimeProvider clock)
    {
        _campusAccess = campusAccess;
        _context = context;
        _tenant = tenant;
        _clock = clock;
    }

    public async Task<IReadOnlyList<StaffClearanceDto>> Handle(GetStaffClearancesQuery request, CancellationToken cancellationToken)
    {
        var schoolId = await SchoolScope.ResolveAsync(_context, _tenant, request.SchoolId, cancellationToken);
        var campusId = await _context.Campuses.Where(c => c.SchoolId == schoolId).ResolveIdAsync(request.CampusId, cancellationToken);
        await _campusAccess.EnsureCampusAsync(campusId, ModuleCode.HrPayroll, AccessRight.View, cancellationToken);

        var clearances = await _context.StaffClearances
            .AsNoTracking()
            .Where(c => c.CampusId == campusId && (request.Type == null || c.Type == request.Type))
            .ToListAsync(cancellationToken);

        var staffIds = clearances.Select(c => c.UserDetailsId).Distinct().ToList();
        var staff = await _context.UserDetails
            .AsNoTracking()
            .Where(u => staffIds.Contains(u.Id))
            .Select(u => new { u.Id, u.PublicId, u.FirstName, u.LastName })
            .ToDictionaryAsync(u => u.Id, cancellationToken);
        var profiles = await _context.StaffProfiles
            .AsNoTracking()
            .Where(p => p.SchoolId == schoolId && staffIds.Contains(p.UserDetailsId))
            .Select(p => new { p.UserDetailsId, p.EmployeeCode, p.Track, p.Department })
            .ToDictionaryAsync(p => p.UserDetailsId, cancellationToken);

        var today = DateOnly.FromDateTime(_clock.GetUtcNow().UtcDateTime);

        return clearances
            .Select(c => (Clearance: c, Standing: c.StandingOn(today)))
            .Where(x => request.Standing is null || x.Standing == request.Standing)
            .Select(x =>
            {
                var person = staff.GetValueOrDefault(x.Clearance.UserDetailsId);
                var profile = profiles.GetValueOrDefault(x.Clearance.UserDetailsId);
                return new StaffClearanceDto(
                    x.Clearance.PublicId,
                    person?.PublicId ?? Guid.Empty,
                    person is null ? string.Empty : $"{person.FirstName} {person.LastName}",
                    request.CampusId,
                    x.Clearance.Type,
                    x.Clearance.Status,
                    x.Standing,
                    x.Clearance.ExpiryDate,
                    profile?.EmployeeCode,
                    profile?.Track,
                    profile?.Department);
            })
            .OrderBy(d => d.StaffName, StringComparer.CurrentCultureIgnoreCase)
            .ThenBy(d => d.Type)
            .ToList();
    }
}
