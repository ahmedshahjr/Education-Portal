using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Localization;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;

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

    public RecordEnquiryAssessmentResultCommandHandler(IApplicationDbContext context, ICampusAccess campusAccess)
    {
        _context = context;
        _campusAccess = campusAccess;
    }

    public async Task Handle(RecordEnquiryAssessmentResultCommand request, CancellationToken cancellationToken)
    {
        var assessmentId = await _context.EnquiryAssessments.ResolveIdAsync(request.AssessmentId, cancellationToken);
        var assessment = await _context.EnquiryAssessments.FirstAsync(a => a.Id == assessmentId, cancellationToken);
        await _campusAccess.EnsureCampusAsync(assessment.CampusId, ModuleCode.Admissions, AccessRight.Edit, cancellationToken);

        // The entity checks the same bounds and throws; these checks answer a client error (400) instead of a server fault.
        if (request.Score > assessment.MaxMarks)
        {
            throw new EducationPortal.Application.Common.Exceptions.ValidationException([new FluentValidation.Results.ValidationFailure(nameof(request.Score), ValidationMessages.AssessmentScoreOutOfRange)]);
        }

        try
        {
            assessment.RecordResult(request.Score, request.InterviewerRemarks);
        }
        catch (InvalidOperationException)
        {
            throw new EducationPortal.Application.Common.Exceptions.ValidationException([new FluentValidation.Results.ValidationFailure(nameof(request.Score), ValidationMessages.AssessmentResultRecordedOnce)]);
        }

        await _context.SaveChangesAsync(cancellationToken);
    }
}
