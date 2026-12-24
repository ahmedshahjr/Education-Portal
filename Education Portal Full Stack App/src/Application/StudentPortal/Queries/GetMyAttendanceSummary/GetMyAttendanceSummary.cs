using EducationPortal.Application.Attendance.Common;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Security;
using EducationPortal.Domain.Enums;

namespace EducationPortal.Application.StudentPortal.Queries.GetMyAttendanceSummary;

/// <summary>A student's attendance in one course: how many days each status was recorded, and the percentage.</summary>
public sealed record MySectionAttendanceDto(Guid SectionId, string SectionName, AttendanceCountsDto Counts);

/// <summary>
/// The signed-in student's own attendance per course (EDP-64). Only the marks of the student's own person record are read, only on
/// campuses the user may view in the Attendance module. An account with no marks sees an empty list. Read only. Needs the
/// Attendance module and the View right.
/// </summary>
[Authorize(Module = ModuleCode.Attendance, Right = AccessRight.View)]
public record GetMyAttendanceSummaryQuery;

public class GetMyAttendanceSummaryQueryHandler
{
    private readonly ICampusAccess _campusAccess;
    private readonly IApplicationDbContext _context;
    private readonly IIdentityService _identityService;
    private readonly IUser _user;

    public GetMyAttendanceSummaryQueryHandler(
        IApplicationDbContext context,
        ICampusAccess campusAccess,
        IIdentityService identityService,
        IUser user)
    {
        _campusAccess = campusAccess;
        _context = context;
        _identityService = identityService;
        _user = user;
    }

    public async Task<IReadOnlyList<MySectionAttendanceDto>> Handle(GetMyAttendanceSummaryQuery request, CancellationToken cancellationToken)
    {
        var personId = await _identityService.FindPersonIdOfAccountAsync(_user.Id ?? string.Empty);
        if (personId is null)
        {
            return [];
        }

        var allowedCampuses = (await _campusAccess.GetAllowedCampusIdsAsync(ModuleCode.Attendance, AccessRight.View, cancellationToken))?.ToList();

        var rows = await (
            from mark in _context.AttendanceMarks.AsNoTracking()
            join register in _context.AttendanceRegisters.AsNoTracking() on mark.RegisterId equals register.Id
            join section in _context.Sections.AsNoTracking() on register.SectionId equals section.Id
            where mark.StudentUserDetailsId == personId.Value
                && (allowedCampuses == null || allowedCampuses.Contains(register.CampusId))
            select new { SectionId = section.PublicId, section.Name, mark.Status })
            .ToListAsync(cancellationToken);

        return rows
            .GroupBy(r => new { r.SectionId, r.Name })
            .Select(g => new MySectionAttendanceDto(g.Key.SectionId, g.Key.Name, AttendanceCountsDto.From(g.Select(r => r.Status))))
            .OrderBy(c => c.SectionName, StringComparer.CurrentCultureIgnoreCase)
            .ToList();
    }
}
