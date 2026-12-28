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

    /// <summary>Only the people of this campus (EDP-48). The sender must have access to it.</summary>
    public Guid? CampusId { get; init; }

    public ClassLevel? Grade { get; init; }

    public Guid? SectionId { get; init; }

    public Guid? RoleId { get; init; }
}

public class SendBroadcastCommandValidator : AbstractValidator<SendBroadcastCommand>
{
    public SendBroadcastCommandValidator()
    {
        RuleFor(c => c.Title).NotEmpty().MaximumLength(OutboxMessage.SubjectMaxLength);
        RuleFor(c => c.Body).MaximumLength(OutboxMessage.BodyMaxLength - BroadcastMessage.FooterReserve);
        RuleFor(c => c.Audience).IsInEnum();
        RuleFor(c => c.Grade).IsInEnum().When(c => c.Grade is not null);
    }
}

public class SendBroadcastCommandHandler
{
    private readonly IApplicationDbContext _context;
    private readonly ICurrentTenant _tenant;
    private readonly AudienceRecipients _recipients;
    private readonly IIdentityService _identityService;
    private readonly ICampusAccess _campusAccess;
    private readonly TimeProvider _timeProvider;

    public SendBroadcastCommandHandler(
        IApplicationDbContext context,
        ICurrentTenant tenant,
        AudienceRecipients recipients,
        IIdentityService identityService,
        ICampusAccess campusAccess,
        TimeProvider timeProvider)
    {
        _context = context;
        _tenant = tenant;
        _recipients = recipients;
        _identityService = identityService;
        _campusAccess = campusAccess;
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

        var language = await SchoolLanguageAsync(schoolId, cancellationToken);
        var body = BroadcastMessage.RenderBody(language, request.Body);

        var narrowing = await AudienceNarrowingResolver.ResolveAsync(_context, _campusAccess, request.CampusId, request.Grade, request.SectionId, request.RoleId, cancellationToken);
        var accounts = await _recipients.AccountIdsAsync(schoolId, request.Audience, narrowing, cancellationToken);
        foreach (var account in accounts)
        {
            _context.OutboxMessages.Add(OutboxMessage.Queue(schoolId, account, OutboxChannel.InApp, request.Title, body, sourceKey, now, request.Audience));

            if (await _identityService.GetEmailAsync(account) is not null)
            {
                _context.OutboxMessages.Add(OutboxMessage.Queue(schoolId, account, OutboxChannel.Email, request.Title, body, sourceKey, now, request.Audience));
            }
        }

        await _context.SaveChangesAsync(cancellationToken);

        return accounts.Count;
    }

    /// <summary>The default language of the school's country, or null when the school has none.</summary>
    private async Task<string?> SchoolLanguageAsync(int schoolId, CancellationToken cancellationToken)
    {
        var countryId = await _context.Schools.AsNoTracking()
            .Where(s => s.Id == schoolId)
            .Select(s => s.CountryId)
            .FirstOrDefaultAsync(cancellationToken);

        if (countryId is null)
        {
            return null;
        }

        return await _context.Countries.AsNoTracking()
            .Where(c => c.Id == countryId)
            .Select(c => c.DefaultLanguage)
            .FirstOrDefaultAsync(cancellationToken);
    }
}
