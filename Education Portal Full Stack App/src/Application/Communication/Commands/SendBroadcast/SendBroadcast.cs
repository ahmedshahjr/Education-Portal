using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Security;
using EducationPortal.Application.Communication.Common;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.Communication.Commands.SendBroadcast;

/// <summary>
/// Sends a message to every account an audience reaches, by email (T-011.1). It is queued in the outbox in the same save, and
/// the dispatcher sends it. Needs the Parent communication module and the Create right. Accounts without an email address
/// are not queued.
/// </summary>
[Authorize(Module = ModuleCode.ParentCommunication, Right = AccessRight.Create)]
public record SendBroadcastCommand
{
    public string Title { get; init; } = string.Empty;

    public string? Body { get; init; }

    public EventAudience Audience { get; init; }
}

public class SendBroadcastCommandValidator : AbstractValidator<SendBroadcastCommand>
{
    public SendBroadcastCommandValidator()
    {
        RuleFor(c => c.Title).NotEmpty().MaximumLength(OutboxMessage.SubjectMaxLength);
        RuleFor(c => c.Body).MaximumLength(OutboxMessage.BodyMaxLength);
        RuleFor(c => c.Audience).IsInEnum();
    }
}

public class SendBroadcastCommandHandler
{
    private readonly IApplicationDbContext _context;
    private readonly ICurrentTenant _tenant;
    private readonly AudienceRecipients _recipients;
    private readonly IIdentityService _identityService;
    private readonly TimeProvider _timeProvider;

    public SendBroadcastCommandHandler(
        IApplicationDbContext context,
        ICurrentTenant tenant,
        AudienceRecipients recipients,
        IIdentityService identityService,
        TimeProvider timeProvider)
    {
        _context = context;
        _tenant = tenant;
        _recipients = recipients;
        _identityService = identityService;
        _timeProvider = timeProvider;
    }

    /// <summary>
    /// Queues the broadcast for every account the audience reaches: an inbox notification for each, and an email for each that
    /// has an address. Returns how many accounts were reached.
    /// </summary>
    public async Task<int> Handle(SendBroadcastCommand request, CancellationToken cancellationToken)
    {
        var schoolId = _tenant.SchoolId;
        var now = _timeProvider.GetUtcNow();
        var sourceKey = $"broadcast:{Guid.CreateVersion7():N}";

        var accounts = await _recipients.AccountIdsAsync(schoolId, request.Audience, cancellationToken);
        foreach (var account in accounts)
        {
            _context.OutboxMessages.Add(OutboxMessage.Queue(schoolId, account, OutboxChannel.InApp, request.Title, request.Body, sourceKey, now));

            if (await _identityService.GetEmailAsync(account) is not null)
            {
                _context.OutboxMessages.Add(OutboxMessage.Queue(schoolId, account, OutboxChannel.Email, request.Title, request.Body, sourceKey, now));
            }
        }

        await _context.SaveChangesAsync(cancellationToken);

        return accounts.Count;
    }
}
