using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Application.HrPayroll.Common;
using EducationPortal.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.HrPayroll.Queries.GetLeaveApplications;

/// <summary>The leave applications of one campus, newest first (EDP-57). Needs the View right on HR and payroll and the campus.</summary>
[Authorize(Module = ModuleCode.HrPayroll, Right = AccessRight.View)]
public record GetLeaveApplicationsQuery
{
    /// <summary>The school's public id. The master tenant must send it; a school user may leave it out.</summary>
    public Guid? SchoolId { get; init; }

    /// <summary>The campus's public id.</summary>
    public Guid CampusId { get; init; }

    /// <summary>Only applications in this state, or every state when <c>null</c>.</summary>
    public LeaveStatus? Status { get; init; }

    /// <summary>Only leave of this type, or every type when <c>null</c>.</summary>
    public LeaveType? Type { get; init; }

    /// <summary>Only staff of this track, or every track when <c>null</c>.</summary>
    public StaffTrack? Track { get; init; }

    /// <summary>Only leave that overlaps this date or later, when set.</summary>
    public DateOnly? From { get; init; }

    /// <summary>Only leave that starts this date or earlier, when set.</summary>
    public DateOnly? To { get; init; }
}

public class GetLeaveApplicationsQueryHandler
{
    private readonly ICampusAccess _campusAccess;
    private readonly IApplicationDbContext _context;
    private readonly ICurrentTenant _tenant;

    public GetLeaveApplicationsQueryHandler(IApplicationDbContext context, ICurrentTenant tenant, ICampusAccess campusAccess)
    {
        _campusAccess = campusAccess;
        _context = context;
        _tenant = tenant;
    }

    public async Task<IReadOnlyList<LeaveApplicationDto>> Handle(GetLeaveApplicationsQuery request, CancellationToken cancellationToken)
    {
        var schoolId = await SchoolScope.ResolveAsync(_context, _tenant, request.SchoolId, cancellationToken);
        var campusId = await _context.Campuses.Where(c => c.SchoolId == schoolId).ResolveIdAsync(request.CampusId, cancellationToken);
        await _campusAccess.EnsureCampusAsync(campusId, ModuleCode.HrPayroll, AccessRight.View, cancellationToken);

        var rows = await _context.LeaveApplications
            .AsNoTracking()
            .Where(l => l.CampusId == campusId
                && (request.Status == null || l.Status == request.Status)
                && (request.Type == null || l.Type == request.Type)
                && (request.From == null || l.EndDate >= request.From)
                && (request.To == null || l.StartDate <= request.To)
                && (request.Track == null || _context.StaffProfiles.Any(p => p.UserDetailsId == l.UserDetailsId && p.Track == request.Track)))
            .OrderByDescending(l => l.StartDate)
            .Select(l => new
            {
                l.PublicId,
                l.UserDetailsId,
                l.Type,
                l.StartDate,
                l.EndDate,
                l.BillableDays,
                l.Reason,
                l.Status,
                l.DecisionRemarks,
                l.UnpaidDays,
                Track = _context.StaffProfiles.Where(p => p.UserDetailsId == l.UserDetailsId).Select(p => (StaffTrack?)p.Track).FirstOrDefault(),
            })
            .ToListAsync(cancellationToken);

        var staffIds = rows.Select(r => r.UserDetailsId).Distinct().ToList();
        var staff = await _context.UserDetails
            .AsNoTracking()
            .Where(u => staffIds.Contains(u.Id))
            .Select(u => new { u.Id, u.PublicId, u.FirstName, u.LastName })
            .ToDictionaryAsync(u => u.Id, cancellationToken);

        return rows.Select(r =>
        {
            var person = staff.GetValueOrDefault(r.UserDetailsId);
            return new LeaveApplicationDto(
                r.PublicId,
                person?.PublicId ?? Guid.Empty,
                person is null ? string.Empty : $"{person.FirstName} {person.LastName}",
                request.CampusId,
                r.Type,
                r.StartDate,
                r.EndDate,
                r.BillableDays,
                r.Reason,
                r.Status,
                r.DecisionRemarks,
                r.Track,
                r.Type == LeaveType.Unpaid ? r.BillableDays : r.UnpaidDays);
        }).ToList();
    }
}
