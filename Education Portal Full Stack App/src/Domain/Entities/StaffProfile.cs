using EducationPortal.Domain.Common;
using EducationPortal.Domain.Enums;

namespace EducationPortal.Domain.Entities;

/// <summary>
/// The employment record of a person of the school (the table <c>StaffProfiles</c>, EDP-52). One profile per person, on
/// exactly one track: a teaching profile carries the qualification, the weekly period cap and the substitute flag; a
/// non-teaching profile carries the department, designation and shift roster. The other track's fields stay empty. Owned by
/// the school (<see cref="SchoolId"/>) and covered by the tenant query filter (SEC-AUTHZ-03).
/// </summary>
public class StaffProfile : BaseAuditableEntity, ITenantOwned
{
    public const int EmployeeCodeMaxLength = 20;
    public const int QualificationMaxLength = 100;
    public const int DesignationMaxLength = 100;
    public const int MinAge = 18;
    public const int MinWeeklyPeriodLimit = 1;
    public const int MaxWeeklyPeriodLimit = 45;
    public const int RegionalStaffIdMaxLength = 30;
    public const int EncryptedValueMaxLength = 512;
    public const int IbanMaxLength = 34;
    public const int BlindIndexLength = 64;
    public const int BiometricPinMaxLength = 20;
    public const int CertificationsMaxLength = 500;

    private StaffProfile()
    {
        // For EF Core.
        EmployeeCode = string.Empty;
    }

    private StaffProfile(int schoolId, int userDetailsId, int campusId, string employeeCode, StaffTrack track, StaffContractType contractType, DateOnly dateOfBirth, DateOnly joiningDate)
    {
        SchoolId = schoolId;
        UserDetailsId = userDetailsId;
        CampusId = campusId;
        EmployeeCode = employeeCode;
        Track = track;
        ContractType = contractType;
        DateOfBirth = dateOfBirth;
        JoiningDate = joiningDate;
    }

    /// <summary>
    /// Creates a teaching profile. The person must be at least 18 on <paramref name="today"/>, and the weekly period cap is
    /// 1 to 45.
    /// </summary>
    public static StaffProfile CreateTeaching(
        int schoolId,
        int userDetailsId,
        int campusId,
        string employeeCode,
        StaffContractType contractType,
        DateOnly dateOfBirth,
        DateOnly joiningDate,
        DateOnly today,
        string highestQualification,
        int maxWeeklyPeriods,
        bool substituteEligible,
        IEnumerable<ClassLevel>? eligibleGradeLevels = null,
        IEnumerable<TeachingSubject>? subjectSpecialisations = null)
    {
        var profile = Create(schoolId, userDetailsId, campusId, employeeCode, StaffTrack.Teaching, contractType, dateOfBirth, joiningDate, today);
        profile.SetTeachingDetails(highestQualification, maxWeeklyPeriods, substituteEligible, eligibleGradeLevels ?? [], subjectSpecialisations ?? []);
        return profile;
    }

    /// <summary>
    /// Changes the contract and dates of a profile. The person must still be at least 18 on <paramref name="today"/>. The
    /// person, campus, employee code and track never change.
    /// </summary>
    public void UpdateEmployment(StaffContractType contractType, DateOnly dateOfBirth, DateOnly joiningDate, DateOnly today)
    {
        EnsureValidEmployment(contractType, dateOfBirth, today);
        ContractType = contractType;
        DateOfBirth = dateOfBirth;
        JoiningDate = joiningDate;
    }

    /// <summary>Sets the fields of a teaching profile. The weekly period cap is 1 to 45.</summary>
    public void SetTeachingDetails(
        string highestQualification,
        int maxWeeklyPeriods,
        bool substituteEligible,
        IEnumerable<ClassLevel> eligibleGradeLevels,
        IEnumerable<TeachingSubject> subjectSpecialisations)
    {
        if (Track != StaffTrack.Teaching)
        {
            throw new InvalidOperationException("Only a teaching profile has teaching details.");
        }

        ArgumentException.ThrowIfNullOrWhiteSpace(highestQualification);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(highestQualification.Trim().Length, QualificationMaxLength, nameof(highestQualification));
        ArgumentOutOfRangeException.ThrowIfLessThan(maxWeeklyPeriods, MinWeeklyPeriodLimit, nameof(maxWeeklyPeriods));
        ArgumentOutOfRangeException.ThrowIfGreaterThan(maxWeeklyPeriods, MaxWeeklyPeriodLimit, nameof(maxWeeklyPeriods));

        HighestQualification = highestQualification.Trim();
        MaxWeeklyPeriods = maxWeeklyPeriods;
        SubstituteEligible = substituteEligible;
        SetEligibleGradeLevels(eligibleGradeLevels);
        SetSubjectSpecialisations(subjectSpecialisations);
    }

