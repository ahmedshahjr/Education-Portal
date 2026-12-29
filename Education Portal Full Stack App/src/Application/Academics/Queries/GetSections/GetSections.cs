using EducationPortal.Application.Attendance.Common;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Security;
using EducationPortal.Domain.Constants;
using EducationPortal.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.Academics.Queries.GetSections;

/// <summary>A section in a list, with its class, academic year and campus, for the pickers of the attendance screens.</summary>
public sealed record SectionListItemDto(Guid SectionId, string Name, ClassLevel Level, string AcademicYear, Guid CampusId, string CampusName);

/// <summary>
/// The sections the signed-in user may take a register for (EDP-33), by campus, class then name. A user sees the sections of the campuses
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
            join offering in _context.ClassOfferings.AsNoTracking() on section.ClassOfferingId equals offering.Id
            orderby campus.Name, offering.AcademicYear, offering.Level, section.Name
            select new SectionListItemDto(
                section.PublicId, section.Name, offering.Level, offering.AcademicYear, campus.PublicId, campus.Name))
            .ToListAsync(cancellationToken);
    }
}
