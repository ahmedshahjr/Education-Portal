using EducationPortal.Application.Admissions.Common;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;

namespace EducationPortal.Application.Admissions.Commands.ScheduleEnquiryAssessment;

/// <summary>
/// Books an entrance test or interview for an open enquiry, with the maximum marks the score is measured against. Needs the Admissions
/// module and the Create right on the enquiry's campus.
/// </summary>
[Authorize(Module = ModuleCode.Admissions, Right = AccessRight.Create)]
public record ScheduleEnquiryAssessmentCommand
{
    public Guid EnquiryId { get; init; }

    public AssessmentKind Kind { get; init; }

    public DateTimeOffset ScheduledAt { get; init; }

    public decimal MaxMarks { get; init; }
}

public class ScheduleEnquiryAssessmentCommandValidator : AbstractValidator<ScheduleEnquiryAssessmentCommand>
{
    public ScheduleEnquiryAssessmentCommandValidator()
    {
        RuleFor(c => c.EnquiryId).NotEmpty();
        RuleFor(c => c.Kind).IsInEnum();
        RuleFor(c => c.ScheduledAt).NotEmpty();
        RuleFor(c => c.MaxMarks).GreaterThan(0);
    }
}

public class ScheduleEnquiryAssessmentCommandHandler
{
    private readonly ICampusAccess _campusAccess;
    private readonly IApplicationDbContext _context;
    private readonly TimeProvider _timeProvider;

    public ScheduleEnquiryAssessmentCommandHandler(IApplicationDbContext context, ICampusAccess campusAccess, TimeProvider timeProvider)
    {
        _context = context;
        _campusAccess = campusAccess;
        _timeProvider = timeProvider;
    }

    public async Task<Guid> Handle(ScheduleEnquiryAssessmentCommand request, CancellationToken cancellationToken)
    {
        var enquiryId = await _context.AdmissionEnquiries.ResolveIdAsync(request.EnquiryId, cancellationToken);
        var enquiry = await _context.AdmissionEnquiries.FirstAsync(e => e.Id == enquiryId, cancellationToken);
        await _campusAccess.EnsureCampusAsync(enquiry.CampusId, ModuleCode.Admissions, AccessRight.Create, cancellationToken);
        await EnquiryPeriod.EnsureOpenAsync(_context, _timeProvider, enquiry.CampusId, cancellationToken);

        EnquiryRules.EnsureOpen(enquiry, nameof(request.EnquiryId));

        var assessment = EnquiryAssessment.Schedule(enquiry, request.Kind, request.ScheduledAt, request.MaxMarks);
        _context.EnquiryAssessments.Add(assessment);
        await _context.SaveChangesAsync(cancellationToken);

        return assessment.PublicId;
    }
}
