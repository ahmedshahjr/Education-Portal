using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Communication.Common;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.Communication.Outbox.QueueStaffClearanceAlerts;

/// <summary>
/// Turns each unsent staff clearance expiry alert (EDP-53) into outbox messages for the people who act on it (see
/// <see cref="StaffClearanceAlertRecipients"/>), in the school's language, and marks the alert sent, all in one save. It runs from the outbox job as the master tenant before the dispatch.
/// An alert nobody can receive is still marked sent, so it is not queued again.
/// </summary>
public record QueueStaffClearanceAlertsCommand
{
    public DateTimeOffset Now { get; init; }
}

public class QueueStaffClearanceAlertsCommandHandler
{
    /// <summary>How many unsent alerts one run takes.</summary>
    public const int BatchSize = 50;

    private readonly IApplicationDbContext _context;
    private readonly IIdentityService _identityService;
    private readonly StaffClearanceAlertRecipients _recipients;

    public QueueStaffClearanceAlertsCommandHandler(IApplicationDbContext context, IIdentityService identityService, StaffClearanceAlertRecipients recipients)
    {
        _context = context;
        _identityService = identityService;
        _recipients = recipients;
    }

    /// <summary>Queues the messages and marks the alerts. Returns how many alerts were handled.</summary>
    public async Task<int> Handle(QueueStaffClearanceAlertsCommand request, CancellationToken cancellationToken)
    {
        var alerts = await _context.StaffClearanceAlerts
            .Where(a => a.SentAt == null)
            .OrderBy(a => a.QueuedAt)
            .Take(BatchSize)
            .ToListAsync(cancellationToken);
        if (alerts.Count == 0)
        {
            return 0;
        }

        var schoolIds = alerts.Select(a => a.SchoolId).Distinct().ToList();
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

        var recipients = new Dictionary<(int SchoolId, int CampusId), IReadOnlyList<string>>();
        foreach (var alert in alerts)
        {
            if (!recipients.TryGetValue((alert.SchoolId, alert.CampusId), out var accounts))
            {
                accounts = await _recipients.AccountIdsAsync(alert.SchoolId, alert.CampusId, cancellationToken);
                recipients[(alert.SchoolId, alert.CampusId)] = accounts;
            }

            languages.TryGetValue(alert.SchoolId, out var language);
            var (subject, body) = StaffClearanceAlertMessage.Render(language, alert.ExpiryDate);
            var sourceKey = $"staff-clearance:{alert.PublicId:N}";

            foreach (var account in accounts)
            {
                _context.OutboxMessages.Add(OutboxMessage.Queue(alert.SchoolId, account, OutboxChannel.InApp, subject, body, sourceKey, request.Now));

                if (await _identityService.GetEmailAsync(account) is not null)
                {
                    _context.OutboxMessages.Add(OutboxMessage.Queue(alert.SchoolId, account, OutboxChannel.Email, subject, body, sourceKey, request.Now));
                }
            }

            alert.MarkSent(request.Now);
        }

        await _context.SaveChangesAsync(cancellationToken);

        return alerts.Count;
    }
}
