using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace EducationPortal.Application.Communication.Outbox.DispatchOutbox;

/// <summary>
/// Sends the outbox messages that are due at <see cref="Now"/>. It runs from the scheduled job as the master tenant, so it
/// sees every school (SEC-AUTHZ-13). It is not an endpoint and has no Authorize attribute.
/// </summary>
public record DispatchOutboxCommand
{
    public DateTimeOffset Now { get; init; }
}

public class DispatchOutboxCommandHandler
{
    /// <summary>How many due messages one run takes. A run that finds more leaves the rest for the next run.</summary>
    public const int BatchSize = 50;

    /// <summary>The error recorded when the account has no email address. It is not retried.</summary>
    public const string NoAddressError = "NoEmailAddress";

    private readonly IApplicationDbContext _context;
    private readonly IIdentityService _identityService;
    private readonly IEmailSender _emailSender;
    private readonly ILogger<DispatchOutboxCommandHandler> _logger;

    public DispatchOutboxCommandHandler(
        IApplicationDbContext context,
        IIdentityService identityService,
        IEmailSender emailSender,
        ILogger<DispatchOutboxCommandHandler> logger)
    {
        _context = context;
        _identityService = identityService;
        _emailSender = emailSender;
        _logger = logger;
    }

    /// <summary>Attempts each due message once and saves the outcomes. Returns how many were attempted.</summary>
    public async Task<int> Handle(DispatchOutboxCommand request, CancellationToken cancellationToken)
    {
        var due = await _context.OutboxMessages
            .Where(m => (m.Status == OutboxStatus.Queued || m.Status == OutboxStatus.Retrying) && m.NextAttemptAt <= request.Now)
            .OrderBy(m => m.NextAttemptAt)
            .Take(BatchSize)
            .ToListAsync(cancellationToken);

        foreach (var message in due)
        {
            if (message.Channel == OutboxChannel.InApp)
            {
                _context.Notifications.Add(Notification.FromMessage(message.SchoolId, message.RecipientAccountId, message.Subject, message.Body, message.SourceKey));
                message.MarkSent(request.Now);
                continue;
            }

            var address = await _identityService.GetEmailAsync(message.RecipientAccountId);
            if (address is null)
            {
                message.DeadLetter(NoAddressError, request.Now);
                continue;
            }

            try
            {
                await _emailSender.SendAsync(address, message.Subject, message.Body, cancellationToken);
                message.MarkSent(request.Now);
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                // Only the type of the error is kept: a server message can carry the address or the body.
                message.RecordFailure(exception.GetType().Name, request.Now);
                _logger.LogWarning("Outbox message {MessageId} failed on attempt {Attempt}", message.PublicId, message.Attempts);
            }
        }

        await _context.SaveChangesAsync(cancellationToken);

        return due.Count;
    }
}
