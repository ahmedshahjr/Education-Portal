namespace EducationPortal.Domain.Enums;

/// <summary>
/// Security-relevant actions that are written to the security audit log (SEC-LOG-03).
/// Stored as its number (ENG-ENUM-02), so append new members with the next number and never change or reuse a number.
/// </summary>
public enum SecurityAuditEventType
{
    SignInSucceeded = 1,
    SignInFailed = 2,
    SignInLockedOut = 3,
    SignedOut = 4,
    AccessDenied = 5,

    /// <summary>A sign-in or session was used on another school's domain than the user's own.</summary>
    TenantMismatch = 6,

    /// <summary>A school's branding (theme, sidebar colour, logo or favicon) was changed.</summary>
    BrandingChanged = 7,

    /// <summary>The master tenant created or changed a country's languages, time zone or currency.</summary>
    CountryChanged = 8,

    /// <summary>The master tenant assigned a school to another country (or to none).</summary>
    SchoolCountryChanged = 9,

    /// <summary>No longer written: modules now have a type and an active switch (<see cref="ModuleChanged"/>). Kept so older records still read.</summary>
    ModuleDefaultChanged = 10,

    /// <summary>The master tenant switched a module on or off for one school.</summary>
    SchoolModuleChanged = 11,

    /// <summary>The master tenant changed a module (name, description, core, sort order) or switched it on or off for every school.</summary>
    ModuleChanged = 12,

    /// <summary>The master tenant added a module to the catalogue.</summary>
    ModuleCreated = 13,

    /// <summary>The master tenant deleted a module from the catalogue (soft delete).</summary>
    ModuleDeleted = 14,

    /// <summary>The master tenant made one module require another.</summary>
    ModuleDependencyAdded = 15,

    /// <summary>The master tenant removed a dependency between two modules.</summary>
    ModuleDependencyRemoved = 16,

    /// <summary>The master tenant added a plan.</summary>
    PlanCreated = 17,

    /// <summary>The master tenant changed a plan (name, description, active, or its modules).</summary>
    PlanChanged = 18,

    /// <summary>The master tenant deleted a plan (soft delete).</summary>
    PlanDeleted = 19,

    /// <summary>The master tenant added a price book.</summary>
    PriceBookCreated = 20,

    /// <summary>The master tenant changed a price book's currency or active switch.</summary>
    PriceBookChanged = 21,

    /// <summary>The master tenant deleted a price book (soft delete).</summary>
    PriceBookDeleted = 22,

    /// <summary>The master tenant added, changed or removed a price in a price book.</summary>
    PriceChanged = 23,

    /// <summary>The master tenant started a subscription for a school.</summary>
    SubscriptionCreated = 24,

    /// <summary>The master tenant set a school's data region.</summary>
    DataRegionChanged = 25,

    /// <summary>A school owner added a role.</summary>
    RoleCreated = 26,

    /// <summary>A school owner changed a role's name or rights.</summary>
    RoleChanged = 27,

    /// <summary>A school owner deleted a role.</summary>
    RoleDeleted = 28,

    /// <summary>The master tenant issued an invoice for a school's subscription.</summary>
    InvoiceCreated = 29,

    /// <summary>The master tenant voided an open invoice.</summary>
    InvoiceVoided = 30,

    /// <summary>The master tenant recorded a payment against an invoice.</summary>
    PaymentRecorded = 31,

    /// <summary>The master tenant set or cleared a school's own tax rate.</summary>
    SchoolTaxRateChanged = 32,

    /// <summary>The master tenant added a school (and its first administrator, audited as <see cref="UserCreated"/>).</summary>
    SchoolCreated = 33,

    /// <summary>An account was created (for example a new school's first administrator).</summary>
    UserCreated = 34,

    /// <summary>A user changed their password (including replacing a one-time password).</summary>
    PasswordChanged = 35,

    /// <summary>The master tenant suspended, reactivated, extended or changed a school's subscription or its modules.</summary>
    SubscriptionChanged = 36,

    /// <summary>A school administrator asked for an add-on module.</summary>
    AddOnRequested = 37,

    /// <summary>The master tenant approved or rejected an add-on request.</summary>
    AddOnRequestDecided = 38,

    /// <summary>The daily lifecycle job found an invoice unpaid after its due date.</summary>
    InvoiceMarkedOverdue = 39,

