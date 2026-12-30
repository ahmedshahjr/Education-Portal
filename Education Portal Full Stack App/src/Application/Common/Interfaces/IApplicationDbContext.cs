using EducationPortal.Domain.Entities;

namespace EducationPortal.Application.Common.Interfaces;

public interface IApplicationDbContext
{
    /// <summary>The tenants. Handlers always scope reads to the current tenant or to a master-only use case.</summary>
    DbSet<School> Schools { get; }

    DbSet<Tenant> Tenants { get; }

    /// <summary>Logos and favicons. Covered by the tenant query filter (SEC-AUTHZ-03).</summary>
    DbSet<BrandingImage> BrandingImages { get; }

    /// <summary>Public requests from schools that want to join. Only the master tenant decides them.</summary>
    DbSet<SchoolRequest> SchoolRequests { get; }

    /// <summary>Countries and their regional settings. Platform reference data that only the master tenant changes.</summary>
    DbSet<Country> Countries { get; }

    DbSet<CountryPack> CountryPacks { get; }

    /// <summary>Statutory payroll deduction rates per country pack. Platform reference data that only the master tenant sets.</summary>
    DbSet<CountryPackStatutoryRate> CountryPackStatutoryRates { get; }

    /// <summary>The clearances each country pack requires of staff. Platform reference data that only the master tenant sets.</summary>
    DbSet<CountryClearanceRequirement> CountryClearanceRequirements { get; }

    /// <summary>States and provinces of each country, for address dropdowns. Platform reference data, not owned by a school.</summary>
    DbSet<State> States { get; }

    /// <summary>Cities of each state, for address dropdowns. Platform reference data, not owned by a school.</summary>
    DbSet<City> Cities { get; }

    /// <summary>The module catalogue: what the platform sells. Platform reference data that only the master tenant changes.</summary>
    DbSet<PortalModule> Modules { get; }

    /// <summary>Which modules require which. Platform reference data that only the master tenant changes.</summary>
    DbSet<ModuleDependency> ModuleDependencies { get; }

    /// <summary>The master tenant's per-school module switches. Covered by the tenant query filter (SEC-AUTHZ-03).</summary>
    /// <summary>The plans the master tenant sells. Platform reference data that only the master tenant changes.</summary>
    DbSet<Plan> Plans { get; }

    /// <summary>The paid modules in each plan.</summary>
    DbSet<PlanModule> PlanModules { get; }

    /// <summary>One price book per country, with its currency. Platform reference data that only the master tenant changes.</summary>
    DbSet<PriceBook> PriceBooks { get; }

    /// <summary>The prices of plans and add-on modules in each price book.</summary>
    DbSet<PriceBookItem> PriceBookItems { get; }

    DbSet<Campus> Campuses { get; }
    /// <summary>The phone numbers of each campus, in order.</summary>
    DbSet<CampusPhone> CampusPhones { get; }
    /// <summary>The people of each school (principals, teachers, staff). Owned by the school and filtered by it.</summary>
    DbSet<UserDetails> UserDetails { get; }

    DbSet<ParentStudent> ParentStudents { get; }

    DbSet<StudentLeaveRequest> StudentLeaveRequests { get; }

    DbSet<Household> Households { get; }

    DbSet<StaffClearance> StaffClearances { get; }

    DbSet<StaffAttendance> StaffAttendances { get; }

    DbSet<StaffShiftHours> StaffShiftHours { get; }

    DbSet<LeaveApplication> LeaveApplications { get; }
    DbSet<LeaveAllowance> LeaveAllowances { get; }

    DbSet<EmployeeLoan> EmployeeLoans { get; }

    DbSet<LibraryBook> LibraryBooks { get; }

    DbSet<LibraryBookCopy> LibraryBookCopies { get; }

    DbSet<LibraryLoan> LibraryLoans { get; }

    DbSet<LibrarySettings> LibrarySettings { get; }
    /// <summary>Employment records of the school's staff, one per person on one track (EDP-52).</summary>
    DbSet<StaffSalaryChange> StaffSalaryChanges { get; }
    DbSet<StaffProfile> StaffProfiles { get; }

    /// <summary>Requested bank account changes awaiting owner approval (EDP-52).</summary>
    DbSet<StaffIbanChange> StaffIbanChanges { get; }
    DbSet<StaffPhoto> StaffPhotos { get; }

    DbSet<StaffClearanceAlert> StaffClearanceAlerts { get; }

