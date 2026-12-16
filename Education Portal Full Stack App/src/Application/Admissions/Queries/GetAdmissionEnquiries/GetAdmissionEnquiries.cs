using EducationPortal.Application.Admissions.Common;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Security;
using EducationPortal.Domain.Enums;

namespace EducationPortal.Application.Admissions.Queries.GetAdmissionEnquiries;

/// <summary>
/// The school's admission enquiries, newest first, on the campuses the user may view. Optionally only one status. Needs the
/// Admissions module and the View right.
/// </summary>
[Authorize(Module = ModuleCode.Admissions, Right = AccessRight.View)]
public record GetAdmissionEnquiriesQuery
{
    public EnquiryStatus? Status { get; init; }
}

public class GetAdmissionEnquiriesQueryHandler
{
    private readonly ICampusAccess _campusAccess;
    private readonly IApplicationDbContext _context;

    public GetAdmissionEnquiriesQueryHandler(IApplicationDbContext context, ICampusAccess campusAccess)
    {
        _context = context;
        _campusAccess = campusAccess;
    }

    public async Task<IReadOnlyList<AdmissionEnquiryDto>> Handle(GetAdmissionEnquiriesQuery request, CancellationToken cancellationToken)
    {
        // null means every campus; otherwise only the campuses the user may view (fails closed on an empty set).
        var allowed = await _campusAccess.GetAllowedCampusIdsAsync(ModuleCode.Admissions, AccessRight.View, cancellationToken);

        var query = _context.AdmissionEnquiries.AsNoTracking().AsQueryable();
        if (allowed is not null)
        {
            var campusIds = allowed.ToList();
            query = query.Where(e => campusIds.Contains(e.CampusId));
        }

        if (request.Status is { } status)
        {
            query = query.Where(e => e.Status == status);
        }

        return await (
            from e in query
            join campus in _context.Campuses.AsNoTracking() on e.CampusId equals campus.Id
            orderby e.SubmittedAt descending
            select new AdmissionEnquiryDto(
                e.PublicId,
                campus.PublicId,
                e.Level,
                e.Channel,
                e.Status,
                e.ChildName,
                e.ParentName,
                e.Phone,
                e.Email,
                e.Message,
                e.SubmittedAt,
                e.ContactedAt,
                e.ClosedAt))
            .ToListAsync(cancellationToken);
    }
}
