using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Security;
using EducationPortal.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.Communication.Queries.GetDeliveryLogs;

/// <summary>The school's newest outbox messages, optionally for one status. Needs the Parent communication module and the View right.</summary>
[Authorize(Module = ModuleCode.ParentCommunication, Right = AccessRight.View)]
public record GetDeliveryLogsQuery
{
    public OutboxStatus? Status { get; init; }
}

public record DeliveryLogDto(
    Guid Id,
    string Subject,
    OutboxChannel Channel,
    /// <summary>The channel that carried a sent message when it differs from <see cref="Channel"/> (a failover); null until sent.</summary>
    OutboxChannel? DeliveredVia,
    OutboxStatus Status,
    int Attempts,
    DateTimeOffset Created,
    DateTimeOffset? SentAt,
    string? LastError);

public class GetDeliveryLogsQueryHandler
{
    /// <summary>How many of the newest messages one request returns.</summary>
    public const int PageSize = 100;

    private readonly IApplicationDbContext _context;

    public GetDeliveryLogsQueryHandler(IApplicationDbContext context)
    {
        _context = context;
    }

    /// <summary>Recipients are not returned: a delivery log shows what was sent and how it went, never who received it by address.</summary>
    public async Task<IReadOnlyList<DeliveryLogDto>> Handle(GetDeliveryLogsQuery request, CancellationToken cancellationToken)
    {
        var messages = _context.OutboxMessages.AsNoTracking().AsQueryable();
        if (request.Status is { } status)
        {
            messages = messages.Where(m => m.Status == status);
        }

        return await messages
            .OrderByDescending(m => m.Created)
            .Take(PageSize)
            .Select(m => new DeliveryLogDto(m.PublicId, m.Subject, m.Channel, m.DeliveredVia, m.Status, m.Attempts, m.Created, m.SentAt, m.LastError))
            .ToListAsync(cancellationToken);
    }
}
