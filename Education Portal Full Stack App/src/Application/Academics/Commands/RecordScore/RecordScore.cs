using EducationPortal.Application.AcademicCalendar.Common;
using EducationPortal.Application.Academics.Common;
using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Localization;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Application.DataLocks.Common;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using FluentValidation.Results;

namespace EducationPortal.Application.Academics.Commands.RecordScore;

/// <summary>
/// Records a student's score in an assessment, or changes it. The student must be enrolled in the course's class, the score
/// must lie within the assessment's maximum, and only the course's teacher (or an administrator) grades it. A student can be
/// marked absent (counts as zero) or exempt (left out of the totals), never both. Audited (ADR-016).
/// </summary>
[Authorize(Module = ModuleCode.Exams, Right = AccessRight.Edit)]
public record RecordScoreCommand
{
    public Guid AssessmentId { get; init; }

    public Guid StudentId { get; init; }

    public decimal Value { get; init; }

    /// <summary>The student was absent from the paper: the value is ignored and the score counts as zero.</summary>
    public bool Absent { get; init; }

    /// <summary>The student is exempt from the paper: the value is ignored and the paper is left out of the totals.</summary>
    public bool Exempt { get; init; }

    /// <summary>An optional note on the student's score, up to 500 characters. Null leaves the note as it is; blank clears it.</summary>
    public string? Remarks { get; init; }
}

public class RecordScoreCommandValidator : AbstractValidator<RecordScoreCommand>
{
    public RecordScoreCommandValidator()
    {
        RuleFor(c => c.AssessmentId).NotEmpty();
        RuleFor(c => c.StudentId).NotEmpty();
        RuleFor(c => c.Value).GreaterThanOrEqualTo(0m).When(c => !c.Absent && !c.Exempt);
        RuleFor(c => c.Remarks).MaximumLength(Domain.Entities.Score.RemarksMaxLength);
        RuleFor(c => c.Exempt)
            .Must((c, exempt) => !(exempt && c.Absent))
            .WithMessage(_ => ValidationMessages.ScoreAbsentAndExempt);
    }
}

public class RecordScoreCommandHandler
{
    private readonly IApplicationDbContext _context;
    private readonly ICurrentTenant _tenant;
    private readonly IIdentityService _identityService;
    private readonly IUser _user;
    private readonly TimeProvider _clock;

    public RecordScoreCommandHandler(IApplicationDbContext context, ICurrentTenant tenant, IIdentityService identityService, IUser user, TimeProvider clock)
    {
        _context = context;
        _tenant = tenant;
        _identityService = identityService;
        _user = user;
        _clock = clock;
    }

    public async Task Handle(RecordScoreCommand request, CancellationToken cancellationToken)
    {
        var schoolId = _tenant.SchoolId;

        var assessmentId = await _context.Assessments.ResolveIdAsync(request.AssessmentId, cancellationToken);
        var assessment = await _context.Assessments.AsNoTracking().FirstAsync(a => a.Id == assessmentId, cancellationToken);
        var course = await _context.Courses.AsNoTracking().FirstAsync(c => c.Id == assessment.CourseId, cancellationToken);
        await CourseOwnership.EnsureCanGradeAsync(_identityService, _user, course.TeacherUserDetailsId, cancellationToken);
        await DataLockRules.EnsureOpenAsync(_context, _clock, course.CampusId, DataLockSection.ExamsMarkSheets, DataLockRules.Today(_clock), cancellationToken);

        // A paper's marks are locked once its mark sheet is submitted or approved (EDP-36).
        var sheetStatus = await (
            from paper in _context.ExamPapers.AsNoTracking()
            join sheet in _context.MarkSheets.AsNoTracking() on paper.Id equals sheet.ExamPaperId
            where paper.AssessmentId == assessmentId
            select (MarkSheetStatus?)sheet.Status)
            .FirstOrDefaultAsync(cancellationToken);
        if (sheetStatus is MarkSheetStatus.Submitted or MarkSheetStatus.Approved)
        {
            throw CalendarRules.Invalid(nameof(request.Value), ValidationMessages.ExamMarkSheetLocked);
        }

        if (!request.Absent && !request.Exempt && request.Value > assessment.MaximumScore)
        {
            throw new EducationPortal.Application.Common.Exceptions.ValidationException(
                [new ValidationFailure(nameof(request.Value), ValidationMessages.ScoreOutOfRange)]);
        }

        var studentId = await _context.UserDetails.ResolveIdAsync(request.StudentId, cancellationToken);
        var enrolmentId = await _context.Enrolments
            .Where(e => e.StudentUserDetailsId == studentId && e.ClassOfferingId == course.ClassOfferingId)
            .Select(e => (int?)e.Id)
            .FirstOrDefaultAsync(cancellationToken);
        if (enrolmentId is not { } enrolment)
        {
            throw new EducationPortal.Application.Common.Exceptions.ValidationException(
                [new ValidationFailure(nameof(request.StudentId), ValidationMessages.StudentNotInCourseClass)]);
        }

        var existing = await _context.Scores.FirstOrDefaultAsync(s => s.AssessmentId == assessmentId && s.EnrolmentId == enrolment, cancellationToken);
        var score = existing ?? Score.Record(schoolId, assessmentId, enrolment, 0m, assessment.MaximumScore);
        if (request.Exempt)
        {
            score.MarkExempt();
        }
        else if (request.Absent)
        {
            score.MarkAbsent();
        }
        else
        {
            score.Change(request.Value, assessment.MaximumScore);
        }

        if (request.Remarks is not null)
        {
            score.SetRemarks(request.Remarks);
        }

        if (existing is null)
        {
            _context.Scores.Add(score);
        }

        await _context.SaveChangesAsync(cancellationToken);
    }
}
