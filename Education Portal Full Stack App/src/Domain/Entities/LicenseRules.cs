using EducationPortal.Domain.Enums;

namespace EducationPortal.Domain.Entities;

/// <summary>The rules that decide a school's licence status (EDP-21). Pure functions of the clock and the stored lease.</summary>
public static class LicenseRules
{
    /// <summary>How far the device clock may fall behind the last observed time before it counts as a rollback.</summary>
    public static readonly TimeSpan ClockSkewTolerance = TimeSpan.FromMinutes(5);

    /// <summary>A lease that ends within this window is reported as expiring soon.</summary>
    public static readonly TimeSpan ExpiringSoonWindow = TimeSpan.FromDays(14);

    /// <summary>True when <paramref name="now"/> is behind the last observed time beyond the skew tolerance.</summary>
    public static bool IsClockRolledBack(DateTimeOffset now, DateTimeOffset? lastObserved) =>
        lastObserved is { } last && now < last - ClockSkewTolerance;

    /// <summary>The status of a school at <paramref name="now"/>.</summary>
    public static LicenseStatus Evaluate(bool offlineDeployment, LicenseLease? current, DateTimeOffset? lastObserved, DateTimeOffset now)
    {
        if (!offlineDeployment)
        {
            return LicenseStatus.NotRequired;
        }

        if (IsClockRolledBack(now, lastObserved))
        {
            return LicenseStatus.ClockRollback;
        }

        if (current is null)
        {
            return LicenseStatus.Missing;
        }

        if (now >= current.ExpiresUtc)
        {
            return LicenseStatus.Expired;
        }

        return current.ExpiresUtc - now <= ExpiringSoonWindow ? LicenseStatus.ExpiringSoon : LicenseStatus.Active;
    }

    /// <summary>True when the status refuses operational writes (Read-Only Restricted Mode).</summary>
    public static bool IsRestricted(LicenseStatus status) =>
        status is LicenseStatus.Missing or LicenseStatus.Expired or LicenseStatus.ClockRollback;
}