    /// <summary>The master tenant changed a school's name or domain.</summary>
    SchoolProfileChanged = 40,

    /// <summary>The master tenant added a campus to a school.</summary>
    CampusCreated = 41,

    /// <summary>The master tenant changed a campus's name or code.</summary>
    CampusUpdated = 42,

    /// <summary>The master tenant deleted a campus (it is kept in the table).</summary>
    CampusDeleted = 43,

    /// <summary>The master tenant deleted a school (it is kept in the table and hidden everywhere).</summary>
    SchoolDeleted = 44,

    /// <summary>The school administrator changed the campus code prefix settings.</summary>
    CampusSettingsChanged = 45,

    /// <summary>The school administrator added a person (principal, teacher or staff) to the school.</summary>
    UserDetailsCreated = 46,

    /// <summary>The master tenant approved a school request, which created the school.</summary>
    SchoolRequestApproved = 47,

    /// <summary>The master tenant rejected a school request.</summary>
    SchoolRequestRejected = 48,

    /// <summary>The school administrator changed a person (principal, teacher or staff) of the school.</summary>
    UserDetailsUpdated = 49,

    /// <summary>The school administrator deleted a person of the school.</summary>
    UserDetailsDeleted = 50,

    /// <summary>The school's public page text was saved (by its administrator or the master tenant).</summary>
    PublicPageProfileChanged = 51,

    /// <summary>The school's public page was published.</summary>
    PublicPagePublished = 52,

    /// <summary>The school's public page was unpublished.</summary>
    PublicPageUnpublished = 53,

    /// <summary>The school's curricula on its public page were replaced.</summary>
    SchoolCurriculaChanged = 54,

    /// <summary>A facility on the school's public page was added, changed or removed.</summary>
    SchoolFacilityChanged = 55,

    /// <summary>A photo was added to the school's gallery.</summary>
    SchoolPhotoUploaded = 56,

    /// <summary>A gallery photo's caption, order or image was changed.</summary>
    SchoolPhotoChanged = 57,

    /// <summary>A gallery photo was deleted (kept in the table).</summary>
    SchoolPhotoDeleted = 58,

    /// <summary>A class offering was added, changed or deleted.</summary>
    ClassOfferingChanged = 59,

    /// <summary>An academic year or one of its terms was added, changed or deleted.</summary>
    AcademicYearChanged = 60,

    /// <summary>A campus shift was added, changed or deleted.</summary>
    ShiftChanged = 61,

    /// <summary>A holiday or an event on the school calendar was added, changed or deleted.</summary>
    SchoolCalendarChanged = 62,

    /// <summary>The school's registration and contact details were changed.</summary>
    SchoolDetailsChanged = 63,

    /// <summary>A signed-in master tenant user used the master bypass of the tenant filters on an API request (ADR-026).</summary>
    MasterTenantAccess = 64,

    /// <summary>A protected personal field was decrypted for one record (SEC-CRYPTO, ADR-004). Never records the value.</summary>
    FieldUnmasked = 65,

    /// <summary>A period lock's cutoff was set or moved, or a temporary unlock was granted or ended (EDP-6).</summary>
    PeriodLockChanged = 66,

    /// <summary>A staff clearance was recorded or its status changed (EDP-53).</summary>
    StaffClearanceChanged = 67,

    /// <summary>A staff member's regional staff id or bank account (IBAN) was set. Never records the value (EDP-52).</summary>
    StaffSecureDetailsChanged = 68,
    /// <summary>A serialized asset was registered, issued, returned or retired (EDP-68).</summary>
    InventoryChanged = 69,
    /// <summary>A library title, copy or loan was added, issued, returned or written off (EDP-67).</summary>
    LibraryChanged = 70,

    /// <summary>A staff member's salary change was requested, approved or rejected (EDP-52). Never records the amount.</summary>
    StaffSalaryChanged = 71,

    /// <summary>A club was added, changed, or a student was put on or taken off its roster (EDP-62).</summary>
    ClubChanged = 72,

    /// <summary>An achievement of a student was logged (EDP-62). Never records the remarks.</summary>
    StudentAchievementRecorded = 73,

    /// <summary>Someone asked for a password reset link. Never records the identifier or the address it was sent to (EDP-51).</summary>
    PasswordResetRequested = 74,

