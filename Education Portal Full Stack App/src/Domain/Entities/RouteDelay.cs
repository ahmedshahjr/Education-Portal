using EducationPortal.Domain.Common;

namespace EducationPortal.Domain.Entities;

/// <summary>
/// A delay reported on a route (EDP-71, table <c>transport.RouteDelays</c>). Reporting one queues a notice to the guardians of
/// the students with an open seat on the route. The delay is kept as a record of what was told to parents.
/// </summary>
public class RouteDelay : BaseAuditableEntity, ITenantOwned
{
    public const int MinDelayMinutes = 1;
    public const int MaxDelayMinutes = 240;
    public const int ReasonMaxLength = 200;

    private RouteDelay()
    {
        // For EF Core.
        Reason = string.Empty;
    }

    private RouteDelay(int schoolId, int campusId, int routeId, int delayMinutes, string? reason, DateTimeOffset reportedAt)
    {
        SchoolId = schoolId;
        CampusId = campusId;
        RouteId = routeId;
        DelayMinutes = delayMinutes;
        Reason = reason?.Trim() ?? string.Empty;
        ReportedAt = reportedAt;
    }

    /// <summary>Creates a delay. The minutes are 1 to 240 and the reason is at most 200 characters.</summary>
    public static RouteDelay Create(int schoolId, int campusId, int routeId, int delayMinutes, string? reason, DateTimeOffset reportedAt)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(schoolId);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(campusId);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(routeId);
        ArgumentOutOfRangeException.ThrowIfLessThan(delayMinutes, MinDelayMinutes);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(delayMinutes, MaxDelayMinutes);
        if (reason is not null && reason.Trim().Length > ReasonMaxLength)
        {
            throw new ArgumentException($"A delay reason is at most {ReasonMaxLength} characters.", nameof(reason));
        }

        return new RouteDelay(schoolId, campusId, routeId, delayMinutes, reason, reportedAt);
    }

    public int SchoolId { get; private set; }

    public int CampusId { get; private set; }

    public int RouteId { get; private set; }

    public int DelayMinutes { get; private set; }

    public string Reason { get; private set; }

    public DateTimeOffset ReportedAt { get; private set; }
}
