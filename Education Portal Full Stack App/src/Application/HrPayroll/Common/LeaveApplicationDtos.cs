using EducationPortal.Domain.Enums;

namespace EducationPortal.Application.HrPayroll.Common;

/// <summary>One leave application as the leave list shows it (EDP-57).</summary>
public record LeaveApplicationDto(
    Guid Id,
    Guid StaffId,
    string StaffName,
    Guid CampusId,
    LeaveType Type,
    DateOnly StartDate,
    DateOnly EndDate,
    int BillableDays,
    string Reason,
    LeaveStatus Status,
    string? DecisionRemarks);
