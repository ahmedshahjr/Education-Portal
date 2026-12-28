using EducationPortal.Application.Attendance.Common;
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
    private readonly IApplicationDbContext _context;
    private readonly AttendanceSectionScope _scope;

    public GetSectionsQueryHandler(IApplicationDbContext context, AttendanceSectionScope scope)
    {
        _context = context;
        _scope = scope;
    }

    public async Task<IReadOnlyList<SectionListItemDto>> Handle(GetSectionsQuery request, CancellationToken cancellationToken)
    {
        var visible = await _scope.VisibleSectionIdsAsync(cancellationToken);

        var sections = _context.Sections.AsNoTracking()
            .Where(s => visible.Contains(s.Id));

        return await (
            from section in sections
            join campus in _context.Campuses.AsNoTracking() on section.CampusId equals campus.Id
            orderby campus.Name, section.Name
            select new SectionListItemDto(section.PublicId, section.Name, campus.PublicId, campus.Name))
            .ToListAsync(cancellationToken);
    }
}
