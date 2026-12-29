using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.Academics.Queries.GetClassSections;

/// <summary>
/// The sections of one class with the students in each, for the year-end promotion screen (EDP-38). Needs the Academic setup
/// module and the View right on the class's campus.
/// </summary>
[Authorize(Module = ModuleCode.AcademicSetup, Right = AccessRight.View)]
public record GetClassSectionsQuery
{
    public Guid ClassOfferingId { get; init; }
}

public record ClassSectionDto(Guid Id, string Name, IReadOnlyList<Guid> StudentIds);

public class GetClassSectionsQueryValidator : AbstractValidator<GetClassSectionsQuery>
{
    public GetClassSectionsQueryValidator() => RuleFor(q => q.ClassOfferingId).NotEmpty();
}

public class GetClassSectionsQueryHandler
{
    private readonly IApplicationDbContext _context;
    private readonly ICampusAccess _campusAccess;

    public GetClassSectionsQueryHandler(IApplicationDbContext context, ICampusAccess campusAccess)
    {
        _context = context;
        _campusAccess = campusAccess;
    }

    public async Task<IReadOnlyList<ClassSectionDto>> Handle(GetClassSectionsQuery request, CancellationToken cancellationToken)
    {
        var classId = await _context.ClassOfferings.ResolveIdAsync(request.ClassOfferingId, cancellationToken);
        var campusId = await _context.ClassOfferings.Where(o => o.Id == classId).Select(o => o.CampusId).SingleAsync(cancellationToken);
        await _campusAccess.EnsureCampusAsync(campusId, ModuleCode.AcademicSetup, AccessRight.View, cancellationToken);

        var sections = await _context.Sections.AsNoTracking()
            .Where(s => s.ClassOfferingId == classId)
            .OrderBy(s => s.Name)
            .Select(s => new { s.Id, s.PublicId, s.Name })
            .ToListAsync(cancellationToken);
        var sectionIds = sections.Select(s => s.Id).ToList();
        var members = await (
                from member in _context.SectionStudents.AsNoTracking()
                join student in _context.UserDetails.AsNoTracking() on member.StudentUserDetailsId equals student.Id
                where sectionIds.Contains(member.SectionId)
                select new { member.SectionId, student.PublicId })
            .ToListAsync(cancellationToken);
        var bySection = members.ToLookup(m => m.SectionId, m => m.PublicId);

        return [.. sections.Select(s => new ClassSectionDto(s.PublicId, s.Name, [.. bySection[s.Id]]))];
    }
}