    /// <summary>Replaces the eligible grade levels of a teaching profile. Each level may appear once and must be a defined level.</summary>
    public void SetEligibleGradeLevels(IEnumerable<ClassLevel> levels)
    {
        ArgumentNullException.ThrowIfNull(levels);
        if (Track != StaffTrack.Teaching)
        {
            throw new InvalidOperationException("Only a teaching profile has eligible grade levels.");
        }

        var list = levels.ToList();
        if (list.Distinct().Count() != list.Count)
        {
            throw new ArgumentException("A grade level can be listed only once.", nameof(levels));
        }

        foreach (var level in list)
        {
            ArgumentOutOfRangeException.ThrowIfNotEqual(Enum.IsDefined(level), true, nameof(levels));
        }

        _eligibleGradeLevels.Clear();
        _eligibleGradeLevels.AddRange(list);
    }

    /// <summary>Replaces the subject specialisations of a teaching profile. Each subject may appear once and must be a catalogue subject.</summary>
    public void SetSubjectSpecialisations(IEnumerable<TeachingSubject> subjects)
    {
        ArgumentNullException.ThrowIfNull(subjects);
        if (Track != StaffTrack.Teaching)
        {
            throw new InvalidOperationException("Only a teaching profile has subject specialisations.");
        }

        var list = subjects.ToList();
        if (list.Distinct().Count() != list.Count)
        {
            throw new ArgumentException("A subject can be listed only once.", nameof(subjects));
        }

        foreach (var subject in list)
        {
            ArgumentOutOfRangeException.ThrowIfNotEqual(Enum.IsDefined(subject), true, nameof(subjects));
        }

        _subjectSpecialisations.Clear();
        _subjectSpecialisations.AddRange(list);
    }

    /// <summary>Creates a non-teaching profile. The person must be at least 18 on <paramref name="today"/>.</summary>
    public static StaffProfile CreateNonTeaching(
        int schoolId,
        int userDetailsId,
        int campusId,
        string employeeCode,
        StaffContractType contractType,
        DateOnly dateOfBirth,
        DateOnly joiningDate,
        DateOnly today,
        NonTeachingDepartment department,
        string designation,
        ShiftRoster shiftRoster)
    {
        var profile = Create(schoolId, userDetailsId, campusId, employeeCode, StaffTrack.NonTeaching, contractType, dateOfBirth, joiningDate, today);
        profile.SetNonTeachingDetails(department, designation, shiftRoster);
        return profile;
    }

    /// <summary>Sets the number the person is enrolled under on the attendance device; blank removes it.</summary>
    public void SetBiometricPin(string? pin)
    {
        var value = Trimmed(pin);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(value?.Length ?? 0, BiometricPinMaxLength, nameof(pin));
        if (value is not null && !value.All(char.IsAsciiDigit))
        {
            throw new ArgumentException("A biometric PIN has digits only.", nameof(pin));
        }

        BiometricPin = value;
    }

    /// <summary>Sets a teacher's certifications; blank removes them.</summary>
    public void SetCertifications(string? certifications)
    {
        if (Track != StaffTrack.Teaching)
        {
            throw new InvalidOperationException("Only a teaching profile has certifications.");
        }

        var value = Trimmed(certifications);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(value?.Length ?? 0, CertificationsMaxLength, nameof(certifications));
        Certifications = value;
    }

    private static string? Trimmed(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    /// <summary>Sets the fields of a non-teaching profile.</summary>
    public void SetNonTeachingDetails(NonTeachingDepartment department, string designation, ShiftRoster shiftRoster)
    {
        if (Track != StaffTrack.NonTeaching)
        {
            throw new InvalidOperationException("Only a non-teaching profile has a department.");
        }

        ArgumentException.ThrowIfNullOrWhiteSpace(designation);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(designation.Trim().Length, DesignationMaxLength, nameof(designation));
        if (!Enum.IsDefined(department))
        {
            throw new ArgumentOutOfRangeException(nameof(department));
        }

        if (!Enum.IsDefined(shiftRoster))
        {
            throw new ArgumentOutOfRangeException(nameof(shiftRoster));
        }

        Department = department;
        Designation = designation.Trim();
        ShiftRoster = shiftRoster;
    }

    private static StaffProfile Create(
        int schoolId,
        int userDetailsId,
        int campusId,
        string employeeCode,
        StaffTrack track,
        StaffContractType contractType,
        DateOnly dateOfBirth,
        DateOnly joiningDate,
        DateOnly today)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(schoolId);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(userDetailsId);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(campusId);
        ArgumentException.ThrowIfNullOrWhiteSpace(employeeCode);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(employeeCode.Length, EmployeeCodeMaxLength, nameof(employeeCode));
        EnsureValidEmployment(contractType, dateOfBirth, today);

        return new StaffProfile(schoolId, userDetailsId, campusId, employeeCode, track, contractType, dateOfBirth, joiningDate);
    }

    private static void EnsureValidEmployment(StaffContractType contractType, DateOnly dateOfBirth, DateOnly today)
    {
        if (!Enum.IsDefined(contractType))
        {
            throw new ArgumentOutOfRangeException(nameof(contractType));
        }

        if (dateOfBirth > today.AddYears(-MinAge))
        {
            throw new ArgumentException($"A staff member is at least {MinAge} years old.", nameof(dateOfBirth));
        }
    }

