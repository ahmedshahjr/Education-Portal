using EducationPortal.Application.Homework.Common;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Models;
using EducationPortal.Domain.Entities;
using EducationPortal.Application.Common.Security;
using EducationPortal.Domain.Enums;
using FluentValidation;

namespace EducationPortal.Application.Homework.Commands.ArchiveAssignment;

/// <summary>
/// The teacher archives an assignment (EDP-61). Only the course's teacher (or an administrator) may do it, for a campus the user is
/// assigned to. Needs the LMS module and the Edit right. Nothing is deleted.
/// </summary>
[Authorize(Module = ModuleCode.Lms, Right = AccessRight.Edit)]
public record ArchiveAssignmentCommand
{
    public Guid AssignmentId { get; init; }
}

public class ArchiveAssignmentCommandValidator : AbstractValidator<ArchiveAssignmentCommand>
{
    public ArchiveAssignmentCommandValidator()
    {
        RuleFor(c => c.AssignmentId).NotEmpty();
    }
}

public class ArchiveAssignmentCommandHandler
{
    private readonly ICampusAccess _campusAccess;
    private readonly IApplicationDbContext _context;
    private readonly IIdentityService _identityService;
    private readonly IUser _user;
    private readonly TimeProvider _time;

    public ArchiveAssignmentCommandHandler(IApplicationDbContext context, ICampusAccess campusAccess, IIdentityService identityService, IUser user, TimeProvider time)
    {
        _campusAccess = campusAccess;
        _context = context;
        _identityService = identityService;
        _user = user;
        _time = time;
    }

    public async Task Handle(ArchiveAssignmentCommand request, CancellationToken cancellationToken)
    {
        var assignmentId = await _context.Assignments.ResolveIdAsync(request.AssignmentId, cancellationToken);
        var assignment = await _context.Assignments.SingleAsync(a => a.Id == assignmentId, cancellationToken);
        await _campusAccess.EnsureCampusAsync(assignment.CampusId, ModuleCode.Lms, AccessRight.Edit, cancellationToken);
        await HomeworkTeachingRules.EnsureCanGradeCourseAsync(_context, _identityService, _user, assignment.CourseId, _time, cancellationToken);

        assignment.Archive(_time.GetUtcNow());
        await _context.SaveChangesAsync(cancellationToken);
    }
}
