using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Security;
using EducationPortal.Application.Parents.Common;
using EducationPortal.Domain.Enums;

namespace EducationPortal.Application.Parents.Queries.GetMyChildSummaries;

/// <summary>
/// The household header of the parent portal (EDP-65): each linked child with the class level of the active enrolment and the
/// name of the child's first campus. A child with no active enrolment or no campus has no level or campus name. Needs the
/// Students module. Only the signed-in parent's linked children are returned (SEC-AUTHZ-04), and an account that is not a parent's
/// is refused with 403.
/// </summary>
[Authorize(Module = ModuleCode.Students)]
public record GetMyChildSummariesQuery;

/// <summary>A linked child in the household header. The notice flags say which tabs the parent may see; the server still refuses the rest.</summary>
public record MyChildSummaryDto(Guid Id, string FirstName, string? LastName, ClassLevel? ClassLevel, string? CampusName, bool ReceivesAcademicNotices, bool ReceivesFinancialNotices);

public class GetMyChildSummariesQueryHandler
{
    private readonly IApplicationDbContext _context;
    private readonly IIdentityService _identityService;
    private readonly IUser _user;

    public GetMyChildSummariesQueryHandler(IApplicationDbContext context, IIdentityService identityService, IUser user)
    {
        _context = context;
        _identityService = identityService;
        _user = user;
    }

    public async Task<IReadOnlyList<MyChildSummaryDto>> Handle(GetMyChildSummariesQuery request, CancellationToken cancellationToken)
    {
        var parentId = await ParentPersona.RequireAsync(_context, _identityService, _user, cancellationToken);

        var children = await _context.ParentStudents
            .AsNoTracking()
            .Where(l => l.ParentUserDetailsId == parentId)
            .Join(
                _context.UserDetails.AsNoTracking(),
                l => l.StudentUserDetailsId,
                u => u.Id,
                (l, u) => new { u.Id, u.PublicId, u.FirstName, u.LastName, l.ReceivesAcademicNotices, l.ReceivesFinancialNotices })
            .OrderBy(u => u.LastName)
            .ThenBy(u => u.FirstName)
            .ToListAsync(cancellationToken);

        var childIds = children.Select(c => c.Id).ToList();

        var levels = await _context.Enrolments
            .AsNoTracking()
            .Where(e => childIds.Contains(e.StudentUserDetailsId) && e.Status == EnrolmentStatus.Active)
            .Join(_context.ClassOfferings.AsNoTracking(), e => e.ClassOfferingId, o => o.Id, (e, o) => new { e.StudentUserDetailsId, o.Level })
            .ToListAsync(cancellationToken);

        var campuses = await _context.UserCampuses
            .AsNoTracking()
            .Where(uc => childIds.Contains(uc.UserDetailsId))
            .Join(_context.Campuses.AsNoTracking(), uc => uc.CampusId, c => c.Id, (uc, c) => new { uc.UserDetailsId, c.Name, uc.CampusId })
            .OrderBy(x => x.CampusId)
            .ToListAsync(cancellationToken);

        return children
            .Select(c => new MyChildSummaryDto(
                c.PublicId,
                c.FirstName,
                c.LastName,
                levels.Where(l => l.StudentUserDetailsId == c.Id).Select(l => (ClassLevel?)l.Level).FirstOrDefault(),
                campuses.Where(x => x.UserDetailsId == c.Id).Select(x => x.Name).FirstOrDefault(),
                c.ReceivesAcademicNotices,
                c.ReceivesFinancialNotices))
            .ToList();
    }
}
