using EducationPortal.Domain.Enums;

namespace EducationPortal.Application.HrPayroll.Common;

/// <summary>The hours of one shift on a campus, as the school entered them (EDP-56). Shifts with no hours are not listed.</summary>
public record StaffShiftHoursDto(Guid CampusId, ShiftRoster Shift, TimeOnly StartTime, TimeOnly EndTime);
