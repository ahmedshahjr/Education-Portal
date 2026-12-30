using EducationPortal.Domain.Entities;
using EducationPortal.Infrastructure.Data.Lookups;
using EducationPortal.Infrastructure.Identity;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Infrastructure.Data;

/// <summary>
/// One PostgreSQL schema per feature area, so the tables of a feature are grouped together in the database. Every entity
/// type must have a schema here: <see cref="ApplyFeatureSchemas"/> throws for an unmapped type, so a new entity cannot
/// silently land in <c>public</c>.
/// </summary>
public static class DatabaseSchemas
{
    public const string Identity = "identity";
    public const string Access = "access";
    public const string Schools = "schools";
    public const string Modules = "modules";
    public const string Billing = "billing";
    public const string Audit = "audit";
    public const string Lookups = "lookups";
    public const string Admissions = "admissions";
    public const string Academics = "academics";
    public const string Transport = "transport";
    public const string Hostel = "hostel";
    public const string Communication = "communication";
    public const string Accounting = "accounting";

    /// <summary>Every feature schema, for tools that reset or inspect the database (Respawn in the functional tests).</summary>
    public const string Fees = "fees";
    public const string Attendance = "attendance";
    public const string Lms = "lms";
    public const string Exams = "exams";
    public const string Sync = "sync";

    /// <summary>Every feature schema, for tools that reset or inspect the database (Respawn in the functional tests).</summary>
    public const string Integrations = "integrations";

    public static readonly string[] All = [Identity, Access, Schools, Modules, Billing, Audit, Lookups, Admissions, Academics, Communication, Accounting, Fees, Attendance, Exams, Lms, Sync, Transport, Hostel, Integrations];

