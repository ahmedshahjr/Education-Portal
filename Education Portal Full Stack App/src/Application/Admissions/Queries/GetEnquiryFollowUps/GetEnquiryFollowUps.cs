using EducationPortal.Application.Admissions.Common;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Domain.Enums;
using FluentValidation;

namespace EducationPortal.Application.Admissions.Queries.GetEnquiryFollowUps;

/// <summary>
/// The follow-ups of one enquiry, newest first (the detail view's timeline). Needs the Admissions module and the View right,
/// and the enquiry's campus must be one the user may view. Another school's enquiry is not found.
/// </summary>
[Authorize(Module = ModuleCode.Admissions, Right = AccessRight.View)]
public record GetEnquiryFollowUpsQuery
{
    public Guid EnquiryId { get; init; }
}

public class GetEnquiryFollowUpsQueryValidator : AbstractValidator<GetEnquiryFollowUpsQuery>
{
    public GetEnquiryFollowUpsQueryValidator()
    {
        RuleFor(q => q.EnquiryId).NotEmpty();
    }
}

public class GetEnquiryFollowUpsQueryHandler
{
    private readonly ICampusAccess _campusAccess;
    private readonly IApplicationDbContext _context;

    public GetEnquiryFollowUpsQueryHandler(IApplicationDbContext context, ICampusAccess campusAccess)
    {
        _context = context;
        _campusAccess = campusAccess;
    }

    public async Task<IReadOnlyList<EnquiryFollowUpDto>> Handle(GetEnquiryFollowUpsQuery request, CancellationToken cancellationToken)
    {
        // The filtered query makes another school's enquiry a 404 before any campus check.
        var enquiryId = await _context.AdmissionEnquiries.ResolveIdAsync(request.EnquiryId, cancellationToken);
        var campusId = await _context.AdmissionEnquiries
            .AsNoTracking()
            .Where(e => e.Id == enquiryId)
            .Select(e => e.CampusId)
            .SingleAsync(cancellationToken);
        await _campusAccess.EnsureCampusAsync(campusId, ModuleCode.Admissions, AccessRight.View, cancellationToken);

        return await _context.EnquiryFollowUps
            .AsNoTracking()
            .Where(f => f.EnquiryId == enquiryId)
            .OrderByDescending(f => f.OccurredAt)
            .ThenByDescending(f => f.Id)
            .Select(f => new EnquiryFollowUpDto(f.Kind, f.Note, f.OccurredAt))
            .ToListAsync(cancellationToken);
    }
}
