using EducationPortal.Application.Academics.Common;
using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Localization;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Domain.Constants;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using FluentValidation.Results;

namespace EducationPortal.Application.Homework.Commands.GradeAssignment;

/// <summary>
/// Records a student's score and feedback on an assignment (EDP-61). Only the course's teacher (or an administrator) grades, the
/// student must be in the course's class, and the score is between zero and the assignment's maximum marks. A regrade replaces the
/// earlier score. Needs the LMS module and the Edit right on the assignment's campus.
/// </summary>
[Authorize(Module = ModuleCode.Lms, Right = AccessRight.Edit)]
public record GradeAssignmentCommand
{
    public Guid AssignmentId { get; init; }

    public Guid StudentId { get; init; }

    public decimal Score { get; init; }

    public string? Feedback { get; init; }
}

public class GradeAssignmentCommandValidator : AbstractValidator<GradeAssignmentCommand>
{
    public GradeAssignmentCommandValidator()
    {
        RuleFor(c => c.AssignmentId).NotEmpty();
        RuleFor(c => c.StudentId).NotEmpty();
        RuleFor(c => c.Score).GreaterThanOrEqualTo(0);
        RuleFor(c => c.Feedback).MaximumLength(Assignment.FeedbackMaxLength);
    }
}

public class GradeAssignmentCommandHandler
{
    private readonly ICampusAccess _campusAccess;
    private readonly IApplicationDbContext _context;
    private readonly IIdentityService _identityService;
    private readonly IUser _user;
    private readonly ICurrentTenant _tenant;

    public GradeAssignmentCommandHandler(
        IApplicationDbContext context,
        ICampusAccess campusAccess,
        IIdentityService identityService,
        IUser user,
        ICurrentTenant tenant)
    {
        _campusAccess = campusAccess;
        _context = context;
        _identityService = identityService;
        _user = user;
        _tenant = tenant;
    }

    public async Task Handle(GradeAssignmentCommand request, CancellationToken cancellationToken)
    {
        var assignmentId = await _context.Assignments.ResolveIdAsync(request.AssignmentId, cancellationToken);
        var assignment = await _context.Assignments.SingleAsync(a => a.Id == assignmentId, cancellationToken);

        await _campusAccess.EnsureCampusAsync(assignment.CampusId, ModuleCode.Lms, AccessRight.Edit, cancellationToken);
        if (assignment.MaxMarks is not { } maxMarks)
        {
            throw new EducationPortal.Application.Common.Exceptions.ValidationException([new ValidationFailure(nameof(assignment.MaxMarks), ValidationMessages.HomeworkNotScored)]);
        }

        var course = await _context.Courses
            .Where(c => c.Id == assignment.CourseId)
            .Select(c => new { c.TeacherUserDetailsId, c.ClassOfferingId })
            .SingleAsync(cancellationToken);
        await CourseOwnership.EnsureCanGradeAsync(_identityService, _user, course.TeacherUserDetailsId, cancellationToken);

        var studentId = await _context.UserDetails.ResolveIdAsync(request.StudentId, cancellationToken);
        var inClass = await _context.Enrolments.AnyAsync(
            e => e.StudentUserDetailsId == studentId && e.ClassOfferingId == course.ClassOfferingId, cancellationToken);
        if (!inClass)
        {
            throw new EducationPortal.Application.Common.Exceptions.ValidationException([new ValidationFailure(nameof(request.StudentId), ValidationMessages.HomeworkStudentNotInClass)]);
        }

        var submission = await _context.AssignmentSubmissions
            .SingleOrDefaultAsync(s => s.AssignmentId == assignmentId && s.StudentUserDetailsId == studentId, cancellationToken);
        if (submission is null)
        {
            submission = AssignmentSubmission.Create(_tenant.SchoolId, assignment.CampusId, assignmentId, studentId);
            _context.AssignmentSubmissions.Add(submission);
        }

        if (request.Score > maxMarks)
        {
            throw new EducationPortal.Application.Common.Exceptions.ValidationException([new ValidationFailure(nameof(request.Score), ValidationMessages.HomeworkScoreAboveMax)]);
        }

        submission.Grade(request.Score, maxMarks, request.Feedback);
        await _context.SaveChangesAsync(cancellationToken);
    }
}
