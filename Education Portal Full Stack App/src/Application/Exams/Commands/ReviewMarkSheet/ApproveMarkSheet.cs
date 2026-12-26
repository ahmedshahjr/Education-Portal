using EducationPortal.Application.AcademicCalendar.Common;
using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.DataLocks.Common;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Localization;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Domain.Enums;

namespace EducationPortal.Application.Exams.Commands.ReviewMarkSheet;

/// <summary>
/// Approves a submitted mark sheet (EDP-36). An approved sheet is locked for the teacher. The principal (the Approve right) approves;
/// the person who submitted the marks cannot. Needs the Exams module and the Approve right on the campus.
/// </summary>
[Authorize(Module = ModuleCode.Exams, Right = AccessRight.Approve)]
public record ApproveMarkSheetCommand
{
    public Guid ExamPaperId { get; init; }
}

public class ApproveMarkSheetCommandValidator : AbstractValidator<ApproveMarkSheetCommand>
{
    public ApproveMarkSheetCommandValidator()
    {
        RuleFor(c => c.ExamPaperId).NotEmpty();
    }
}

public class ApproveMarkSheetCommandHandler
{
    private readonly ICampusAccess _campusAccess;
    private readonly IApplicationDbContext _context;
    private readonly IUser _user;
    private readonly TimeProvider _clock;

    public ApproveMarkSheetCommandHandler(IApplicationDbContext context, ICampusAccess campusAccess, IUser user, TimeProvider clock)
    {
        _context = context;
        _campusAccess = campusAccess;
        _user = user;
        _clock = clock;
    }

    public async Task Handle(ApproveMarkSheetCommand request, CancellationToken cancellationToken)
    {
        var paperId = await _context.ExamPapers.ResolveIdAsync(request.ExamPaperId, cancellationToken);
        var paper = await _context.ExamPapers.AsNoTracking().SingleAsync(p => p.Id == paperId, cancellationToken);
        await _campusAccess.EnsureCampusAsync(paper.CampusId, ModuleCode.Exams, AccessRight.Approve, cancellationToken);
        await DataLockRules.EnsureOpenAsync(_context, _clock, paper.CampusId, DataLockSection.ExamsMarkSheets, DataLockRules.Today(_clock), cancellationToken);

        var sheet = await _context.MarkSheets.SingleAsync(s => s.ExamPaperId == paperId, cancellationToken);
        if (sheet.Status != MarkSheetStatus.Submitted)
        {
            throw CalendarRules.Invalid(nameof(request.ExamPaperId), ValidationMessages.ExamMarkSheetWrongState);
        }

        var accountId = _user.Id ?? string.Empty;
        if (accountId.Length == 0)
        {
            throw new ForbiddenAccessException();
        }

        if (string.Equals(accountId, sheet.SubmittedByAccountId, StringComparison.Ordinal))
        {
            throw CalendarRules.Invalid(nameof(request.ExamPaperId), ValidationMessages.ExamSubmitterCannotReview);
        }

        sheet.Approve(accountId, _clock.GetUtcNow());
        await _context.SaveChangesAsync(cancellationToken);
    }
}
