using EducationPortal.Domain.Common;

namespace EducationPortal.Domain.Entities;

/// <summary>
/// An ordered pickup stop of a transport route (EDP-71, table <c>transport.RouteStops</c>). Sequence numbers are unique per route.
/// </summary>
public class RouteStop : BaseAuditableEntity, ITenantOwned
{
    public const int NameMaxLength = 200;
    public const int MaxSequence = 100;
    public const decimal MaxMonthlyFee = 100_000m;

    private RouteStop()
    {
        // For EF Core.
    }

    private RouteStop(int schoolId, int campusId, int routeId, string name, TimeOnly pickupTime, int sequence, decimal monthlyFee, TimeOnly? dropOffTime)
    {
        SchoolId = schoolId;
        CampusId = campusId;
        RouteId = routeId;
        Name = name;
        PickupTime = pickupTime;
        Sequence = sequence;
        MonthlyFee = monthlyFee;
        DropOffTime = dropOffTime;
    }

    public static RouteStop Create(int schoolId, int campusId, int routeId, string name, TimeOnly pickupTime, int sequence, decimal monthlyFee = 0m, TimeOnly? dropOffTime = null)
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
        ArgumentOutOfRangeException.ThrowIfNegative(monthlyFee, nameof(monthlyFee));
        ArgumentOutOfRangeException.ThrowIfGreaterThan(monthlyFee, MaxMonthlyFee, nameof(monthlyFee));

        return new RouteStop(schoolId, campusId, routeId, trimmedName, pickupTime, sequence, monthlyFee, dropOffTime);
    }

    public int SchoolId { get; private set; }

    public int CampusId { get; private set; }

    public int RouteId { get; private set; }

    public string Name { get; private set; } = string.Empty;

    public TimeOnly PickupTime { get; private set; }

    /// <summary>When the bus returns students to this stop; null when the school has not set it.</summary>
    public TimeOnly? DropOffTime { get; private set; }

    public int Sequence { get; private set; }

    /// <summary>The fee for a seat at this stop, per month, in the campus's currency. Zero means no transport charge.</summary>
    public decimal MonthlyFee { get; private set; }
}
