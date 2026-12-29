using EducationPortal.Application.Admissions.Common;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Domain.Enums;
using FluentValidation;

namespace EducationPortal.Application.Admissions.Queries.GetAdmissionEnquiry;

/// <summary>
/// One admission enquiry, for its own page (EDP-124). Needs the Admissions module and the View right, and the enquiry's campus
/// must be one the user may view. Another school's enquiry is not found.
/// </summary>
[Authorize(Module = ModuleCode.Admissions, Right = AccessRight.View)]
public record GetAdmissionEnquiryQuery
{
    public Guid EnquiryId { get; init; }
}

public class GetAdmissionEnquiryQueryValidator : AbstractValidator<GetAdmissionEnquiryQuery>
{
    public GetAdmissionEnquiryQueryValidator()
    {
        RuleFor(q => q.EnquiryId).NotEmpty();
    }
}

public class GetAdmissionEnquiryQueryHandler
{
    private readonly ICampusAccess _campusAccess;
    private readonly IApplicationDbContext _context;
    private readonly TimeProvider _timeProvider;

    public GetAdmissionEnquiryQueryHandler(IApplicationDbContext context, ICampusAccess campusAccess, TimeProvider timeProvider)
    {
        _context = context;
        _campusAccess = campusAccess;
        _timeProvider = timeProvider;
    }

    public async Task<AdmissionEnquiryDto> Handle(GetAdmissionEnquiryQuery request, CancellationToken cancellationToken)
    {
        // The filtered query makes another school's enquiry a 404 before any campus check.
        var enquiryId = await _context.AdmissionEnquiries.ResolveIdAsync(request.EnquiryId, cancellationToken);
        var enquiry = _context.AdmissionEnquiries.AsNoTracking().Where(e => e.Id == enquiryId);
        var campusId = await enquiry.Select(e => e.CampusId).SingleAsync(cancellationToken);
        await _campusAccess.EnsureCampusAsync(campusId, ModuleCode.Admissions, AccessRight.View, cancellationToken);

        return await enquiry.ToDtos(_context, _timeProvider.GetUtcNow()).SingleAsync(cancellationToken);
    }
}