    DbSet<ChangeAuditEntry> ChangeAuditEntries { get; }

    DbSet<AccountRole> AccountRoles { get; }

    DbSet<UserCampus> UserCampuses { get; }

    DbSet<Course> Courses { get; }

    DbSet<Section> Sections { get; }

    DbSet<TeacherSectionAssignment> TeacherSectionAssignments { get; }

    DbSet<SectionStudent> SectionStudents { get; }

    DbSet<Enrolment> Enrolments { get; }

    DbSet<Assessment> Assessments { get; }

    DbSet<Score> Scores { get; }

    DbSet<TimetableSlot> TimetableSlots { get; }

    DbSet<SubstituteAssignment> SubstituteAssignments { get; }

    DbSet<Club> Clubs { get; }

    DbSet<Vehicle> Vehicles { get; }

    DbSet<TransportRoute> TransportRoutes { get; }

    DbSet<RouteStop> RouteStops { get; }

    DbSet<StudentTransportAllocation> StudentTransportAllocations { get; }

    DbSet<RouteDelay> RouteDelays { get; }

    DbSet<StudentBoardingEvent> StudentBoardingEvents { get; }

    DbSet<ClubMembership> ClubMemberships { get; }

    DbSet<ClubJoinRequest> ClubJoinRequests { get; }

    DbSet<ApiToken> ApiTokens { get; }

    DbSet<McpPlatformSetting> McpPlatformSettings { get; }

    DbSet<McpSchoolSetting> McpSchoolSettings { get; }

    DbSet<HomeroomAssignment> HomeroomAssignments { get; }

    DbSet<HostelBuilding> HostelBuildings { get; }

    DbSet<HostelRoom> HostelRooms { get; }

    DbSet<HostelBedAllocation> HostelBedAllocations { get; }

    DbSet<HostelRollCallEntry> HostelRollCallEntries { get; }
    DbSet<HostelOutPass> HostelOutPasses { get; }

    DbSet<HostelBuildingWarden> HostelBuildingWardens { get; }

    DbSet<Assignment> Assignments { get; }

    DbSet<AssignmentSubmission> AssignmentSubmissions { get; }

    DbSet<AssignmentSubmissionFile> AssignmentSubmissionFiles { get; }

    DbSet<AssignmentWorksheet> AssignmentWorksheets { get; }

    DbSet<GradingScale> GradingScales { get; }

    DbSet<GradingBand> GradingBands { get; }

    DbSet<SchoolEvent> SchoolEvents { get; }

    DbSet<Notification> Notifications { get; }

    DbSet<OutboxMessage> OutboxMessages { get; }
    /// <summary>The admission form of each student, one per student person. Owned by the school and filtered by it.</summary>
    DbSet<StudentProfile> StudentProfiles { get; }

    DbSet<StudentStatusChange> StudentStatusChanges { get; }

    DbSet<TransferCertificate> TransferCertificates { get; }

    /// <summary>Staff exits with the 3-department clearance (EDP-54). Covered by the tenant query filter (SEC-AUTHZ-03).</summary>
    DbSet<ExitClearance> ExitClearances { get; }

    DbSet<PayrollRun> PayrollRuns { get; }

    DbSet<PayrollLoanRecovery> PayrollLoanRecoveries { get; }

    DbSet<PayrollLine> PayrollLines { get; }

    DbSet<PayrollPosting> PayrollPostings { get; }

    DbSet<InventoryUnit> InventoryUnits { get; }

    DbSet<AssetCustodyLog> AssetCustodyLogs { get; }
    // The public page of a school and its admission enquiries. Owned by the school and filtered by it.
    DbSet<SchoolProfile> SchoolProfiles { get; }
    DbSet<SchoolCurriculum> SchoolCurricula { get; }
    DbSet<SchoolFacility> SchoolFacilities { get; }
    DbSet<ClassOffering> ClassOfferings { get; }

    DbSet<FeeConcession> FeeConcessions { get; }

    DbSet<FeeConcessionFeeHead> FeeConcessionFeeHeads { get; }
    DbSet<FeeHead> FeeHeads { get; }

    DbSet<FeeSchedule> FeeSchedules { get; }

    DbSet<FeeInvoice> FeeInvoices { get; }
    DbSet<FeeInvoiceLine> FeeInvoiceLines { get; }
    DbSet<FeeReceipt> FeeReceipts { get; }

    DbSet<SyncOperation> SyncOperations { get; }

    DbSet<SyncBatchLog> SyncBatchLogs { get; }

