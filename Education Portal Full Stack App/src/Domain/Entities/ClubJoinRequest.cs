using EducationPortal.Domain.Common;

namespace EducationPortal.Domain.Entities;

/// <summary>
/// A student's request to join a club (table <c>academics.ClubJoinRequests</c>). Pending while <see cref="DecidedAt"/> is empty;
/// once decided it stays as history, approved or rejected. A student has at most one pending request per club.
/// </summary>
public class ClubJoinRequest : BaseAuditableEntity, ITenantOwned
{
    private ClubJoinRequest()
    {
        // For EF Core.
    }

    private ClubJoinRequest(int schoolId, int clubId, int studentUserDetailsId, DateTimeOffset requestedAt)
    {
        SchoolId = schoolId;
        ClubId = clubId;
        StudentUserDetailsId = studentUserDetailsId;
        RequestedAt = requestedAt;
    }

    public static ClubJoinRequest Create(int schoolId, int clubId, int studentUserDetailsId, DateTimeOffset requestedAt)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(schoolId);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(clubId);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(studentUserDetailsId);

        return new ClubJoinRequest(schoolId, clubId, studentUserDetailsId, requestedAt);
    }

    public int SchoolId { get; private set; }

    public int ClubId { get; private set; }

    public int StudentUserDetailsId { get; private set; }

    public DateTimeOffset RequestedAt { get; private set; }

    /// <summary>When the request was decided; empty while it is pending.</summary>
    public DateTimeOffset? DecidedAt { get; private set; }

    /// <summary>True when the request was approved, false when rejected. Meaningful only once decided.</summary>
    public bool IsApproved { get; private set; }

    public bool IsPending => DecidedAt is null;

    public void Approve(DateTimeOffset decidedAt) => Decide(decidedAt, approved: true);

    public void Reject(DateTimeOffset decidedAt) => Decide(decidedAt, approved: false);

    private void Decide(DateTimeOffset decidedAt, bool approved)
    {
        if (!IsPending)
        {
            throw new InvalidOperationException("The join request has already been decided.");
        }

        DecidedAt = decidedAt;
        IsApproved = approved;
    }
}
