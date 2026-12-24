using EducationPortal.Application.Academics.Common;
using EducationPortal.Application.Attendance.Common;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Domain.Constants;
using EducationPortal.Domain.Enums;

namespace EducationPortal.Application.Attendance.Queries.GetAttendanceRegisters;

/// <summary>
/// The saved registers, newest first, optionally for one section and a date range (EDP-33). A user sees the registers of the campuses
/// they are assigned to; a teacher sees only the registers of the sections they are assigned to. Needs the Attendance module and the
/// View right.
/// </summary>
[Authorize(Module = ModuleCode.Attendance, Right = AccessRight.View)]
public record GetAttendanceRegistersQuery
{
    public Guid? SectionId { get; init; }

    public DateOnly? From { get; init; }

    public DateOnly? To { get; init; }

    /// <summary>True lists only locked registers, false only open ones, null both.</summary>
    public bool? Locked { get; init; }
}

public class GetAttendanceRegistersQueryHandler
{
    private readonly ICampusAccess _campusAccess;
    private readonly IApplicationDbContext _context;
    private readonly IIdentityService _identityService;
    private readonly IUser _user;

    public GetAttendanceRegistersQueryHandler(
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

    public async Task<IReadOnlyList<AttendanceRegisterSummaryDto>> Handle(GetAttendanceRegistersQuery request, CancellationToken cancellationToken)
    {
        var sectionId = request.SectionId is { } publicId
            ? await _context.Sections.ResolveIdAsync(publicId, cancellationToken)
            : (int?)null;
        var allowedCampuses = await _campusAccess.GetAllowedCampusIdsAsync(ModuleCode.Attendance, AccessRight.View, cancellationToken);
        var allowedIds = allowedCampuses?.ToList();

        var registers = _context.AttendanceRegisters.AsNoTracking()
            .Where(r => (allowedIds == null || allowedIds.Contains(r.CampusId))
                && (sectionId == null || r.SectionId == sectionId)
                && (request.From == null || r.Date >= request.From)
                && (request.To == null || r.Date <= request.To)
                && (request.Locked == null || r.IsLocked == request.Locked));

        if (!CourseOwnership.IsAdministrator(_user))
        {
            // A teacher sees only the registers of the sections they are assigned to. A user without a person record sees none.
            var personId = await _identityService.FindPersonIdOfAccountAsync(_user.Id ?? string.Empty) ?? -1;
            registers = registers.Where(r => _context.TeacherSectionAssignments.Any(a => a.SectionId == r.SectionId && a.TeacherUserDetailsId == personId));
        }

        var rows = await (
            from register in registers
            join section in _context.Sections.AsNoTracking() on register.SectionId equals section.Id
            join campus in _context.Campuses.AsNoTracking() on register.CampusId equals campus.Id
            join marker in _context.UserDetails.AsNoTracking() on register.MarkedByUserDetailsId equals marker.Id into markers
            from marker in markers.DefaultIfEmpty()
            orderby register.Date descending, register.Id descending
            select new
            {
                register.Id,
                register.PublicId,
                SectionId = section.PublicId,
                section.Name,
                CampusId = campus.PublicId,
                CampusName = campus.Name,
                register.Date,
                register.IsLocked,
                MarkedBy = marker == null ? null : marker.FirstName + " " + marker.LastName,
            })
            .ToListAsync(cancellationToken);

        // The counts come from one grouped query, not from a call inside the projection, so the database does the counting.
        var registerIds = rows.Select(r => r.Id).ToList();
        var statusesByRegister = (await _context.AttendanceMarks.AsNoTracking()
            .Where(m => registerIds.Contains(m.RegisterId))
            .Select(m => new { m.RegisterId, m.Status })
            .ToListAsync(cancellationToken))
            .GroupBy(m => m.RegisterId)
            .ToDictionary(g => g.Key, g => g.Select(m => m.Status).ToList());

        return rows
            .Select(r => new AttendanceRegisterSummaryDto(
                r.PublicId,
                r.SectionId,
                r.Name,
                r.CampusId,
                r.Date,
                AttendanceCountsDto.From(statusesByRegister.GetValueOrDefault(r.Id) ?? []),
                r.IsLocked,
                r.MarkedBy,
                r.CampusName))
            .ToList();
    }
}
