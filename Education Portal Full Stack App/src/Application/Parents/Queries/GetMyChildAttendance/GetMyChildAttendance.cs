using EducationPortal.Application.Attendance.Common;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Security;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Parents.Common;
using EducationPortal.Application.StudentPortal.Queries.GetMyAttendanceSummary;
using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Domain.Enums;

namespace EducationPortal.Application.Parents.Queries.GetMyChildAttendance;

/// <summary>
/// One linked child's attendance per course, for the signed-in parent (EDP-65). The parent must be linked to the child with
/// academic notices switched on; any other child is refused with 403. Read only. Needs the Attendance module and the View right.
/// </summary>
[Authorize(Module = ModuleCode.Attendance, Right = AccessRight.View)]
public record GetMyChildAttendanceQuery
{
    public Guid StudentId { get; init; }
}

public class GetMyChildAttendanceQueryHandler
{
    private readonly IApplicationDbContext _context;
    private readonly IIdentityService _identityService;
    private readonly IUser _user;

    public GetMyChildAttendanceQueryHandler(IApplicationDbContext context, IIdentityService identityService, IUser user)
    {
        _context = context;
        _identityService = identityService;
        _user = user;
    }

    public async Task<IReadOnlyList<MySectionAttendanceDto>> Handle(GetMyChildAttendanceQuery request, CancellationToken cancellationToken)
    {
        var parentId = await _identityService.FindPersonIdOfAccountAsync(_user.Id ?? string.Empty)
            ?? throw new ForbiddenAccessException();
        var studentId = await _context.UserDetails.ResolveIdAsync(request.StudentId, cancellationToken);
        await ParentChildren.RequireAcademicLinkAsync(_context, parentId, studentId, cancellationToken);

        var rows = await (
            from mark in _context.AttendanceMarks.AsNoTracking()
            join register in _context.AttendanceRegisters.AsNoTracking() on mark.RegisterId equals register.Id
            join section in _context.Sections.AsNoTracking() on register.SectionId equals section.Id
            where mark.StudentUserDetailsId == studentId
            select new { SectionId = section.PublicId, section.Name, mark.Status })
            .ToListAsync(cancellationToken);

        return rows
            .GroupBy(r => new { r.SectionId, r.Name })
            .Select(g => new MySectionAttendanceDto(g.Key.SectionId, g.Key.Name, AttendanceCountsDto.From(g.Select(r => r.Status))))
            .OrderBy(c => c.SectionName, StringComparer.CurrentCultureIgnoreCase)
            .ToList();
    }
}
