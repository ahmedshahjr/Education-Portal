using EducationPortal.Domain.Common;

namespace EducationPortal.Domain.Entities;

/// <summary>
/// A queued alert that a verified clearance expires within <see cref="StaffClearance.ExpiryWarningDays"/> days (EDP-53),
/// written by the daily job. It holds no text: whatever sends it renders the message in the school's language. One row per
/// clearance and expiry date, so a run that repeats the same day queues nothing twice. Owned by the school and recorded on
/// the clearance's campus, covered by the tenant query filter (SEC-AUTHZ-03).
/// </summary>
public class StaffClearanceAlert : BaseAuditableEntity, ITenantOwned
{
    private StaffClearanceAlert()
    {
        // For EF Core.
    }

    private StaffClearanceAlert(StaffClearance clearance, DateTimeOffset queuedAt)
    {
        ArgumentNullException.ThrowIfNull(clearance);
        if (clearance.ExpiryDate is not { } expiry)
        {
            throw new ArgumentException("Only a clearance with an expiry date can be alerted.", nameof(clearance));
        }

        SchoolId = clearance.SchoolId;
        CampusId = clearance.CampusId;
        StaffClearanceId = clearance.Id;
        ExpiryDate = expiry;
        QueuedAt = queuedAt;
    }

    /// <summary>Marks the alert delivered to the outbox. Marking it again keeps the first time.</summary>
    public void MarkSent(DateTimeOffset sentAt)
    {
        SentAt ??= sentAt.ToUniversalTime();
    }

    /// <summary>Queues the alert for the clearance's current expiry date.</summary>
    public static StaffClearanceAlert Queue(StaffClearance clearance, DateTimeOffset queuedAt) => new(clearance, queuedAt);

    public int SchoolId { get; private set; }

    public int CampusId { get; private set; }

    public int StaffClearanceId { get; private set; }

    /// <summary>The expiry date of the clearance the alert is about.</summary>
    public DateOnly ExpiryDate { get; private set; }

    public DateTimeOffset QueuedAt { get; private set; }

    /// <summary>When it was sent, or <c>null</c> while it waits in the queue.</summary>
    public DateTimeOffset? SentAt { get; private set; }
}
