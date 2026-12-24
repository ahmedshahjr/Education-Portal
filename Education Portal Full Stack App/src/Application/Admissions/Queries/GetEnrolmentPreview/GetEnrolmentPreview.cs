using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Application.Households.Common;
using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using FluentValidation;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.Admissions.Queries.GetEnrolmentPreview;

/// <summary>
/// The household the child would join when the enquiry is approved (EDP-29, section 4 of the ticket). It is read from the guardian
/// phone on the enquiry, the same match the approval uses: a single household shows its code and how many children it already
/// holds, and no names. Several matches are counted, so the principal knows the approval will not pick one. Needs the Admissions
/// module and the View right on the enquiry's campus.
/// </summary>
[Authorize(Module = ModuleCode.Admissions, Right = AccessRight.View)]
public record GetEnrolmentPreviewQuery
{
    /// <summary>The enquiry's public id.</summary>
    public Guid EnquiryId { get; init; }
}

public record EnrolmentPreviewDto(int MatchedHouseholdCount, string? HouseholdCode, int ChildrenInHousehold);

public class GetEnrolmentPreviewQueryValidator : AbstractValidator<GetEnrolmentPreviewQuery>
{
    public GetEnrolmentPreviewQueryValidator()
    {
        RuleFor(q => q.EnquiryId).NotEmpty();
    }
}

public class GetEnrolmentPreviewQueryHandler
{
    private readonly IApplicationDbContext _context;
    private readonly ICampusAccess _campusAccess;
    private readonly SiblingHouseholdFinder _siblings;

    public GetEnrolmentPreviewQueryHandler(IApplicationDbContext context, ICampusAccess campusAccess, SiblingHouseholdFinder siblings)
    {
        _context = context;
        _campusAccess = campusAccess;
        _siblings = siblings;
    }

    public async Task<EnrolmentPreviewDto> Handle(GetEnrolmentPreviewQuery request, CancellationToken cancellationToken)
    {
        var enquiryId = await _context.AdmissionEnquiries.ResolveIdAsync(request.EnquiryId, cancellationToken);
        var enquiry = await _context.AdmissionEnquiries.AsNoTracking().FirstOrDefaultAsync(e => e.Id == enquiryId, cancellationToken)
            ?? throw new NotFoundException(request.EnquiryId.ToString(), nameof(AdmissionEnquiry));

        await _campusAccess.EnsureCampusAsync(enquiry.CampusId, ModuleCode.Admissions, AccessRight.View, cancellationToken);

        var matches = await _siblings.MatchingHouseholdIdsAsync(enquiry.Phone, excludeProfileId: null, cancellationToken);
        if (matches.Count != 1)
        {
            return new EnrolmentPreviewDto(matches.Count, null, 0);
        }

        var householdId = matches[0];
        var code = await _context.Households.AsNoTracking().Where(h => h.Id == householdId).Select(h => h.Code).SingleAsync(cancellationToken);
        var children = await _context.StudentProfiles.AsNoTracking().CountAsync(s => s.HouseholdId == householdId, cancellationToken);
        return new EnrolmentPreviewDto(1, code, children);
    }
}
