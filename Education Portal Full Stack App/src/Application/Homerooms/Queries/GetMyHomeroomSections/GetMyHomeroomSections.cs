using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Domain.Enums;

namespace EducationPortal.Application.Homerooms.Queries.GetMyHomeroomSections;

/// <summary>
/// One homeroom section the signed-in teacher is the homeroom teacher of (EDP-63). <see cref="SectionId"/> is the class
/// section of the same name, which the attendance register opens by; it is null when the class has no section of that name.
/// </summary>
public sealed record MyHomeroomSectionDto(Guid Id, string Level, string AcademicYear, string Section, Guid CampusId, Guid? SectionId);

/// <summary>
/// The homeroom sections the signed-in teacher is the homeroom teacher of, on the campuses the user can act on. An account with
/// no linked person sees none. Needs the Attendance module and the View right.
/// </summary>
[Authorize(Module = ModuleCode.Attendance, Right = AccessRight.View)]
public record GetMyHomeroomSectionsQuery;

public class GetMyHomeroomSectionsQueryHandler
{
    private readonly IApplicationDbContext _context;
    private readonly ICampusAccess _campusAccess;
    private readonly IIdentityService _identity;
    private readonly IUser _user;

    public GetMyHomeroomSectionsQueryHandler(IApplicationDbContext context, ICampusAccess campusAccess, IIdentityService identity, IUser user)
    {
        _context = context;
        _campusAccess = campusAccess;
        _identity = identity;
        _user = user;
    }

    public async Task<IReadOnlyList<MyHomeroomSectionDto>> Handle(GetMyHomeroomSectionsQuery request, CancellationToken cancellationToken)
    {
        if (_user.Id is null || await _identity.FindPersonIdOfAccountAsync(_user.Id) is not { } personId)
        {
            return [];
        }

        var allowed = (await _campusAccess.GetAllowedCampusIdsAsync(ModuleCode.Attendance, AccessRight.View, cancellationToken))?.ToList();

        return await (
            from homeroom in _context.HomeroomAssignments.AsNoTracking()
            join offering in _context.ClassOfferings.AsNoTracking() on homeroom.ClassOfferingId equals offering.Id
            join campus in _context.Campuses.AsNoTracking() on homeroom.CampusId equals campus.Id
            where homeroom.TeacherUserDetailsId == personId
                && (allowed == null || allowed.Contains(homeroom.CampusId))
            orderby offering.AcademicYear, homeroom.Section
            select new MyHomeroomSectionDto(
                homeroom.PublicId,
                offering.Level.ToString(),
                offering.AcademicYear,
                homeroom.Section,
                campus.PublicId,
                _context.Sections
                    .Where(s => s.ClassOfferingId == homeroom.ClassOfferingId && s.CampusId == homeroom.CampusId && s.Name == homeroom.Section)
                    .Select(s => (Guid?)s.PublicId)
                    .FirstOrDefault()))
            .ToListAsync(cancellationToken);
    }
}
