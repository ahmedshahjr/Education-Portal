using EducationPortal.Domain.Enums;

namespace EducationPortal.Application.Transport.Common;

/// <summary>Works out a driver's compliance from the verified HR clearances on file (EDP-71).</summary>
public static class DriverComplianceRules
{
    /// <summary>Days before an expiry date at which a driver shows as expiring soon.</summary>
    public const int WarningDays = 30;

    private static readonly ClearanceType[] RequiredTypes = [ClearanceType.DrivingLicence, ClearanceType.PoliceClearance];

    /// <summary>
    /// The verified clearances of the driver, as (type, expiry) pairs. A missing or lapsed clearance means <see cref="DriverCompliance.Expired"/>.
    /// </summary>
    public static DriverCompliance Evaluate(bool hasDriver, IEnumerable<(ClearanceType Type, DateOnly Expiry)> verified, DateOnly today)
    {
        if (!hasDriver)
        {
            return DriverCompliance.NoDriver;
        }

        var clearances = verified.ToList();
        var soonest = DateOnly.MaxValue;
        foreach (var type in RequiredTypes)
        {
            var latest = clearances.Where(c => c.Type == type).Select(c => (DateOnly?)c.Expiry).Max();
            if (latest is not { } expiry || expiry <= today)
            {
                return DriverCompliance.Expired;
            }

            soonest = expiry < soonest ? expiry : soonest;
        }

        return soonest <= today.AddDays(WarningDays) ? DriverCompliance.ExpiringSoon : DriverCompliance.Cleared;
    }
}