    DbSet<DualPaymentConflict> DualPaymentConflicts { get; }
    DbSet<FeeReceiptReversal> FeeReceiptReversals { get; }

    DbSet<FeePosting> FeePostings { get; }

    DbSet<FeeReceiptPosting> FeeReceiptPostings { get; }

    DbSet<FeeInstallment> FeeInstallments { get; }
    DbSet<SchoolPhoto> SchoolPhotos { get; }
    DbSet<AdmissionEnquiry> AdmissionEnquiries { get; }
    DbSet<EnquiryFollowUp> EnquiryFollowUps { get; }

    DbSet<ClassWaitlistEntry> ClassWaitlistEntries { get; }

    DbSet<SchoolDocument> SchoolDocuments { get; }

    DbSet<EnquiryDocument> EnquiryDocuments { get; }
    DbSet<CampusVisit> CampusVisits { get; }
    DbSet<EnquiryAssessment> EnquiryAssessments { get; }
    DbSet<SchoolReview> SchoolReviews { get; }


    DbSet<Subscription> Subscriptions { get; }

    DbSet<TenantModule> TenantModules { get; }

    DbSet<AddOnRequest> AddOnRequests { get; }

    /// <summary>Renewal reminders queued by the daily lifecycle job. Covered by the tenant query filter (SEC-AUTHZ-03).</summary>
    DbSet<RenewalReminder> RenewalReminders { get; }

    DbSet<Invoice> Invoices { get; }

    DbSet<InvoiceLine> InvoiceLines { get; }

    DbSet<Payment> Payments { get; }

    DbSet<SchoolRole> SchoolRoles { get; }

    DbSet<RolePermission> RolePermissions { get; }

    /// <summary>The academic years of each school.</summary>
    DbSet<AcademicYear> AcademicYears { get; }

    /// <summary>The terms of each academic year.</summary>
    DbSet<Term> Terms { get; }

    /// <summary>The shifts of each campus.</summary>
    DbSet<Shift> Shifts { get; }

    /// <summary>The co-curricular clubs of each campus (EDP-62).</summary>

    /// <summary>The students on each club's roster (EDP-62).</summary>

    /// <summary>The achievements of students, logged by staff (EDP-62).</summary>
    DbSet<StudentAchievement> StudentAchievements { get; }

    DbSet<LedgerAccount> LedgerAccounts { get; }

    DbSet<JournalEntry> JournalEntries { get; }

    DbSet<BankPayout> BankPayouts { get; }

    DbSet<JournalLine> JournalLines { get; }
    DbSet<JournalEntryAttachment> JournalEntryAttachments { get; }

    /// <summary>Holidays on each school's calendar.</summary>
    DbSet<Holiday> Holidays { get; }

    DbSet<AttendanceRegister> AttendanceRegisters { get; }

    DbSet<AttendanceMark> AttendanceMarks { get; }

    DbSet<ExamTerm> ExamTerms { get; }

    DbSet<ExamPaper> ExamPapers { get; }

    DbSet<MarkSheet> MarkSheets { get; }

    DbSet<MarkSheetEvent> MarkSheetEvents { get; }

    DbSet<AttendanceAbsenceAlert> AttendanceAbsenceAlerts { get; }

    DbSet<AttendanceCorrectionAudit> AttendanceCorrectionAudits { get; }

    /// <summary>The append-only history of register locks and unlocks (EDP-34).</summary>
    DbSet<AttendanceRegisterLockChange> AttendanceRegisterLockChanges { get; }

    /// <summary>The cutoff of each operational section per campus (EDP-6).</summary>
    DbSet<PeriodLock> PeriodLocks { get; }

    /// <summary>The append-only history of period locks (EDP-6).</summary>
    DbSet<PeriodLockChange> PeriodLockChanges { get; }

    /// <summary>The history of bulk student imports (EDP-32): one row per commit.</summary>
    DbSet<StudentImportBatch> StudentImportBatches { get; }

    /// <summary>Events on each school's calendar.</summary>
    DbSet<CalendarEvent> CalendarEvents { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken);

    /// <summary>
    /// Runs <paramref name="operation"/> in one database transaction, so every save inside it, Identity's included, is
    /// committed together or not at all. An exception rolls everything back. Inside a running transaction it just runs.
    /// </summary>
    Task<T> ExecuteInTransactionAsync<T>(Func<CancellationToken, Task<T>> operation, CancellationToken cancellationToken);
}
