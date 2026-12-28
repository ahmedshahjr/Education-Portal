using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.Academics.Queries.GetSectionRoster;

/// <summary>One student of a section.</summary>
public record SectionRosterMemberDto(Guid StudentId, string StudentName);

/// <summary>The students of a section, by name (EDP-33). Needs the Academic setup module and the View right on the section's campus.</summary>
[Authorize(Module = ModuleCode.AcademicSetup, Right = AccessRight.View)]
public record GetSectionRosterQuery
{
    public Guid SectionId { get; init; }
}

public class GetSectionRosterQueryHandler
{
    private readonly ICampusAccess _campusAccess;
    private readonly IApplicationDbContext _context;

    public GetSectionRosterQueryHandler(IApplicationDbContext context, ICampusAccess campusAccess)
    {
        _campusAccess = campusAccess;
        _context = context;
    }

    public async Task<IReadOnlyList<SectionRosterMemberDto>> Handle(GetSectionRosterQuery request, CancellationToken cancellationToken)
    {
        var sectionId = await _context.Sections.ResolveIdAsync(request.SectionId, cancellationToken);
        var section = await _context.Sections.AsNoTracking().SingleAsync(s => s.Id == sectionId, cancellationToken);
        await _campusAccess.EnsureCampusAsync(section.CampusId, ModuleCode.AcademicSetup, AccessRight.View, cancellationToken);

        return await _context.SectionStudents.AsNoTracking()
            .Where(s => s.SectionId == sectionId)
            .Join(_context.UserDetails.AsNoTracking(), s => s.StudentUserDetailsId, u => u.Id, (s, u) => new { u.PublicId, u.FirstName, u.LastName })
            .OrderBy(u => u.FirstName).ThenBy(u => u.LastName)
            .Select(u => new SectionRosterMemberDto(u.PublicId, u.FirstName + " " + u.LastName))
            .ToListAsync(cancellationToken);
    }
}
