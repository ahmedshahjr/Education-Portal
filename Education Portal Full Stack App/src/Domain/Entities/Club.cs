using EducationPortal.Domain.Common;
using EducationPortal.Domain.Enums;

namespace EducationPortal.Domain.Entities;

/// <summary>
/// A co-curricular club of one campus, for example Robotics, with a faculty advisor (a teacher of the school) and a seat
/// capacity (table <c>Clubs</c>). Names are unique within a campus. A club with history is set inactive, never deleted
/// (EDP-62). Campus data: it has the school and the campus (SEC-AUTHZ-03).
/// </summary>
public class Club : BaseAuditableEntity, ITenantOwned
{
    public const int NameMaxLength = 100;
    public const int ScheduleMaxLength = 100;
    public const int MinimumCapacity = 1;
    public const int MaximumCapacity = 500;

    private Club()
    {
        // For EF Core.
        Name = string.Empty;
    }

    public static Club Create(int schoolId, int campusId, string name, ClubCategory category, int advisorUserDetailsId, int capacity, string? schedule)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(schoolId);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(campusId);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(advisorUserDetailsId);

        var club = new Club { SchoolId = schoolId, CampusId = campusId, IsActive = true };
        club.Change(name, category, advisorUserDetailsId, capacity, schedule, true);
        return club;
    }

    public int SchoolId { get; private set; }

    public int CampusId { get; private set; }

    public string Name { get; private set; }

    public ClubCategory Category { get; private set; }

    public int AdvisorUserDetailsId { get; private set; }

    public int Capacity { get; private set; }

    public string? Schedule { get; private set; }

    /// <summary>An inactive club takes no new members and is hidden from the default list.</summary>
    public bool IsActive { get; private set; }

    public void Change(string name, ClubCategory category, int advisorUserDetailsId, int capacity, string? schedule, bool isActive)
    {
        var trimmed = (name ?? string.Empty).Trim();
        ArgumentException.ThrowIfNullOrWhiteSpace(trimmed, nameof(name));
        ArgumentOutOfRangeException.ThrowIfGreaterThan(trimmed.Length, NameMaxLength, nameof(name));
        ArgumentOutOfRangeException.ThrowIfLessThan(capacity, MinimumCapacity, nameof(capacity));
        ArgumentOutOfRangeException.ThrowIfGreaterThan(capacity, MaximumCapacity, nameof(capacity));

        var trimmedSchedule = string.IsNullOrWhiteSpace(schedule) ? null : schedule.Trim();
        if (trimmedSchedule is { Length: > ScheduleMaxLength })
        {
            throw new ArgumentOutOfRangeException(nameof(schedule));
        }

        Name = trimmed;
        Category = category;
        AdvisorUserDetailsId = advisorUserDetailsId;
        Capacity = capacity;
        Schedule = trimmedSchedule;
        IsActive = isActive;
    }
}
