using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Localization;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Application.Homework.Common;
using EducationPortal.Domain.Enums;
using FluentValidation.Results;

namespace EducationPortal.Application.Homework.Commands.MarkHomeworkCompletion;

/// <summary>
/// Records the teacher's verdict on a student's homework (EDP-61): Completed, Incomplete or Missing. It does not touch the score.
/// Only the course's teacher (or an administrator) marks it, the student must be in the course's class. Needs the LMS module and the
/// Edit right on the assignment's campus.
/// </summary>
[Authorize(Module = ModuleCode.Lms, Right = AccessRight.Edit)]
public record MarkHomeworkCompletionCommand
{
    public Guid AssignmentId { get; init; }

    public Guid StudentId { get; init; }

    public HomeworkCompletion Completion { get; init; }
}

public class MarkHomeworkCompletionCommandValidator : AbstractValidator<MarkHomeworkCompletionCommand>
{
    public MarkHomeworkCompletionCommandValidator()
    {
        RuleFor(c => c.AssignmentId).NotEmpty();
        RuleFor(c => c.StudentId).NotEmpty();
        RuleFor(c => c.Completion).IsInEnum();
    }
}

public class MarkHomeworkCompletionCommandHandler
{
    private readonly ICampusAccess _campusAccess;
    private readonly IApplicationDbContext _context;
    private readonly IIdentityService _identityService;
    private readonly IUser _user;
    private readonly TimeProvider _clock;
    private readonly ICurrentTenant _tenant;

    public MarkHomeworkCompletionCommandHandler(
        IApplicationDbContext context,
        ICampusAccess campusAccess,
        IIdentityService identityService,
        IUser user, TimeProvider clock,
        ICurrentTenant tenant)
    {
        _campusAccess = campusAccess;
        _context = context;
        _identityService = identityService;
        _user = user;
        _clock = clock;
        _tenant = tenant;
    }

    public async Task Handle(MarkHomeworkCompletionCommand request, CancellationToken cancellationToken)
    {
        var assignmentId = await _context.Assignments.ResolveIdAsync(request.AssignmentId, cancellationToken);
        var assignment = await _context.Assignments.SingleAsync(a => a.Id == assignmentId, cancellationToken);

        await _campusAccess.EnsureCampusAsync(assignment.CampusId, ModuleCode.Lms, AccessRight.Edit, cancellationToken);

        var course = await _context.Courses
            .Where(c => c.Id == assignment.CourseId)
            .Select(c => new { c.TeacherUserDetailsId, c.ClassOfferingId })
            .SingleAsync(cancellationToken);
        await HomeworkTeachingRules.EnsureCanGradeCourseAsync(_context, _identityService, _user, assignment.CourseId, _clock, cancellationToken);

        var studentId = await _context.UserDetails.ResolveIdAsync(request.StudentId, cancellationToken);
        var inClass = await _context.Enrolments.AnyAsync(
            e => e.StudentUserDetailsId == studentId && e.ClassOfferingId == course.ClassOfferingId, cancellationToken);
        if (!inClass)
        {
            throw new EducationPortal.Application.Common.Exceptions.ValidationException([new ValidationFailure(nameof(request.StudentId), ValidationMessages.HomeworkStudentNotInClass)]);
        }

        var submission = await SubmissionRecords.GetOrAddAsync(_context, _tenant.SchoolId, assignment.CampusId, assignmentId, studentId, cancellationToken);
        submission.MarkCompletion(request.Completion);
        await _context.SaveChangesAsync(cancellationToken);
    }
}