    private static readonly Dictionary<Type, string> BySchool = new()
    {
        [typeof(SchoolRole)] = Access,
        [typeof(RolePermission)] = Access,
        [typeof(AccountRole)] = Access,
        [typeof(UserCampus)] = Access,
        [typeof(ApiToken)] = Integrations,
        [typeof(McpPlatformSetting)] = Integrations,
        [typeof(McpSchoolSetting)] = Integrations,

        [typeof(School)] = Schools,
        [typeof(Tenant)] = Schools,
        [typeof(Campus)] = Schools,
        [typeof(CampusPhone)] = Schools,
        [typeof(UserDetails)] = Schools,
        [typeof(StudentProfile)] = Schools,
        [typeof(StudentStatusChange)] = Schools,
        [typeof(TransferCertificate)] = Schools,
        [typeof(ExitClearance)] = Schools,
        [typeof(Club)] = Academics,
        [typeof(Vehicle)] = Transport,
        [typeof(TransportRoute)] = Transport,
        [typeof(RouteStop)] = Transport,
        [typeof(StudentTransportAllocation)] = Transport,
        [typeof(RouteDelay)] = Transport,
        [typeof(StudentBoardingEvent)] = Transport,
        [typeof(HostelBuilding)] = Hostel,
        [typeof(HostelOutPass)] = Hostel,
        [typeof(HostelRoom)] = Hostel,
        [typeof(HostelBedAllocation)] = Hostel,
        [typeof(HostelRollCallEntry)] = Hostel,
        [typeof(HostelBuildingWarden)] = Hostel,
        [typeof(ClubMembership)] = Academics,
        [typeof(ClubJoinRequest)] = Academics,
        [typeof(HomeroomAssignment)] = Academics,
        [typeof(InventoryUnit)] = Schools,
        [typeof(AssetCustodyLog)] = Schools,
        [typeof(ParentStudent)] = Schools,
        [typeof(Household)] = Schools,
        [typeof(StaffClearance)] = Schools,
        [typeof(StaffSalaryChange)] = Schools,
        [typeof(StaffIbanChange)] = Schools,
        [typeof(StaffPhoto)] = Schools,
        [typeof(LibraryBook)] = Schools,
        [typeof(LibraryBookCopy)] = Schools,
        [typeof(LibrarySettings)] = Schools,
        [typeof(LibraryLoan)] = Schools,
        [typeof(StaffClearanceAlert)] = Schools,
        [typeof(StaffAttendance)] = Schools,
        [typeof(StaffShiftHours)] = Schools,
        [typeof(LeaveApplication)] = Schools,
        [typeof(LeaveAllowance)] = Schools,
        [typeof(StudentLeaveRequest)] = Schools,
        [typeof(EmployeeLoan)] = Schools,
        [typeof(EmployeeLoanInstallment)] = Schools,
        [typeof(EmployeeLoanAdjustment)] = Schools,
        [typeof(PayrollRun)] = Schools,
        [typeof(PayrollLine)] = Schools,
        [typeof(PayrollLoanRecovery)] = Schools,
        [typeof(PayrollPosting)] = Schools,
        [typeof(StaffProfile)] = Schools,
        [typeof(SchoolProfile)] = Schools,
        [typeof(SchoolCurriculum)] = Schools,
        [typeof(SchoolFacility)] = Schools,
        [typeof(ClassOffering)] = Schools,
        [typeof(SchoolPhoto)] = Schools,
        [typeof(SchoolReview)] = Schools,
        [typeof(AdmissionEnquiry)] = Admissions,
        [typeof(EnquiryFollowUp)] = Admissions,
        [typeof(CampusVisit)] = Admissions,
        [typeof(EnquiryAssessment)] = Admissions,
        [typeof(ClassWaitlistEntry)] = Admissions,
        [typeof(SchoolDocument)] = Admissions,
        [typeof(EnquiryDocument)] = Admissions,

        [typeof(FeeConcession)] = Fees,
        [typeof(FeeConcessionFeeHead)] = Fees,
        [typeof(LedgerAccount)] = Accounting,
        [typeof(JournalEntry)] = Accounting,
        [typeof(BankPayout)] = Accounting,
        [typeof(JournalLine)] = Accounting,
        [typeof(JournalEntryAttachment)] = Accounting,

        [typeof(FeeHead)] = Fees,
        [typeof(FeeSchedule)] = Fees,
        [typeof(FeeInvoice)] = Fees,
        [typeof(FeeInvoiceLine)] = Fees,
        [typeof(FeePosting)] = Fees,
        [typeof(FeeInstallment)] = Fees,
        [typeof(FeeReceipt)] = Fees,
        [typeof(FeeReceiptReversal)] = Fees,
        [typeof(FeeReceiptPosting)] = Fees,
        [typeof(ReceiptSequence)] = Fees,
        [typeof(SyncOperation)] = Sync,
        [typeof(SyncBatchLog)] = Sync,
        [typeof(DualPaymentConflict)] = Sync,

        [typeof(AcademicYear)] = Academics,
        [typeof(Term)] = Academics,
        [typeof(Shift)] = Academics,
        [typeof(StudentAchievement)] = Academics,
        [typeof(Holiday)] = Academics,
        [typeof(PeriodLock)] = Academics,
        [typeof(PeriodLockChange)] = Academics,
        [typeof(StudentImportBatch)] = Schools,
        [typeof(CalendarEvent)] = Academics,

        [typeof(BrandingImage)] = Schools,
        [typeof(SchoolRequest)] = Schools,
        [typeof(Country)] = Schools,
        [typeof(CountryPack)] = Schools,
        [typeof(CountryPackStatutoryRate)] = Schools,
        [typeof(CountryClearanceRequirement)] = Schools,
        [typeof(State)] = Schools,
        [typeof(City)] = Schools,

        [typeof(PortalModule)] = Modules,
        [typeof(ModuleDependency)] = Modules,
        [typeof(TenantModule)] = Modules,

        [typeof(Plan)] = Billing,
        [typeof(PlanModule)] = Billing,
        [typeof(PriceBook)] = Billing,
        [typeof(PriceBookItem)] = Billing,
        [typeof(Subscription)] = Billing,
        [typeof(AddOnRequest)] = Billing,
        [typeof(RenewalReminder)] = Billing,
        [typeof(Invoice)] = Billing,
        [typeof(InvoiceLine)] = Billing,
        [typeof(Payment)] = Billing,

        [typeof(Course)] = Academics,
        [typeof(Section)] = Academics,
        [typeof(TeacherSectionAssignment)] = Academics,
        [typeof(SectionStudent)] = Academics,
        [typeof(Enrolment)] = Academics,
        [typeof(Assessment)] = Academics,
        [typeof(Score)] = Academics,
        [typeof(TimetableSlot)] = Academics,
        [typeof(SubstituteAssignment)] = Academics,
        [typeof(Assignment)] = Lms,
        [typeof(AssignmentSubmission)] = Lms,
        [typeof(AssignmentSubmissionFile)] = Lms,
        [typeof(AssignmentWorksheet)] = Lms,
        [typeof(AttendanceRegister)] = Attendance,
        [typeof(ExamTerm)] = Exams,
        [typeof(ExamPaper)] = Exams,
        [typeof(MarkSheet)] = Exams,
        [typeof(MarkSheetEvent)] = Exams,
        [typeof(AttendanceMark)] = Attendance,
        [typeof(AttendanceAbsenceAlert)] = Attendance,
        [typeof(AttendanceCorrectionAudit)] = Attendance,
        [typeof(AttendanceRegisterLockChange)] = Attendance,
        [typeof(GradingScale)] = Academics,
        [typeof(GradingBand)] = Academics,
        [typeof(SchoolEvent)] = Communication,
        [typeof(Notification)] = Communication,
        [typeof(OutboxMessage)] = Communication,

        [typeof(SecurityAuditEvent)] = Audit,
        [typeof(ChangeAuditEntry)] = Audit,
    };

    /// <summary>Puts every entity type of the model into its feature schema. Call after the entity configurations are applied.</summary>
    public static void ApplyFeatureSchemas(this ModelBuilder builder)
    {
        foreach (var entityType in builder.Model.GetEntityTypes())
        {
            // An owned type or a complex type (a value object) is stored in its owner's table, so it takes the owner's
            // schema. A complex type has no key of its own; every table-backed entity has one.
            if (entityType.IsOwned() || entityType.FindPrimaryKey() is null)
            {
                continue;
            }

            entityType.SetSchema(SchemaFor(entityType.ClrType, entityType.Name));
        }
    }

    private static string SchemaFor(Type clrType, string name)
    {
        if (clrType.IsGenericType && clrType.GetGenericTypeDefinition() == typeof(EnumLookup<>))
        {
            return Lookups;
        }

        if (clrType == typeof(ApplicationUser) || clrType.Namespace?.StartsWith("Microsoft.AspNetCore.Identity", StringComparison.Ordinal) == true)
        {
            return Identity;
        }

        if (BySchool.TryGetValue(clrType, out var schema))
        {
            return schema;
        }

        throw new InvalidOperationException($"Entity '{name}' has no feature schema. Add it to DatabaseSchemas.");
    }
}
