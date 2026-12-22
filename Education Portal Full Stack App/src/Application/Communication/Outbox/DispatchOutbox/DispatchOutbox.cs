using EducationPortal.Application.Common.Exceptions;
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

/// <summary>
/// Routes each due message to its channel. Email and the inbox are sent as before. A WhatsApp message fails over to SMS when
/// WhatsApp throttles (HTTP 429), or when its last attempt fails. An SMS that cannot be sent falls back to the inbox, so the
/// recipient still sees the message (T-011.2). Every fallback is recorded in <see cref="OutboxMessage.DeliveredVia"/>.
/// </summary>
public class DispatchOutboxCommandHandler
{
    /// <summary>How many due messages one run takes. A run that finds more leaves the rest for the next run.</summary>
    public const int BatchSize = 50;

    /// <summary>The error recorded when the account has no email address. It is not retried.</summary>
    public const string NoAddressError = "NoEmailAddress";

    /// <summary>The error recorded when the person has no phone number. It is not retried.</summary>
    public const string NoPhoneError = "NoPhoneNumber";

    private readonly IApplicationDbContext _context;
    private readonly IIdentityService _identityService;
    private readonly IEmailSender _emailSender;
    private readonly IWhatsAppSender _whatsAppSender;
    private readonly ISmsSender _smsSender;
    private readonly ILogger<DispatchOutboxCommandHandler> _logger;

    public DispatchOutboxCommandHandler(
        IApplicationDbContext context,
        IIdentityService identityService,
        IEmailSender emailSender,
        IWhatsAppSender whatsAppSender,
        ISmsSender smsSender,
        ILogger<DispatchOutboxCommandHandler> logger)
    {
        _context = context;
        _identityService = identityService;
        _emailSender = emailSender;
        _whatsAppSender = whatsAppSender;
        _smsSender = smsSender;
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
            switch (message.Channel)
            {
                case OutboxChannel.InApp:
                    DeliverInApp(message, request.Now);
                    break;
                case OutboxChannel.Email:
                    await DispatchEmailAsync(message, request.Now, cancellationToken);
                    break;
                case OutboxChannel.WhatsApp:
                    await DispatchWhatsAppAsync(message, request.Now, cancellationToken);
                    break;
                case OutboxChannel.Sms:
                    await DispatchSmsAsync(message, request.Now, cancellationToken);
                    break;
            }
        }

        await _context.SaveChangesAsync(cancellationToken);

        return due.Count;
    }

    private void DeliverInApp(OutboxMessage message, DateTimeOffset now)
    {
        _context.Notifications.Add(Notification.FromMessage(message.SchoolId, message.RecipientAccountId, message.Subject, message.Body, message.SourceKey));
        message.MarkSent(now);
    }

    private async Task DispatchEmailAsync(OutboxMessage message, DateTimeOffset now, CancellationToken cancellationToken)
    {
        var address = await _identityService.GetEmailAsync(message.RecipientAccountId);
        if (address is null)
        {
            message.DeadLetter(NoAddressError, now);
            return;
        }

        try
        {
            await _emailSender.SendAsync(address, message.Subject, message.Body, cancellationToken);
            message.MarkSent(now);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            // Only the type of the error is kept: a server message can carry the address or the body.
            message.RecordFailure(exception.GetType().Name, now);
            _logger.LogWarning("Outbox message {MessageId} failed on attempt {Attempt}", message.PublicId, message.Attempts);
        }
    }

    /// <summary>
    /// WhatsApp first. A throttled send, or a failure on the last allowed attempt, goes to SMS in this same run. Any other
    /// failure is kept for a retry with backoff.
    /// </summary>
    private async Task DispatchWhatsAppAsync(OutboxMessage message, DateTimeOffset now, CancellationToken cancellationToken)
    {
        var phone = await PhoneOfAsync(message.RecipientAccountId, cancellationToken);
        if (phone is null)
        {
            message.DeadLetter(NoPhoneError, now);
            return;
        }

        try
        {
            await _whatsAppSender.SendAsync(phone, message.Subject, message.Body, cancellationToken);
            message.MarkSent(now);
            return;
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            var throttled = exception is ChannelThrottledException;
            var lastAttempt = message.Attempts + 1 >= OutboxMessage.MaxAttempts;
            if (!throttled && !lastAttempt)
            {
                message.RecordFailure(exception.GetType().Name, now);
                _logger.LogWarning("Outbox message {MessageId} failed on WhatsApp attempt {Attempt}", message.PublicId, message.Attempts);
                return;
            }

            _logger.LogWarning("Outbox message {MessageId} fails over to SMS after WhatsApp error {Error}", message.PublicId, exception.GetType().Name);
        }

        await SendSmsOrInboxAsync(message, now, phone, cancellationToken);
    }

    private async Task DispatchSmsAsync(OutboxMessage message, DateTimeOffset now, CancellationToken cancellationToken)
    {
        var phone = await PhoneOfAsync(message.RecipientAccountId, cancellationToken);
        if (phone is null)
        {
            message.DeadLetter(NoPhoneError, now);
            return;
        }

        await SendSmsOrInboxAsync(message, now, phone, cancellationToken);
    }

    /// <summary>
    /// Sends by SMS. A send that fails, or an SMS provider that is not configured, falls back to the recipient's inbox, and the
    /// message is recorded as delivered there.
    /// </summary>
    private async Task SendSmsOrInboxAsync(OutboxMessage message, DateTimeOffset now, string phone, CancellationToken cancellationToken)
    {
        try
        {
            await _smsSender.SendAsync(phone, message.Subject, message.Body, cancellationToken);
            message.MarkSent(now, OutboxChannel.Sms);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            _logger.LogWarning("Outbox message {MessageId} fails over to the inbox after SMS error {Error}", message.PublicId, exception.GetType().Name);
            _context.Notifications.Add(Notification.FromMessage(message.SchoolId, message.RecipientAccountId, message.Subject, message.Body, message.SourceKey));
            message.MarkSent(now, OutboxChannel.InApp);
        }
    }

    /// <summary>The phone number of the person linked to the account, in E.164, or null when there is none.</summary>
    private async Task<string?> PhoneOfAsync(string accountId, CancellationToken cancellationToken)
    {
        var personId = await _identityService.FindPersonIdOfAccountAsync(accountId);
        if (personId is null)
        {
            return null;
        }

        return await _context.UserDetails
            .Where(u => u.Id == personId.Value)
            .Select(u => u.PhoneE164)
            .SingleOrDefaultAsync(cancellationToken);
    }
}
