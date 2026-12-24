using EducationPortal.Application.Academics.Common;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Domain.Constants;
using EducationPortal.Domain.Enums;

namespace EducationPortal.Application.Attendance.Queries.GetAttendanceLockHistory;

/// <summary>One lock or unlock of a saved register (EDP-34). The reason is set only for an unlock.</summary>
public sealed record AttendanceLockChangeDto(
    DateTimeOffset ChangedAt,
    Guid CampusId,
    string CampusName,
    Guid SectionId,
    string SectionName,
    DateOnly Date,
    bool Locked,
    string? Reason,
    string? ChangedBy);

/// <summary>
/// The lock history of the saved registers (EDP-34), newest first. Optionally for one section. A user sees the changes of the
/// campuses they are assigned to; a teacher sees only those of their own sections. Needs the Attendance module and the View right.
/// </summary>
[Authorize(Module = ModuleCode.Attendance, Right = AccessRight.View)]
public record GetAttendanceLockHistoryQuery
{
    public Guid? SectionId { get; init; }
}

public class GetAttendanceLockHistoryQueryHandler
{
    private readonly ICampusAccess _campusAccess;
    private readonly IApplicationDbContext _context;
    private readonly IIdentityService _identityService;
    private readonly IUser _user;

    public GetAttendanceLockHistoryQueryHandler(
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

    public async Task<IReadOnlyList<AttendanceLockChangeDto>> Handle(GetAttendanceLockHistoryQuery request, CancellationToken cancellationToken)
    {
        var sectionId = request.SectionId is { } sectionPublicId
            ? await _context.Sections.ResolveIdAsync(sectionPublicId, cancellationToken)
            : (int?)null;
        var allowedCampuses = await _campusAccess.GetAllowedCampusIdsAsync(ModuleCode.Attendance, AccessRight.View, cancellationToken);
        var allowedIds = allowedCampuses?.ToList();

        var changes = from change in _context.AttendanceRegisterLockChanges.AsNoTracking()
                      join register in _context.AttendanceRegisters.AsNoTracking() on change.RegisterId equals register.Id
                      join section in _context.Sections.AsNoTracking() on register.SectionId equals section.Id
                      join campus in _context.Campuses.AsNoTracking() on change.CampusId equals campus.Id
                      where (allowedIds == null || allowedIds.Contains(change.CampusId))
                          && (sectionId == null || register.SectionId == sectionId)
                      select new { change, register.Date, section, campus };

        if (!CourseOwnership.IsAdministrator(_user))
        {
            // A teacher sees only the changes of the sections they are assigned to. A user without a person record sees none.
            var personId = await _identityService.FindPersonIdOfAccountAsync(_user.Id ?? string.Empty) ?? -1;
            changes = changes.Where(c => _context.TeacherSectionAssignments.Any(t => t.SectionId == c.section.Id && t.TeacherUserDetailsId == personId));
        }

        var rows = await changes
            .OrderByDescending(c => c.change.ChangedAt)
            .ThenByDescending(c => c.change.Id)
            .Take(500)
            .ToListAsync(cancellationToken);

        var changerIds = rows.Where(r => r.change.ChangedByUserDetailsId is not null).Select(r => r.change.ChangedByUserDetailsId!.Value).Distinct().ToList();
        var changerNames = await _context.UserDetails.AsNoTracking()
            .Where(u => changerIds.Contains(u.Id))
            .Select(u => new { u.Id, Name = u.FirstName + " " + u.LastName })
            .ToDictionaryAsync(u => u.Id, u => u.Name, cancellationToken);

        return rows.Select(r => new AttendanceLockChangeDto(
            r.change.ChangedAt,
            r.campus.PublicId,
            r.campus.Name,
            r.section.PublicId,
            r.section.Name,
            r.Date,
            r.change.Locked,
            r.change.Reason,
            r.change.ChangedByUserDetailsId is { } by ? changerNames.GetValueOrDefault(by) : null))
            .ToList();
    }
}
