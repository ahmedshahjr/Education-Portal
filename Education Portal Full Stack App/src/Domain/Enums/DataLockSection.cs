namespace EducationPortal.Domain.Enums;

/// <summary>
/// The operational sections a period lock can close (EDP-6). Append-only: never renumber or reuse a number, and add the
/// Phase 2 and 3 sections at the end. Stored as its number; the API sends the name.
/// </summary>
public enum DataLockSection
{
    AdmissionsEnquiries = 1,
    AdmissionsDecisions = 2,
    StudentsJoining = 3,
    StudentsProfile = 4,
    StudentsEnrolments = 5,
    StudentsWithdrawals = 6,
    AttendanceStudentDaily = 7,
    AttendanceStudentLeaves = 8,
    ExamsMarkSheets = 9,
    ExamsPublishing = 10,
    ExamsPromotions = 11,
    FeesBilling = 12,
    FeesConcessions = 13,
    FeesCollection = 14,
    AccountingVouchers = 15,
    AccountingReconciliation = 16,
    HrStaffAttendanceAndLeaves = 17,
    HrPayrollRuns = 18,
    LibraryCirculation = 19,
    InventoryCustody = 20,
}
