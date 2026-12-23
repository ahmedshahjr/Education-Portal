using EducationPortal.Domain.Common;
using EducationPortal.Domain.Enums;
using EducationPortal.Domain.ValueObjects;

namespace EducationPortal.Domain.Entities;

/// <summary>
/// A person of a school (the table <c>UserDetails</c>): a principal, a teacher or other staff, with the person's name and
/// contact. Owned by the school (<see cref="SchoolId"/>) and covered by the tenant query filter (SEC-AUTHZ-03). The
/// person is not yet linked to a sign-in account. A campus names its principal with one of these rows.
/// </summary>
public class UserDetails : BaseSoftDeletableEntity, ITenantOwned
{
    public const int NameMaxLength = 100;

    /// <summary>Room for the encrypted identity number (the envelope of the field encryption, EDP-4).</summary>
    public const int IdentityNumberEncryptedMaxLength = 128;

    public const int IdentityNumberMaskedMaxLength = 32;

    /// <summary>Room for the id of the user who verified the number (an Identity user id).</summary>
    public const int IdentityVerifiedByMaxLength = 450;

    private UserDetails()
    {
        // For EF Core.
        FirstName = string.Empty;
        LastName = string.Empty;
    }

    private UserDetails(int schoolId, string firstName, string? middleName, string lastName, UserType userType, string? phone)
    {
        SchoolId = schoolId;
        FirstName = firstName;
        MiddleName = middleName;
        LastName = lastName;
        UserType = userType;
        Phone = phone;
        PhoneE164 = ContactRules.NormalizeE164(phone);
    }

    /// <summary>
    /// Creates a person of the school. The first and last names are required; the middle name is optional. Every name is
    /// trimmed and at most 100 characters; a blank middle name is stored as <c>null</c>.
    /// </summary>
    public static UserDetails Create(int schoolId, string firstName, string? middleName, string lastName, UserType userType, string? phone)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(schoolId);
        var values = Validate(firstName, middleName, lastName, userType, phone);

