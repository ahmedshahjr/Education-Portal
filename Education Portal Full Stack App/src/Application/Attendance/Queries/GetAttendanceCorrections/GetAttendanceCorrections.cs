using EducationPortal.Application.Academics.Common;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Domain.Constants;
using EducationPortal.Domain.Enums;

namespace EducationPortal.Application.Attendance.Queries.GetAttendanceCorrections;

/// <summary>One change of a saved mark (EDP-34), newest first in the list.</summary>
public sealed record AttendanceCorrectionDto(
    DateTimeOffset ChangedAt,
    Guid CampusId,
    string CampusName,
    Guid SectionId,
    string SectionName,
    DateOnly Date,
    string StudentName,
    AttendanceStatus OldStatus,
    AttendanceStatus NewStatus,
    string Reason,
    string? ChangedBy);

/// <summary>
/// The correction audit log of the saved registers (EDP-34), newest first. Optionally for one section, one student and a range of
/// register dates. A user sees the corrections of the campuses they are assigned to; a teacher sees only those of their own sections.
/// Needs the Attendance module and the View right.
/// </summary>
[Authorize(Module = ModuleCode.Attendance, Right = AccessRight.View)]
public record GetAttendanceCorrectionsQuery
{
    public Guid? CampusId { get; init; }

    public Guid? SectionId { get; init; }

    public Guid? StudentId { get; init; }

    /// <summary>The person who made the change (EDP-34 "Changed By" filter).</summary>
    public Guid? ChangedById { get; init; }

    public DateOnly? From { get; init; }

    public DateOnly? To { get; init; }
}

public class GetAttendanceCorrectionsQueryHandler
{
    private readonly ICampusAccess _campusAccess;
    private readonly IApplicationDbContext _context;
    private readonly IIdentityService _identityService;
    private readonly IUser _user;

    public GetAttendanceCorrectionsQueryHandler(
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

    public async Task<IReadOnlyList<AttendanceCorrectionDto>> Handle(GetAttendanceCorrectionsQuery request, CancellationToken cancellationToken)
    {
        var sectionId = request.SectionId is { } sectionPublicId
            ? await _context.Sections.ResolveIdAsync(sectionPublicId, cancellationToken)
            : (int?)null;
        var campusId = request.CampusId is { } campusPublicId
            ? await _context.Campuses.ResolveIdAsync(campusPublicId, cancellationToken)
            : (int?)null;
        var studentId = request.StudentId is { } studentPublicId
            ? await _context.UserDetails.ResolveIdAsync(studentPublicId, cancellationToken)
            : (int?)null;
        var changedById = request.ChangedById is { } changerPublicId
            ? await _context.UserDetails.ResolveIdAsync(changerPublicId, cancellationToken)
            : (int?)null;
        var allowedCampuses = await _campusAccess.GetAllowedCampusIdsAsync(ModuleCode.Attendance, AccessRight.View, cancellationToken);
        var allowedIds = allowedCampuses?.ToList();

        var audits = from audit in _context.AttendanceCorrectionAudits.AsNoTracking()
                     join register in _context.AttendanceRegisters.AsNoTracking() on audit.RegisterId equals register.Id
                     join section in _context.Sections.AsNoTracking() on register.SectionId equals section.Id
                     join campus in _context.Campuses.AsNoTracking() on audit.CampusId equals campus.Id
                     join student in _context.UserDetails.AsNoTracking() on audit.StudentUserDetailsId equals student.Id
                     where (allowedIds == null || allowedIds.Contains(audit.CampusId))
                         && (campusId == null || audit.CampusId == campusId)
                         && (sectionId == null || register.SectionId == sectionId)
                         && (studentId == null || audit.StudentUserDetailsId == studentId)
                         && (changedById == null || audit.ChangedByUserDetailsId == changedById)
                         && (request.From == null || register.Date >= request.From)
                         && (request.To == null || register.Date <= request.To)
                     select new { audit, register.Date, section, campus, student };

        if (!CourseOwnership.IsAdministrator(_user))
        {
            // A teacher sees only the corrections of the sections they are assigned to. A user without a person record sees none.
            var personId = await _identityService.FindPersonIdOfAccountAsync(_user.Id ?? string.Empty) ?? -1;
            audits = audits.Where(a => _context.TeacherSectionAssignments.Any(t => t.SectionId == a.section.Id && t.TeacherUserDetailsId == personId));
        }

        var rows = await audits
            .OrderByDescending(a => a.audit.ChangedAt)
            .ThenByDescending(a => a.audit.Id)
            .Take(500)
            .ToListAsync(cancellationToken);

        var changerIds = rows.Where(r => r.audit.ChangedByUserDetailsId is not null).Select(r => r.audit.ChangedByUserDetailsId!.Value).Distinct().ToList();
        var changerNames = await _context.UserDetails.AsNoTracking()
            .Where(u => changerIds.Contains(u.Id))
            .Select(u => new { u.Id, Name = u.FirstName + " " + u.LastName })
            .ToDictionaryAsync(u => u.Id, u => u.Name, cancellationToken);

        return rows.Select(r => new AttendanceCorrectionDto(
            r.audit.ChangedAt,
            r.campus.PublicId,
            r.campus.Name,
            r.section.PublicId,
            r.section.Name,
            r.Date,
            r.student.FirstName + " " + r.student.LastName,
            r.audit.OldStatus,
            r.audit.NewStatus,
            r.audit.Reason,
            r.audit.ChangedByUserDetailsId is { } by ? changerNames.GetValueOrDefault(by) : null))
            .ToList();
    }
}
