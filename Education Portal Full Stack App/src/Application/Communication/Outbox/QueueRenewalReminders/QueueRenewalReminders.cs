using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Communication.Common;
using EducationPortal.Domain.Constants;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.Communication.Outbox.QueueRenewalReminders;

/// <summary>
/// Turns each unsent renewal reminder into outbox email for the school's administrators, in the school's language, and marks
/// the reminder sent, all in one save. It runs from the outbox job as the master tenant before the dispatch. A reminder with
/// no administrator with an email address is still marked sent, so it is not queued again.
/// </summary>
public record QueueRenewalRemindersCommand
{
    public DateTimeOffset Now { get; init; }
}

public class QueueRenewalRemindersCommandHandler
{
    /// <summary>How many unsent reminders one run takes.</summary>
    public const int BatchSize = 50;

    private readonly IApplicationDbContext _context;
    private readonly IIdentityService _identityService;

    public QueueRenewalRemindersCommandHandler(IApplicationDbContext context, IIdentityService identityService)
    {
        _context = context;
        _identityService = identityService;
    }

    /// <summary>Queues the messages and marks the reminders. Returns how many reminders were handled.</summary>
    public async Task<int> Handle(QueueRenewalRemindersCommand request, CancellationToken cancellationToken)
    {
        var reminders = await _context.RenewalReminders
            .Where(r => r.SentAt == null)
            .OrderBy(r => r.QueuedAt)
            .Take(BatchSize)
            .ToListAsync(cancellationToken);
        if (reminders.Count == 0)
        {
            return 0;
        }

        var schoolIds = reminders.Select(r => r.SchoolId).Distinct().ToList();
        var schools = await _context.Schools.AsNoTracking()
            .Where(s => schoolIds.Contains(s.Id))
            .Select(s => new { s.Id, s.CountryId })
            .ToListAsync(cancellationToken);
        var countryIds = schools.Where(s => s.CountryId is not null).Select(s => s.CountryId!.Value).Distinct().ToList();
        var countryLanguages = await _context.Countries.AsNoTracking()
            .Where(c => countryIds.Contains(c.Id))
            .ToDictionaryAsync(c => c.Id, c => c.DefaultLanguage, cancellationToken);
        var languages = schools.ToDictionary(
            s => s.Id,
            s => s.CountryId is { } country && countryLanguages.TryGetValue(country, out var language) ? language : null);

        var administrators = new Dictionary<int, IReadOnlyList<string>>();
        foreach (var reminder in reminders)
        {
            if (!administrators.TryGetValue(reminder.SchoolId, out var accounts))
            {
                accounts = await AdministratorAccountsAsync(reminder.SchoolId, cancellationToken);
                administrators[reminder.SchoolId] = accounts;
            }

            languages.TryGetValue(reminder.SchoolId, out var language);
            var (subject, body) = RenewalReminderMessage.Render(language, DateOnly.FromDateTime(reminder.PeriodEnd.UtcDateTime));
            var sourceKey = $"renewal:{reminder.PublicId:N}";

            foreach (var account in accounts)
            {
                _context.OutboxMessages.Add(OutboxMessage.Queue(reminder.SchoolId, account, OutboxChannel.InApp, subject, body, sourceKey, request.Now));

                if (await _identityService.GetEmailAsync(account) is not null)
                {
                    _context.OutboxMessages.Add(OutboxMessage.Queue(reminder.SchoolId, account, OutboxChannel.Email, subject, body, sourceKey, request.Now));
                }
            }

            reminder.MarkSent(request.Now);
        }

        await _context.SaveChangesAsync(cancellationToken);

        return reminders.Count;
    }

    private async Task<IReadOnlyList<string>> AdministratorAccountsAsync(int schoolId, CancellationToken cancellationToken)
    {
        var accounts = await _identityService.FindAccountIdsAsync(schoolId, null);
        var administrators = new List<string>();
        foreach (var account in accounts)
        {
            if (await _identityService.IsInRoleAsync(account, Roles.Administrator))
            {
                administrators.Add(account);
            }
        }

        return administrators;
    }
}
