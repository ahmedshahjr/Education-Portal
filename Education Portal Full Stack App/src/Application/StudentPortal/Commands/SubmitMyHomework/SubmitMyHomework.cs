using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Localization;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using FluentValidation;
using FluentValidation.Results;

namespace EducationPortal.Application.StudentPortal.Commands.SubmitMyHomework;

/// <summary>The student marks one of their own class's assignments as handed in (EDP-64). Needs the LMS module and the View right.</summary>
[Authorize(Module = ModuleCode.Lms, Right = AccessRight.View)]
public record SubmitMyHomeworkCommand
{
    public Guid AssignmentId { get; init; }
}

public class SubmitMyHomeworkCommandValidator : AbstractValidator<SubmitMyHomeworkCommand>
{
    public SubmitMyHomeworkCommandValidator()
    {
        RuleFor(c => c.AssignmentId).NotEmpty();
    }
}

/// <summary>
/// Records the signed-in student's hand-in of an assignment. Only a student enrolled in the course's class may do it, on a campus
/// they may view. Marking it again keeps the first time. Nothing is taken after the due date. Work is never graded here: that stays with the teacher.
/// </summary>
public class SubmitMyHomeworkCommandHandler
{
    private readonly ICampusAccess _campusAccess;
    private readonly IApplicationDbContext _context;
    private readonly IIdentityService _identityService;
    private readonly IUser _user;
    private readonly ICurrentTenant _tenant;
    private readonly TimeProvider _time;

    public SubmitMyHomeworkCommandHandler(
        IApplicationDbContext context,
        ICampusAccess campusAccess,
        IIdentityService identityService,
        IUser user,
        ICurrentTenant tenant,
        TimeProvider time)
    {
        _campusAccess = campusAccess;
        _context = context;
        _identityService = identityService;
        _user = user;
        _tenant = tenant;
        _time = time;
    }

    public async Task Handle(SubmitMyHomeworkCommand request, CancellationToken cancellationToken)
    {
        var personId = await _identityService.FindPersonIdOfAccountAsync(_user.Id ?? string.Empty)
            ?? throw new ForbiddenAccessException();

        var assignmentId = await _context.Assignments.ResolveIdAsync(request.AssignmentId, cancellationToken);
        var assignment = await _context.Assignments.SingleAsync(a => a.Id == assignmentId, cancellationToken);
        await _campusAccess.EnsureCampusAsync(assignment.CampusId, ModuleCode.Lms, AccessRight.View, cancellationToken);
        if (assignment.IsClosed)
        {
            // A closed assignment takes no more hand-ins (EDP-61, close and archive).
            throw new ForbiddenAccessException();
        }

        if (assignment.IsPastDue(_time.GetUtcNow()))
        {
            throw new EducationPortal.Application.Common.Exceptions.ValidationException([new ValidationFailure(nameof(request.AssignmentId), ValidationMessages.HomeworkPastDue)]);
        }

        var classOfferingId = await _context.Courses
            .Where(c => c.Id == assignment.CourseId)
            .Select(c => c.ClassOfferingId)
            .SingleAsync(cancellationToken);
        var enrolled = await _context.Enrolments.AnyAsync(
            e => e.StudentUserDetailsId == personId && e.ClassOfferingId == classOfferingId, cancellationToken);
        if (!enrolled)
        {
            throw new ForbiddenAccessException();
        }

        var submission = await _context.AssignmentSubmissions
            .SingleOrDefaultAsync(s => s.AssignmentId == assignmentId && s.StudentUserDetailsId == personId, cancellationToken);
        if (submission is null)
        {
            submission = AssignmentSubmission.Create(_tenant.SchoolId, assignment.CampusId, assignmentId, personId);
            _context.AssignmentSubmissions.Add(submission);
        }

        submission.MarkSubmitted(_time.GetUtcNow());
        await _context.SaveChangesAsync(cancellationToken);
    }
}
