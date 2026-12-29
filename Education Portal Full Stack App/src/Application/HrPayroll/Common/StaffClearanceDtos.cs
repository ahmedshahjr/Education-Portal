using EducationPortal.Domain.Enums;

namespace EducationPortal.Application.HrPayroll.Common;

/// <summary>One clearance of a staff member, as the list shows it. <see cref="Standing"/> is computed on the day asked.</summary>
public record StaffClearanceDto(
    Guid Id,
    Guid StaffId,
    string StaffName,
    Guid CampusId,
    ClearanceType Type,
    ClearanceStatus Status,
    ClearanceStanding Standing,
    DateOnly? ExpiryDate,
    string? EmployeeCode,
    StaffTrack? Track,
    NonTeachingDepartment? Department);

/// <summary>
/// One recorded step of a clearance (EDP-53): when it was recorded or changed, by whom, and the status and expiry date it
/// had after the step. <see cref="ActorName"/> is null for the system or an account that is gone.
/// </summary>
public record StaffClearanceHistoryDto(DateTimeOffset OccurredAt, string? ActorName, ClearanceStatus Status, DateOnly? ExpiryDate);
