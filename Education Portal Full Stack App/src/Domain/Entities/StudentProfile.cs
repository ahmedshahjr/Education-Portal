using EducationPortal.Domain.Common;
using EducationPortal.Domain.Enums;
using EducationPortal.Domain.ValueObjects;

namespace EducationPortal.Domain.Entities;

/// <summary>
/// A student's admission form (the table <c>StudentProfiles</c>): the basic fields of a Pakistani school's admission form,
/// on top of the student's name and phone in <see cref="UserDetails"/>. One profile per student. Owned by the school
/// (<see cref="SchoolId"/>) and covered by the tenant query filter (SEC-AUTHZ-03).
/// </summary>
/// <remarks>
/// Not in this profile, on purpose: the B-Form or CNIC number, blood group, religion and medical notes. They are personal
/// data of a special category or government identifiers, and they wait for the column-encryption decision
/// (SEC-CRYPTO-04, student-data-privacy).
/// </remarks>
public class StudentProfile : BaseAuditableEntity, ITenantOwned
{
    public const int FatherNameMaxLength = 100;
    public const int NationalityMaxLength = 60;
    public const int AddressMaxLength = 300;
    public const int CityMaxLength = 100;
    public const int ClassMaxLength = 50;
    public const int PreviousSchoolMaxLength = 200;

    /// <summary>The encrypted number: base64 of a 12-byte nonce, a 16-byte tag and the number.</summary>
    public const int IdentityNumberEncryptedMaxLength = 128;

    public const int IdentityNumberMaskedMaxLength = 32;

    /// <summary>The youngest and oldest age, in whole years on the admission date, that the portal accepts.</summary>
    public const int MinimumAgeYears = 3;
    public const int MaximumAgeYears = 30;

    /// <summary>How many days after today an admission date may be (a student can be admitted for next year).</summary>
    public const int MaximumAdmissionDaysAhead = 366;

    /// <summary>Where the student stands. A new student is Active; see <see cref="MoveTo"/> for the changes allowed.</summary>
    public StudentStatus Status { get; private set; } = StudentStatus.Active;

    private StudentProfile()
    {
        // For EF Core.
        FatherName = string.Empty;
        Nationality = string.Empty;
        Address = string.Empty;
        City = string.Empty;
        ClassApplied = string.Empty;
        GuardianPhone = string.Empty;
        UserDetails = null!;
    }

    private StudentProfile(UserDetails person, StudentAdmissionDetails details)
    {
        SchoolId = person.SchoolId;
        UserDetails = person;
        DateOfBirth = details.DateOfBirth;
        Gender = details.Gender;
        FatherName = details.FatherName;
        Nationality = details.Nationality;
        Address = details.Address;
        City = details.City;
        ClassApplied = details.ClassApplied;
        PreviousSchool = details.PreviousSchool;
        GuardianPhone = details.GuardianPhone;
        AdmissionDate = details.AdmissionDate;
    }

    /// <summary>True when the student may move from the current status to <paramref name="to"/>.</summary>
    /// <remarks>Active and Suspended can move between each other and leave; Withdrawn, TransferredOut and Graduated are final. A student graduates only through <see cref="Graduate"/>.</remarks>
    public bool CanMoveTo(StudentStatus to) => (Status, to) switch
    {
        (StudentStatus.Active, StudentStatus.Suspended) => true,
        (StudentStatus.Suspended, StudentStatus.Active) => true,
        (StudentStatus.Active or StudentStatus.Suspended, StudentStatus.Withdrawn or StudentStatus.TransferredOut) => true,
        _ => false,
    };

    /// <summary>
    /// Moves the student to <paramref name="to"/> and returns the history entry. The reason is required; the effective date is
    /// not before the admission date. Throws <see cref="InvalidOperationException"/> when the move is not allowed (see <see cref="CanMoveTo"/>).
    /// </summary>
    public StudentStatusChange MoveTo(StudentStatus to, string reason, DateOnly effectiveDate)
    {
        if (!CanMoveTo(to))
        {
            throw new InvalidOperationException($"A student cannot move from {Status} to {to}.");
        }

        if (string.IsNullOrWhiteSpace(reason) || reason.Trim().Length > StudentStatusChange.ReasonMaxLength)
        {
            throw new ArgumentOutOfRangeException(nameof(reason));
        }

        if (effectiveDate < AdmissionDate)
        {
            throw new ArgumentOutOfRangeException(nameof(effectiveDate), "The effective date cannot be before the admission date.");
        }

        var change = StudentStatusChange.Create(SchoolId, UserDetailsId, Status, to, reason, effectiveDate);
        Status = to;
        return change;
    }

    /// <summary>
    /// Marks the student graduated at a year-end promotion and returns the history entry, or <c>null</c> when the student has
    /// already left. Graduation is final.
    /// </summary>
    public StudentStatusChange? Graduate(string reason, DateOnly effectiveDate)
    {
        if (Status is not (StudentStatus.Active or StudentStatus.Suspended))
        {
            return null;
        }

        var on = effectiveDate < AdmissionDate ? AdmissionDate : effectiveDate;
        var change = StudentStatusChange.Create(SchoolId, UserDetailsId, Status, StudentStatus.Graduated, reason, on);
        Status = StudentStatus.Graduated;
        return change;
    }

