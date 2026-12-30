using EducationPortal.Domain.Common;

namespace EducationPortal.Domain.Entities;

/// <summary>
/// A transport route of a campus (EDP-71, table <c>transport.TransportRoutes</c>). Names are unique per campus.
/// Stops and vehicle assignment come in later steps of EDP-71.
/// </summary>
public class TransportRoute : BaseAuditableEntity, ITenantOwned
{
    public const int NameMaxLength = 200;

    private TransportRoute()
    {
        // For EF Core.
    }

    private TransportRoute(int schoolId, int campusId, string name)
    {
        SchoolId = schoolId;
        CampusId = campusId;
        Name = name;
    }

    public static TransportRoute Create(int schoolId, int campusId, string name)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(schoolId);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(campusId);

        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException("A route needs a name.", nameof(name));
        }

        var trimmedName = name.Trim();
        ArgumentOutOfRangeException.ThrowIfGreaterThan(trimmedName.Length, NameMaxLength, nameof(name));

        return new TransportRoute(schoolId, campusId, trimmedName);
    }

    public int SchoolId { get; private set; }

    public int CampusId { get; private set; }

    public string Name { get; private set; } = string.Empty;

    /// <summary>The vehicle that runs the route. Its seat count caps the route's allocations; <c>null</c> until one is assigned.</summary>
    public int? VehicleId { get; private set; }

    /// <summary>The accounts that changed the route since it was last approved; none of them may approve it (EDP-90).</summary>
    public List<string> PendingChangedBy { get; private set; } = [];

    /// <summary>When the oldest unapproved change was made, or <c>null</c> while nothing waits for approval.</summary>
    public DateTimeOffset? PendingSince { get; private set; }

    /// <summary>Counts the changes, so an approver approves exactly what they saw.</summary>
    public int ChangeNumber { get; private set; }

    public string? ApprovedBy { get; private set; }

    public DateTimeOffset? ApprovedAt { get; private set; }

    /// <summary>
    /// Notes that the route, its stops, its fees or its vehicle changed (EDP-90). The change applies at once; the route then
    /// waits for a second person's approval.
    /// </summary>
    public void RecordChange(string changedBy, DateTimeOffset at)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(changedBy);

        if (!PendingChangedBy.Contains(changedBy))
        {
            PendingChangedBy = [.. PendingChangedBy, changedBy];
        }

        PendingSince ??= at;
        ChangeNumber++;
    }

    /// <summary>Approves every waiting change. Nobody approves a change they made themselves (segregation of duties).</summary>
    public void ApproveChanges(string approvedBy, DateTimeOffset at)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(approvedBy);

        if (PendingSince is null)
        {
            throw new InvalidOperationException("Nothing waits for approval.");
        }

        if (PendingChangedBy.Contains(approvedBy))
        {
            throw new InvalidOperationException("Nobody may approve their own change.");
        }

        PendingChangedBy = [];
        PendingSince = null;
        ApprovedBy = approvedBy;
        ApprovedAt = at;
    }

    /// <summary>Changes the route's name, with the same rules as a new route. The caller checks that the name is free on the campus.</summary>
    public void Rename(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException("A route needs a name.", nameof(name));
        }

        var trimmedName = name.Trim();
        ArgumentOutOfRangeException.ThrowIfGreaterThan(trimmedName.Length, NameMaxLength, nameof(name));
        Name = trimmedName;
    }

    public void AssignVehicle(int vehicleId)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(vehicleId);
        VehicleId = vehicleId;
    }
}