        return new UserDetails(schoolId, values.FirstName, values.MiddleName, values.LastName, values.UserType, values.Phone);
    }

    /// <summary>
    /// Replaces the person's name, type and phone with the given ones, checked the same way as <see cref="Create"/>. A deleted
    /// person cannot be changed.
    /// </summary>
    public void Update(string firstName, string? middleName, string lastName, UserType userType, string? phone)
    {
        if (IsDeleted)
        {
            throw new InvalidOperationException("A deleted person cannot be changed.");
        }

        var values = Validate(firstName, middleName, lastName, userType, phone);
        FirstName = values.FirstName;
        MiddleName = values.MiddleName;
        LastName = values.LastName;
        UserType = values.UserType;
        Phone = values.Phone;
        PhoneE164 = ContactRules.NormalizeE164(values.Phone);
    }

    private static (string FirstName, string? MiddleName, string LastName, UserType UserType, string? Phone) Validate(
        string firstName,
        string? middleName,
        string lastName,
        UserType userType,
        string? phone)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(firstName);
        ArgumentException.ThrowIfNullOrWhiteSpace(lastName);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(firstName.Trim().Length, NameMaxLength, nameof(firstName));
        ArgumentOutOfRangeException.ThrowIfGreaterThan(lastName.Trim().Length, NameMaxLength, nameof(lastName));

        var trimmedMiddle = middleName?.Trim();
        if (!string.IsNullOrEmpty(trimmedMiddle))
        {
            ArgumentOutOfRangeException.ThrowIfGreaterThan(trimmedMiddle.Length, NameMaxLength, nameof(middleName));
        }

        if (!Enum.IsDefined(userType))
        {
            throw new ArgumentOutOfRangeException(nameof(userType));
        }

        var trimmedPhone = phone?.Trim();
        if (!string.IsNullOrEmpty(trimmedPhone) && !ContactRules.IsValidPhone(trimmedPhone))
        {
            throw new ArgumentException("A phone number has 7 to 15 digits and an optional leading +.", nameof(phone));
        }

        return (
            firstName.Trim(),
            string.IsNullOrEmpty(trimmedMiddle) ? null : trimmedMiddle,
            lastName.Trim(),
            userType,
            string.IsNullOrEmpty(trimmedPhone) ? null : trimmedPhone);
    }

    public int SchoolId { get; private set; }

    public string FirstName { get; private set; }

    /// <summary>The middle name, when the person has one.</summary>
    public string? MiddleName { get; private set; }

    public string LastName { get; private set; }

    public UserType UserType { get; private set; }

    public string? Phone { get; private set; }

    /// <summary>
    /// The phone number in E.164 form (<c>+</c> and digits), or null when the number is not international. Derived from
    /// <see cref="Phone"/> on every save; sign-in by phone looks it up within the school (EDP-51).
    /// </summary>
    public string? PhoneE164 { get; private set; }

    /// <summary>The national identity document of the person, when the school's country asks for one.</summary>
    public IdentityDocumentType? IdentityDocument { get; private set; }

    /// <summary>The encrypted number of <see cref="IdentityDocument"/>. Never stored in plain text (EDP-4).</summary>
    public string? IdentityNumberEncrypted { get; private set; }

    /// <summary>The number as readers without the Unmask right see it (EDP-27), for example <c>******1234</c>.</summary>
    public string? IdentityNumberMasked { get; private set; }

    /// <summary>When the identity number was checked against the document (UTC). Null when it is not verified (EDP-27).</summary>
    public DateTimeOffset? IdentityVerifiedAt { get; private set; }

    /// <summary>The id of the user who verified the number. Never the number itself.</summary>
    public string? IdentityVerifiedBy { get; private set; }

    /// <summary>True once a user has verified the stored number. A verified number is read-only (EDP-27).</summary>
    public bool IsIdentityNumberVerified => IdentityVerifiedAt is not null;

    /// <summary>The student's admission number, <c>ADM-CCCC-YYYY-NNNN</c>, set once when the student is admitted (EDP-29). Null for staff and for students who were not admitted through an enquiry.</summary>
    public string? AdmissionNumber { get; private set; }

    /// <summary>Sets the admission number of a student. It is set once, and only for a student who is not deleted.</summary>
    public void AssignAdmissionNumber(string number)
    {
        if (IsDeleted)
        {
            throw new InvalidOperationException("A deleted person cannot be changed.");
        }

        if (UserType != UserType.Student)
        {
            throw new InvalidOperationException("Only a student has an admission number.");
        }

        if (AdmissionNumber is not null)
        {
            throw new InvalidOperationException("A student already has an admission number.");
        }

        if (!StudentAdmissionNumber.IsValid(number))
        {
            throw new ArgumentException("A student admission number has the form ADM-CCCC-YYYY-NNNN.", nameof(number));
        }

        AdmissionNumber = number;
    }

    /// <summary>Records the identity document, its already encrypted number and its masked form. All three are set together. A new number is not verified.</summary>
    public void RecordIdentityDocument(IdentityDocumentType document, string encryptedNumber, string maskedNumber)
    {
        if (IsDeleted)
        {
            throw new InvalidOperationException("A deleted person cannot be changed.");
        }

        ArgumentException.ThrowIfNullOrWhiteSpace(encryptedNumber);
        ArgumentException.ThrowIfNullOrWhiteSpace(maskedNumber);
        IdentityDocument = document;
        IdentityNumberEncrypted = encryptedNumber;
        IdentityNumberMasked = maskedNumber;
        ClearIdentityVerification();
    }

    /// <summary>Marks the stored identity number as verified by the given user, at the given UTC time (EDP-27).</summary>
    public void VerifyIdentityNumber(string verifiedBy, DateTimeOffset verifiedAt)
    {
        if (IsDeleted)
        {
            throw new InvalidOperationException("A deleted person cannot be changed.");
        }

        ArgumentException.ThrowIfNullOrWhiteSpace(verifiedBy);
        if (IdentityNumberEncrypted is null)
        {
            throw new InvalidOperationException("The person has no identity number to verify.");
        }

        IdentityVerifiedAt = verifiedAt;
        IdentityVerifiedBy = verifiedBy;
    }

    /// <summary>Removes the identity document of the person, and its verification with it.</summary>
    public void ClearIdentityDocument()
    {
        IdentityDocument = null;
        IdentityNumberEncrypted = null;
        IdentityNumberMasked = null;
        ClearIdentityVerification();
    }

    private void ClearIdentityVerification()
    {
        IdentityVerifiedAt = null;
        IdentityVerifiedBy = null;
    }
}