    public string? BiometricPin { get; private set; }

    public string? Certifications { get; private set; }

    public int SchoolId { get; private set; }

    /// <summary>The person (<see cref="UserDetails"/>) this profile belongs to. One profile per person.</summary>
    public int UserDetailsId { get; private set; }

    /// <summary>The primary campus of the staff member.</summary>
    public int CampusId { get; private set; }

    /// <summary>The employee code, unique within the school, for example <c>EMP-0002-0001</c>.</summary>
    public string EmployeeCode { get; private set; }

    public StaffTrack Track { get; private set; }

    public StaffContractType ContractType { get; private set; }

    public DateOnly DateOfBirth { get; private set; }

    public DateOnly JoiningDate { get; private set; }

    /// <summary>Teaching track: the highest qualification.</summary>
    public string? HighestQualification { get; private set; }

    /// <summary>Teaching track: the weekly period cap, 1 to 45.</summary>
    public int? MaxWeeklyPeriods { get; private set; }

    /// <summary>Teaching track: whether the teacher can cover for absent colleagues.</summary>
    public bool? SubstituteEligible { get; private set; }

    private readonly List<ClassLevel> _eligibleGradeLevels = [];

    private readonly List<TeachingSubject> _subjectSpecialisations = [];

    /// <summary>The subjects a teacher specialises in (teaching profiles only; each subject once).</summary>
    public IReadOnlyList<TeachingSubject> SubjectSpecialisations => _subjectSpecialisations.AsReadOnly();

    /// <summary>The grade levels a teacher may be assigned to (teaching profiles only; each level once).</summary>
    public IReadOnlyList<ClassLevel> EligibleGradeLevels => _eligibleGradeLevels.AsReadOnly();

    /// <summary>Non-teaching track: the department.</summary>
    public NonTeachingDepartment? Department { get; private set; }

    /// <summary>Non-teaching track: the job title.</summary>
    public string? Designation { get; private set; }

    /// <summary>Non-teaching track: the shift roster.</summary>
    public ShiftRoster? ShiftRoster { get; private set; }

    /// <summary>The regional staff id, encrypted at rest (SEC-CRYPTO, EDP-4). Null until it is recorded.</summary>
    public string? RegionalStaffIdEncrypted { get; private set; }

    /// <summary>The last four characters of the regional staff id, the only part shown after saving.</summary>
    public string? RegionalStaffIdLast4 { get; private set; }

    /// <summary>The bank account (IBAN), encrypted at rest. Null until it is recorded.</summary>
    public string? IbanEncrypted { get; private set; }

    /// <summary>The last four characters of the IBAN, the only part shown after saving.</summary>
    public string? IbanLast4 { get; private set; }

    /// <summary>A keyed, school-salted hash of the IBAN, used to refuse the same account for two staff members (ADR-026).</summary>
    public string? IbanBlindIndex { get; private set; }

    /// <summary>A keyed, school-salted hash of the regional staff id, used to refuse the same id for two staff members.</summary>
    public string? RegionalStaffIdBlindIndex { get; private set; }

    /// <summary>Records the regional staff id, already encrypted, with its last four characters and blind index.</summary>
    public void SetRegionalStaffId(string encrypted, string last4, string blindIndex)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(blindIndex);
        ArgumentException.ThrowIfNullOrWhiteSpace(encrypted);
        ArgumentException.ThrowIfNullOrWhiteSpace(last4);
        RegionalStaffIdEncrypted = encrypted;
        RegionalStaffIdLast4 = last4;
        RegionalStaffIdBlindIndex = blindIndex;
    }

    /// <summary>Records the IBAN, already encrypted, with its last four characters and blind index.</summary>
    public void SetIban(string encrypted, string last4, string blindIndex)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(encrypted);
        ArgumentException.ThrowIfNullOrWhiteSpace(last4);
        ArgumentException.ThrowIfNullOrWhiteSpace(blindIndex);
        IbanEncrypted = encrypted;
        IbanLast4 = last4;
        IbanBlindIndex = blindIndex;
    }

    /// <summary>The current monthly salary, set only by an approved salary change (EDP-52). Null until one is approved.</summary>
    public decimal? MonthlySalary { get; private set; }

    /// <summary>The monthly allowance added to basic pay in each payroll run (EDP-59). Zero when none is set.</summary>
    public decimal MonthlyAllowance { get; private set; }

    /// <summary>Sets the monthly allowance. Zero removes it; the amount is at most <see cref="StaffSalaryChange.MaxAmount"/>.</summary>
    public void SetMonthlyAllowance(decimal amount)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(amount);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(amount, (decimal)StaffSalaryChange.MaxAmount, nameof(amount));
        MonthlyAllowance = decimal.Round(amount, 2);
    }

    /// <summary>Sets the monthly salary. Called only when a salary change is approved.</summary>
    public void SetMonthlySalary(decimal amount)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(amount);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(amount, (decimal)StaffSalaryChange.MaxAmount, nameof(amount));
        MonthlySalary = decimal.Round(amount, 2);
    }
}
