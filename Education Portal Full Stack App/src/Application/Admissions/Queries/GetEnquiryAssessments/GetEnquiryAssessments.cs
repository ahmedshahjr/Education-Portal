using EducationPortal.Application.Admissions.Common;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Domain.Enums;
using FluentValidation;

namespace EducationPortal.Application.Admissions.Queries.GetEnquiryAssessments;

/// <summary>The tests and interviews of one enquiry, in the order they are scheduled. Needs the Admissions module and the View right on the campus.</summary>
[Authorize(Module = ModuleCode.Admissions, Right = AccessRight.View)]
public record GetEnquiryAssessmentsQuery
{
    public Guid EnquiryId { get; init; }
}

public class GetEnquiryAssessmentsQueryValidator : AbstractValidator<GetEnquiryAssessmentsQuery>
{
    public GetEnquiryAssessmentsQueryValidator()
    {
        RuleFor(q => q.EnquiryId).NotEmpty();
    }
}

public class GetEnquiryAssessmentsQueryHandler
{
    private readonly ICampusAccess _campusAccess;
    private readonly IApplicationDbContext _context;

    public GetEnquiryAssessmentsQueryHandler(IApplicationDbContext context, ICampusAccess campusAccess)
    {
        _context = context;
        _campusAccess = campusAccess;
    }

    public async Task<IReadOnlyList<EnquiryAssessmentDto>> Handle(GetEnquiryAssessmentsQuery request, CancellationToken cancellationToken)
    {
        var enquiryId = await _context.AdmissionEnquiries.ResolveIdAsync(request.EnquiryId, cancellationToken);
        var campusId = await _context.AdmissionEnquiries
            .Where(e => e.Id == enquiryId)
            .Select(e => e.CampusId)
            .FirstAsync(cancellationToken);
        await _campusAccess.EnsureCampusAsync(campusId, ModuleCode.Admissions, AccessRight.View, cancellationToken);

        return await _context.EnquiryAssessments
            .AsNoTracking()
            .Where(a => a.EnquiryId == enquiryId)
            .OrderBy(a => a.ScheduledAt)
            .Select(a => new EnquiryAssessmentDto(a.PublicId, a.Kind, a.Status, a.ScheduledAt, a.MaxMarks, a.Score, a.InterviewerRemarks))
            .ToListAsync(cancellationToken);
    }
}
