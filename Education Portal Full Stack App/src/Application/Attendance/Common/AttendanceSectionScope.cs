using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.Attendance.Common;

/// <summary>
/// Which sections' attendance the signed-in person may see (EDP-33, EDP-34, SEC-AUTHZ-04): every section of a campus where
/// they hold the Attendance Approve right (a principal, and the school's administrators), and otherwise only the sections
/// they are assigned to teach. Never outside the campuses they may view.
/// </summary>
public sealed class AttendanceSectionScope
{
    private readonly IApplicationDbContext _context;
    private readonly ICampusAccess _campusAccess;
    private readonly IIdentityService _identityService;
    private readonly IUser _user;

    public AttendanceSectionScope(IApplicationDbContext context, ICampusAccess campusAccess, IIdentityService identityService, IUser user)
    {
        _context = context;
        _campusAccess = campusAccess;
        _identityService = identityService;
        _user = user;
    }

    /// <summary>The internal ids of the visible sections, as a query to filter with.</summary>
    public async Task<IQueryable<int>> VisibleSectionIdsAsync(CancellationToken cancellationToken)
    {
        var viewable = (await _campusAccess.GetAllowedCampusIdsAsync(ModuleCode.Attendance, AccessRight.View, cancellationToken))?.ToList();
        var sections = _context.Sections.AsNoTracking()
            .Where(s => viewable == null || viewable.Contains(s.CampusId));

        var approvable = (await _campusAccess.GetAllowedCampusIdsAsync(ModuleCode.Attendance, AccessRight.Approve, cancellationToken))?.ToList();
        if (approvable is not null)
        {
            // A user without a person record teaches nothing.
            var personId = await _identityService.FindPersonIdOfAccountAsync(_user.Id ?? string.Empty) ?? -1;
            sections = sections.Where(s => approvable.Contains(s.CampusId)
                || _context.TeacherSectionAssignments.Any(a => a.SectionId == s.Id && a.TeacherUserDetailsId == personId));
        }

        return sections.Select(s => s.Id);
    }
}