    /// <summary>
    /// Replaces the details of the admission form, under the same rules as <see cref="Create"/>. The admission date and the
    /// class applied for are part of the admission and stay as they are.
    /// </summary>
    public void Correct(StudentAdmissionDetails details, DateOnly today)
    {
        ArgumentNullException.ThrowIfNull(details);
        var values = Validated(details with { AdmissionDate = AdmissionDate, ClassApplied = ClassApplied }, today);

        DateOfBirth = values.DateOfBirth;
        Gender = values.Gender;
        FatherName = values.FatherName;
        Nationality = values.Nationality;
        Address = values.Address;
        City = values.City;
        PreviousSchool = values.PreviousSchool;
        GuardianPhone = values.GuardianPhone;
    }

    /// <summary>
    /// Creates the admission form of a student. The person must be of type <see cref="UserType.Student"/>. The student is
    /// <see cref="MinimumAgeYears"/> to <see cref="MaximumAgeYears"/> years old on the admission date; the birth date is
    /// not after <paramref name="today"/>; the admission date is not before the birth date and at most
    /// <see cref="MaximumAdmissionDaysAhead"/> days after <paramref name="today"/>. Text is trimmed; a blank previous school
    /// is stored as <c>null</c>.
    /// </summary>
    public static StudentProfile Create(UserDetails person, StudentAdmissionDetails details, DateOnly today)
    {
        ArgumentNullException.ThrowIfNull(person);
        ArgumentNullException.ThrowIfNull(details);

        if (person.UserType != UserType.Student)
        {
            throw new ArgumentException("Only a person of type Student can have an admission form.", nameof(person));
        }

        return new StudentProfile(person, Validated(details, today));
    }

    /// <summary>The details trimmed and checked. Throws when one of them breaks a rule of the admission form.</summary>
    private static StudentAdmissionDetails Validated(StudentAdmissionDetails details, DateOnly today)
    {
        if (!Enum.IsDefined(details.Gender))
        {
            throw new ArgumentOutOfRangeException(nameof(details));
        }

        var values = new StudentAdmissionDetails(
            details.DateOfBirth,
            details.Gender,
            Required(details.FatherName, FatherNameMaxLength, nameof(details.FatherName)),
            Required(details.Nationality, NationalityMaxLength, nameof(details.Nationality)),
            Required(details.Address, AddressMaxLength, nameof(details.Address)),
            Required(details.City, CityMaxLength, nameof(details.City)),
            Required(details.ClassApplied, ClassMaxLength, nameof(details.ClassApplied)),
            Optional(details.PreviousSchool, PreviousSchoolMaxLength, nameof(details.PreviousSchool)),
            Phone(details.GuardianPhone),
            details.AdmissionDate);

        if (values.DateOfBirth > today)
        {
            throw new ArgumentOutOfRangeException(nameof(details), "The date of birth cannot be in the future.");
        }

        if (values.AdmissionDate < values.DateOfBirth)
        {
            throw new ArgumentOutOfRangeException(nameof(details), "The admission date cannot be before the date of birth.");
        }

        if (values.AdmissionDate > today.AddDays(MaximumAdmissionDaysAhead))
        {
            throw new ArgumentOutOfRangeException(nameof(details), "The admission date is too far in the future.");
        }

        var age = AgeOn(values.DateOfBirth, values.AdmissionDate);
        if (age < MinimumAgeYears || age > MaximumAgeYears)
        {
            throw new ArgumentOutOfRangeException(nameof(details), $"The student must be {MinimumAgeYears} to {MaximumAgeYears} years old on the admission date.");
        }

        return values;
    }

    /// <summary>The age in whole years on <paramref name="on"/>.</summary>
    public static int AgeOn(DateOnly dateOfBirth, DateOnly on)
    {
        var age = on.Year - dateOfBirth.Year;
        if (on < dateOfBirth.AddYears(age))
        {
            age--;
        }

        return age;
    }

