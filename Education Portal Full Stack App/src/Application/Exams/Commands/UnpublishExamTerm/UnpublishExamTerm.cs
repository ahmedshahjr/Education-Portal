using System.Globalization;
using EducationPortal.Application.AcademicCalendar.Common;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Localization;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Application.DataLocks.Common;
using EducationPortal.Application.Exams.Common;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;

namespace EducationPortal.Application.Exams.Commands.UnpublishExamTerm;

/// <summary>
/// Takes the results of a published term back, with a reason, so that a mark can be corrected (EDP-37). Students and parents no longer
/// see them until the term is published again. Refused while the ExamsPublishing period lock is closed. Needs the Exams module and the
/// Approve right on the campus. Audited (SEC-LOG-03).
/// </summary>
[Authorize(Module = ModuleCode.Exams, Right = AccessRight.Approve)]
public record UnpublishExamTermCommand
{
    /// <summary>The term's public id, taken from the route.</summary>
    public Guid ExamTermId { get; init; }

    public string Reason { get; init; } = string.Empty;
}

public class UnpublishExamTermCommandValidator : AbstractValidator<UnpublishExamTermCommand>
{
    public UnpublishExamTermCommandValidator()
    {
        RuleFor(c => c.ExamTermId).NotEmpty();
        RuleFor(c => c.Reason).NotEmpty().WithMessage(_ => ValidationMessages.ExamReasonRequired).MaximumLength(ExamCorrectionReason.MaxLength);
    }
}

public class UnpublishExamTermCommandHandler
{
    private readonly IApplicationDbContext _context;
    private readonly ICampusAccess _campusAccess;
    private readonly ISecurityAuditLog _auditLog;
    private readonly TimeProvider _clock;

    public UnpublishExamTermCommandHandler(IApplicationDbContext context, ICampusAccess campusAccess, ISecurityAuditLog auditLog, TimeProvider clock)
    {
        _context = context;
        _campusAccess = campusAccess;
        _auditLog = auditLog;
        _clock = clock;
    }

    public async Task Handle(UnpublishExamTermCommand request, CancellationToken cancellationToken)
    {
        var termId = await _context.ExamTerms.ResolveIdAsync(request.ExamTermId, cancellationToken);
        var term = await _context.ExamTerms.SingleAsync(t => t.Id == termId, cancellationToken);
        await _campusAccess.EnsureCampusAsync(term.CampusId, ModuleCode.Exams, AccessRight.Approve, cancellationToken);
        await DataLockRules.EnsureOpenAsync(_context, _clock, term.CampusId, DataLockSection.ExamsPublishing, DataLockRules.Today(_clock), cancellationToken);

        if (!term.IsPublished)
        {
            throw CalendarRules.Invalid(nameof(request.ExamTermId), ValidationMessages.ExamTermNotPublished);
        }

        term.Unpublish();
        await _context.SaveChangesAsync(cancellationToken);

        await _auditLog.WriteAsync(
            SecurityAuditEventType.ExamTermUnpublished,
            SecurityAuditOutcome.Success,
            targetType: nameof(ExamTerm),
            targetId: term.Id.ToString(CultureInfo.InvariantCulture),
            details: ExamCorrectionReason.AuditDetails(request.Reason));
    }
}
