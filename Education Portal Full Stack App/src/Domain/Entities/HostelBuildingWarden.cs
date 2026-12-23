using EducationPortal.Domain.Common;

namespace EducationPortal.Domain.Entities;

/// <summary>
/// A member of staff who wardens a hostel building (Hostel module, table <c>hostel.HostelBuildingWardens</c>, EDP-72). The
/// assignment is refused unless the person holds a verified police clearance (the background check, EDP-53). One warden
/// is recorded once per building.
/// </summary>
public class HostelBuildingWarden : BaseAuditableEntity, ITenantOwned
{
    private HostelBuildingWarden()
    {
        // For EF Core.
    }

    private HostelBuildingWarden(int schoolId, int campusId, int buildingId, int userDetailsId)
    {
        SchoolId = schoolId;
        CampusId = campusId;
        BuildingId = buildingId;
        UserDetailsId = userDetailsId;
    }

    public static HostelBuildingWarden Assign(int schoolId, int campusId, int buildingId, int userDetailsId)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(schoolId);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(campusId);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(buildingId);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(userDetailsId);

        return new HostelBuildingWarden(schoolId, campusId, buildingId, userDetailsId);
    }

    public int SchoolId { get; private set; }

    public int CampusId { get; private set; }

    public int BuildingId { get; private set; }

    public int UserDetailsId { get; private set; }
}
