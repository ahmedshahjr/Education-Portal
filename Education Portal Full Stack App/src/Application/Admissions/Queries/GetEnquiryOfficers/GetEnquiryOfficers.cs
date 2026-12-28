using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Domain.Enums;

namespace EducationPortal.Application.Admissions.Queries.GetEnquiryOfficers;

/// <summary>A staff member an enquiry can be given to, with the campuses (of those the user may view) they work on.</summary>
public sealed record EnquiryOfficerDto(Guid PersonId, string Name, IReadOnlyList<Guid> CampusIds);

/// <summary>
/// The staff the officer picker and the officer filter offer (EDP-28): principals, teachers and other staff assigned to a
/// campus the user may view enquiries on. Only the id and the name are returned, so an admissions officer needs no HR or
/// Staff right. Needs the Admissions module and the View right.
/// </summary>
[Authorize(Module = ModuleCode.Admissions, Right = AccessRight.View)]
public record GetEnquiryOfficersQuery;

public class GetEnquiryOfficersQueryHandler
{
    private readonly ICampusAccess _campusAccess;
    private readonly IApplicationDbContext _context;

    public GetEnquiryOfficersQueryHandler(IApplicationDbContext context, ICampusAccess campusAccess)
    {
        _context = context;
        _campusAccess = campusAccess;
    }

    public async Task<IReadOnlyList<EnquiryOfficerDto>> Handle(GetEnquiryOfficersQuery request, CancellationToken cancellationToken)
    {
        // null means every campus; otherwise only the campuses the user may view (fails closed on an empty set).
        var allowed = (await _campusAccess.GetAllowedCampusIdsAsync(ModuleCode.Admissions, AccessRight.View, cancellationToken))?.ToList();

        var rows = await (
            from assignment in _context.UserCampuses.AsNoTracking()
            join person in _context.UserDetails.AsNoTracking() on assignment.UserDetailsId equals person.Id
            join campus in _context.Campuses.AsNoTracking() on assignment.CampusId equals campus.Id
            where (allowed == null || allowed.Contains(assignment.CampusId))
                && (person.UserType == UserType.Principal || person.UserType == UserType.Teacher || person.UserType == UserType.Staff)
            select new { person.PublicId, person.FirstName, person.LastName, CampusId = campus.PublicId })
            .ToListAsync(cancellationToken);

        return rows
            .GroupBy(r => new { r.PublicId, r.FirstName, r.LastName })
            .OrderBy(g => g.Key.FirstName).ThenBy(g => g.Key.LastName)
            .Select(g => new EnquiryOfficerDto(g.Key.PublicId, $"{g.Key.FirstName} {g.Key.LastName}", g.Select(r => r.CampusId).ToList()))
            .ToList();
    }
}
