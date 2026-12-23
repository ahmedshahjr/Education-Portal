using EducationPortal.Application.Academics.Common;

using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Localization;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Application.Homework.Common;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using FluentValidation;
using FluentValidation.Results;

namespace EducationPortal.Application.Homework.Commands.UpdateAssignment;

/// <summary>
/// The teacher edits an assignment's title, instructions and due time (EDP-61). Only the course's teacher (or an administrator) may do
/// it, for a campus the user is assigned to. The due time is not before the publish time. Needs the LMS module and the Edit right.
/// </summary>
[Authorize(Module = ModuleCode.Lms, Right = AccessRight.Edit)]
public record UpdateAssignmentCommand
{
    public Guid AssignmentId { get; init; }

    public string Title { get; init; } = string.Empty;

    public string? Instructions { get; init; }

    public DateTimeOffset DueAt { get; init; }
}

public class UpdateAssignmentCommandValidator : AbstractValidator<UpdateAssignmentCommand>
{
    public UpdateAssignmentCommandValidator()
    {
        RuleFor(c => c.AssignmentId).NotEmpty();
        RuleFor(c => c.Title).NotEmpty().MaximumLength(Assignment.TitleMaxLength);
        RuleFor(c => c.Instructions).MaximumLength(Assignment.InstructionsMaxLength);
    }
}

public class UpdateAssignmentCommandHandler
{
    private readonly ICampusAccess _campusAccess;
    private readonly IApplicationDbContext _context;
    private readonly IIdentityService _identityService;
    private readonly IUser _user;
    private readonly TimeProvider _time;

    public UpdateAssignmentCommandHandler(IApplicationDbContext context, ICampusAccess campusAccess, IIdentityService identityService, IUser user, TimeProvider time)
    {
        _campusAccess = campusAccess;
        _context = context;
        _identityService = identityService;
        _user = user;
        _time = time;
    }

    public async Task Handle(UpdateAssignmentCommand request, CancellationToken cancellationToken)
    {
        var assignmentId = await _context.Assignments.ResolveIdAsync(request.AssignmentId, cancellationToken);
        var assignment = await _context.Assignments.SingleAsync(a => a.Id == assignmentId, cancellationToken);
        await _campusAccess.EnsureCampusAsync(assignment.CampusId, ModuleCode.Lms, AccessRight.Edit, cancellationToken);

        var teacherId = await _context.Courses
            .Where(c => c.Id == assignment.CourseId)
            .Select(c => c.TeacherUserDetailsId)
            .SingleAsync(cancellationToken);
        await CourseOwnership.EnsureCanGradeAsync(_identityService, _user, teacherId, cancellationToken);
        var classOfferingId = await _context.Courses.Where(c => c.Id == assignment.CourseId).Select(c => c.ClassOfferingId).SingleAsync(cancellationToken);
        var courseId = assignment.CourseId;
        await HomeworkTeachingRules.EnsureCanTeachCourseAsync(_context, _identityService, _user, courseId, classOfferingId, _time, cancellationToken);

        if (request.DueAt < assignment.PublishedAt)
        {
            throw new EducationPortal.Application.Common.Exceptions.ValidationException([new ValidationFailure(nameof(request.DueAt), ValidationMessages.HomeworkDueBeforePublished)]);
        }

        assignment.ChangeDetails(request.Title, request.Instructions, request.DueAt);
        await _context.SaveChangesAsync(cancellationToken);
    }
}
