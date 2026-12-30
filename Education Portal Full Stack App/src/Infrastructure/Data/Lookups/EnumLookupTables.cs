using System.Linq.Expressions;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Infrastructure.Data.Lookups;

/// <summary>The lookup table for every enum column (ENG-ENUM-04). Add a line here when an entity gets an enum property.</summary>
public static class EnumLookupTables
{
    /// <summary>
    /// The lookup tables. They are reference data seeded with the schema, so anything that empties the database between
    /// tests (Respawn) leaves them alone.
    /// </summary>
    public static IReadOnlyList<string> Tables { get; } =
["SecurityAuditEventTypes", "SecurityAuditOutcomes", "BrandingImageKinds", "SchoolRequestStatuses", "StateTypes", "BillingCycles", "SubscriptionStatuses", "TenantModuleStatuses", "DataRegions", "InvoiceStatuses", "PaymentMethods", "AddOnRequestStatuses", "ChangeAuditActions", "CampusKinds", "UserTypes", "Genders", "ModuleCodes", "SchoolGenderPolicies", "CurriculumKinds", "FacilityKinds", "ClassLevels", "AdmissionStatuses", "PhotoKinds", "EnquiryChannels", "EnquiryStatuses", "FollowUpKinds", "VisitStatuses", "ReviewStatuses", "ReviewerRelations", "Weekdays", "EventAudiences", "AcademicYearStatuses", "HolidayTypes", "HolidayAudiences", "CalendarEventTypes", "CalendarEventAudiences", "DaysOfWeek", "IdentityDocumentTypes", "DataLockSections", "PeriodLockChangeKinds", "StudentImportOutcomes", "StudentStatuses", "StaffTracks", "StaffContractTypes", "NonTeachingDepartments", "ShiftRosters", "ExitTypes", "ClearanceTypes", "ClearanceStatuses", "FeeTaxClassifications", "AccountTypes", "InventoryStatuses", "FeeConcessionKinds", "FeeConcessionStatuses", "FeeDiscountTypes", "FeeInvoiceStatuses", "VoucherTypes", "JournalSources", "JournalStatuses", "OutboxChannels", "OutboxStatuses", "LibraryCopyStatuses", "LibraryBorrowerTypes", "AttendanceStatuses", "StaffAttendanceStatuses", "FeePostingStatuses", "SalaryChangeStatuses", "MarkSheetStatuses", "LeaveTypes", "LeaveStatuses", "AssignmentSubmissionModes", "EnrolmentStatuses", "EmployeeLoanStatuses", "SubstitutionStatuses", "AchievementCategories", "SyncOutcomes", "PayrollRunStatuses", "PayrollPostingStatuses", "ConflictResolutions", "EnquiryAssessmentKinds", "EnquiryAssessmentStatuses", "BoardingKinds", "SyncDirections", "TeachingSubjects", "OutPassStatuses", "HostelBedEndReasons", "HomeworkCompletions", "ClubCategories", "MarkSheetActions", "IbanChangeStatuses", "EmployeeLoanAdjustmentTypes"];

