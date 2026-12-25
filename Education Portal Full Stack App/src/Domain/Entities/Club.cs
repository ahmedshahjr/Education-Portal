using EducationPortal.Domain.Common;
using EducationPortal.Domain.Enums;

namespace EducationPortal.Domain.Entities;

/// <summary>
/// A club of a campus that students can join (EDP-64, table <c>academics.Clubs</c>). Campus-scoped: a club belongs to one campus,
/// and its members are read only on campuses the user may see in the Clubs module.
/// </summary>
public class Club : BaseAuditableEntity, ITenantOwned
{
    public const int NameMaxLength = 200;
    public const int DescriptionMaxLength = 2000;
    public const int ScheduleMaxLength = 200;

    /// <summary>The fewest seats a club can have (EDP-62). A hard limit: an advisor cannot override it.</summary>
    public const int SeatCapacityMin = 1;

    /// <summary>The most seats a club can have (EDP-62).</summary>
    public const int SeatCapacityMax = 1000;

    private Club()
    {
        // For EF Core.
    }

    private Club(int schoolId, int campusId, string name, string? description, int seatCapacity, ClubCategory category, string? schedule)
    {
        SchoolId = schoolId;
        CampusId = campusId;
        Name = name;
        Description = description;
        SeatCapacity = seatCapacity;
        Category = category;
        Schedule = schedule;
        IsActive = true;
    }

    public static Club Create(
        int schoolId,
        int campusId,
        string name,
        string? description,
        int seatCapacity,
        ClubCategory category = ClubCategory.Other,
        string? schedule = null)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(schoolId);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(campusId);

        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException("A club needs a name.", nameof(name));
        }

        var trimmedName = name.Trim();
        ArgumentOutOfRangeException.ThrowIfGreaterThan(trimmedName.Length, NameMaxLength, nameof(name));

        var trimmedDescription = string.IsNullOrWhiteSpace(description) ? null : description.Trim();
        if (trimmedDescription is not null)
        {
            ArgumentOutOfRangeException.ThrowIfGreaterThan(trimmedDescription.Length, DescriptionMaxLength, nameof(description));
        }

        ArgumentOutOfRangeException.ThrowIfLessThan(seatCapacity, SeatCapacityMin, nameof(seatCapacity));
        ArgumentOutOfRangeException.ThrowIfGreaterThan(seatCapacity, SeatCapacityMax, nameof(seatCapacity));

        var trimmedSchedule = string.IsNullOrWhiteSpace(schedule) ? null : schedule.Trim();
        if (trimmedSchedule is not null)
        {
            ArgumentOutOfRangeException.ThrowIfGreaterThan(trimmedSchedule.Length, ScheduleMaxLength, nameof(schedule));
        }

        if (!Enum.IsDefined(category))
        {
            throw new ArgumentOutOfRangeException(nameof(category));
        }

        return new Club(schoolId, campusId, trimmedName, trimmedDescription, seatCapacity, category, trimmedSchedule);
    }

    /// <summary>
    /// Changes the club's details. The seat count may not fall below the members already on the roster (a hard limit, EDP-62).
    /// </summary>
    public void Update(string name, string? description, ClubCategory category, string? schedule, int seatCapacity, int currentMembers)
    {
        var updated = Create(SchoolId, CampusId, name, description, seatCapacity, category, schedule);
        ArgumentOutOfRangeException.ThrowIfLessThan(seatCapacity, currentMembers, nameof(seatCapacity));

        Name = updated.Name;
        Description = updated.Description;
        Category = updated.Category;
        Schedule = updated.Schedule;
        SeatCapacity = updated.SeatCapacity;
    }

    /// <summary>Makes the club inactive. A club with history is never deleted (EDP-62).</summary>
    public void Deactivate() => IsActive = false;

    /// <summary>Makes an inactive club active again.</summary>
    public void Activate() => IsActive = true;

    /// <summary>Whether the club takes new members. An inactive club refuses joins (EDP-62).</summary>
    public bool AcceptsMembers => IsActive;

    /// <summary>The staff profile of the member who advises the club, on the club's campus (EDP-62). Optional.</summary>
    public int? FacultyAdvisorStaffProfileId { get; private set; }

    public void AssignAdvisor(int? staffProfileId) => FacultyAdvisorStaffProfileId = staffProfileId;

    public ClubCategory Category { get; private set; }

    public string? Schedule { get; private set; }

    public bool IsActive { get; private set; }

    /// <summary>Whether one more student fits, given the members already on the roster (EDP-62).</summary>
    public bool HasRoomFor(int currentMembers) => currentMembers < SeatCapacity;

    public int SchoolId { get; private set; }

    public int CampusId { get; private set; }

    public string Name { get; private set; } = string.Empty;

    public string? Description { get; private set; }

    /// <summary>The number of seats. The roster may not hold more students than this (EDP-62).</summary>
    public int SeatCapacity { get; private set; }

    /// <summary>
    /// Counts the changes to the roster. It is a concurrency token: two adds that read the same version cannot both save, so the
    /// last seat is taken by one student only (EDP-62).
    /// </summary>
    public int RosterVersion { get; private set; }

    /// <summary>Records a change to the roster, which changes <see cref="RosterVersion"/> and so guards the roster against a race.</summary>
    public void RecordRosterChange() => RosterVersion++;
}
