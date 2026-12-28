using EducationPortal.Domain.Enums;

namespace EducationPortal.Application.HrPayroll.Common;

/// <summary>One day's attendance of a staff member, as the register shows it (EDP-56).</summary>
public record StaffAttendanceDto(
    Guid Id,
    Guid StaffId,
    string StaffName,
    Guid CampusId,
    DateOnly Date,
    StaffAttendanceStatus Status,
    string? Remarks,
    StaffTrack? Track = null,
    NonTeachingDepartment? Department = null,
    string CampusName = "",
    ShiftRoster? Shift = null,
    TimeOnly? CheckIn = null,
    TimeOnly? CheckOut = null,
    string EmployeeCode = "");