    internal static void Configure(ModelBuilder builder)
    {
        Map<SecurityAuditEvent, SecurityAuditEventType>(builder, Tables[0], e => e.EventType);
        Map<SecurityAuditEvent, SecurityAuditOutcome>(builder, Tables[1], e => e.Outcome);
        Map<BrandingImage, BrandingImageKind>(builder, Tables[2], i => i.Kind);
        Map<SchoolRequest, SchoolRequestStatus>(builder, Tables[3], r => r.Status);
        Map<State, StateType>(builder, Tables[4], s => s.Type);
        Map<PriceBookItem, BillingCycle>(builder, Tables[5], i => i.BillingCycle);
        Map<Subscription, SubscriptionStatus>(builder, Tables[6], s => s.Status);
        Map<TenantModule, TenantModuleStatus>(builder, Tables[7], m => m.Status);
        Map<School, DataRegion?>(builder, Tables[8], s => s.DataRegion);
        Map<Invoice, InvoiceStatus>(builder, Tables[9], i => i.Status);
        Map<Payment, PaymentMethod>(builder, Tables[10], p => p.Method);
        Map<AddOnRequest, AddOnRequestStatus>(builder, Tables[11], r => r.Status);
        Map<ChangeAuditEntry, ChangeAuditAction>(builder, Tables[12], e => e.Action);
        Map<Campus, CampusKind>(builder, Tables[13], b => b.Kind);
        Map<UserDetails, UserType>(builder, Tables[14], u => u.UserType);
        Map<StudentProfile, Gender>(builder, Tables[15], s => s.Gender);
        Map<StudentProfile, IdentityDocumentType?>(builder, Tables[37], s => s.IdentityDocument);
        Reference<UserDetails, IdentityDocumentType?>(builder, u => u.IdentityDocument);
        Map<PortalModule, ModuleCode>(builder, Tables[16], m => m.Code);
        Map<SchoolProfile, SchoolGenderPolicy>(builder, Tables[17], p => p.GenderPolicy);
        Map<SchoolCurriculum, CurriculumKind>(builder, Tables[18], c => c.Kind);
        Map<SchoolFacility, FacilityKind>(builder, Tables[19], f => f.Kind);
        Map<ClassOffering, ClassLevel>(builder, Tables[20], o => o.Level);
        Map<ClassOffering, AdmissionStatus>(builder, Tables[21], o => o.Status);
        Map<SchoolPhoto, PhotoKind>(builder, Tables[22], p => p.Kind);
        Map<AdmissionEnquiry, EnquiryChannel>(builder, Tables[23], e => e.Channel);
        Map<AdmissionEnquiry, EnquiryStatus>(builder, Tables[24], e => e.Status);
        Map<EnquiryFollowUp, FollowUpKind>(builder, Tables[25], f => f.Kind);
        Map<CampusVisit, VisitStatus>(builder, Tables[26], v => v.Status);
        Map<SchoolReview, ReviewStatus>(builder, Tables[27], r => r.Status);
        Map<SchoolReview, ReviewerRelation>(builder, Tables[28], r => r.Relation);
        Map<TimetableSlot, Weekday>(builder, Tables[29], t => t.Day);
        Map<SchoolEvent, EventAudience>(builder, Tables[30], e => e.Audience);
        Map<AcademicYear, AcademicYearStatus>(builder, Tables[31], y => y.Status);
        Map<Holiday, HolidayType>(builder, Tables[32], h => h.Type);
        Map<Holiday, HolidayAudience>(builder, Tables[33], h => h.AppliesTo);
        Map<CalendarEvent, CalendarEventType>(builder, Tables[34], e => e.Type);
        Map<CalendarEvent, CalendarEventAudience>(builder, Tables[35], e => e.Audience);
        Map<Country, DayOfWeek>(builder, Tables[36], c => c.WeekStartDay);

        Map<PeriodLock, DataLockSection>(builder, Tables[38], l => l.Section);
        Reference<PeriodLockChange, DataLockSection>(builder, c => c.Section);
        Map<PeriodLockChange, PeriodLockChangeKind>(builder, Tables[39], c => c.Kind);

        Map<StudentImportBatch, StudentImportOutcome>(builder, Tables[40], b => b.Outcome);
        Map<StudentProfile, StudentStatus>(builder, Tables[41], s => s.Status);

        Map<StaffProfile, StaffTrack>(builder, Tables[42], s => s.Track);
        Map<StaffProfile, StaffContractType>(builder, Tables[43], s => s.ContractType);
        Map<StaffProfile, NonTeachingDepartment?>(builder, Tables[44], s => s.Department);
        Map<StaffProfile, ShiftRoster?>(builder, Tables[45], s => s.ShiftRoster);
        Reference<StaffShiftHours, ShiftRoster>(builder, h => h.Shift);

        Map<ExitClearance, ExitType>(builder, Tables[46], e => e.Type);

        // The history columns share the lookup table of the status (one seed per enum); the references only point at it.
        Reference<StudentStatusChange, StudentStatus>(builder, c => c.From);
        Reference<StudentStatusChange, StudentStatus>(builder, c => c.To);

        // More columns of an enum that already has its lookup table.
        Reference<Subscription, BillingCycle>(builder, s => s.BillingCycle);
        Reference<AdmissionEnquiry, ClassLevel?>(builder, e => e.Level);
        Reference<Campus, SchoolGenderPolicy>(builder, c => c.GenderPolicy);
        Reference<HostelBuilding, SchoolGenderPolicy>(builder, b => b.GenderPolicy);

        Map<StaffClearance, ClearanceType>(builder, Tables[47], c => c.Type);
        Map<StaffClearance, ClearanceStatus>(builder, Tables[48], c => c.Status);
        Map<FeeHead, FeeTaxClassification>(builder, Tables[49], f => f.TaxClassification);
        Map<LedgerAccount, AccountType>(builder, Tables[50], a => a.Type);
        Map<InventoryUnit, InventoryStatus>(builder, Tables[51], u => u.Status);
        Map<FeeConcession, FeeConcessionKind>(builder, Tables[52], c => c.Kind);
        Map<FeeConcession, FeeConcessionStatus>(builder, Tables[53], c => c.Status);
        Map<FeeConcession, FeeDiscountType>(builder, Tables[54], c => c.DiscountType);
        Map<FeeInvoice, FeeInvoiceStatus>(builder, Tables[55], i => i.Status);
        Reference<FeeReceipt, PaymentMethod>(builder, r => r.Method);
        Map<JournalEntry, VoucherType>(builder, Tables[56], e => e.Type);
        Map<JournalEntry, JournalSource>(builder, Tables[57], e => e.Source);
        Map<JournalEntry, JournalStatus>(builder, Tables[58], e => e.Status);
        Map<OutboxMessage, OutboxChannel>(builder, Tables[59], m => m.Channel);
        Map<OutboxMessage, OutboxStatus>(builder, Tables[60], m => m.Status);
        Reference<OutboxMessage, OutboxChannel?>(builder, m => m.DeliveredVia);
        Reference<OutboxMessage, EventAudience?>(builder, m => m.Audience);
        Map<LibraryBookCopy, LibraryCopyStatus>(builder, Tables[61], c => c.Status);
        Map<LibraryLoan, LibraryBorrowerType>(builder, Tables[62], l => l.BorrowerType);
        Map<AttendanceMark, AttendanceStatus>(builder, Tables[63], m => m.Status);
        Map<StaffAttendance, StaffAttendanceStatus>(builder, Tables[64], a => a.Status);
        Map<FeePosting, FeePostingStatus>(builder, Tables[65], p => p.Status);
        Reference<FeeReceiptPosting, FeePostingStatus>(builder, p => p.Status);
        Map<StaffSalaryChange, SalaryChangeStatus>(builder, Tables[66], c => c.Status);
        Map<StaffIbanChange, IbanChangeStatus>(builder, Tables[89], c => c.Status);
        Map<MarkSheet, MarkSheetStatus>(builder, Tables[67], s => s.Status);
        Map<LeaveApplication, LeaveType>(builder, Tables[68], a => a.Type);
        Map<LeaveApplication, LeaveStatus>(builder, Tables[69], a => a.Status);
        Map<Assignment, AssignmentSubmissionMode>(builder, Tables[70], a => a.SubmissionMode);
        Map<Enrolment, EnrolmentStatus>(builder, Tables[71], e => e.Status);
        Map<EmployeeLoan, EmployeeLoanStatus>(builder, Tables[72], l => l.Status);
        Map<SubstituteAssignment, SubstitutionStatus>(builder, Tables[73], a => a.Status);
        Map<StudentAchievement, AchievementCategory>(builder, Tables[74], a => a.Category);
        Map<SyncOperation, SyncOutcome>(builder, Tables[75], o => o.Outcome);
        Map<PayrollRun, PayrollRunStatus>(builder, Tables[76], r => r.Status);
        Map<PayrollPosting, PayrollPostingStatus>(builder, Tables[77], p => p.Status);
        Map<DualPaymentConflict, ConflictResolution?>(builder, Tables[78], c => c.Resolution);
        Map<EnquiryAssessment, AssessmentKind>(builder, Tables[79], a => a.Kind);
        Map<EnquiryAssessment, AssessmentStatus>(builder, Tables[80], a => a.Status);
        Map<StudentBoardingEvent, BoardingKind>(builder, Tables[81], e => e.Kind);
        Map<SyncBatchLog, SyncDirection>(builder, Tables[82], l => l.Direction);
        // The subject catalogue is stored in an array column of StaffProfile, so it has no Map; its lookup table is still seeded (ENG-ENUM-04).
        ConfigureLookup<TeachingSubject>(builder, Tables[83]);
        Map<HostelOutPass, OutPassStatus>(builder, Tables[84], p => p.Status);
        Map<HostelBedAllocation, HostelBedEndReason?>(builder, Tables[85], a => a.EndReason);
Map<AssignmentSubmission, HomeworkCompletion?>(builder, Tables[86], s => s.Completion);
Map<Club, ClubCategory>(builder, Tables[87], c => c.Category);
        Map<MarkSheetEvent, MarkSheetAction>(builder, Tables[88], e => e.Action);
        Map<EmployeeLoanAdjustment, EmployeeLoanAdjustmentType>(builder, Tables[90], a => a.Type);
    }

