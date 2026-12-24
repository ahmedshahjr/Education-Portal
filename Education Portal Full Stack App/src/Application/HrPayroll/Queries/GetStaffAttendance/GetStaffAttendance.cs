using EducationPortal.Application.AcademicCalendar.Common;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Application.HrPayroll.Common;
using EducationPortal.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.HrPayroll.Queries.GetStaffAttendance;

/// <summary>
/// The staff attendance register of one campus for a date range, newest day first (EDP-56). Needs the View right on HR and
/// payroll and the campus. The range is at most 62 days, so a register stays a page of data.
/// </summary>
[Authorize(Module = ModuleCode.HrPayroll, Right = AccessRight.View)]
public record GetStaffAttendanceQuery
{
    /// <summary>The school's public id. The master tenant must send it; a school user may leave it out.</summary>
    public Guid? SchoolId { get; init; }

    /// <summary>The campus's public id. Required: attendance is recorded per campus.</summary>
    public Guid CampusId { get; init; }

    public DateOnly From { get; init; }

    public DateOnly To { get; init; }

    /// <summary>Only the staff on this track (EDP-56). Null means every track.</summary>
    public StaffTrack? Track { get; init; }

    /// <summary>Only the non-teaching staff in this department (EDP-56). Null means every department.</summary>
    public NonTeachingDepartment? Department { get; init; }
}

public class GetStaffAttendanceQueryHandler
{
    public const int MaxRangeDays = 62;

    private readonly ICampusAccess _campusAccess;
    private readonly IApplicationDbContext _context;
    private readonly ICurrentTenant _tenant;

    public GetStaffAttendanceQueryHandler(IApplicationDbContext context, ICurrentTenant tenant, ICampusAccess campusAccess)
    {
        _campusAccess = campusAccess;
        _context = context;
        _tenant = tenant;
    }

    public async Task<IReadOnlyList<StaffAttendanceDto>> Handle(GetStaffAttendanceQuery request, CancellationToken cancellationToken)
    {
        if (request.To < request.From || request.To.DayNumber - request.From.DayNumber > MaxRangeDays)
        {
            throw new ArgumentException("The range must run from an earlier day to a later one, at most 62 days.");
        }

        var schoolId = await SchoolScope.ResolveAsync(_context, _tenant, request.SchoolId, cancellationToken);
        var campusId = await _context.Campuses.Where(c => c.SchoolId == schoolId).ResolveIdAsync(request.CampusId, cancellationToken);
        await _campusAccess.EnsureCampusAsync(campusId, ModuleCode.HrPayroll, AccessRight.View, cancellationToken);

        var rows = await _context.StaffAttendances
            .AsNoTracking()
            .Where(a => a.CampusId == campusId && a.Date >= request.From && a.Date <= request.To)
            .Select(a => new { a.PublicId, a.UserDetailsId, a.Date, a.Status, a.Remarks })
            .ToListAsync(cancellationToken);

        var staffIds = rows.Select(r => r.UserDetailsId).Distinct().ToList();
        var staff = await _context.UserDetails
            .AsNoTracking()
            .Where(u => staffIds.Contains(u.Id))
            .Select(u => new { u.Id, u.PublicId, u.FirstName, u.LastName })
            .ToDictionaryAsync(u => u.Id, cancellationToken);

        var profiles = await _context.StaffProfiles
            .AsNoTracking()
            .Where(p => p.CampusId == campusId && staffIds.Contains(p.UserDetailsId))
            .Select(p => new { p.UserDetailsId, p.Track, p.Department })
            .ToDictionaryAsync(p => p.UserDetailsId, cancellationToken);

        rows = rows
            .Where(r => request.Track is null || profiles.GetValueOrDefault(r.UserDetailsId)?.Track == request.Track)
            .Where(r => request.Department is null || profiles.GetValueOrDefault(r.UserDetailsId)?.Department == request.Department)
            .ToList();

        return rows
            .Select(r =>
            {
                var person = staff.GetValueOrDefault(r.UserDetailsId);
                var profile = profiles.GetValueOrDefault(r.UserDetailsId);
                return new StaffAttendanceDto(
                    r.PublicId,
                    person?.PublicId ?? Guid.Empty,
                    person is null ? string.Empty : $"{person.FirstName} {person.LastName}",
                    request.CampusId,
                    r.Date,
                    r.Status,
                    r.Remarks,
                    profile?.Track,
                    profile?.Department);
            })
            .OrderByDescending(d => d.Date)
            .ThenBy(d => d.StaffName, StringComparer.CurrentCultureIgnoreCase)
            .ToList();
    }
}
