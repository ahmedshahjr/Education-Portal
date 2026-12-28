using EducationPortal.Domain.Common;

namespace EducationPortal.Domain.Entities;

/// <summary>
/// A student's membership of a club (EDP-64, table <c>academics.ClubMemberships</c>). One membership per student and club. The
/// club's campus decides who may see it.
/// </summary>
public class ClubMembership : BaseAuditableEntity, ITenantOwned
{
    private ClubMembership()
    {
        // For EF Core.
    }

    private ClubMembership(int schoolId, int clubId, int studentUserDetailsId)
    {
        SchoolId = schoolId;
        ClubId = clubId;
        StudentUserDetailsId = studentUserDetailsId;
    }

    public static ClubMembership Create(int schoolId, int clubId, int studentUserDetailsId)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(schoolId);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(clubId);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(studentUserDetailsId);

        return new ClubMembership(schoolId, clubId, studentUserDetailsId);
    }

    public int SchoolId { get; private set; }

    public int ClubId { get; private set; }

    public int StudentUserDetailsId { get; private set; }
}
