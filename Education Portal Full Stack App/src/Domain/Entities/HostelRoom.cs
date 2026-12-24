using EducationPortal.Domain.Common;

namespace EducationPortal.Domain.Entities;

/// <summary>
/// A room of a hostel building (Hostel module, table <c>hostel.HostelRooms</c>). Room numbers are unique per building and the
/// bed capacity is at least one. The campus is the building's campus, copied when the room is created.
/// </summary>
public class HostelRoom : BaseAuditableEntity, ITenantOwned
{
    public const int RoomNumberMaxLength = 20;

    private HostelRoom()
    {
        // For EF Core.
    }

    private HostelRoom(int schoolId, int campusId, int buildingId, string roomNumber, int bedCapacity)
    {
        SchoolId = schoolId;
        CampusId = campusId;
        BuildingId = buildingId;
        RoomNumber = roomNumber;
        BedCapacity = bedCapacity;
    }

    public static HostelRoom Create(int schoolId, int campusId, int buildingId, string roomNumber, int bedCapacity)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(schoolId);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(campusId);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(buildingId);

        if (string.IsNullOrWhiteSpace(roomNumber))
        {
            throw new ArgumentException("A hostel room needs a room number.", nameof(roomNumber));
        }

        var trimmedNumber = roomNumber.Trim().ToUpperInvariant();
        ArgumentOutOfRangeException.ThrowIfGreaterThan(trimmedNumber.Length, RoomNumberMaxLength, nameof(roomNumber));
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(bedCapacity, nameof(bedCapacity));

        return new HostelRoom(schoolId, campusId, buildingId, trimmedNumber, bedCapacity);
    }

    /// <summary>Changes the room number and bed capacity. The number stays unique per building (checked by the caller).</summary>
    public void Update(string roomNumber, int bedCapacity)
    {
        if (string.IsNullOrWhiteSpace(roomNumber))
        {
            throw new ArgumentException("A hostel room needs a room number.", nameof(roomNumber));
        }

        var trimmedNumber = roomNumber.Trim().ToUpperInvariant();
        ArgumentOutOfRangeException.ThrowIfGreaterThan(trimmedNumber.Length, RoomNumberMaxLength, nameof(roomNumber));
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(bedCapacity, nameof(bedCapacity));

        RoomNumber = trimmedNumber;
        BedCapacity = bedCapacity;
    }

    public int SchoolId { get; private set; }

    public int CampusId { get; private set; }

    public int BuildingId { get; private set; }

    public string RoomNumber { get; private set; } = string.Empty;

    public int BedCapacity { get; private set; }
}
