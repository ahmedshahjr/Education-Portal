using EducationPortal.Application.Academics.Common;
using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.DataLocks.Common;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Localization;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Application.AcademicCalendar.Common;
using EducationPortal.Domain.Enums;

namespace EducationPortal.Application.Exams.Commands.SubmitMarkSheet;

/// <summary>
/// Sends a paper's marks to the principal for review (EDP-36). Only the course's teacher (or an administrator) submits, from a draft
/// or after the principal returned it. Submitting locks the teacher's edits until the sheet is returned. Needs the Exams module and the Edit right.
/// </summary>
[Authorize(Module = ModuleCode.Exams, Right = AccessRight.Edit)]
public record SubmitMarkSheetCommand
{
    public Guid ExamPaperId { get; init; }
}

public class SubmitMarkSheetCommandValidator : AbstractValidator<SubmitMarkSheetCommand>
{
    public SubmitMarkSheetCommandValidator()
    {
        RuleFor(c => c.ExamPaperId).NotEmpty();
    }
}

public class SubmitMarkSheetCommandHandler
{
    private readonly ICampusAccess _campusAccess;
    private readonly IApplicationDbContext _context;
    private readonly IIdentityService _identityService;
    private readonly IUser _user;
    private readonly TimeProvider _clock;

    public SubmitMarkSheetCommandHandler(
        IApplicationDbContext context,
        ICampusAccess campusAccess,
        IIdentityService identityService,
        IUser user,
        TimeProvider clock)
    {
        _context = context;
        _campusAccess = campusAccess;
        _identityService = identityService;
        _user = user;
        _clock = clock;
    }

    public async Task Handle(SubmitMarkSheetCommand request, CancellationToken cancellationToken)
    {
        var paperId = await _context.ExamPapers.ResolveIdAsync(request.ExamPaperId, cancellationToken);
        var paper = await _context.ExamPapers.AsNoTracking().SingleAsync(p => p.Id == paperId, cancellationToken);
        await _campusAccess.EnsureCampusAsync(paper.CampusId, ModuleCode.Exams, AccessRight.Edit, cancellationToken);
        await DataLockRules.EnsureOpenAsync(_context, _clock, paper.CampusId, DataLockSection.ExamsMarkSheets, DataLockRules.Today(_clock), cancellationToken);

        var course = await _context.Courses.AsNoTracking().SingleAsync(c => c.Id == paper.CourseId, cancellationToken);
        await CourseOwnership.EnsureCanGradeAsync(_identityService, _user, course.TeacherUserDetailsId, cancellationToken);

        var sheet = await _context.MarkSheets.SingleAsync(s => s.ExamPaperId == paperId, cancellationToken);
        if (!sheet.IsEditable)
        {
            throw CalendarRules.Invalid(nameof(request.ExamPaperId), ValidationMessages.ExamMarkSheetWrongState);
        }

        var accountId = _user.Id ?? string.Empty;
        if (accountId.Length == 0)
        {
            throw new ForbiddenAccessException();
        }

        sheet.Submit(accountId, _clock.GetUtcNow());
        await _context.SaveChangesAsync(cancellationToken);
    }
}
