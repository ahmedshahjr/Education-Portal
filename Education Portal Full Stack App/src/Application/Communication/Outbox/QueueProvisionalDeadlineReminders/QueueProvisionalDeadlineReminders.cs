using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Communication.Common;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.Communication.Outbox.QueueProvisionalDeadlineReminders;

/// <summary>
/// Queues an in-app reminder to each school administrator for every provisional child whose document deadline is within
/// <see cref="ReminderDays"/> days, or has passed (EDP-29). One reminder per child and deadline: a message already queued for
/// that administrator is not queued again. It runs from the outbox job as the master tenant before the dispatch.
/// </summary>
public record QueueProvisionalDeadlineRemindersCommand
{
    public DateTimeOffset Now { get; init; }
}

public class QueueProvisionalDeadlineRemindersCommandHandler
{
    /// <summary>A reminder starts this many days before a document deadline.</summary>
    public const int ReminderDays = 7;

    private readonly IApplicationDbContext _context;
    private readonly IIdentityService _identityService;

    public QueueProvisionalDeadlineRemindersCommandHandler(IApplicationDbContext context, IIdentityService identityService)
    {
        _context = context;
        _identityService = identityService;
    }

    /// <summary>Queues the reminders that are not queued yet. Returns how many messages were queued.</summary>
    public async Task<int> Handle(QueueProvisionalDeadlineRemindersCommand request, CancellationToken cancellationToken)
    {
        var today = DateOnly.FromDateTime(request.Now.UtcDateTime);
        var horizon = today.AddDays(ReminderDays);

        var children = await (
            from e in _context.Enrolments.AsNoTracking()
            join u in _context.UserDetails.AsNoTracking() on e.StudentUserDetailsId equals u.Id
            where e.ProvisionalUntil != null && e.ProvisionalUntil <= horizon
            select new { e.SchoolId, e.PublicId, u.FirstName, u.LastName, Until = e.ProvisionalUntil!.Value })
            .ToListAsync(cancellationToken);
        if (children.Count == 0)
        {
            return 0;
        }

        var keys = children.Select(c => SourceKey(c.PublicId, c.Until)).ToList();
        var queuedBefore = (await _context.OutboxMessages.AsNoTracking()
            .Where(o => keys.Contains(o.SourceKey))
            .Select(o => new { o.SourceKey, o.RecipientAccountId })
            .ToListAsync(cancellationToken))
            .Select(o => (o.SourceKey, o.RecipientAccountId))
            .ToHashSet();

        var languages = await SchoolLanguages.ForSchoolsAsync(_context, children.Select(c => c.SchoolId).Distinct().ToList(), cancellationToken);
        var administrators = new Dictionary<int, IReadOnlyList<string>>();
        var queued = 0;
        foreach (var child in children)
        {
            if (!administrators.TryGetValue(child.SchoolId, out var accounts))
            {
                accounts = await SchoolAdministrators.AccountIdsAsync(_identityService, child.SchoolId);
                administrators[child.SchoolId] = accounts;
            }

            languages.TryGetValue(child.SchoolId, out var language);
            var sourceKey = SourceKey(child.PublicId, child.Until);
            var (subject, body) = ProvisionalDeadlineMessage.Render(language, $"{child.FirstName} {child.LastName}", child.Until);

            foreach (var account in accounts)
            {
                if (queuedBefore.Contains((sourceKey, account)))
                {
                    continue;
                }

                _context.OutboxMessages.Add(OutboxMessage.Queue(child.SchoolId, account, OutboxChannel.InApp, subject, body, sourceKey, request.Now));
                queued++;
            }
        }

        if (queued > 0)
        {
            await _context.SaveChangesAsync(cancellationToken);
        }

        return queued;
    }

    /// <summary>The key that makes one child's deadline one reminder: the enrolment and the deadline date.</summary>
    private static string SourceKey(Guid enrolmentId, DateOnly until) => $"provisional:{enrolmentId:N}:{until:yyyyMMdd}";
}
