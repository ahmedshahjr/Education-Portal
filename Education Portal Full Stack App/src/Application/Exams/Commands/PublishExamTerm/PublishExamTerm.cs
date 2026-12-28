using EducationPortal.Application.AcademicCalendar.Common;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Localization;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Application.Communication.Common;
using EducationPortal.Application.DataLocks.Common;
using EducationPortal.Domain.Enums;
using Microsoft.EntityFrameworkCore;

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
    private readonly IIdentityService _identityService;

    public PublishExamTermCommandHandler(IApplicationDbContext context, ICampusAccess campusAccess, IUser user, TimeProvider clock, IIdentityService identityService)
    {
        _context = context;
        _campusAccess = campusAccess;
        _user = user;
        _clock = clock;
        _identityService = identityService;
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

        var now = _clock.GetUtcNow();
        term.Publish(accountId, now);
        await QueueResultNoticesAsync(term, now, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);
    }

    /// <summary>
    /// Tells each guardian with academic notices on, of a student enrolled on the term's campus, that the results are published (EDP-13).
    /// The message carries no score: the guardian opens the exams section to see it. The key holds the publishing time, because a term
    /// that was taken back and published again sends a new notice.
    /// </summary>
    private async Task QueueResultNoticesAsync(EducationPortal.Domain.Entities.ExamTerm term, DateTimeOffset now, CancellationToken cancellationToken)
    {
        var students = await (
            from uc in _context.UserCampuses.AsNoTracking()
            join p in _context.StudentProfiles.AsNoTracking() on uc.UserDetailsId equals p.UserDetailsId
            where uc.CampusId == term.CampusId && p.Status == EducationPortal.Domain.Enums.StudentStatus.Active
            select p.UserDetailsId)
            .ToListAsync(cancellationToken);
        var links = await GuardianMessages.GuardianLinksAsync(_context, term.SchoolId, students, GuardianMessages.Notice.Academic, cancellationToken);
        if (links.Count == 0)
        {
            return;
        }

        var language = await GuardianNoticeMessage.SchoolLanguageAsync(_context, term.SchoolId, cancellationToken);
        var (subject, body) = GuardianNoticeMessage.ExamResults(language);
        foreach (var guardianId in links.Select(l => l.GuardianUserDetailsId).Distinct())
        {
            await GuardianMessages.QueueForGuardianAsync(
                _context, _identityService, term.SchoolId, guardianId, subject, body, $"exam-results:{term.PublicId:N}:{now:yyyyMMddHHmmss}:{guardianId}", now, cancellationToken);
        }
    }
}
