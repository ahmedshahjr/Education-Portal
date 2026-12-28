using EducationPortal.Domain.Attendance;
using EducationPortal.Domain.Enums;

namespace EducationPortal.Application.Attendance.Common;

/// <summary>How many students stood in each status, and the attendance percentage (see <see cref="AttendancePercentage"/>).</summary>
public sealed record AttendanceCountsDto(int Present, int Absent, int Late, int Excused, int HalfDay, decimal? Percentage)
{
    public static AttendanceCountsDto From(IEnumerable<AttendanceStatus> statuses)
    {
        var list = statuses.ToList();
        var present = list.Count(s => s == AttendanceStatus.Present);
        var absent = list.Count(s => s == AttendanceStatus.Absent);
        var late = list.Count(s => s == AttendanceStatus.Late);
        var excused = list.Count(s => s == AttendanceStatus.Excused);
        var halfDay = list.Count(s => s == AttendanceStatus.HalfDay);
        return new AttendanceCountsDto(present, absent, late, excused, halfDay, AttendancePercentage.Of(present, absent, late, excused, halfDay));
    }
}

/// <summary>One student on the roll of a register. Students not yet saved show <see cref="AttendanceStatus.Present"/>.</summary>
public sealed record RosterStudentDto(Guid StudentId, string Name, AttendanceStatus Status, string? Remarks, bool OnApprovedLeave = false, string? RollNumber = null);

/// <summary>The daily register of a section on a day, with its roll.</summary>
public sealed record DailyRegisterDto(
    Guid SectionId,
    string SectionName,
    Guid CampusId,
    DateOnly Date,
    Guid? RegisterId,
    bool Saved,
    bool Locked,
    bool RegisterLocked,
    IReadOnlyList<RosterStudentDto> Students,
    AttendanceCountsDto Counts,
    string? HolidayTitle = null);

/// <summary>A saved register in a list.</summary>
public sealed record AttendanceRegisterSummaryDto(
    Guid RegisterId,
    Guid SectionId,
    string SectionName,
    Guid CampusId,
    DateOnly Date,
    AttendanceCountsDto Counts,
    bool Locked = false,
    string? MarkedBy = null,
    string CampusName = "");

/// <summary>A section with no saved register on the day, for the "Not yet marked" list.</summary>
public sealed record UnmarkedSectionDto(Guid SectionId, string SectionName, Guid CampusId, string CampusName);
