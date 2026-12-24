using EducationPortal.Application.Academics.Common;
using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Localization;
using EducationPortal.Application.Common.Security;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using FluentValidation;
using FluentValidation.Results;

namespace EducationPortal.Application.Homework.Commands.UploadWorksheet;

/// <summary>A worksheet a teacher attaches to a homework of their own course (EDP-64). Needs the LMS module and the Edit right.</summary>
[Authorize(Module = ModuleCode.Lms, Right = AccessRight.Edit)]
public record UploadWorksheetCommand
{
    public Guid AssignmentId { get; init; }

    public string? FileName { get; init; }

    public byte[] Content { get; init; } = [];
}

public class UploadWorksheetCommandValidator : AbstractValidator<UploadWorksheetCommand>
{
    public UploadWorksheetCommandValidator()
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
/// Stores a worksheet for a homework (EDP-64). Only the teacher of the homework's course, or an administrator, may attach one, on a campus
/// they may edit. The file is scanned first and kept only when it is clean, and a homework keeps up to three worksheets.
/// </summary>
public class UploadWorksheetCommandHandler
{
    private readonly ICampusAccess _campusAccess;
    private readonly IApplicationDbContext _context;
    private readonly IHomeworkFileScanner _scanner;
    private readonly IIdentityService _identityService;
    private readonly IUser _user;
    private readonly ICurrentTenant _tenant;

    public UploadWorksheetCommandHandler(
        IApplicationDbContext context,
        ICampusAccess campusAccess,
        IHomeworkFileScanner scanner,
        IIdentityService identityService,
        IUser user,
        ICurrentTenant tenant)
    {
        _campusAccess = campusAccess;
        _context = context;
        _scanner = scanner;
        _identityService = identityService;
        _user = user;
        _tenant = tenant;
    }

    public async Task Handle(UploadWorksheetCommand request, CancellationToken cancellationToken)
    {
        var assignmentId = await _context.Assignments.ResolveIdAsync(request.AssignmentId, cancellationToken);
        var assignment = await _context.Assignments.SingleAsync(a => a.Id == assignmentId, cancellationToken);
        await _campusAccess.EnsureCampusAsync(assignment.CampusId, ModuleCode.Lms, AccessRight.Edit, cancellationToken);

        var teacherId = await _context.Courses
            .Where(c => c.Id == assignment.CourseId)
            .Select(c => c.TeacherUserDetailsId)
            .SingleAsync(cancellationToken);
        await CourseOwnership.EnsureCanGradeAsync(_identityService, _user, teacherId, cancellationToken);

        var clean = await _scanner.IsCleanAsync(request.Content, cancellationToken);
        if (!clean)
        {
            throw new EducationPortal.Application.Common.Exceptions.ValidationException([new ValidationFailure(nameof(request.Content), ValidationMessages.HomeworkFileInfected)]);
        }

        var stored = await _context.AssignmentWorksheets.CountAsync(w => w.AssignmentId == assignmentId, cancellationToken);
        if (stored >= HomeworkFileRules.MaxFiles)
        {
            throw new EducationPortal.Application.Common.Exceptions.ValidationException([new ValidationFailure(nameof(request.Content), ValidationMessages.HomeworkFileLimit)]);
        }

        _context.AssignmentWorksheets.Add(AssignmentWorksheet.Create(_tenant.SchoolId, assignment.CampusId, assignmentId, request.FileName, request.Content));
        await _context.SaveChangesAsync(cancellationToken);
    }
}