    /// <summary>A password was reset with an emailed link (EDP-51). Never records the password or the token.</summary>
    PasswordReset = 75,

    /// <summary>A leave application was approved or rejected (EDP-57). Never records the reason or remarks.</summary>
    LeaveDecided = 76,

    /// <summary>An employee loan was approved or rejected (EDP-58). Never records the amount or the reason.</summary>
    EmployeeLoanDecided = 77,

    /// <summary>A teacher was named the homeroom teacher of a section (EDP-63). Records the section's id, never the teacher's name.</summary>
    HomeroomAssigned = 78,

    /// <summary>A saved attendance register was locked or unlocked (EDP-34). Records the register's id; an unlock's reason is kept in the lock history, not here.</summary>
    AttendanceRegisterLockChanged = 79,

    /// <summary>A fee invoice was voided (EDP-41). Records the invoice's id, never the reason or the student.</summary>
    FeeInvoiceVoided = 80,

    /// <summary>A dual-payment sync conflict was resolved (EDP-22). Records the conflict's id and the resolution, never the reason.</summary>
    SyncConflictResolved = 81,

    /// <summary>An approved payroll run was marked as disbursed (EDP-59). Records the run's id, never the amounts or the bank accounts.</summary>
    PayrollRunDisbursed = 82,
    /// <summary>A person's identity number was verified against the document (EDP-27). Never records the number.</summary>
    IdentityNumberVerified = 83,

    /// <summary>A verified identity number was changed or removed by an administrator or the Principal, with a reason (EDP-27). Records the reason and the masked values only, never the number.</summary>
    IdentityNumberOverridden = 84,

    /// <summary>The student directory was exported as CSV (EDP-30). Records the number of rows only, never the names.</summary>
    StudentDirectoryExported = 85,

    /// <summary>A hostel out-pass was refused because the guardian may not collect the boarder (EDP-89). Records the boarder's or the pass's id, never the guardian's name or the reason.</summary>
    HostelOutPassRefused = 86,

    /// <summary>A student was put in a household by hand (EDP-31). Records the student's and the household's ids, never the reason.</summary>
    HouseholdStudentLinked = 87,

    /// <summary>A student was taken out of a household (EDP-31). Records the student's and the household's ids, never the reason.</summary>
    HouseholdStudentUnlinked = 88,

    /// <summary>An approved mark sheet was opened for correction again (EDP-36). Records the sheet's id and the reason.</summary>
    MarkSheetReopened = 89,

    /// <summary>The results of a published exam term were taken back (EDP-37). Records the term's id and the reason.</summary>
    ExamTermUnpublished = 90,

    /// <summary>A fee invoice's late fine was waived (EDP-41). Records the invoice's id, never the reason or the student.</summary>
    FeeLateFineWaived = 91,

    /// <summary>A change of a staff member's bank account was approved or rejected (EDP-52). Records the request's id, never the account.</summary>
    StaffIbanChangeDecided = 92,

    /// <summary>A student's profile was edited; the details name the changed fields, never their values.</summary>
    StudentProfileUpdated = 93,

    /// <summary>A loan balance was settled early or deducted at exit (EDP-58). Records the loan's id, never the amount or the note.</summary>
    EmployeeLoanSettled = 94,

    /// <summary>The dashboard figures were exported (EDP-50). Records the format and the number of cards, never the figures.</summary>
    DashboardExported = 95,

    /// <summary>The master tenant added or removed a clearance a country pack requires (EDP-53). Records the row's id.</summary>
    ClearanceRequirementChanged = 96,

    /// <summary>An MCP access token was created (ADR-029). Records the token's id, never the token.</summary>
    McpTokenCreated = 97,

    /// <summary>An MCP access token was revoked (ADR-029). Records the token's id.</summary>
    McpTokenRevoked = 98,

    /// <summary>A switch for AI tool access was changed (ADR-029): the global one, a school's own, or a school's block.</summary>
    McpSettingChanged = 99,

    /// <summary>A known access token was refused: expired, revoked or its account can no longer use it.</summary>
    McpTokenRejected = 100,

    /// <summary>A valid token was refused because AI tool access is off for the school.</summary>
    McpAccessRefused = 101,

    /// <summary>An AI tool was called.</summary>
    McpToolCalled = 102,
}
