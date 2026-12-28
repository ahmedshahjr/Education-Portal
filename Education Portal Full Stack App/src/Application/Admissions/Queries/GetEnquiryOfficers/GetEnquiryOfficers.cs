using EducationPortal.Application.Admissions.Common;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Domain.Enums;

namespace EducationPortal.Application.Admissions.Queries.GetEnquiryOfficers;

/// <summary>
/// The people an enquiry can be given to (EDP-28): staff assigned to a campus the user may view, the same rule
/// <c>AssignEnquiryOfficer</c> applies. With <see cref="CampusId"/>, only that campus. Needs the Admissions module and the
/// View right, so a front desk user needs no HR right to pick an officer.
/// </summary>
[Authorize(Module = ModuleCode.Admissions, Right = AccessRight.View)]
public record GetEnquiryOfficersQuery
{
    public Guid? CampusId { get; init; }
}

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
        var allowed = (await _campusAccess.GetAllowedCampusIdsAsync(ModuleCode.Admissions, AccessRight.View, cancellationToken))?.ToList();
        int? campusFilter = null;
        if (request.CampusId is { } campusPublicId)
        {
            campusFilter = await _context.Campuses.ResolveIdAsync(campusPublicId, cancellationToken);
        }

        var assignments = _context.UserCampuses.AsNoTracking()
            .Where(c => (allowed == null || allowed.Contains(c.CampusId))
                && (campusFilter == null || c.CampusId == campusFilter));

        return await _context.UserDetails.AsNoTracking()
            .Where(u => EnquiryRules.OfficerTypes.Contains(u.UserType) && assignments.Any(c => c.UserDetailsId == u.Id))
            .OrderBy(u => u.LastName)
            .ThenBy(u => u.FirstName)
            .Select(u => new EnquiryOfficerDto(u.PublicId, u.FirstName + " " + u.LastName))
            .ToListAsync(cancellationToken);
    }
}
