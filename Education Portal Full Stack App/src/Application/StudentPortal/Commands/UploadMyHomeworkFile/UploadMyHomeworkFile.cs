using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Localization;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using FluentValidation;
using FluentValidation.Results;

namespace EducationPortal.Application.StudentPortal.Commands.UploadMyHomeworkFile;

/// <summary>The student's file for one of their class's homework (EDP-61). Needs the LMS module and the View right.</summary>
[Authorize(Module = ModuleCode.Lms, Right = AccessRight.View)]
public record UploadMyHomeworkFileCommand
{
    public Guid AssignmentId { get; init; }

    public string? FileName { get; init; }

    public byte[] Content { get; init; } = [];
}

public class UploadMyHomeworkFileCommandValidator : AbstractValidator<UploadMyHomeworkFileCommand>
{
    public UploadMyHomeworkFileCommandValidator()
    {
        RuleFor(c => c.AssignmentId).NotEmpty();
        RuleFor(c => c.FileName).MaximumLength(HomeworkFileRules.FileNameMaxLength);
        RuleFor(c => c.Content)
            .Must(content => content.Length <= HomeworkFileRules.MaxBytes)
            .WithMessage(_ => ValidationMessages.HomeworkFileTooLarge);
        RuleFor(c => c.Content)
            .Must(content => HomeworkFileRules.DetectContentType(content) is not null)
            .WithMessage(_ => ValidationMessages.HomeworkFileType);
    }
}

/// <summary>
/// Stores the signed-in student's file for their class's homework (EDP-61). Only a student enrolled in the course's class may do it,
/// on a campus they may view, and only for homework that is handed in as a file. The file is scanned first and kept only when it is
/// clean; a student may keep up to three files for one homework.
/// </summary>
public class UploadMyHomeworkFileCommandHandler
{
    private readonly ICampusAccess _campusAccess;
    private readonly IApplicationDbContext _context;
    private readonly IHomeworkFileScanner _scanner;
    private readonly IIdentityService _identityService;
    private readonly IUser _user;
    private readonly ICurrentTenant _tenant;
    private readonly TimeProvider _time;

    public UploadMyHomeworkFileCommandHandler(
        IApplicationDbContext context,
        ICampusAccess campusAccess,
        IHomeworkFileScanner scanner,
        IIdentityService identityService,
        IUser user,
        ICurrentTenant tenant,
        TimeProvider time)
    {
        _campusAccess = campusAccess;
        _context = context;
        _scanner = scanner;
        _identityService = identityService;
        _user = user;
        _tenant = tenant;
        _time = time;
    }

    public async Task Handle(UploadMyHomeworkFileCommand request, CancellationToken cancellationToken)
    {
        var personId = await _identityService.FindPersonIdOfAccountAsync(_user.Id ?? string.Empty)
            ?? throw new ForbiddenAccessException();

        var assignmentId = await _context.Assignments.ResolveIdAsync(request.AssignmentId, cancellationToken);
        var assignment = await _context.Assignments.SingleAsync(a => a.Id == assignmentId, cancellationToken);
        if (assignment.IsClosed)
        {
            // A closed assignment takes no more uploads (EDP-61, close and archive).
            throw new ForbiddenAccessException();
        }
        await _campusAccess.EnsureCampusAsync(assignment.CampusId, ModuleCode.Lms, AccessRight.View, cancellationToken);
        if (assignment.IsPastDue(_time.GetUtcNow()))
        {
            throw new EducationPortal.Application.Common.Exceptions.ValidationException([new ValidationFailure(nameof(request.AssignmentId), ValidationMessages.HomeworkPastDue)]);
        }

        if (assignment.SubmissionMode != AssignmentSubmissionMode.DigitalUpload)
        {
            throw new EducationPortal.Application.Common.Exceptions.ValidationException([new ValidationFailure(nameof(request.AssignmentId), ValidationMessages.HomeworkNotUploadable)]);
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

        var clean = await _scanner.IsCleanAsync(request.Content, cancellationToken);
        if (!clean)
        {
            throw new EducationPortal.Application.Common.Exceptions.ValidationException([new ValidationFailure(nameof(request.Content), ValidationMessages.HomeworkFileInfected)]);
        }

        var submission = await _context.AssignmentSubmissions
            .SingleOrDefaultAsync(s => s.AssignmentId == assignmentId && s.StudentUserDetailsId == personId, cancellationToken);
        if (submission is null)
        {
            submission = AssignmentSubmission.Create(_tenant.SchoolId, assignment.CampusId, assignmentId, personId);
            _context.AssignmentSubmissions.Add(submission);
            await _context.SaveChangesAsync(cancellationToken);
        }

        var stored = await _context.AssignmentSubmissionFiles.CountAsync(f => f.SubmissionId == submission.Id, cancellationToken);
        if (stored >= HomeworkFileRules.MaxFiles)
        {
            throw new EducationPortal.Application.Common.Exceptions.ValidationException([new ValidationFailure(nameof(request.Content), ValidationMessages.HomeworkFileLimit)]);
        }

        _context.AssignmentSubmissionFiles.Add(AssignmentSubmissionFile.Create(
            _tenant.SchoolId, assignment.CampusId, submission.Id, request.FileName, request.Content));
        await _context.SaveChangesAsync(cancellationToken);
    }
}
