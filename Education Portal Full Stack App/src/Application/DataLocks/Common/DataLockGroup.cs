using EducationPortal.Domain.Enums;

namespace EducationPortal.Application.DataLocks.Common;

/// <summary>
/// The module group a lock section belongs to (EDP-6). A whole group is locked to one date at once, such as the month-end
/// close of every fees and accounting section. Stored as nothing: the API sends the name, and the sections come from
/// <see cref="DataLockGroups"/>. Append-only, with explicit numbers.
/// </summary>
public enum DataLockGroup
{
    Admissions = 1,
    Students = 2,
    Attendance = 3,
    Exams = 4,
    Fees = 5,
    Accounting = 6,
    HrPayroll = 7,
    Library = 8,
    Inventory = 9,
}

/// <summary>The sections of each module group. Every section belongs to exactly one group.</summary>
public static class DataLockGroups
{
    public static DataLockGroup GroupOf(DataLockSection section) => section switch
    {
        DataLockSection.AdmissionsEnquiries or DataLockSection.AdmissionsDecisions => DataLockGroup.Admissions,
        DataLockSection.StudentsJoining or DataLockSection.StudentsProfile or DataLockSection.StudentsEnrolments
            or DataLockSection.StudentsWithdrawals => DataLockGroup.Students,
        DataLockSection.AttendanceStudentDaily or DataLockSection.AttendanceStudentLeaves => DataLockGroup.Attendance,
        DataLockSection.ExamsMarkSheets or DataLockSection.ExamsPublishing or DataLockSection.ExamsPromotions => DataLockGroup.Exams,
        DataLockSection.FeesBilling or DataLockSection.FeesConcessions or DataLockSection.FeesCollection => DataLockGroup.Fees,
        DataLockSection.AccountingVouchers or DataLockSection.AccountingReconciliation => DataLockGroup.Accounting,
        DataLockSection.HrStaffAttendanceAndLeaves or DataLockSection.HrPayrollRuns => DataLockGroup.HrPayroll,
        DataLockSection.LibraryCirculation => DataLockGroup.Library,
        DataLockSection.InventoryCustody => DataLockGroup.Inventory,
        _ => throw new ArgumentOutOfRangeException(nameof(section), section, "The section has no module group."),
    };

    public static IReadOnlyList<DataLockSection> SectionsOf(DataLockGroup group) =>
        Enum.GetValues<DataLockSection>().Where(section => GroupOf(section) == group).ToList();
}
