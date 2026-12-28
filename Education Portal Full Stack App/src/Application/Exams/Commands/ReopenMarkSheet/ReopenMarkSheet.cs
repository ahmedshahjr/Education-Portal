using System.Globalization;
using EducationPortal.Application.AcademicCalendar.Common;
using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Localization;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Application.DataLocks.Common;
using EducationPortal.Application.Exams.Common;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;

namespace EducationPortal.Application.Exams.Commands.ReopenMarkSheet;

/// <summary>
/// Opens an approved mark sheet for correction again, with a reason the teacher sees (EDP-36). Refused while the term is published
/// and for the person who submitted the marks. Needs the Exams module and the Approve right on the campus. Audited (SEC-LOG-03).
/// </summary>
[Authorize(Module = ModuleCode.Exams, Right = AccessRight.Approve)]
public record ReopenMarkSheetCommand
{
    public Guid ExamPaperId { get; init; }

    public string Reason { get; init; } = string.Empty;
}

public class ReopenMarkSheetCommandValidator : AbstractValidator<ReopenMarkSheetCommand>
{
    public ReopenMarkSheetCommandValidator()
    {
        RuleFor(c => c.ExamPaperId).NotEmpty();
        RuleFor(c => c.Reason).NotEmpty().WithMessage(_ => ValidationMessages.ExamReasonRequired).MaximumLength(ExamCorrectionReason.MaxLength);
    }
}

public class ReopenMarkSheetCommandHandler
{
    private readonly IApplicationDbContext _context;
    private readonly ICampusAccess _campusAccess;
    private readonly ISecurityAuditLog _auditLog;
    private readonly IUser _user;
    private readonly TimeProvider _clock;

    public ReopenMarkSheetCommandHandler(IApplicationDbContext context, ICampusAccess campusAccess, ISecurityAuditLog auditLog, IUser user, TimeProvider clock)
    {
        _context = context;
        _campusAccess = campusAccess;
        _auditLog = auditLog;
        _user = user;
        _clock = clock;
    }

    public async Task Handle(ReopenMarkSheetCommand request, CancellationToken cancellationToken)
    {
        var paperId = await _context.ExamPapers.ResolveIdAsync(request.ExamPaperId, cancellationToken);
        var paper = await _context.ExamPapers.AsNoTracking().SingleAsync(p => p.Id == paperId, cancellationToken);
        await _campusAccess.EnsureCampusAsync(paper.CampusId, ModuleCode.Exams, AccessRight.Approve, cancellationToken);
        await DataLockRules.EnsureOpenAsync(_context, _clock, paper.CampusId, DataLockSection.ExamsMarkSheets, DataLockRules.Today(_clock), cancellationToken);

        if (string.IsNullOrEmpty(_user.Id))
        {
            throw new ForbiddenAccessException();
        }

        var sheet = await _context.MarkSheets.SingleAsync(s => s.ExamPaperId == paperId, cancellationToken);
        if (sheet.Status != MarkSheetStatus.Approved)
        {
            throw CalendarRules.Invalid(nameof(request.ExamPaperId), ValidationMessages.ExamMarkSheetWrongState);
        }

        if (string.Equals(_user.Id, sheet.SubmittedByAccountId, StringComparison.Ordinal))
        {
            throw CalendarRules.Invalid(nameof(request.ExamPaperId), ValidationMessages.ExamSubmitterCannotReview);
        }

        if (await _context.ExamTerms.AnyAsync(t => t.Id == paper.ExamTermId && t.IsPublished, cancellationToken))
        {
            throw CalendarRules.Invalid(nameof(request.ExamPaperId), ValidationMessages.ExamTermPublishedNoReopen);
        }

        sheet.Reopen(_user.Id, request.Reason, _clock.GetUtcNow());
        await _context.SaveChangesAsync(cancellationToken);

        await _auditLog.WriteAsync(
            SecurityAuditEventType.MarkSheetReopened,
            SecurityAuditOutcome.Success,
            targetType: nameof(MarkSheet),
            targetId: sheet.Id.ToString(CultureInfo.InvariantCulture),
            details: ExamCorrectionReason.AuditDetails(request.Reason));
    }
}
