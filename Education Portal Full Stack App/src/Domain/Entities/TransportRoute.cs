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
}
