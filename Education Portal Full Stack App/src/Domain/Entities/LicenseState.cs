using EducationPortal.Domain.Common;

namespace EducationPortal.Domain.Entities;

/// <summary>
/// The offline licensing state of one school (EDP-21): whether it runs in offline or hybrid mode, and the latest time the
/// server observed. One row per school, changed in place. Cloud schools have no row, or one with <see cref="OfflineDeployment"/>
/// false, and are never restricted by a lease.
/// </summary>
public class LicenseState : BaseAuditableEntity, ITenantOwned
{
    private LicenseState()
    {
        // For EF Core.
    }

    public static LicenseState Create(int schoolId)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(schoolId);

        return new LicenseState { SchoolId = schoolId };
    }

    public int SchoolId { get; private set; }

    /// <summary>True when the school runs on its own campus server and needs a lease.</summary>
    public bool OfflineDeployment { get; private set; }

    /// <summary>The latest time the server saw, used to detect a clock moved back. It only ever moves forward.</summary>
    public DateTimeOffset? LastObservedUtc { get; private set; }

    public void SetOfflineDeployment(bool enabled) => OfflineDeployment = enabled;

    /// <summary>Records that the server saw time <paramref name="now"/>. An earlier time never lowers the mark.</summary>
    public void Observe(DateTimeOffset now)
    {
        if (LastObservedUtc is not { } last || now > last)
        {
            LastObservedUtc = now;
        }
    }
}
