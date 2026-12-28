using EducationPortal.Domain.Common;
using EducationPortal.Domain.Enums;

namespace EducationPortal.Domain.Entities;

/// <summary>
/// One licence or clearance of a staff member (EDP-53), for example a driving licence. Owned by the school and recorded on a
/// campus (<see cref="CampusId"/>), so campus access applies. A person holds at most one row per clearance type in the
/// school. Only the status and the expiry date are kept, never the certificate itself (privacy minimisation).
/// </summary>
public class StaffClearance : BaseAuditableEntity, ITenantOwned
{
    /// <summary>A verified clearance expiring within this many days is shown as expiring soon.</summary>
    public const int ExpiryWarningDays = 30;

    private StaffClearance()
    {
        // For EF Core.
    }

    private StaffClearance(int schoolId, int campusId, int userDetailsId, ClearanceType type)
    {
        SchoolId = schoolId;
        CampusId = campusId;
        UserDetailsId = userDetailsId;
        Type = type;
        Status = ClearanceStatus.Pending;
    }

    /// <summary>Records a clearance that is still pending.</summary>
    public static StaffClearance Record(int schoolId, int campusId, int userDetailsId, ClearanceType type)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(schoolId);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(campusId);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(userDetailsId);
        if (!Enum.IsDefined(type))
        {
            throw new ArgumentOutOfRangeException(nameof(type), type, "Unknown clearance type.");
        }

        return new StaffClearance(schoolId, campusId, userDetailsId, type);
    }

    public int SchoolId { get; private set; }

    public int CampusId { get; private set; }

    public int UserDetailsId { get; private set; }

    public ClearanceType Type { get; private set; }

    public ClearanceStatus Status { get; private set; }

    /// <summary>The last day the clearance is valid. Required for <see cref="ClearanceStatus.Verified"/>.</summary>
    public DateOnly? ExpiryDate { get; private set; }

    /// <summary>
    /// Sets the status. A verified clearance needs an expiry date after <paramref name="today"/>; a pending or failed one may
    /// carry an expiry date or none.
    /// </summary>
    public void SetStatus(ClearanceStatus status, DateOnly? expiryDate, DateOnly today)
    {
        if (!Enum.IsDefined(status))
        {
            throw new ArgumentOutOfRangeException(nameof(status), status, "Unknown clearance status.");
        }

        if (status == ClearanceStatus.Verified && (expiryDate is null || expiryDate <= today))
        {
            throw new ArgumentException("A verified clearance needs an expiry date after today.", nameof(expiryDate));
        }

        Status = status;
        ExpiryDate = expiryDate;
    }

    /// <summary>True when the clearance clears a gated duty on <paramref name="today"/>: verified and not yet expired.</summary>
    public bool IsClearedOn(DateOnly today) => Status == ClearanceStatus.Verified && ExpiryDate is { } expiry && expiry > today;

    /// <summary>What the clearance means on <paramref name="today"/>, for the list and its badge.</summary>
    public ClearanceStanding StandingOn(DateOnly today)
    {
        if (Status == ClearanceStatus.Pending)
        {
            return ClearanceStanding.Pending;
        }

        if (Status == ClearanceStatus.Failed)
        {
            return ClearanceStanding.Failed;
        }

        if (ExpiryDate is not { } expiry || expiry <= today)
        {
            return ClearanceStanding.Expired;
        }

        return expiry.DayNumber - today.DayNumber <= ExpiryWarningDays ? ClearanceStanding.ExpiringSoon : ClearanceStanding.Verified;
    }
}
