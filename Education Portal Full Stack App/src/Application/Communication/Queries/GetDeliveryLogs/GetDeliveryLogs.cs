using EducationPortal.Application.AcademicCalendar.Common;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Security;
using EducationPortal.Domain.Constants;
using EducationPortal.Domain.Enums;
using FluentValidation;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.Communication.Queries.GetDeliveryLogs;

/// <summary>
/// The school's newest outbox messages, optionally for one status, one channel, one campus and a date range (EDP-48). The range
/// is by the day a message was queued, UTC, both ends included. A campus filter must be a campus the user may see. Without it,
/// the log shows the school-wide messages and the messages of the campuses the user may see, never another campus's.
/// Needs the Parent communication module and the View right.
/// </summary>
[Authorize(Module = ModuleCode.ParentCommunication, Right = AccessRight.View)]
public record GetDeliveryLogsQuery
{
    public OutboxStatus? Status { get; init; }

    public OutboxChannel? Channel { get; init; }

    /// <summary>The first day of the range (inclusive), or null for no lower bound.</summary>
    public DateOnly? From { get; init; }

    /// <summary>The last day of the range (inclusive), or null for no upper bound.</summary>
    public DateOnly? To { get; init; }

    /// <summary>Only the messages of this campus (school-wide messages are not included), or every campus when left out.</summary>
    public Guid? CampusId { get; init; }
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
    string? LastError,
    /// <summary>The campus the message is about (its public id), or null for a school-wide message.</summary>
    Guid? CampusId,
    /// <summary>The campus's name, or null for a school-wide message (also null when the campus was since removed).</summary>
    string? CampusName,
    /// <summary>When the next attempt is due, for a queued or retrying message; the time it was queued otherwise.</summary>
    DateTimeOffset NextAttemptAt,
    /// <summary>When the message became a dead letter; null for any other status.</summary>
    DateTimeOffset? DeadLetteredAt);

public class GetDeliveryLogsQueryValidator : AbstractValidator<GetDeliveryLogsQuery>
{
    /// <summary>The last day the range may end on, so that the day after it is still a valid date.</summary>
    public static readonly DateOnly LatestDate = new(9999, 12, 30);

    public GetDeliveryLogsQueryValidator()
    {
        RuleFor(q => q.Status).IsInEnum().When(q => q.Status is not null);
        RuleFor(q => q.Channel).IsInEnum().When(q => q.Channel is not null);
        RuleFor(q => q.To)
            .GreaterThanOrEqualTo(q => q.From!.Value)
            .When(q => q.From is not null && q.To is not null);
        RuleFor(q => q.To)
            .LessThanOrEqualTo(LatestDate)
            .When(q => q.To is not null);
    }
}

public class GetDeliveryLogsQueryHandler
{
    /// <summary>How many of the newest messages one request returns.</summary>
    public const int PageSize = 100;

    private readonly ICampusAccess _campusAccess;
    private readonly IApplicationDbContext _context;
    private readonly ICurrentTenant _tenant;

    public GetDeliveryLogsQueryHandler(IApplicationDbContext context, ICurrentTenant tenant, ICampusAccess campusAccess)
    {
        _campusAccess = campusAccess;
        _context = context;
        _tenant = tenant;
    }

    /// <summary>Recipients are not returned: a delivery log shows what was sent and how it went, never who received it by address.</summary>
    public async Task<IReadOnlyList<DeliveryLogDto>> Handle(GetDeliveryLogsQuery request, CancellationToken cancellationToken)
    {
        var schoolId = _tenant.SchoolId;
        var campusId = await CalendarRules.ResolveOptionalCampusAsync(_context, schoolId, request.CampusId, cancellationToken);
        if (campusId is { } campusToCheck)
        {
            await _campusAccess.EnsureCampusAsync(campusToCheck, ModuleCode.ParentCommunication, AccessRight.View, cancellationToken);
        }

        var allowed = await _campusAccess.GetAllowedCampusIdsAsync(ModuleCode.ParentCommunication, AccessRight.View, cancellationToken);

        var messages = _context.OutboxMessages.AsNoTracking().AsQueryable();
        if (campusId is { } campus)
        {
            messages = messages.Where(m => m.CampusId == campus);
        }
        else if (allowed is not null)
        {
            // School-wide messages (no campus) stay visible; a campus message shows only for a campus the user may see.
            messages = messages.Where(m => m.CampusId == null || allowed.Contains(m.CampusId.Value));
        }

        if (request.Status is { } status)
        {
            messages = messages.Where(m => m.Status == status);
        }

        if (request.Channel is { } channel)
        {
            messages = messages.Where(m => m.Channel == channel);
        }

        if (request.From is { } from)
        {
            var start = from.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
            messages = messages.Where(m => m.Created >= start);
        }

        if (request.To is { } to)
        {
            var endExclusive = to.AddDays(1).ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
            messages = messages.Where(m => m.Created < endExclusive);
        }

        // The campus of a message is read by a correlated subquery, so each row needs no second round trip.
        var campuses = _context.Campuses.AsNoTracking();
        return await messages
            .OrderByDescending(m => m.Created)
            .Take(PageSize)
            .Select(m => new DeliveryLogDto(
                m.PublicId,
                m.Subject,
                m.Channel,
                m.DeliveredVia,
                m.Status,
                m.Attempts,
                m.Created,
                m.SentAt,
                m.LastError,
                campuses.Where(c => c.Id == m.CampusId).Select(c => (Guid?)c.PublicId).FirstOrDefault(),
                campuses.Where(c => c.Id == m.CampusId).Select(c => c.Name).FirstOrDefault(),
                m.NextAttemptAt,
                m.DeadLetteredAt))
            .ToListAsync(cancellationToken);
    }
}