    // A nullable enum column (TColumn is TEnum?) is allowed to be empty; its lookup table is the one of TEnum.
    private static void Map<TEntity, TColumn>(ModelBuilder builder, string table, Expression<Func<TEntity, TColumn>> column)
        where TEntity : class
    {
        var enumType = Nullable.GetUnderlyingType(typeof(TColumn)) ?? typeof(TColumn);
        typeof(EnumLookupTables)
            .GetMethod(nameof(ConfigureLookup), System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static)!
            .MakeGenericMethod(enumType)
            .Invoke(null, [builder, table]);

        Reference<TEntity, TColumn>(builder, column, enumType);
    }

    private static void Reference<TEntity, TColumn>(ModelBuilder builder, Expression<Func<TEntity, TColumn>> column, Type? enumType = null)
        where TEntity : class
    {
        enumType ??= Nullable.GetUnderlyingType(typeof(TColumn)) ?? typeof(TColumn);
        builder.Entity<TEntity>()
            .HasOne(typeof(EnumLookup<>).MakeGenericType(enumType), null)
            .WithMany()
            .HasForeignKey(((MemberExpression)column.Body).Member.Name)
            .OnDelete(DeleteBehavior.Restrict);
    }

    private static void ConfigureLookup<TEnum>(ModelBuilder builder, string table)
        where TEnum : struct, Enum
    {
        builder.Entity<EnumLookup<TEnum>>(lookup =>
        {
            lookup.ToTable(table);
            lookup.HasKey(l => l.Id);
            lookup.Property(l => l.Id).ValueGeneratedNever();
            lookup.Property(l => l.Name).IsRequired().HasMaxLength(EnumLookup<TEnum>.NameMaxLength);
            lookup.HasData(Enum.GetValues<TEnum>().Select(value => new EnumLookup<TEnum> { Id = value, Name = value.ToString() }));
        });
    }

}
