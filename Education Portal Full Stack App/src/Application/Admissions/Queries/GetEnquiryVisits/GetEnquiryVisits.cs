using EducationPortal.Application.Admissions.Common;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Domain.Enums;
using FluentValidation;

namespace EducationPortal.Application.Admissions.Queries.GetEnquiryVisits;

/// <summary>
/// The campus visits booked from one enquiry, newest first by scheduled time. Needs the Admissions module and the View right,
/// and the enquiry's campus must be one the user may view. Another school's enquiry is not found.
/// </summary>
[Authorize(Module = ModuleCode.Admissions, Right = AccessRight.View)]
public record GetEnquiryVisitsQuery
{
    public Guid EnquiryId { get; init; }
}

public class GetEnquiryVisitsQueryValidator : AbstractValidator<GetEnquiryVisitsQuery>
{
    public GetEnquiryVisitsQueryValidator()
    {
        RuleFor(q => q.EnquiryId).NotEmpty();
    }
}

public class GetEnquiryVisitsQueryHandler
{
    private readonly ICampusAccess _campusAccess;
    private readonly IApplicationDbContext _context;

    public GetEnquiryVisitsQueryHandler(IApplicationDbContext context, ICampusAccess campusAccess)
    {
        _context = context;
        _campusAccess = campusAccess;
    }

    public async Task<IReadOnlyList<CampusVisitDto>> Handle(GetEnquiryVisitsQuery request, CancellationToken cancellationToken)
    {
        // The filtered query makes another school's enquiry a 404 before any campus check.
        var enquiryId = await _context.AdmissionEnquiries.ResolveIdAsync(request.EnquiryId, cancellationToken);
        var campusId = await _context.AdmissionEnquiries
            .AsNoTracking()
            .Where(e => e.Id == enquiryId)
            .Select(e => e.CampusId)
            .SingleAsync(cancellationToken);
        await _campusAccess.EnsureCampusAsync(campusId, ModuleCode.Admissions, AccessRight.View, cancellationToken);

        return await (
            from v in _context.CampusVisits.AsNoTracking()
            join campus in _context.Campuses.AsNoTracking() on v.CampusId equals campus.Id
            where v.EnquiryId == enquiryId
            orderby v.ScheduledAt descending, v.Id descending
            select new CampusVisitDto(campus.PublicId, v.ScheduledAt, v.Status, v.Notes))
            .ToListAsync(cancellationToken);
    }
}
