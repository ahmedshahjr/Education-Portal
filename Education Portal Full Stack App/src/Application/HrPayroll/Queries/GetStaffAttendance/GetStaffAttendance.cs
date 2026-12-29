using EducationPortal.Application.Common.Localization;
using FluentValidation;
using EducationPortal.Application.AcademicCalendar.Common;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Application.HrPayroll.Common;
using EducationPortal.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.HrPayroll.Queries.GetStaffAttendance;

/// <summary>
/// The staff attendance register for a date range, newest day first (EDP-56). Without a campus it covers every campus the
/// user can see. Needs the View right on HR and payroll. The range is at most 62 days, so a register stays a page of data.
/// </summary>
[Authorize(Module = ModuleCode.HrPayroll, Right = AccessRight.View)]
public record GetStaffAttendanceQuery
{
    /// <summary>The school's public id. The master tenant must send it; a school user may leave it out.</summary>
    public Guid? SchoolId { get; init; }

    /// <summary>The campus's public id. Null covers every campus the user can see.</summary>
    public Guid? CampusId { get; init; }

    public DateOnly From { get; init; }

    public DateOnly To { get; init; }

    /// <summary>Only the staff on this track (EDP-56). Null means every track.</summary>
    public StaffTrack? Track { get; init; }

    /// <summary>Only the non-teaching staff in this department (EDP-56). Null means every department.</summary>
    public NonTeachingDepartment? Department { get; init; }
}

public class GetStaffAttendanceQueryValidator : AbstractValidator<GetStaffAttendanceQuery>
{
    public GetStaffAttendanceQueryValidator()
    {
        RuleFor(q => q.To).GreaterThanOrEqualTo(q => q.From);
        RuleFor(q => q.To).Must((q, to) => to.DayNumber - q.From.DayNumber <= GetStaffAttendanceQueryHandler.MaxRangeDays)
            .WithMessage(_ => ValidationMessages.StaffAttendanceRangeTooLong);
    }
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
        var schoolId = await SchoolScope.ResolveAsync(_context, _tenant, request.SchoolId, cancellationToken);
        var campuses = await CampusesInScopeAsync(request, schoolId, cancellationToken);
        var campusIds = campuses.Keys.ToList();

        var rows = await _context.StaffAttendances
            .AsNoTracking()
            .Where(a => campusIds.Contains(a.CampusId) && a.Date >= request.From && a.Date <= request.To)
            .Select(a => new { a.PublicId, a.CampusId, a.UserDetailsId, a.Date, a.Status, a.Remarks, a.CheckInTime, a.CheckOutTime })
            .ToListAsync(cancellationToken);

        var staffIds = rows.Select(r => r.UserDetailsId).Distinct().ToList();
        // A mark stays in the register after the staff record is deleted. Such a row has no name or id: the screen says
        // the record was removed and offers no action on it.
        var staff = await _context.UserDetails
            .AsNoTracking()
            .Where(u => staffIds.Contains(u.Id))
            .Select(u => new { u.Id, u.PublicId, u.FirstName, u.LastName })
            .ToDictionaryAsync(u => u.Id, cancellationToken);

        var profiles = await _context.StaffProfiles
            .AsNoTracking()
            .Where(p => campusIds.Contains(p.CampusId) && staffIds.Contains(p.UserDetailsId))
            .Select(p => new { p.UserDetailsId, p.CampusId, p.Track, p.Department, p.ShiftRoster, p.EmployeeCode })
            .ToDictionaryAsync(p => (p.UserDetailsId, p.CampusId), cancellationToken);

        return rows
            .Select(r =>
            {
                var person = staff.GetValueOrDefault(r.UserDetailsId);
                var profile = profiles.GetValueOrDefault((r.UserDetailsId, r.CampusId));
                return new
                {
                    Row = new StaffAttendanceDto(
                        r.PublicId,
                        person?.PublicId ?? Guid.Empty,
                        person is null ? string.Empty : $"{person.FirstName} {person.LastName}",
                        campuses[r.CampusId].PublicId,
                        r.Date,
                        r.Status,
                        r.Remarks,
                        profile?.Track,
                        profile?.Department,
                        campuses[r.CampusId].Name,
                        profile?.ShiftRoster,
                        r.CheckInTime,
                        r.CheckOutTime,
                        profile?.EmployeeCode ?? string.Empty),
                    Track = profile?.Track,
                    Department = profile?.Department,
                };
            })
            .Where(x => request.Track is null || x.Track == request.Track)
            .Where(x => request.Department is null || x.Department == request.Department)
            .Select(x => x.Row)
            .OrderByDescending(d => d.Date)
            .ThenBy(d => d.StaffName, StringComparer.CurrentCultureIgnoreCase)
            .ThenBy(d => d.CampusName, StringComparer.CurrentCultureIgnoreCase)
            .ToList();
    }

    private async Task<Dictionary<int, (Guid PublicId, string Name)>> CampusesInScopeAsync(GetStaffAttendanceQuery request, int schoolId, CancellationToken cancellationToken)
    {
        var allowed = await _campusAccess.GetAllowedCampusIdsAsync(ModuleCode.HrPayroll, AccessRight.View, cancellationToken);
        var campuses = _context.Campuses.Where(c => c.SchoolId == schoolId);

        if (request.CampusId is { } publicId)
        {
            var campusId = await campuses.ResolveIdAsync(publicId, cancellationToken);
            await _campusAccess.EnsureCampusAsync(campusId, ModuleCode.HrPayroll, AccessRight.View, cancellationToken);
            campuses = campuses.Where(c => c.Id == campusId);
        }
        else if (allowed is not null)
        {
            var ids = allowed.ToList();
            campuses = campuses.Where(c => ids.Contains(c.Id));
        }

        return await campuses
            .AsNoTracking()
            .Select(c => new { c.Id, c.PublicId, c.Name })
            .ToDictionaryAsync(c => c.Id, c => (c.PublicId, c.Name), cancellationToken);
    }
}
