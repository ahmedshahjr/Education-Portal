using EducationPortal.Application.Academics.Common;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Security;
using EducationPortal.Domain.Constants;
using EducationPortal.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.Academics.Queries.GetSections;

/// <summary>A section in a list, with its campus, for the pickers of the attendance screens.</summary>
public sealed record SectionListItemDto(Guid SectionId, string Name, Guid CampusId, string CampusName);

/// <summary>
/// The sections the signed-in user may take a register for (EDP-33), by campus then name. A user sees the sections of the campuses
/// they are assigned to; a teacher sees only the sections they are assigned to. Needs the Attendance module and the View right.
/// </summary>
[Authorize(Module = ModuleCode.Attendance, Right = AccessRight.View)]
public record GetSectionsQuery;

public class GetSectionsQueryHandler
{
    private readonly ICampusAccess _campusAccess;
    private readonly IApplicationDbContext _context;
    private readonly IIdentityService _identityService;
    private readonly IUser _user;

    public GetSectionsQueryHandler(IApplicationDbContext context, ICampusAccess campusAccess, IIdentityService identityService, IUser user)
    {
        _campusAccess = campusAccess;
        _context = context;
        _identityService = identityService;
        _user = user;
    }

    public async Task<IReadOnlyList<SectionListItemDto>> Handle(GetSectionsQuery request, CancellationToken cancellationToken)
    {
        var allowed = (await _campusAccess.GetAllowedCampusIdsAsync(ModuleCode.Attendance, AccessRight.View, cancellationToken))?.ToList();

        var sections = _context.Sections.AsNoTracking()
            .Where(s => allowed == null || allowed.Contains(s.CampusId));
        if (!CourseOwnership.IsAdministrator(_user))
        {
            // A teacher sees only the sections they are assigned to. A user without a person record sees none.
            var personId = await _identityService.FindPersonIdOfAccountAsync(_user.Id ?? string.Empty) ?? -1;
            sections = sections.Where(s => _context.TeacherSectionAssignments.Any(a => a.SectionId == s.Id && a.TeacherUserDetailsId == personId));
        }

        return await (
            from section in sections
            join campus in _context.Campuses.AsNoTracking() on section.CampusId equals campus.Id
            orderby campus.Name, section.Name
            select new SectionListItemDto(section.PublicId, section.Name, campus.PublicId, campus.Name))
            .ToListAsync(cancellationToken);
    }
}
