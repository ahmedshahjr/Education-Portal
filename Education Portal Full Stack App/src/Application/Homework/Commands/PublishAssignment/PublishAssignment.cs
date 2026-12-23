using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Academics.Common;
using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Localization;
using EducationPortal.Application.Common.Security;
using EducationPortal.Application.Homework.Common;
using EducationPortal.Domain.Constants;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;

namespace EducationPortal.Application.Homework.Commands.PublishAssignment;

/// <summary>
/// Publishes an assignment to a course (EDP-61). Only the course's teacher (or an administrator) publishes, and only for a campus the
/// user is assigned to. The due time is not before the publish time. Needs the LMS module and the Create right.
/// </summary>
[Authorize(Module = ModuleCode.Lms, Right = AccessRight.Create)]
public record PublishAssignmentCommand
{
    public Guid CourseId { get; init; }

    public Guid CampusId { get; init; }

    public string Title { get; init; } = string.Empty;

    public string? Instructions { get; init; }

    public DateTimeOffset PublishedAt { get; init; }

    public DateTimeOffset DueAt { get; init; }

    public AssignmentSubmissionMode SubmissionMode { get; init; }

    /// <summary>The most marks for the assignment; null when it is not scored.</summary>
    public decimal? MaxMarks { get; init; }
}

public class PublishAssignmentCommandValidator : AbstractValidator<PublishAssignmentCommand>
{
    public PublishAssignmentCommandValidator()
    {
        RuleFor(c => c.CourseId).NotEmpty();
        RuleFor(c => c.CampusId).NotEmpty();
        RuleFor(c => c.Title).NotEmpty().MaximumLength(Assignment.TitleMaxLength);
        RuleFor(c => c.Instructions).MaximumLength(Assignment.InstructionsMaxLength);
        RuleFor(c => c.SubmissionMode).IsInEnum();
        RuleFor(c => c.MaxMarks).GreaterThan(0).When(c => c.MaxMarks.HasValue);
        RuleFor(c => c.DueAt).GreaterThanOrEqualTo(c => c.PublishedAt).WithMessage(_ => ValidationMessages.HomeworkDueBeforePublished);
    }
}

public class PublishAssignmentCommandHandler
{
    private readonly ICampusAccess _campusAccess;
    private readonly IApplicationDbContext _context;
    private readonly IIdentityService _identityService;
    private readonly IUser _user;
    private readonly TimeProvider _time;
    private readonly ICurrentTenant _tenant;

    public PublishAssignmentCommandHandler(
        IApplicationDbContext context,
        ICampusAccess campusAccess,
        IIdentityService identityService,
        IUser user,
        ICurrentTenant tenant, TimeProvider time)
    {
        _campusAccess = campusAccess;
        _context = context;
        _identityService = identityService;
        _user = user;
        _tenant = tenant;
        _time = time;
    }

    public async Task<Guid> Handle(PublishAssignmentCommand request, CancellationToken cancellationToken)
    {
        var courseId = await _context.Courses.ResolveIdAsync(request.CourseId, cancellationToken);
        var campusId = await _context.Campuses.ResolveIdAsync(request.CampusId, cancellationToken);
        await _campusAccess.EnsureCampusAsync(campusId, ModuleCode.Lms, AccessRight.Create, cancellationToken);

        var teacherId = await _context.Courses
            .Where(c => c.Id == courseId)
            .Select(c => c.TeacherUserDetailsId)
            .SingleAsync(cancellationToken);
        await CourseOwnership.EnsureCanGradeAsync(_identityService, _user, teacherId, cancellationToken);
        var classOfferingId = await _context.Courses.Where(c => c.Id == courseId).Select(c => c.ClassOfferingId).SingleAsync(cancellationToken);
        await HomeworkTeachingRules.EnsureCanTeachCourseAsync(_context, _identityService, _user, courseId, classOfferingId, _time, cancellationToken);

        var assignment = Assignment.Create(
            _tenant.SchoolId, courseId, campusId, request.Title, request.Instructions, request.PublishedAt, request.DueAt, request.SubmissionMode, request.MaxMarks);
        _context.Assignments.Add(assignment);
        await _context.SaveChangesAsync(cancellationToken);

        return assignment.PublicId;
    }
}
