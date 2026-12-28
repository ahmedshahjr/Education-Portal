using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Security;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.Communication.Queries.GetBroadcasts;

/// <summary>
/// The school's newest broadcasts (EDP-48). A broadcast is the set of outbox messages that share a source key
/// (<c>broadcast:&lt;guid&gt;</c>), so the list is read from the outbox and needs no table of its own. Only this school's rows are
/// read (the tenant filter). Needs the Parent communication module and the View right.
/// </summary>
[Authorize(Module = ModuleCode.ParentCommunication, Right = AccessRight.View)]
public record GetBroadcastsQuery;

/// <summary>One broadcast. <paramref name="Recipients"/> is the number of accounts it reached; <paramref name="Delivery"/> counts its messages.</summary>
public record BroadcastDto(
    Guid Id,
    string Title,
    /// <summary>The audience the broadcast was sent to; null for broadcasts sent before it was stored.</summary>
    EventAudience? TargetAudience,
    IReadOnlyList<OutboxChannel> Channels,
    int Recipients,
    string? SentBy,
    DateTimeOffset SentAt,
    BroadcastDeliveryDto Delivery);

/// <summary>How the messages of one broadcast went: sent, still waiting (queued or retrying) and failed (dead letter).</summary>
public record BroadcastDeliveryDto(int Sent, int Pending, int Failed);

public class GetBroadcastsQueryHandler
{
    /// <summary>How many of the newest broadcasts one request returns.</summary>
    public const int PageSize = 50;

    private const string Prefix = "broadcast:";

    private readonly IApplicationDbContext _context;
    private readonly IIdentityService _identityService;

    public GetBroadcastsQueryHandler(IApplicationDbContext context, IIdentityService identityService)
    {
        _context = context;
        _identityService = identityService;
    }

    public async Task<IReadOnlyList<BroadcastDto>> Handle(GetBroadcastsQuery request, CancellationToken cancellationToken)
    {
        var groups = await _context.OutboxMessages.AsNoTracking()
            .Where(m => m.SourceKey.StartsWith(Prefix))
            .GroupBy(m => m.SourceKey)
            .Select(g => new
            {
                SourceKey = g.Key,
                Title = g.Max(m => m.Subject),
                Audience = g.Max(m => (int?)m.Audience),
                SentBy = g.Max(m => m.CreatedBy),
                SentAt = g.Min(m => m.Created),
                Recipients = g.Count(m => m.Channel == OutboxChannel.InApp),
                Sent = g.Count(m => m.Status == OutboxStatus.Sent),
                Pending = g.Count(m => m.Status == OutboxStatus.Queued || m.Status == OutboxStatus.Retrying),
                Failed = g.Count(m => m.Status == OutboxStatus.DeadLetter),
            })
            .OrderByDescending(g => g.SentAt)
            .Take(PageSize)
            .ToListAsync(cancellationToken);

        if (groups.Count == 0)
        {
            return [];
        }

        // The channels each broadcast used: one row per (broadcast, channel), so the page stays small.
        var keys = groups.Select(g => g.SourceKey).ToList();
        var used = await _context.OutboxMessages.AsNoTracking()
            .Where(m => keys.Contains(m.SourceKey))
            .Select(m => new { m.SourceKey, m.Channel })
            .Distinct()
            .ToListAsync(cancellationToken);

        var senders = new Dictionary<string, string?>(StringComparer.Ordinal);
        var broadcasts = new List<BroadcastDto>(groups.Count);
        foreach (var group in groups)
        {
            if (group.SentBy is not null && !senders.ContainsKey(group.SentBy))
            {
                senders[group.SentBy] = await _identityService.GetUserNameAsync(group.SentBy);
            }

            var channels = used
                .Where(u => u.SourceKey == group.SourceKey)
                .Select(u => u.Channel)
                .OrderBy(c => c)
                .ToList();

            broadcasts.Add(new BroadcastDto(
                Guid.ParseExact(group.SourceKey[Prefix.Length..], "N"),
                group.Title ?? string.Empty,
                group.Audience is { } audience ? (EventAudience)audience : null,
                channels,
                group.Recipients,
                group.SentBy is null ? null : senders[group.SentBy],
                group.SentAt,
                new BroadcastDeliveryDto(group.Sent, group.Pending, group.Failed)));
        }

        return broadcasts;
    }

}
