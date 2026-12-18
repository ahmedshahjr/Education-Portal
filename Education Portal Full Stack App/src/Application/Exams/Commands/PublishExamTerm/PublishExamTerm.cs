using EducationPortal.Application.AcademicCalendar.Common;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Localization;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Application.DataLocks.Common;
using EducationPortal.Domain.Enums;

namespace EducationPortal.Application.Exams.Commands.PublishExamTerm;

/// <summary>
/// Publishes an exam term (EDP-37): every subject paper must have an approved mark sheet, then the results are frozen and shown.
/// Refused while the campus's ExamsPublishing period lock is closed. Needs the Exams module and the Approve right on the campus.
/// </summary>
[Authorize(Module = ModuleCode.Exams, Right = AccessRight.Approve)]
public record PublishExamTermCommand
{
    public Guid ExamTermId { get; init; }
}

public class PublishExamTermCommandValidator : AbstractValidator<PublishExamTermCommand>
{
    public PublishExamTermCommandValidator()
    {
        RuleFor(c => c.ExamTermId).NotEmpty();
    }
}

public class PublishExamTermCommandHandler
{
    private readonly ICampusAccess _campusAccess;
    private readonly IApplicationDbContext _context;
    private readonly IUser _user;
    private readonly TimeProvider _clock;

    public PublishExamTermCommandHandler(IApplicationDbContext context, ICampusAccess campusAccess, IUser user, TimeProvider clock)
    {
        _context = context;
        _campusAccess = campusAccess;
        _user = user;
        _clock = clock;
    }

    public async Task Handle(PublishExamTermCommand request, CancellationToken cancellationToken)
    {
        var termId = await _context.ExamTerms.ResolveIdAsync(request.ExamTermId, cancellationToken);
        var term = await _context.ExamTerms.SingleAsync(t => t.Id == termId, cancellationToken);
        await _campusAccess.EnsureCampusAsync(term.CampusId, ModuleCode.Exams, AccessRight.Approve, cancellationToken);

        if (term.IsPublished)
        {
            throw CalendarRules.Invalid(nameof(request.ExamTermId), ValidationMessages.ExamTermAlreadyPublished);
        }

        await DataLockRules.EnsureOpenAsync(_context, _clock, term.CampusId, DataLockSection.ExamsPublishing, DataLockRules.Today(_clock), cancellationToken);

        var paperStatuses = await (
            from paper in _context.ExamPapers.AsNoTracking()
            join sheet in _context.MarkSheets.AsNoTracking() on paper.Id equals sheet.ExamPaperId into sheets
            from sheet in sheets.DefaultIfEmpty()
            where paper.ExamTermId == termId
            select (MarkSheetStatus?)sheet.Status)
            .ToListAsync(cancellationToken);

        if (paperStatuses.Count == 0)
        {
            throw CalendarRules.Invalid(nameof(request.ExamTermId), ValidationMessages.ExamTermHasNoPapers);
        }

        if (paperStatuses.Any(s => s != MarkSheetStatus.Approved))
        {
            throw CalendarRules.Invalid(nameof(request.ExamTermId), ValidationMessages.ExamTermNotAllApproved);
        }

        var accountId = _user.Id ?? string.Empty;
        if (accountId.Length == 0)
        {
            throw new EducationPortal.Application.Common.Exceptions.ForbiddenAccessException();
        }

        term.Publish(accountId, _clock.GetUtcNow());
        await _context.SaveChangesAsync(cancellationToken);
    }
}
