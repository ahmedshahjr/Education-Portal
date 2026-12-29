using EducationPortal.Domain.Enums;

namespace EducationPortal.Application.StaffProfiles.Dtos;

/// <summary>One row of the staff directory (EDP-52). Track-specific fields are filled only for their own track.</summary>
public record StaffProfileListItemDto
{
    public Guid Id { get; init; }

    /// <summary>The person's public id (UserDetails). Enquiry officers and other person-keyed records use it.</summary>
    public Guid PersonId { get; init; }

    public string EmployeeCode { get; init; } = string.Empty;

    public string FirstName { get; init; } = string.Empty;

    public string LastName { get; init; } = string.Empty;

    public StaffTrack Track { get; init; }

    public Guid CampusId { get; init; }

    public string CampusName { get; init; } = string.Empty;

    /// <summary>The person's phone number, for the directory search.</summary>
    public string? Phone { get; init; }

    public StaffContractType ContractType { get; init; }

    public NonTeachingDepartment? Department { get; init; }

    public int? MaxWeeklyPeriods { get; init; }

    public IReadOnlyList<TeachingSubject> SubjectSpecialisations { get; init; } = [];

    public DateOnly JoiningDate { get; init; }

    public StaffEmploymentStatus Status { get; init; }

    public StaffComplianceStatus Compliance { get; init; }

    /// <summary>The photo's version, or <c>null</c> when the person has none.</summary>
    public string? PhotoVersion { get; init; }
}

/// <summary>A section whose homeroom teacher is this staff member.</summary>
public record HomeroomSectionDto
{
    public ClassLevel ClassLevel { get; init; }

    public string Section { get; init; } = string.Empty;

    public string AcademicYear { get; init; } = string.Empty;
}

/// <summary>A staff member's full profile (EDP-52).</summary>
public record StaffProfileDto
{
    public Guid Id { get; init; }

    /// <summary>The person's public id (UserDetails). Clearances and exits are recorded against it.</summary>
    public Guid PersonId { get; init; }

    public string EmployeeCode { get; init; } = string.Empty;

    public string FirstName { get; init; } = string.Empty;

    public string LastName { get; init; } = string.Empty;

    public Guid CampusId { get; init; }

    public string CampusName { get; init; } = string.Empty;

    public StaffTrack Track { get; init; }

    public StaffContractType ContractType { get; init; }

    public DateOnly DateOfBirth { get; init; }

    public DateOnly JoiningDate { get; init; }

    public string? HighestQualification { get; init; }

    public int? MaxWeeklyPeriods { get; init; }

    public bool? SubstituteEligible { get; init; }

    /// <summary>The grade levels a teacher may be assigned to (teaching profiles only).</summary>
    public IReadOnlyList<ClassLevel> EligibleGradeLevels { get; init; } = [];

    /// <summary>The subjects a teacher specialises in (teaching profiles only), from the fixed catalogue.</summary>
    public IReadOnlyList<TeachingSubject> SubjectSpecialisations { get; init; } = [];

    public NonTeachingDepartment? Department { get; init; }

    public string? Designation { get; init; }

    public string? PhotoVersion { get; init; }

    public string? BiometricPin { get; init; }

    public string? Certifications { get; init; }

    public IReadOnlyList<HomeroomSectionDto> HomeroomSections { get; init; } = [];

    public ShiftRoster? ShiftRoster { get; init; }

    /// <summary>The last four characters of the regional staff id. The id itself is never returned (SEC-CRYPTO).</summary>
    public string? RegionalStaffIdLast4 { get; init; }

    /// <summary>The last four characters of the IBAN. The account itself is never returned (SEC-PII).</summary>
    public string? IbanLast4 { get; init; }

    /// <summary>The current monthly salary, set only by an approved salary change (View right on HR &amp; Payroll).</summary>
    public decimal? MonthlySalary { get; init; }

    /// <summary>The monthly allowance paid on top of basic pay (zero when none). Set with the Edit right on HR &amp; Payroll.</summary>
    public decimal MonthlyAllowance { get; init; }
}

/// <summary>One bank account change request (EDP-52). The account is never returned, only its last four characters.</summary>
public record IbanChangeDto
{
    public Guid Id { get; init; }

    public string IbanLast4 { get; init; } = string.Empty;

    public IbanChangeStatus Status { get; init; }

    public DateTimeOffset RequestedAt { get; init; }

    public DateTimeOffset? DecidedAt { get; init; }
}
