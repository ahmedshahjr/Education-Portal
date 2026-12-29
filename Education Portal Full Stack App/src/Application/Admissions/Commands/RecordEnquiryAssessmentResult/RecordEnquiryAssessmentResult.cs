using EducationPortal.Application.Admissions.Common;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using System.Globalization;
using FluentValidation.Results;
using ValidationException = EducationPortal.Application.Common.Exceptions.ValidationException;

namespace EducationPortal.Application.Admissions.Commands.RecordEnquiryAssessmentResult;

/// <summary>
/// Records the score and the interviewer's remarks of a scheduled test or interview. The score must be between zero and the assessment's
/// maximum marks. Needs the Admissions module and the Edit right on the campus.
/// </summary>
[Authorize(Module = ModuleCode.Admissions, Right = AccessRight.Edit)]
public record RecordEnquiryAssessmentResultCommand
{
    public Guid AssessmentId { get; init; }

    public decimal Score { get; init; }

    public string? InterviewerRemarks { get; init; }
}

public class RecordEnquiryAssessmentResultCommandValidator : AbstractValidator<RecordEnquiryAssessmentResultCommand>
{
    public RecordEnquiryAssessmentResultCommandValidator()
    {
        RuleFor(c => c.AssessmentId).NotEmpty();

        // The upper bound is the assessment's own maximum marks, so the entity checks it (EnquiryAssessment.RecordResult).
        RuleFor(c => c.Score).GreaterThanOrEqualTo(0);
        RuleFor(c => c.InterviewerRemarks).MaximumLength(EnquiryAssessment.RemarksMaxLength);
    }
}

public class RecordEnquiryAssessmentResultCommandHandler
{
    private readonly ICampusAccess _campusAccess;
    private readonly IApplicationDbContext _context;
    private readonly TimeProvider _timeProvider;

    public RecordEnquiryAssessmentResultCommandHandler(IApplicationDbContext context, ICampusAccess campusAccess, TimeProvider timeProvider)
    {
        _context = context;
        _campusAccess = campusAccess;
        _timeProvider = timeProvider;
    }

    public async Task Handle(RecordEnquiryAssessmentResultCommand request, CancellationToken cancellationToken)
    {
        var assessmentId = await _context.EnquiryAssessments.ResolveIdAsync(request.AssessmentId, cancellationToken);
        var assessment = await _context.EnquiryAssessments.FirstAsync(a => a.Id == assessmentId, cancellationToken);
        await _campusAccess.EnsureCampusAsync(assessment.CampusId, ModuleCode.Admissions, AccessRight.Edit, cancellationToken);
        await EnquiryPeriod.EnsureOpenAsync(_context, _timeProvider, assessment.CampusId, cancellationToken);

        var enquiry = await _context.AdmissionEnquiries.FirstAsync(e => e.Id == assessment.EnquiryId, cancellationToken);
        EnquiryRules.EnsureOpen(enquiry, nameof(request.AssessmentId));

        if (assessment.Status != AssessmentStatus.Scheduled)
        {
            throw new ValidationException([new ValidationFailure(nameof(request.AssessmentId), ValidationMessages.AssessmentResultAlreadyRecorded)]);
        }

        if (request.Score > assessment.MaxMarks)
        {
            throw new ValidationException([new ValidationFailure(
                nameof(request.Score),
                string.Format(CultureInfo.CurrentCulture, ValidationMessages.AssessmentScoreAboveMaximum, assessment.MaxMarks))]);
        }

        assessment.RecordResult(request.Score, request.InterviewerRemarks);
        await _context.SaveChangesAsync(cancellationToken);
    }
}
