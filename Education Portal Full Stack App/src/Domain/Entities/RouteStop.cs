using EducationPortal.Domain.Common;

namespace EducationPortal.Domain.Entities;

/// <summary>
/// An ordered pickup stop of a transport route (EDP-71, table <c>transport.RouteStops</c>). Sequence numbers are unique per route.
/// </summary>
public class RouteStop : BaseAuditableEntity, ITenantOwned
{
    public const int NameMaxLength = 200;
    public const int MaxSequence = 100;

    private RouteStop()
    {
        // For EF Core.
    }

    private RouteStop(int schoolId, int campusId, int routeId, string name, TimeOnly pickupTime, int sequence)
    {
        SchoolId = schoolId;
        CampusId = campusId;
        RouteId = routeId;
        Name = name;
        PickupTime = pickupTime;
        Sequence = sequence;
    }

    public static RouteStop Create(int schoolId, int campusId, int routeId, string name, TimeOnly pickupTime, int sequence)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(schoolId);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(campusId);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(routeId);

        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException("A stop needs a name.", nameof(name));
        }

        var trimmedName = name.Trim();
        ArgumentOutOfRangeException.ThrowIfGreaterThan(trimmedName.Length, NameMaxLength, nameof(name));
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(sequence, nameof(sequence));
        ArgumentOutOfRangeException.ThrowIfGreaterThan(sequence, MaxSequence, nameof(sequence));

        return new RouteStop(schoolId, campusId, routeId, trimmedName, pickupTime, sequence);
    }

    public int SchoolId { get; private set; }

    public int CampusId { get; private set; }

    public int RouteId { get; private set; }

    public string Name { get; private set; } = string.Empty;

    public TimeOnly PickupTime { get; private set; }

    public int Sequence { get; private set; }
}