    private static string Required(string value, int maxLength, string name)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(value, name);
        var trimmed = value.Trim();
        ArgumentOutOfRangeException.ThrowIfGreaterThan(trimmed.Length, maxLength, name);
        return trimmed;
    }

    private static string? Optional(string? value, int maxLength, string name)
    {
        var trimmed = value?.Trim();
        if (string.IsNullOrEmpty(trimmed))
        {
            return null;
        }

        ArgumentOutOfRangeException.ThrowIfGreaterThan(trimmed.Length, maxLength, name);
        return trimmed;
    }

    private static string Phone(string value)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(value, nameof(StudentAdmissionDetails.GuardianPhone));
        var trimmed = value.Trim();
        if (!ContactRules.IsValidPhone(trimmed))
        {
            throw new ArgumentException("A phone number has 7 to 15 digits and an optional leading +.", nameof(StudentAdmissionDetails.GuardianPhone));
        }

        return trimmed;
    }

    public int SchoolId { get; private set; }

    /// <summary>The student's person record: the name and the student's own phone. One student, one profile.</summary>
    public int UserDetailsId { get; private set; }

    public UserDetails UserDetails { get; private set; }

    public DateOnly DateOfBirth { get; private set; }

    public Gender Gender { get; private set; }

    public string FatherName { get; private set; }

    public string Nationality { get; private set; }

    public string Address { get; private set; }

    public string City { get; private set; }

    /// <summary>The class the student is applying for, for example <c>Class 5</c>.</summary>
    public string ClassApplied { get; private set; }

    /// <summary>The school the student left, when the form gives one.</summary>
    public string? PreviousSchool { get; private set; }

    /// <summary>The parent or guardian's phone number.</summary>
    public string GuardianPhone { get; private set; }

    public DateOnly AdmissionDate { get; private set; }

    /// <summary>The identity document the school's country pack asked for, when one was recorded (EDP-27). Optional.</summary>
    public IdentityDocumentType? IdentityDocument { get; private set; }

    /// <summary>The identity number, encrypted with AES-256-GCM (EDP-4). Never returned by the API.</summary>
    public string? IdentityNumberEncrypted { get; private set; }

    /// <summary>The number as readers without the Unmask right see it (EDP-27), for example <c>******1234</c>.</summary>
    public string? IdentityNumberMasked { get; private set; }

    /// <summary>When the identity number was checked against the document (UTC). Null when it is not verified (EDP-27).</summary>
    public DateTimeOffset? IdentityVerifiedAt { get; private set; }

    /// <summary>The id of the user who verified the number. Never the number itself.</summary>
    public string? IdentityVerifiedBy { get; private set; }

    /// <summary>True once a user has verified the stored number. A verified number is read-only (EDP-27).</summary>
    public bool IsIdentityNumberVerified => IdentityVerifiedAt is not null;

    /// <summary>The household the student belongs to, when linked (EDP-31). At most one.</summary>
    public int? HouseholdId { get; private set; }

    public const int HouseholdLinkReasonMaxLength = 500;

    /// <summary>Why the student was last moved to a household (EDP-31). Required with every link.</summary>
    public string? HouseholdLinkReason { get; private set; }

    /// <summary>
    /// Links the student to a household of the same school, with the reason for the change. Replaces any earlier link. The
    /// reason is trimmed and required; the change is recorded by the change audit.
    /// </summary>
    public void AssignToHousehold(Household household, string reason)
    {
        ArgumentNullException.ThrowIfNull(household);
        if (household.SchoolId != SchoolId)
        {
            throw new ArgumentException("A household of another school cannot hold this student.", nameof(household));
        }

        ArgumentException.ThrowIfNullOrWhiteSpace(reason);
        var trimmed = reason.Trim();
        ArgumentOutOfRangeException.ThrowIfGreaterThan(trimmed.Length, HouseholdLinkReasonMaxLength, nameof(reason));

        HouseholdId = household.Id;
        HouseholdLinkReason = trimmed;
    }

    /// <summary>
    /// Takes the student out of their household, with the reason for the change (EDP-31). The reason is trimmed and required,
    /// the same as a link; the change is recorded by the change audit.
    /// </summary>
    public void RemoveFromHousehold(string reason)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(reason);
        var trimmed = reason.Trim();
        ArgumentOutOfRangeException.ThrowIfGreaterThan(trimmed.Length, HouseholdLinkReasonMaxLength, nameof(reason));

        HouseholdId = null;
        HouseholdLinkReason = trimmed;
    }

    /// <summary>Records the identity document with its number already encrypted by the caller.</summary>
    public void RecordIdentityDocument(IdentityDocumentType document, string encryptedNumber, string maskedNumber)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(encryptedNumber);
        IdentityDocument = document;
        IdentityNumberEncrypted = encryptedNumber;
        IdentityNumberMasked = maskedNumber;
        ClearIdentityVerification();
    }

    /// <summary>Removes the identity document of the student, and its verification with it (EDP-27).</summary>
    public void ClearIdentityDocument()
    {
        IdentityDocument = null;
        IdentityNumberEncrypted = null;
        IdentityNumberMasked = null;
        ClearIdentityVerification();
    }

    /// <summary>Marks the stored identity number as verified by the given user, at the given UTC time (EDP-27).</summary>
    public void VerifyIdentityNumber(string verifiedBy, DateTimeOffset verifiedAt)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(verifiedBy);
        if (IdentityNumberEncrypted is null)
        {
            throw new InvalidOperationException("The student has no identity number to verify.");
        }

        IdentityVerifiedAt = verifiedAt;
        IdentityVerifiedBy = verifiedBy;
    }

    private void ClearIdentityVerification()
    {
        IdentityVerifiedAt = null;
        IdentityVerifiedBy = null;
    }
}

/// <summary>The fields of an admission form, as the administrator enters them.</summary>
public sealed record StudentAdmissionDetails(
    DateOnly DateOfBirth,
    Gender Gender,
    string FatherName,
    string Nationality,
    string Address,
    string City,
    string ClassApplied,
    string? PreviousSchool,
    string GuardianPhone,
    DateOnly AdmissionDate);
