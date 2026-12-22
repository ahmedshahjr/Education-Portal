using EducationPortal.Domain.Common;

namespace EducationPortal.Domain.Entities;

/// <summary>
/// A student on a club's roster (table <c>ClubMemberships</c>). A student is on a club once; the club's seat capacity
/// is checked when the row is added (EDP-62). Campus data: it has the school and the campus (SEC-AUTHZ-03).
/// </summary>
public class ClubMembership : BaseAuditableEntity, ITenantOwned
{
    private ClubMembership()
    {
        // For EF Core.
    }

    public static ClubMembership Create(int schoolId, int campusId, int clubId, int studentProfileId)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(schoolId);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(campusId);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(clubId);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(studentProfileId);

        return new ClubMembership { SchoolId = schoolId, CampusId = campusId, ClubId = clubId, StudentProfileId = studentProfileId };
    }

    public int SchoolId { get; private set; }

    public int CampusId { get; private set; }

    public int ClubId { get; private set; }

    public int StudentProfileId { get; private set; }
}
