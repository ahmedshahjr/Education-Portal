using EducationPortal.Domain.Common;
using EducationPortal.Domain.Enums;

namespace EducationPortal.Domain.Entities;

/// <summary>
/// The days of one leave type that a staff member may take in one calendar year (EDP-63). HR sets it per person; the
/// balance is the allowance minus the approved leave days of that year. Owned by the school and covered by the tenant
/// query filter (SEC-AUTHZ-03). An allowance is changed in place, never deleted.
/// </summary>
public class LeaveAllowance : BaseAuditableEntity, ITenantOwned
{
    public const int MaxDays = 366;
    public const int MinYear = 2000;
    public const int MaxYear = 9999;

    private LeaveAllowance()
    {
        // For EF Core.
    }

    private LeaveAllowance(int schoolId, int userDetailsId, LeaveType type, int year, int days)
    {
        SchoolId = schoolId;
        UserDetailsId = userDetailsId;
        Type = type;
        Year = year;
        Days = days;
    }

    /// <summary>Creates the allowance of one leave type for one staff member and year.</summary>
    public static LeaveAllowance Grant(int schoolId, int userDetailsId, LeaveType type, int year, int days)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(schoolId);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(userDetailsId);
        if (!Enum.IsDefined(type))
        {
            throw new ArgumentOutOfRangeException(nameof(type), type, "Unknown leave type.");
        }

        ArgumentOutOfRangeException.ThrowIfLessThan(year, MinYear);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(year, MaxYear);
        ValidateDays(days);

        return new LeaveAllowance(schoolId, userDetailsId, type, year, days);
    }

    public int SchoolId { get; private set; }

    public int UserDetailsId { get; private set; }

    public LeaveType Type { get; private set; }

    public int Year { get; private set; }

    /// <summary>The days allowed for the year.</summary>
    public int Days { get; private set; }

    /// <summary>Sets a new number of days for the allowance.</summary>
    public void Change(int days)
    {
        ValidateDays(days);
        Days = days;
    }

    private static void ValidateDays(int days)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(days);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(days, MaxDays, nameof(days));
    }
}
